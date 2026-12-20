using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Documents;

namespace GameOn.Models.Sudoku
{
    // Related : même ligne, colonne ou bloc que la case sélectionnée ; SameValue : même chiffre
    public enum CellHighlight
    {
        None,
        Related,
        SameValue,
        Selected,
    }

    public class SudokuCell : INotifyPropertyChanged
    {
        // Valeur de la case (entre 0 et 9), avec 0 uniquement comme valeur de case vide
        private int cellValue;

		public int CellValue
		{
			get { return cellValue; }
			set
			{
				if (value < 0 || value >= 10)
				{
					throw new ArgumentOutOfRangeException("The cell value must be between 0 and 9, with 0 only for the empty cells !");
				}

				if (value != cellValue)
				{
                    cellValue = value;
					OnPropertyChanged();
					OnPropertyChanged(nameof(DisplayValue));
					OnPropertyChanged(nameof(IsEmpty));
                }
			}
		}

        // Ligne de la case (entre 0 et 8)
        private int row;

		public int Row
		{
			get { return row; }
			set
			{
                if (value < 0 || value > 8)
                {
                    throw new ArgumentOutOfRangeException("The cell row must be between 0 and 8 !");
                }

                row = value;
			}
		}

        // Colonne de la case (entre 0 et 8)
        private int column;

		public int Column
		{
			get { return column; }
			set
			{
                if (value < 0 || value > 8)
                {
                    throw new ArgumentOutOfRangeException("The cell column must be between 0 and 8 !");
                }

                column = value;
			}
		}

        // Ligne du bloc de la case (entre 0 et 2) => C'est-à-dire, la position verticale du bloc dans lequel se trouve la case
        private int blockRow;

		public int BlockRow
		{
			get { return blockRow; }
			set
			{
                if (value < 0 || value > 2)
                {
                    throw new ArgumentOutOfRangeException("The block row of the cell must be between 0 and 2 !");
                }

                blockRow = value;
			}
		}

        // Colonne du bloc de la case (entre 0 et 2) => C'est-à-dire, la position horizontale du bloc dans lequel se trouve la case
        private int blockColumn;

		public int BlockColumn
		{
			get { return blockColumn; }
			set
			{
                if (value < 0 || value > 2)
                {
                    throw new ArgumentOutOfRangeException("The block column of the cell must be between 0 and 2 !");
                }

                blockColumn = value;
			}
		}

		// Booléen qui définit si la case est modifiable ou non
		private bool isEditable;

		public bool IsEditable
		{
			get { return isEditable; }
			set
			{
				if (isEditable != value)
				{
					isEditable = value;
					OnPropertyChanged(); // la grille se verrouille à la fin de la partie
				}
			}
		}

		// Collection qui contient les 9 notes possibles (valeurs 1 à 9)
		private ObservableCollection<SudokuNote> notes;

		public ObservableCollection<SudokuNote> Notes
		{
			get { return notes; }
		}


		// Évènement qui permet de notifier l'interface lorsqu'une propriété est modifiée (en l'occurence, la valeur de la cellule)
		public event PropertyChangedEventHandler? PropertyChanged;

        // Méthode qui permet de déclancher l'évènement PropertyChanged pour la propriété concernée (en l'occurence, la valeur de la cellule)
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
		{
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}

		// Valeur affichée dans la grille (les cases 0 sont vides)
		public string DisplayValue
		{
			get
			{
				return CellValue == 0 ? "" : CellValue.ToString();
			}
			set
			{
				if (int.TryParse(value, out int result))
				{
					CellValue = result;
				}
				else if (string.IsNullOrEmpty(value))
				{
					CellValue = 0;
				}
			}
		}

		// Indique si la case est vide ou non (valeur 0)
		public bool IsEmpty
		{
			get { return CellValue == 0; }
		}

		// Épaisseur des bordures, configurée pour séparer les blocs de 3 x 3
		public Thickness BorderThickness
		{
			get
			{
				return new Thickness(
					Column is 3 or 6 ? 3 : 0, // Séparation à gauche du bloc
					Row is 3 or 6 ? 3 : 0,    // Séparation au-dessus du bloc
					0,
					0
				);
			}
		}

		// Surlignage de la case selon la case sélectionnée
		private CellHighlight highlight;

		public CellHighlight Highlight
		{
			get { return highlight; }
			set
			{
				if (highlight != value)
				{
					highlight = value;
					OnPropertyChanged();
				}
			}
		}

		// Constructeur d'une case
        public SudokuCell(int cellValue, int row, int column, bool isEditable)
        {
            CellValue = cellValue;
            Row = row;
            Column = column;
            IsEditable = isEditable;
            BlockRow = Row / 3;
            BlockColumn = Column / 3;

			notes = new ObservableCollection<SudokuNote>();
			for (int i = 1; i <= 9; i++)
			{
				notes.Add(new SudokuNote(i));
			}
        }
    }
}
