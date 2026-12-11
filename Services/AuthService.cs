using System;
using System.Data.Entity.Infrastructure;
using System.Text.RegularExpressions;
using RelayChat.Web.Data.Repositories;
using RelayChat.Web.Models;

namespace RelayChat.Web.Services
{
    /// <summary>
    /// Business-logic layer for authentication.
    /// Depends only on IUserRepository and IPasswordHasher (abstraction).
    /// Composed in BasePage — no static state, one instance per request.
    /// </summary>
    public class AuthService
    {
        private readonly IUserRepository  _users;
        private readonly IPasswordHasher  _hasher;

        public AuthService(IUserRepository users, IPasswordHasher hasher)
        {
            _users  = users  ?? throw new ArgumentNullException(nameof(users));
            _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
        }

        /// <summary>Validate credentials and return the matching user.</summary>
        public AuthResult Login(string usernameOrEmail, string plainTextPassword)
        {
            if (string.IsNullOrWhiteSpace(usernameOrEmail) || string.IsNullOrWhiteSpace(plainTextPassword))
                return AuthResult.Failure("Please enter your username/email and password.");

            User user = _users.GetByUsernameOrEmail(usernameOrEmail);
            if (user == null)
                return AuthResult.Failure("That username/email and password combination doesn't match our records.");

            if (user.IsSuspended)
                return AuthResult.Failure("This account has been suspended. Contact an administrator.");

            if (!_hasher.VerifyPassword(plainTextPassword, user.PasswordHash))
                return AuthResult.Failure("That username/email and password combination doesn't match our records.");

            return AuthResult.Success(user);
        }

        /// <summary>Create a new user account after all uniqueness checks.</summary>
        public AuthResult Register(string username, string email, string displayName, string plainTextPassword)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(displayName) ||
                string.IsNullOrWhiteSpace(plainTextPassword))
            {
                return AuthResult.Failure("Please enter a valid username, email, display name, and password.");
            }

            var normalizedUsername = username.Trim();
            var normalizedEmail = email.Trim();
            var normalizedDisplayName = displayName.Trim();

            if (!Regex.IsMatch(normalizedUsername, @"\A[a-zA-Z0-9._-]{3,50}\z"))
                return AuthResult.Failure("Username must be 3–50 characters: letters, numbers, dots, hyphens, or underscores.");

            if (normalizedEmail.Length > 256 ||
                !Regex.IsMatch(normalizedEmail, @"\A[^@\s]+@[^@\s]+\.[^@\s]+\z"))
                return AuthResult.Failure("Please enter a valid email address.");

            if (normalizedDisplayName.Length < 2 || normalizedDisplayName.Length > 100)
                return AuthResult.Failure("Display name must be 2–100 characters.");

            if (!Regex.IsMatch(plainTextPassword, @"\A(?=.*[A-Za-z])(?=.*\d).{8,128}\z"))
                return AuthResult.Failure("Password must be 8–128 characters and include a letter and a number.");

            if (_users.IsUsernameTaken(normalizedUsername))
                return AuthResult.Failure("That username is already taken.");

            if (_users.IsEmailTaken(normalizedEmail))
                return AuthResult.Failure("An account with that email already exists.");

            var user = new User
            {
                Username     = normalizedUsername,
                Email        = normalizedEmail.ToLower(),
                DisplayName  = normalizedDisplayName,
                PasswordHash = _hasher.HashPassword(plainTextPassword),
                Role         = "User",
                AvatarColor  = PickAvatarColor(normalizedUsername),
                IsOnline     = false,
                IsSuspended  = false,
                CreatedAt    = DateTime.UtcNow
            };

            try
            {
                _users.Add(user);
            }
            catch (DbUpdateException)
            {
                // Unique database indexes close the race between the checks above and insert.
                if (_users.IsUsernameTaken(normalizedUsername))
                    return AuthResult.Failure("That username is already taken.");

                if (_users.IsEmailTaken(normalizedEmail))
                    return AuthResult.Failure("An account with that email already exists.");

                throw;
            }

            return AuthResult.Success(user);
        }

        /// <summary>Deterministically assigns one of the prototype's avatar colours.</summary>
        private static string PickAvatarColor(string username)
        {
            string[] palette = { "#5B5FEF", "#17BFB0", "#E4572E", "#9B51E0", "#F0A63E", "#EF4B5F" };
            string safeUser = username ?? string.Empty;
            int idx = (int)((uint)safeUser.GetHashCode() % (uint)palette.Length);
            return palette[idx];
        }
    }
}
