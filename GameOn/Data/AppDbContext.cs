using DotNetEnv;
using GameOn.Models;
using GameOn.Models.Sudoku;
using GameOn.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace GameOn.Data
{
    public class AppDbContext : DbContext
    {
        // Une table par DbSet
        public DbSet<Duel> Duels => Set<Duel>();
        public DbSet<Company> Companies => Set<Company>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<Game> Games => Set<Game>();
        public DbSet<GameSession> GameSessions => Set<GameSession>();
        public DbSet<GameScore> GameScores => Set<GameScore>();
        public DbSet<DailyChallenge> DailyChallenges => Set<DailyChallenge>();

        // Version fixe du serveur : AutoDetect se connecte de façon synchrone et fige l'interface si la base ne répond pas
        private static readonly ServerVersion ServerVersion = new MySqlServerVersion(new Version(8, 0, 46));

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (optionsBuilder.IsConfigured) return;

            // Nécessaire aussi pour les commandes de migration, qui ne passent pas par App.xaml.cs
            Env.TraversePath().Load();

            string connection = Environment.GetEnvironmentVariable("DB_CONNECTION")
                ?? throw new InvalidOperationException("DB_CONNECTION est absent du fichier .env");

            optionsBuilder.UseMySql(connection, ServerVersion);
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // Les enums sont stockés en texte ("ADMIN", "EASY"...) plutôt qu'en nombre : plus lisible en base
            configurationBuilder.Properties<Role>().HaveConversion<string>();
            configurationBuilder.Properties<Difficulty>().HaveConversion<string>();
            configurationBuilder.Properties<Status>().HaveConversion<string>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Clés primaires dont le nom ne suit pas la convention (Id ou NomDeLaClasseId)
            modelBuilder.Entity<GameSession>().HasKey(s => s.SessionId);
            modelBuilder.Entity<GameScore>().HasKey(s => s.ScoreId);
            modelBuilder.Entity<DailyChallenge>().HasKey(c => c.ChallengeId);

            // Un seul défi par jour et par difficulté : l'index unique bloque les doublons,
            // même si deux générations tournent en même temps
            modelBuilder.Entity<DailyChallenge>(c =>
            {
                c.Property(x => x.Difficulty).HasMaxLength(20);
                c.HasIndex(x => new { x.Date, x.Difficulty }).IsUnique();
            });

            // Email unique (une longueur max est obligatoire pour un index MySQL)
            modelBuilder.Entity<Employee>(e =>
            {
                e.Property(x => x.Email).HasMaxLength(255);
                e.HasIndex(x => x.Email).IsUnique();
                e.Property(x => x.Firstname).HasMaxLength(AccountValidator.NameMaxLength);
                e.Property(x => x.Lastname).HasMaxLength(AccountValidator.NameMaxLength);
            });

            modelBuilder.Entity<Company>(c =>
            {
                c.Property(x => x.Domain).HasMaxLength(255);
                c.HasIndex(x => x.Domain).IsUnique();
            });

            // Point 4 : Preferences (List<int>) stockée en texte "1,3,5"
            modelBuilder.Entity<Employee>()
                .Property(e => e.Preferences)
                .HasConversion(
                    liste => string.Join(',', liste),
                    texte => texte.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                  .Select(s => int.Parse(s))
                                  .ToList(),
                    new ValueComparer<List<int>>(
                        (a, b) => a!.SequenceEqual(b!),
                        l => l.Aggregate(0, (h, v) => HashCode.Combine(h, v)),
                        l => l.ToList()));

            // Accès aux jeux par département (plusieurs à plusieurs) : table DepartmentGames
            modelBuilder.Entity<Department>()
                .HasMany(d => d.Games)
                .WithMany(g => g.Departments)
                .UsingEntity<Dictionary<string, object>>(
                    "DepartmentGames",
                    game => game.HasOne<Game>().WithMany().HasForeignKey("GameId"),
                    department => department.HasOne<Department>().WithMany().HasForeignKey("DepartmentId"),
                    table => table.HasKey("DepartmentId", "GameId"));

            // Duels, deux relations vers Employee
            modelBuilder.Entity<Duel>(d =>
            {
                d.HasOne(x => x.Challenger).WithMany().HasForeignKey(x => x.ChallengerId);
                d.HasOne(x => x.Opponent).WithMany().HasForeignKey(x => x.OpponentId);

                // On ne défie pas deux fois la même personne sur le même défi
                d.HasIndex(x => new { x.ChallengerId, x.OpponentId, x.DailyChallengeId }).IsUnique();
            });

            // Le sujet exige de conserver toutes les données :
            // supprimer une ligne ne doit jamais effacer en cascade l'historique lié
            foreach (var key in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            {
                key.DeleteBehavior = DeleteBehavior.Restrict;
            }

            SeedData.Apply(modelBuilder);

        }
    }
}