using GameOn.Data;
using GameOn.Models;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace GameOn.Services
{
    public class AuthService
    {

        private const int MinPasswordLength = 8;

        // Connexion : renvoie l'employé, ou null si le courriel ou le mot de passe est incorrect
        public async Task<Employee?> LoginAsync(string email, string password)
        {
            using var context = new AppDbContext();

            Employee? employee = await context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.Email == Normalize(email));

            // Même réponse si le courriel est inconnu ou le mot de passe faux
            if (employee == null || !BCrypt.Net.BCrypt.Verify(password, employee.Password))
                return null;

            return employee;
        }

        // Inscription trouve la compagnie d'après le domaine du courriel 
        public async Task<Company?> FindCompanyAsync(string email)
        {
            string? domain = ExtractDomain(email);
            if (domain == null) return null;

            using var context = new AppDbContext();
            return await context.Companies
                .Include(c => c.Departments)
                .FirstOrDefaultAsync(c => c.Domain == domain);
        }

        // Inscription: crée le compte. Lance une exception avec un message affichable si c'est refusé.
        public async Task<Employee> RegisterAsync(string email, string firstName, string lastName,
                                          string password, int departmentId)
        {
            email = Normalize(email);

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
                throw new InvalidOperationException("Le prénom et le nom sont obligatoires.");

            if (password.Length < MinPasswordLength)
                throw new InvalidOperationException($"Le mot de passe doit contenir au moins {MinPasswordLength} caractères.");

            using var context = new AppDbContext();

            // Le domaine doit appartenir à une entreprise reconnue
            string? domain = ExtractDomain(email);
            Company? company = await context.Companies
                .Include(c => c.Departments)
                .FirstOrDefaultAsync(c => c.Domain == domain);

            if (company == null)
                throw new InvalidOperationException("Ce courriel n'appartient à aucune entreprise reconnue.");


            if (!company.Departments.Any(d => d.DepartmentId == departmentId))
                throw new InvalidOperationException("Département invalide pour cette entreprise.");

            if (await context.Employees.AnyAsync(e => e.Email == email))
                throw new InvalidOperationException("Un compte existe déjà avec ce courriel.");

            string hash = BCrypt.Net.BCrypt.HashPassword(password);

            var employee = new Employee(0, email, firstName.Trim(), lastName.Trim(), hash, Role.EMPLOYEE)
            {
                Department = company.Departments.First(d => d.DepartmentId == departmentId)
            };

            context.Employees.Add(employee);
            await context.SaveChangesAsync();

            return employee;
        }

        private static string Normalize(string email) => email.Trim().ToLower();

        private static string? ExtractDomain(string email)
        {
            string[] parts = Normalize(email).Split('@');
            return parts.Length == 2 && parts[0].Length > 0 && parts[1].Contains('.')
                ? parts[1]
                : null;
        }



    }
}
