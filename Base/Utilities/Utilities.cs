using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace CS.Common
{
    public static class Utilities
    {

        public static TEnum ParseEnum<TEnum>(string value, bool ignoreCase = true) where TEnum : struct, Enum
        {
            if (Enum.TryParse<TEnum>(value, ignoreCase, out var result))
            {
                return result;
            }

            throw new ArgumentException($"Invalid value '{value}' for enum type '{typeof(TEnum).Name}'.");
        }
        public static string GenerateEventCreationToken(string issuer, string audience, string secretKey, string publisherCode)
        {
            var signingKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secretKey));
            var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim("PublisherCode", publisherCode)
            };

            var token = new JwtSecurityToken(issuer,
                audience,
                expires: null,
                claims: claims,
                signingCredentials: creds);

            var encToken = new JwtSecurityTokenHandler().WriteToken(token);

            return encToken;
        }
        private static long ToUnixEpochDate(DateTime date)
        {
            return (long)Math.Round((date.ToUniversalTime() - new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero)).TotalSeconds);
        }
        private static Random rnd = new Random();
        public static double GenerateRandomAmount(double max = 3500)
        {
            //return rnd.NextDouble() * (maximum - minimum) + minimum; 
            double range = rnd.NextDouble();
            double rndValue = range * max;
            return rndValue;
        }

        public static int GenerateRandomInteger(int max = 10)
        {
            int rndValue = rnd.Next(0, max);
            return rndValue;
        }

        public static string GenerateRandomName(int nLength)
        {
            char[] chars = { 'a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'i', 'j', 'k', 'l', 'm', 'n', 'o', 'p', 'q', 'r', 's', 't', 'u', 'v', 'w', 'x', 'y', 'z' };
            int charsNo = 26;
            int length = nLength;
            String rndString = "";

            for (int i = 0; i < length; i++)
                rndString += chars[rnd.Next(charsNo)];

            return rndString;
        }

        public static string GenerateRandomNumber(int nLength)
        {
            char[] chars = { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' };
            int charsNo = 9;
            int length = nLength;
            String rndString = "";

            for (int i = 0; i < length; i++)
                rndString += chars[rnd.Next(charsNo)];

            return rndString;
        }

        public static string GenerateRandomAlphaNumeric(int nLength)
        {
            char[] chars = { '2', '3', '4', '5', '6', '7', '8', '9', 'a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'j', 'k', 'l', 'm', 'n', 'p', 'q', 'r', 's', 't', 'u', 'v', 'w', 'x', 'y', 'z' };
            int charsNo = 8 + 24;
            int length = nLength;
            String rndString = "";

            for (int i = 0; i < length; i++)
                rndString += chars[rnd.Next(charsNo)];

            return rndString.ToUpper();
        }
    }
}
