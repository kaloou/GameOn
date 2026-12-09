using GameOn.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using GameOn.Models;

namespace GameOn.Services
{
    public class AdminService
    {
        private readonly SessionService session;

        public AdminService(SessionService session)
        {
            this.session = session;
        }

        private async Task EnsureAdminAsync(AppDbContext context)
        {
            int? employeeId = session.User?.EmployeeId;

            if (!session.IsAdmin || employeeId == null)
            {
                throw new UnauthorizedAccessException("Accès reffusé !");
            }

            bool isAdmin = await context.Employees.AnyAsync(e => e.EmployeeId == employeeId && e.Role == Role.ADMIN);

            if (!isAdmin || !session.IsAdmin || session.User?.EmployeeId != employeeId)
            {
                throw new UnauthorizedAccessException("Accès refusé !");
            }
        }

        public async Task<(List<Company> Companies, List<Game> Games, List<DepartmentGameAccess> Departments)> LoadAsync()
        {
            using var context = new AppDbContext();

            await EnsureAdminAsync(context);

            var companies = await context.Companies.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
            var games = await context.Games.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
            var departments = await context.Departments.AsNoTracking().Include(d => d.Games).OrderBy(d => d.Name).ToListAsync();
            var rows = departments.Select(department => new DepartmentGameAccess(
                department.DepartmentId, department.CompanyId, department.Name,
                games.Select(game => new GameAccess(
                    department.DepartmentId, game.GameId, game.Name, department.Games.Any(g => g.GameId == game.GameId)
                )).ToList())
            ).ToList();

            return (companies, games, rows);
        }

        public async Task<int> SaveAccessAsync(int companyId, List<GameAccess> accesses)
        {
            using var context = new AppDbContext();

            await EnsureAdminAsync(context);

            var modifiedAccesses = accesses.Where(a => a.IsModified).ToList();

            if (modifiedAccesses.Count == 0) return 0;

            var departments = await context.Departments.Include(d => d.Games).Where(d => d.CompanyId == companyId).ToDictionaryAsync(d => d.DepartmentId);

            var games = await context.Games.ToDictionaryAsync(g => g.GameId);

            foreach (var access in modifiedAccesses)
            {
                if (!departments.TryGetValue(access.DepartmentId, out var department))
                {
                    throw new InvalidOperationException("Département invalide !");
                }

                if (!games.TryGetValue(access.GameId, out var game))
                {
                    throw new InvalidOperationException("Jeu invalide !");
                }

                bool exists = department.Games.Any(g => g.GameId == access.GameId);

                if (access.IsAllowed && !exists)
                {
                    department.Games.Add(game);
                }

                else if (!access.IsAllowed && exists)
                {
                    department.Games.Remove(game);
                }
            }
            await EnsureAdminAsync(context);

            await context.SaveChangesAsync();

            return modifiedAccesses.Count;
        }
    }
}
