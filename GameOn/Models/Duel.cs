using GameOn.Models.Sudoku;

namespace GameOn.Models
{
    // Duel "Bats mon temps" : un joueur défie un collègue sur le défi du jour qu'il vient de terminer.
    // Le résultat n'est pas stocké : il se calcule à partir des deux GameSession du même DailyChallenge.
    public class Duel
    {
        public int DuelId { get; set; }
        public DateTime CreatedAt { get; set; }

        public int ChallengerId { get; set; }
        public Employee Challenger { get; set; } = null!;

        public int OpponentId { get; set; }
        public Employee Opponent { get; set; } = null!;

        // Le défi du jour sur lequel ils s'affrontent (même grille, même difficulté)
        public int DailyChallengeId { get; set; }
        public DailyChallenge DailyChallenge { get; set; } = null!;
    }
}