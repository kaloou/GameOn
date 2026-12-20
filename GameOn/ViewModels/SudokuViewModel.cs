using GameOn.Commande;
using GameOn.Data;
using GameOn.Games.Sudoku;
using GameOn.Models;
using GameOn.Models.Sudoku;
using GameOn.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Windows.Threading;

namespace GameOn.ViewModels
{
    // Une touche du pavé numérique et le nombre de fois où son chiffre reste à placer
    public record NumberKey(int Number, int Remaining);

    // Un des meilleurs temps du jour, placé sur la barre « Course du jour »
    public record RaceMarker(int Rank, double Left);

    public class SudokuViewModel : BaseViewModel
    {
        // Collection qui contiendra les 81 cases du Sudoku
        public ObservableCollection<SudokuCell> Cells { get; set; }

        // Moteur qui récupère et convertit la grille de Sudoku
        private SudokuEngine sudokuEngine;

        // Commande qui permet de revenir à la page d'accueil des jeux
        public RelaisCommande BackCommand { get; }

        // Tableau qui stocke la solution du Sudoku
        private int[,]? solutionGrid;

        // Sauvegarde de la partie 
        private readonly SessionService session;
        private readonly GameSessionService sessions;
        private readonly IDailyChallengeProvider challenges;
        private DailyChallenge? challenge;   // défi du jour chargé pour cette partie


        private readonly Difficulty difficulty;
        private int? sessionId;                   // null tant que la partie n'existe pas en base
        private bool saveInProgress;
        private bool savePending;
        private DateTime? startedAt;

        // Minuteur qui actualise le chrono chaque seconde
        private readonly DispatcherTimer timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        // Temps depuis le lancement de la partie
        private TimeSpan time = TimeSpan.Zero;

