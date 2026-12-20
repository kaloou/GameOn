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
            // Format invalide : inutile d'interroger la base (et pas de BCrypt sur une saisie de 10 000 caractères)
            if (AccountValidator.ValidateEmail(email) != null
                || string.IsNullOrEmpty(password)
                || password.Length > AccountValidator.PasswordMaxLength)
            {
                return null;
            }

            using var context = new AppDbContext();

            Employee? employee = await context.Employees
                .Include(e => e.Department)
                .FirstOrDefaultAsync(e => e.Email == AccountValidator.NormalizeEmail(email));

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
            // Toutes les règles, revérifiées ici même si l'écran l'a déjà fait
            string? error = AccountValidator.ValidateEmail(email)
                            ?? AccountValidator.ValidateName(firstName, "Le prénom")
                            ?? AccountValidator.ValidateName(lastName, "Le nom")
                            ?? AccountValidator.ValidatePassword(password);
            if (error != null)
                throw new InvalidOperationException(error);

            // Valeurs nettoyées : ce sont elles qu'on enregistre
            email = AccountValidator.NormalizeEmail(email);
            firstName = AccountValidator.NormalizeName(firstName);
            lastName = AccountValidator.NormalizeName(lastName);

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

            var employee = new Employee(0, email, firstName, lastName, hash, Role.EMPLOYEE)
            {
                Department = company.Departments.First(d => d.DepartmentId == departmentId)
            };

            context.Employees.Add(employee);
            await context.SaveChangesAsync();

            return employee;
        }

        // "emilie@hourglass.test" -> "hourglass.test" ; null si le courriel est invalide
        private static string? ExtractDomain(string email)
        {
            if (AccountValidator.ValidateEmail(email) != null) return null;
            return AccountValidator.NormalizeEmail(email).Split('@')[1];
        }




    }
}
