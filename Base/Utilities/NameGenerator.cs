using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Utilities
{
    public static class NameGenerator
    {
        private static readonly List<string> FirstNames = new()
    {
        "John", "Jane", "Michael", "Emily", "David", "Sarah", "Chris", "Jessica", "Daniel", "Ashley"
    };

        private static readonly List<string> LastNames = new()
    {
        "Smith", "Johnson", "Brown", "Taylor", "Anderson", "Clark", "Wright", "Mitchell", "Walker", "Harris"
    };

        private static readonly Random _random = new();

        public static string GenerateRandomInsuredName()
        {
            var firstName = FirstNames[_random.Next(FirstNames.Count)];
            var lastName = LastNames[_random.Next(LastNames.Count)];
            return $"{firstName} {lastName}";
        }
    }
}
