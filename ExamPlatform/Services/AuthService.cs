using System;
using System.Linq;
using System.Security.Cryptography;
using ExamPlatform.Data;
using ExamPlatform.Models;

namespace ExamPlatform.Services
{
    /// <summary>The signed-in user and per-session state shared by all forms.</summary>
    public static class AppSession
    {
        public static User CurrentUser { get; set; }
        public static InactivityService Inactivity { get; set; }
        public static string LogoutReason { get; set; }
    }

    /// <summary>Password hashing (BCrypt), login and password policy.</summary>
    public static class AuthService
    {
        private const int WorkFactor = 11;
        private static readonly Lazy<string> DummyHash =
            new Lazy<string>(() => BCrypt.Net.BCrypt.HashPassword("dummy-password", WorkFactor));

        public static string HashPassword(string plain)
        {
            return BCrypt.Net.BCrypt.HashPassword(plain, WorkFactor);
        }

        public static bool Verify(string plain, string hash)
        {
            try
            {
                return BCrypt.Net.BCrypt.Verify(plain, hash);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Returns the user on success, null on bad credentials. Throws if the account is disabled.</summary>
        public static User Login(string username, string password)
        {
            User user = UserRepository.GetByUsername((username ?? "").Trim());
            if (user == null)
            {
                Verify(password ?? "", DummyHash.Value);   // keeps timing similar for unknown users
                return null;
            }
            if (!Verify(password ?? "", user.PasswordHash)) return null;
            if (!user.IsActive)
                throw new InvalidOperationException("This account is disabled. Please contact an administrator.");
            return user;
        }

        /// <summary>Returns an error message, or null when the password meets the policy.</summary>
        public static string ValidatePassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                return "Password must be at least 8 characters long.";
            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                return "Password must contain both letters and numbers.";
            return null;
        }

        /// <summary>Returns an error message, or null when the password was changed.</summary>
        public static string ChangePassword(int userId, string currentPassword, string newPassword)
        {
            User user = UserRepository.GetById(userId);
            if (user == null || !Verify(currentPassword ?? "", user.PasswordHash))
                return "The current password is incorrect.";

            string error = ValidatePassword(newPassword);
            if (error != null) return error;

            if (Verify(newPassword, user.PasswordHash))
                return "The new password must be different from the current one.";

            UserRepository.SetPassword(userId, newPassword, false);
            return null;
        }

        /// <summary>Temporary password that satisfies the policy (used by admin "Reset Password").</summary>
        public static string GenerateTemporaryPassword()
        {
            return "Temp" + RandomNumberGenerator.GetInt32(100000, 999999);
        }
    }
}
