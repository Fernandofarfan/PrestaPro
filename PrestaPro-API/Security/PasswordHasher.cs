using Microsoft.AspNetCore.Identity;

namespace PrestaPro.Security;
    public class PasswordHasher
    {
        private static readonly PasswordHasher<object> _hasher = new();

        public static string Hash(string password)
        {
            return _hasher.HashPassword(new object(), password);
        }

        public static bool Verify(string password, string hash)
        {
            var result = _hasher.VerifyHashedPassword(new object(), hash, password);
            return result == PasswordVerificationResult.Success;
        }

        public static string HashToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return string.Empty;
            using var sha = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(token.Trim());
            var hash = sha.ComputeHash(bytes);
            return Convert.ToHexString(hash);
        }
    }
