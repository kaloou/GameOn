using System.Text.RegularExpressions;

namespace GameOn.Services
{
    // Règles de validation des comptes (inscription et connexion), réunies à un seul endroit
    public static class AccountValidator
    {
        public const int EmailMaxLength = 254;
        public const int EmailLocalMaxLength = 64;
        public const int NameMinLength = 2;
        public const int NameMaxLength = 50;
        public const int PasswordMinLength = 8;
        public const int PasswordMaxLength = 64;


        private static readonly Regex LocalPartRegex =
            new Regex(@"^[a-z0-9_+\-]+(\.[a-z0-9_+\-]+)*$", RegexOptions.Compiled);

        // Domaine : segments de lettres, chiffres et tirets séparés par des points,
        private static readonly Regex DomainRegex =
            new Regex(@"^([a-z0-9]([a-z0-9\-]*[a-z0-9])?\.)+[a-z]{2,}$", RegexOptions.Compiled);

        // Nom : des lettres (accents compris), séparées par UN espace, un tiret ou une apostrophe
        // ex. "Émilie", "Marc-Antoine", "O'Brien", "De La Fontaine"
        private static readonly Regex NameRegex =
            new Regex(@"^\p{L}+([ '’\-]\p{L}+)*$", RegexOptions.Compiled);

        private static readonly Regex MultipleSpaces =
            new Regex(@"\s+", RegexOptions.Compiled);

        // "  Emilie@Hourglass.TEST " -> "emilie@hourglass.test"
        public static string NormalizeEmail(string? email)
        {
            return (email ?? "").Trim().ToLowerInvariant();
        }

        // "  Marc   Antoine " -> "Marc Antoine"
        public static string NormalizeName(string? name)
        {
            return MultipleSpaces.Replace((name ?? "").Trim(), " ");
        }

        public static string? ValidateEmail(string? email)
        {
            string value = NormalizeEmail(email);

            if (value.Length == 0)
                return "Le courriel est obligatoire.";
            if (value.Length > EmailMaxLength)
                return $"Le courriel ne peut pas dépasser {EmailMaxLength} caractères.";
            if (value.Any(char.IsWhiteSpace))
                return "Le courriel ne doit pas contenir d'espace.";

            string[] parts = value.Split('@');
            if (parts.Length != 2)
                return "Le courriel doit contenir un seul @ (ex. prenom.nom@entreprise.com).";

            string localPart = parts[0];
            string domain = parts[1];

            if (localPart.Length == 0 || localPart.Length > EmailLocalMaxLength || !LocalPartRegex.IsMatch(localPart))
                return "Avant le @, seuls les lettres sans accent, les chiffres et . _ - + sont permis.";
            if (!DomainRegex.IsMatch(domain))
                return "Le domaine du courriel est invalide (ex. entreprise.com).";

            return null;
        }

        // fieldLabel : "Le prénom" ou "Le nom", pour des messages précis
        public static string? ValidateName(string? name, string fieldLabel)
        {
            string value = NormalizeName(name);

            if (value.Length == 0)
                return $"{fieldLabel} est obligatoire.";
            if (value.Length < NameMinLength)
                return $"{fieldLabel} doit contenir au moins {NameMinLength} caractères.";
            if (value.Length > NameMaxLength)
                return $"{fieldLabel} ne peut pas dépasser {NameMaxLength} caractères.";
            if (!NameRegex.IsMatch(value))
                return $"{fieldLabel} ne peut contenir que des lettres, des espaces, des tirets et des apostrophes.";

            return null;
        }

        public static string? ValidatePassword(string? password)
        {
            string value = password ?? "";

            if (value.Length < PasswordMinLength)
                return $"Le mot de passe doit contenir au moins {PasswordMinLength} caractères.";
            if (value.Length > PasswordMaxLength)
                return $"Le mot de passe ne peut pas dépasser {PasswordMaxLength} caractères.";
            if (value.Any(char.IsWhiteSpace))
                return "Le mot de passe ne doit pas contenir d'espace.";
            if (!value.Any(char.IsLetter) || !value.Any(char.IsDigit))
                return "Le mot de passe doit contenir au moins une lettre et un chiffre.";

            return null;
        }
    }
}