        // Propriété qui actualise l'affichage quand le temps change
        public TimeSpan Time
        {
            get => time;

            private set
            {
                time = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FormattedTime));
                RefreshRace();
            }
        }

        // Conversion du temps dans le format d'affichage
        public string FormattedTime => Format(Time);

        private static string Format(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");

        // Niveau affiché dans la pastille (EASY, NORMAL, HARD) et type de partie
        public string DifficultyLabel => difficulty switch
        {
            Difficulty.EASY or Difficulty.EASY_CASUAL => "EASY",
            Difficulty.HARD or Difficulty.HARD_CASUAL => "HARD",
            _ => "NORMAL"
        };
        public string Title => IsCasual ? "Entraînement" : "Sudoku du jour";

        // Affiché à la place de la grille tant qu'elle n'est pas chargée
        private string loadMessage = "Chargement de la grille…";
        public string LoadMessage
        {
            get => loadMessage;
            private set { loadMessage = value; OnPropertyChanged(); }
        }

        // ===== Case sélectionnée et pavé numérique =====
        private SudokuCell? selectedCell;

        public void SelectCell(SudokuCell? cell)
        {
            selectedCell = cell;
            RefreshHighlights();
        }

        // Flèches du clavier : déplace la sélection sans sortir de la grille
        public void MoveSelection(int rows, int columns)
        {
            if (Cells.Count != 81) return;

            int row = selectedCell == null ? 0 : Math.Clamp(selectedCell.Row + rows, 0, 8);
            int column = selectedCell == null ? 0 : Math.Clamp(selectedCell.Column + columns, 0, 8);
            SelectCell(Cells[row * 9 + column]);
        }

        // Place un chiffre (ou une note) dans la case sélectionnée
        public void EnterNumber(int number)
        {
            if (selectedCell == null || !selectedCell.IsEditable) return;

            if (IsNoteMode)
            {
                ManageNote(selectedCell, number);
            }
            else
            {
                selectedCell.CellValue = number;
                ClearNotes(selectedCell);
            }
        }

        // Efface le chiffre de la case sélectionnée, ou ses notes si elle est vide
        public void EraseCell()
        {
            if (selectedCell == null || !selectedCell.IsEditable) return;

            if (selectedCell.IsEmpty)
            {
                ClearNotes(selectedCell);
            }
            else
            {
                selectedCell.CellValue = 0;
            }
        }

        // Remplit la case sélectionnée avec la bonne réponse
        public void RevealCell()
        {
            if (selectedCell != null && selectedCell.IsEditable)
            {
                selectedCell.CellValue = GiveCellAnswer(selectedCell);
            }
        }

        // Retire tous les chiffres et notes du joueur
        public void ResetGrid()
        {
            foreach (SudokuCell cell in Cells)
            {
                if (cell.IsEditable)
                {
                    cell.CellValue = 0;
                    ClearNotes(cell);
                }
            }
        }

        private static void ClearNotes(SudokuCell cell)
        {
            foreach (SudokuNote note in cell.Notes)
            {
                note.IsVisible = false;
            }
        }

        private void RefreshHighlights()
        {
            foreach (SudokuCell cell in Cells)
            {
                if (selectedCell == null)
                    cell.Highlight = CellHighlight.None;
                else if (cell == selectedCell)
                    cell.Highlight = CellHighlight.Selected;
                else if (!cell.IsEmpty && cell.CellValue == selectedCell.CellValue)
                    cell.Highlight = CellHighlight.SameValue;
                else if (cell.Row == selectedCell.Row || cell.Column == selectedCell.Column
                         || (cell.BlockRow == selectedCell.BlockRow && cell.BlockColumn == selectedCell.BlockColumn))
                    cell.Highlight = CellHighlight.Related;
                else
                    cell.Highlight = CellHighlight.None;
            }
        }

        public List<NumberKey> NumberKeys => Enumerable.Range(1, 9)
            .Select(n => new NumberKey(n, Math.Max(0, 9 - Cells.Count(c => c.CellValue == n))))
            .ToList();

        public string CompletionText => $"{Cells.Count(c => !c.IsEmpty) * 100 / 81} %";

        // Tout ce qui dépend du contenu de la grille
        private void RefreshGrid()
        {
            OnPropertyChanged(nameof(IsGridComplete));
            OnPropertyChanged(nameof(CanConfirm));
            OnPropertyChanged(nameof(NumberKeys));
            OnPropertyChanged(nameof(CompletionText));
            RefreshHighlights();
        }

        // ===== Course du jour : mon chrono face aux 4 meilleurs temps de la compagnie =====
        private const double RaceWidth = 478; // largeur de la barre dans SudokuView (500) moins une pastille (22)

        private readonly ScoreService scores;
        private List<TimeSpan> topTimes = new();

        // L'entraînement n'est pas classé
        public bool HasRace => !IsCasual;

        private double RacePosition(TimeSpan t)
        {
            // La barre s'allonge quand le joueur dépasse le dernier temps
            TimeSpan longest = topTimes.Append(Time).Append(TimeSpan.FromMinutes(1)).Max();
            return t / longest * RaceWidth / 1.15;
        }

        public double PlayerPosition => RacePosition(Time);

        public List<RaceMarker> RaceMarkers => topTimes.Select((t, i) => new RaceMarker(i + 1, RacePosition(t))).ToList();

        public string RaceText
        {
            get
            {
                if (topTimes.Count == 0) return "Aucun temps pour l'instant";
                return Time < topTimes[0] && !IsFinished
                    ? $"Record du jour dans {Format(topTimes[0] - Time)}"
                    : $"Record du jour : {Format(topTimes[0])}";
            }
        }

        private void RefreshRace()
        {
            OnPropertyChanged(nameof(PlayerPosition));
            OnPropertyChanged(nameof(RaceMarkers));
            OnPropertyChanged(nameof(RaceText));
        }

        private async Task LoadRaceAsync()
        {
            if (IsCasual) return;

            try
            {
                topTimes = (await scores.GetLeaderboardAsync(session.User!.Department.CompanyId, SeedData.SudokuGameId,
                        difficulty, DateTime.Today, DateTime.Today, live: true))
                    .Select(p => p.BestTime).Order().Take(4).ToList();
                RefreshRace();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Course du jour indisponible : {ex.Message}");
            }
        }

        // Booléen qui définit si la partie est terminée
        private bool isFinished;

        public bool IsFinished
        {
            get => isFinished;
            private set
            {
                if (isFinished != value)
                {
                    isFinished = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(CanConfirm));
                }
            }
        }

        // Booléen qui définir le statut du bouton "Confirmer". Il n'est actif que si la grille est pleine et la partie pas encore terminée
        public bool CanConfirm => IsGridComplete && !IsFinished;


        // Booléen qui définit si la grille de sudoku est en mode notes ou pas
        private bool isNoteMode;

        public bool IsNoteMode
        {
            get
            {
                return isNoteMode;
            }
            set
            {
                if (isNoteMode != value)
                {
                    isNoteMode = value;
                    OnPropertyChanged();
                }
            }
        }

        // ===== Duel =====
        private readonly DuelService duels;

        // Collègues qu'on peut défier (chargés une fois la grille terminée)
        private List<ColleagueOption> colleagues = new();
        public List<ColleagueOption> Colleagues
        {
            get => colleagues;
            private set
            {
                colleagues = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanChallenge));
            }
        }

        private ColleagueOption? selectedColleague;
        public ColleagueOption? SelectedColleague
        {
            get => selectedColleague;
            set { selectedColleague = value; OnPropertyChanged(); }
        }

        // Message après l'envoi (succès ou refus)
        private string duelMessage = string.Empty;
        public string DuelMessage
        {
            get => duelMessage;
            private set { duelMessage = value; OnPropertyChanged(); }
        }

        public bool CanChallenge => IsFinished && !IsCasual && Colleagues.Count > 0;

        // En casual, on peut demander des réponses : un duel ne serait pas équitable
        private bool IsCasual =>
            difficulty == Difficulty.EASY_CASUAL
            || difficulty == Difficulty.MEDIUM_CASUAL
            || difficulty == Difficulty.HARD_CASUAL;

        public RelaisCommande ChallengeCommand { get; }


        // Initialisation des cases, du moteur sudoku et de la commande de retour
        public SudokuViewModel(Action back, Difficulty difficulty, SessionService session,
               GameSessionService sessions, IDailyChallengeProvider challenges, DuelService duels, ScoreService scores)
        {
            Cells = new ObservableCollection<SudokuCell>();
            sudokuEngine = new SudokuEngine();

            this.session = session;
            this.sessions = sessions;
            this.difficulty = difficulty;
            this.challenges = challenges;

            this.duels = duels;
            this.scores = scores;

            ChallengeCommand = new RelaisCommande(
                async () => await SendChallengeAsync(),
                () => SelectedColleague != null);

            // Actualisation du chrono chaque seconde
            timer.Tick += (sender, e) =>
            {
                UpdateTimer();
            };

            // Reprend la partie du jour si elle existe, sinon charge le défi du jour
            // (casual et classé ont chacun leur propre défi)
            _ = StartGameAsync();

            BackCommand = new RelaisCommande(back);
        }

        // Actualisation du temps écoulé à partir de l'heure du début de la partie
        private void UpdateTimer()
        {
            if (startedAt != null && !IsFinished)
            {
                Time = DateTime.Now - startedAt.Value;
            }
        }

        // Démarrage du chrono
        public void StartTimer()
        {
            UpdateTimer();
            timer.Start();
        }

        // Arrêt du chrono (lorsque le joueur quitte la page)
        public void StopTimer()
        {
            timer.Stop();
        }

        // Relance du chrono (lorsque le joueur revient sur le jeu)
        public void ResumeTimer()
        {
            if (startedAt != null && !IsFinished)
            {
                StartTimer();
            }
        }

        // Récupèration de la grille depuis le moteur Sudoku
        public async Task LoadSudokuAsync(Difficulty difficulty)
        {
            try
            {
                int[,] grid = await sudokuEngine.GetSudokuBaseGridAsync(difficulty);
                int[,] solution = await sudokuEngine.GetSudokuSolutionGridAsync(difficulty);
                solutionGrid = solution;

                foreach (SudokuCell cell in Cells)
                {
                    cell.PropertyChanged -= Cell_PropertyChanged;

                    foreach (SudokuNote note in cell.Notes)
                    {
                        note.PropertyChanged -= Note_PropertyChanged;
                    }
                }
                Cells.Clear();

                for (int row = 0; row < 9; row++)
                {
                    for (int col = 0; col < 9; col++)
                    {
                        int value = grid[row, col];
                        bool isEditable = value == 0;

                        SudokuCell cell = new SudokuCell(value, row, col, isEditable);

                        AddCell(cell);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur dans l'affichage du Sudoku : {ex.Message}");
            }
        }

        // Vérification de la validité de la grille
        public bool IsGridValid()
        {
            if (solutionGrid == null || Cells.Count != 81)
            {
                return false;
            }
            else
            {
                foreach (SudokuCell cell in Cells)
                {
                    if (cell.CellValue != solutionGrid[cell.Row, cell.Column])
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        // Vérifie que la grille est bien chargée et complète
        public bool IsGridComplete
        {
            get
            {
                return Cells.Count == 81 && Cells.All(c => c.CellValue != 0);
            }
        }

        // Retourne la réponse de la case sélectionnée par le joueur (uniquement disponible pour le mode Casual en production)
        public int GiveCellAnswer(SudokuCell selectedCell)
        {
            if (solutionGrid == null)
            {
                return 0;
            }
            else
            {
                return solutionGrid[selectedCell.Row, selectedCell.Column];
            }
        }

        // Changement du mode (notes ou pas)
        public void SwitchNoteMode()
        {
            IsNoteMode = !IsNoteMode;
        }

        // Ajout d'une note dans une case vide (valeurs 1 à 9)
        public void ManageNote(SudokuCell cell, int value)
        {
            if (cell.IsEditable && cell.CellValue == 0 && value >= 1 && value <= 9)
            {
                SudokuNote note = cell.Notes[value - 1];
                note.IsVisible = !note.IsVisible;
            }
        }

        // Actualisation de l'état du bouton "Confirmer" lorsqu'une case change
        private void Cell_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SudokuCell.CellValue))
            {
                RefreshGrid();
                _ = SaveGameAsync();
            }
        }

        // [TEMPORAIRE] Remplissage de la grille avec la solution
        public void SolveGrid()
        {
            if (solutionGrid != null && Cells.Count == 81)
            {
                foreach (SudokuCell cell in Cells)
                {
                    if (cell.IsEditable)
                    {
                        cell.CellValue = solutionGrid[cell.Row, cell.Column];
                        ClearNotes(cell);
                    }
                }
            }
        }


        // ===== Sauvegarde de la partie (Save a game) =====

        // Reprise de la partie du jour, ou création d'une nouvelle partie
        private async Task StartGameAsync()
        {
            _ = LoadRaceAsync();

            try
            {
                int employeeId = session.User!.EmployeeId;

                GameSession? gameSession = await sessions.FindDailySessionAsync(
                    employeeId, SeedData.SudokuGameId, difficulty);

                if (gameSession != null)
                {
                    challenge = gameSession.DailyChallenge!;
                    RestoreGame(SudokuSaveData.FromJson(gameSession.GameData));
                    sessionId = gameSession.SessionId;
                    startedAt = gameSession.StartedAt;

                    // Partie du jour déjà terminée : on l'affiche, verrouillée
                    if (gameSession.Status == Status.COMPLETED)
                    {
                        Time = (gameSession.CompletedAt ?? DateTime.Now) - gameSession.StartedAt;
                        LockGrid();
                    }
                    else
                    {
                        StartTimer();
                    }

                    // Préparation des défis manquants d'aujourd'hui et de demain
                    _ = PrepareDailyChallengesAsync(DateTime.Today);

                    return;
                }

                await LoadChallengeAsync();

                // la grille n'a pas pu être chargée
                if (Cells.Count != 81) return;

                GameSession newSession = await sessions.CreateSessionAsync(
                                employeeId, SeedData.SudokuGameId,
                                challenge!.ChallengeId,
                                CreateSaveData().ToJson());
                sessionId = newSession.SessionId;
                startedAt = newSession.StartedAt;

                StartTimer();

                // Préparation des défis manquants d'aujourd'hui et de demain
                _ = PrepareDailyChallengesAsync(DateTime.Today);

                // Enregistre les coups joués pendant la création de la partie
                _ = SaveGameAsync();
            }
            catch (Exception ex)
            {
                if (Cells.Count != 81)
                {
                    LoadMessage = "Grille indisponible. Vérifiez votre connexion, puis relancez le défi.";
                }
                System.Diagnostics.Debug.WriteLine($"Erreur de sauvegarde du Sudoku : {ex.Message}");
            }
        }


        // ===== Fin de la partie (Complete a game) =====

        // Vérifie la condition de fin (grille = solution) puis enregistre le résultat.
        // Renvoie le temps de résolution, ou null si la grille est fausse / la partie n'a pas pu être enregistrée.
        public async Task<TimeSpan?> CompleteGameAsync()
        {
            if (IsFinished || sessionId == null || startedAt == null || !IsGridValid())
            {
                return null;
            }

            DateTime? completedAt = await sessions.CompleteAsync(sessionId.Value, CreateSaveData().ToJson());
            if (completedAt == null)
            {
                return null; // la partie n'était plus en cours en base (déjà terminée ou expirée)
            }

            timer.Stop();
            Time = completedAt.Value - startedAt.Value;

            LockGrid();
            _ = LoadRaceAsync(); // mon temps fait maintenant partie de la course
            return Time;
        }

        // Bloque la grille et coupe la sauvegarde
        private void LockGrid()
        {
            IsFinished = true;
            foreach (SudokuCell cell in Cells)
            {
                cell.IsEditable = false;
            }

            // Grille terminée : on peut maintenant défier un collègue
            OnPropertyChanged(nameof(CanChallenge));
            _ = LoadColleaguesAsync();

        }

        // Ajoute une case à la grille et écoute ses changements (valeur et notes)
        private void AddCell(SudokuCell cell)
        {
            cell.PropertyChanged += Cell_PropertyChanged;
            foreach (SudokuNote note in cell.Notes)
            {
                note.PropertyChanged += Note_PropertyChanged;
            }
            Cells.Add(cell);
        }

        private void Note_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SudokuNote.IsVisible))
            {
                _ = SaveGameAsync();
            }
        }

        // État actuel de la grille et  données à sauvegarder
        private SudokuSaveData CreateSaveData()
        {
            var data = new SudokuSaveData();

            foreach (SudokuCell cell in Cells)
            {
                int i = cell.Row * 9 + cell.Column;
                data.Valeurs[i] = cell.CellValue;
                data.Notes[i] = cell.Notes.Where(n => n.IsVisible).Select(n => n.NoteValue).ToArray();
            }

            return data;
        }

        // Grille de départ et solution depuis le défi du jour, progression depuis la sauvegarde
        private void RestoreGame(SudokuSaveData data)
        {
            int[,] grid = sudokuEngine.JsonToList(challenge!.ChallengeData, "puzzle");
            solutionGrid = sudokuEngine.JsonToList(challenge.ChallengeData, "solution");
            Cells.Clear();

            for (int i = 0; i < 81; i++)
            {
                bool isEditable = grid[i / 9, i % 9] == 0;
                var cell = new SudokuCell(data.Valeurs[i], i / 9, i % 9, isEditable);

                foreach (int note in data.Notes[i])
                {
                    cell.Notes[note - 1].IsVisible = true;
                }

                AddCell(cell); // abonnement APRÈS avoir rempli la case : la restauration ne déclenche pas de sauvegarde
            }

            LoadMessage = string.Empty;
            RefreshGrid();
        }


        // Sauvegarde garantie quand le joueur quitte le jeu (changement d'écran ou fermeture).
        // Attend la fin d'une sauvegarde en cours, puis enregistre l'état final.
        public async Task QuitAsync()
        {
            StopTimer();

            if (sessionId == null || IsFinished) return;

            while (saveInProgress)
            {
                await Task.Delay(50);
            }

            try
            {
                await sessions.SaveAsync(sessionId.Value, CreateSaveData().ToJson());
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur de sauvegarde du Sudoku : {ex.Message}");
            }
        }

        // Sauvegarde à chaque coup. Si plusieurs coups arrivent pendant une sauvegarde
        private async Task SaveGameAsync()
        {
            if (sessionId == null || IsFinished) return;

            if (saveInProgress)
            {
                savePending = true;
                return;
            }

            saveInProgress = true;
            try
            {
                do
                {
                    savePending = false;
                    await sessions.SaveAsync(sessionId.Value, CreateSaveData().ToJson());
                }
                while (savePending);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur de sauvegarde du Sudoku : {ex.Message}");
            }
            finally
            {
                saveInProgress = false;
            }
        }

        // Charge la grille et la solution depuis le défi du jour (une seule source : grille et solution correspondent)
        private async Task LoadChallengeAsync()
        {
            challenge = await challenges.GetDailyChallengeAsync(difficulty);

            int[,] grid = sudokuEngine.JsonToList(challenge.ChallengeData, "puzzle");
            solutionGrid = sudokuEngine.JsonToList(challenge.ChallengeData, "solution");

            Cells.Clear();
            for (int row = 0; row < 9; row++)
            {
                for (int col = 0; col < 9; col++)
                {
                    int value = grid[row, col];
                    AddCell(new SudokuCell(value, row, col, value == 0));
                }
            }

            LoadMessage = string.Empty;
            RefreshGrid();
        }

        // Génération en arrière-plan des défis manqaunts d'aujourd'hui et de demain
        private async Task PrepareDailyChallengesAsync(DateTime date)
        {
            try
            {
                await challenges.GenerateMissingDailyChallengesAsync(date);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur dans la génération des défis du jour : {ex.Message}");
            }

            try
            {
                await challenges.GenerateMissingDailyChallengesAsync(date.AddDays(1));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur dans la génération des défis de demain : {ex.Message}");
            }
        }

        // ===== Duel "Bats mon temps" =====

        private async Task LoadColleaguesAsync()
        {
            if (IsCasual) return;

            try
            {
                Colleagues = await duels.GetColleaguesAsync(session.User!.EmployeeId, SeedData.SudokuGameId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Collègues indisponibles : {ex.Message}");
            }
        }

        private async Task SendChallengeAsync()
        {
            if (SelectedColleague == null || challenge == null) return;

            try
            {
                await duels.SendDuelAsync(session.User!.EmployeeId, SelectedColleague.EmployeeId, challenge.ChallengeId);
                DuelMessage = "Défi envoyé ! Il le verra sur son accueil.";
            }
            catch (InvalidOperationException ex)
            {
                // Refus prévus par DuelService (déjà défié, grille non terminée...)
                DuelMessage = ex.Message;
            }
            catch (Exception)
            {
                DuelMessage = "Connexion à la base de données impossible. Réessayez plus tard.";
            }
        }

    }
}
