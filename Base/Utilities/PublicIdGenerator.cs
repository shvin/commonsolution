using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CS.Base.Utilities
{
    public static class PublicIdGenerator
    {
        private static readonly Regex PrefixPattern = new("^[A-Z0-9_\\-]{1,20}$", RegexOptions.Compiled);

        /// <summary>
        /// Validates and generates a secure, short public ID.
        /// </summary>
        public static string Generate(string prefix = null)
        {
            ValidatePrefix(prefix);

            var bytes = new byte[6]; // 48 bits = 12 base64 chars
            RandomNumberGenerator.Fill(bytes);

            var id = Convert.ToBase64String(bytes)
                            .Replace('+', '-')
                            .Replace('/', '_')
                            .TrimEnd('=');

            return string.IsNullOrWhiteSpace(prefix) ? id : $"{prefix}-{id}";
        }

        /// <summary>
        /// Generates a time-based public ID with randomness and validates the prefix.
        /// </summary>
        public static string GenerateWithTimestamp(string prefix = null)
        {
            /* Gemini review : Excellent
             * Hex Encoding: Using :X (Hex) for the timestamp and random bytes is excellent. 
             * It keeps IDs shorter than GUIDs while maintaining a timestamp sort-order.
             * Uniqueness: Using RandomNumberGenerator (cryptographically secure) for the suffix 
             * significantly reduces collision risk compared to System.Random.
             */

            ValidatePrefix(prefix);

            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var randomBytes = new byte[4];
            RandomNumberGenerator.Fill(randomBytes);
            var random = BitConverter.ToUInt32(randomBytes, 0);

            var id = $"{timestamp:X}-{random:X}";

            return string.IsNullOrWhiteSpace(prefix) ? id : $"{prefix}-{id}";
        }

        /// <summary>
        /// Ensures prefix contains only uppercase alphanumerics, dashes, or underscores.
        /// </summary>
        private static void ValidatePrefix(string prefix)
        {
            if (!string.IsNullOrWhiteSpace(prefix) && !PrefixPattern.IsMatch(prefix))
                throw new ArgumentException("Prefix must be 1–20 characters long and contain only uppercase letters, numbers, dashes, or underscores.");
        }

        /// <summary>
        /// Validates if a given ID matches the expected pattern.
        /// </summary>
        public static bool IsValidPublicId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   Regex.IsMatch(id, @"^[A-Z0-9_\-]+-[A-Za-z0-9_\-]{6,24}$", RegexOptions.IgnoreCase);
        }
        public static string GenerateRandomAlphanumeric(int length = 12)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var buffer = new byte[length];
            RandomNumberGenerator.Fill(buffer);

            var result = new char[length];
            for (int i = 0; i < length; i++)
            {
                result[i] = chars[buffer[i] % chars.Length];
            }

            return new string(result);
        }
        public static string GenerateRandomAlphanumericWithPrefix(string prefix = null, int length = 12)
        {
            ValidatePrefix(prefix); // reuse existing validation

            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var buffer = new byte[length];
            RandomNumberGenerator.Fill(buffer);

            var result = new char[length];
            for (int i = 0; i < length; i++)
            {
                result[i] = chars[buffer[i] % chars.Length];
            }

            var randomPart = new string(result);
            return string.IsNullOrWhiteSpace(prefix) ? randomPart : $"{prefix}-{randomPart}";
        }
    }
}
