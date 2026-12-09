using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameOn.Data
{
    public class SeedData
    {

        // Id du jeu Sudoku dans la table Games 
        public const int SudokuGameId = 1;

        // Jeux bonus : aucun score enregistré, mais le même accès par département que le Sudoku
        public const int BattleRobotGameId = 2;
        public const int BlackOpsGameId = 3;

        public static readonly string[] DepartmentNames =
        {
            "Gestion de projet",
            "Analyse d'affaires",
            "Analyse d'applications",
            "Développement",
            "Assurance qualité"
        };

        public static void Apply(ModelBuilder modelBuilder)
        {
            // Compagnies pour le test, avec des domaines fictifs
            var companies = new[]
            {
                new { CompanyId = 1, Name = "Hourglass Unlimited", Domain = "hourglass.test" },
                new { CompanyId = 2, Name = "Mathieu Tech", Domain = "math.test" },
                new { CompanyId = 3, Name = "edgardCoorp Tech", Domain = "bbk.test" }
            };
            modelBuilder.Entity<Models.Company>().HasData(companies);

            // Chaque compagnie reçoit les 5 départements
            var departments = new List<object>();
            int id = 1;
            foreach (var company in companies)
            {
                foreach (string name in DepartmentNames)
                {
                    departments.Add(new { DepartmentId = id++, Name = name, CompanyId = company.CompanyId });
                }
            }
            modelBuilder.Entity<Models.Department>().HasData(departments);

            // Le jeu Sudoku : chaque GameSession doit être reliée à un jeu
            modelBuilder.Entity<Models.Game>().HasData(new
            {
                GameId = SudokuGameId,
                Name = "Sudoku",
                Description = "Remplissez la grille de 9x9 avec les chiffres de 1 à 9.",
                Rules = "Chaque ligne, chaque colonne et chaque bloc de 3x3 doit contenir les chiffres de 1 à 9 une seule fois."
            });

            modelBuilder.Entity<Models.Game>().HasData(
                new
                {
                    GameId = BattleRobotGameId,
                    Name = "Battle Robot",
                    Description = "Duel de robots au tour par tour, à deux sur le même poste.",
                    Rules = "Répartissez 10 points entre vie, armure, dégâts et dextérité, puis attaquez, défendez ou rechargez à chaque tour. Le premier robot détruit perd."
                },
                new
                {
                    GameId = BlackOpsGameId,
                    Name = "Black Ops",
                    Description = "Les zombies de Call of Duty: Black Ops, dans le navigateur.",
                    Rules = "Survivez au plus grand nombre de manches face aux vagues de zombies."
                });

            // Accès aux jeux : départements 1 à 10 (compagnies 1 et 2).
            // Les départements 11 à 15 (compagnie 3) n'y ont pas accès : pour tester le refus.
            int[] gameIds = { SudokuGameId, BattleRobotGameId, BlackOpsGameId };
            modelBuilder.Entity("DepartmentGames").HasData(
                Enumerable.Range(1, 10)
                    .SelectMany(id => gameIds.Select(gameId => new { DepartmentId = id, GameId = gameId }))
                    .ToArray());

        }




    }
}
