using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace NCCTools
{
    public partial class Analysis
    {

        [GeneratedRegex("[^A-Z]")]
        private static partial Regex NormalizeRegex();

        [GeneratedRegex("[^A-Z0-9]")]
        private static partial Regex NormalizeWithDigitsRegex();

        public static readonly double[] EnglishLetterFrequencies =
        {
            0.0805,0.0148,0.0334,0.0382,0.1249,
            0.0240,0.0187,0.0505,0.0757,0.0016,
            0.0054,0.0407,0.0251,0.0723,0.0765,
            0.0214,0.0012,0.0628,0.0651,0.0928,
            0.0273,0.0105,0.0168,0.0023,0.0166,
            0.0009
        };

        public static string Normalize(string text)
        {
            //return new string(text.Where(char.IsLetter).ToArray()).ToUpper();
            return NormalizeRegex().Replace(text.ToUpper(), "");
        }

        public static string NormalizeWithDigits(string text)
        {
            //return new string(text.Where(char.IsLetter).ToArray()).ToUpper();
            return NormalizeWithDigitsRegex().Replace(text.ToUpper(), "");
        }

        public static int[] LetterCount(string text)
        {
            var normalized = Normalize(text);

            int[] letterCount = new int[26];
            foreach (char c in normalized)
            {
                if (c == 0)
                    continue;

                letterCount[c - 'A']++;
            }

            return letterCount;
        }

        public static double[] LetterFrequency(string text)
        {
            var normalized = Normalize(text);
            int n = normalized.Length;

            int[] letterCount = LetterCount(normalized);

            return letterCount.Select(i => (double)i / n).ToArray();
        }

        public static double ChiSquaredScore(string text)
        {
            var normalized = Normalize(text);
            int n = normalized.Length;

            double[] letterFrequencies = LetterFrequency(normalized);
            //double[] expectedCount = EnglishLetterFrequencies.Select(f => f * n).ToArray();

            //        double[] error = Enumerable.Zip(letterCount, expectedCount, (count, expected) => count - expected).ToArray();
            //        double[] squaredError = error.Select(d => Math.Pow(d, 2)).ToArray();
            //        double[] normalizedSquaredError = Enumerable.Zip(squaredError, expectedCount, (d, expected) => d / expected).ToArray();

            double[] normalizedSquaredError = Enumerable.Zip(letterFrequencies, EnglishLetterFrequencies, (count, expected) => Math.Pow(count - expected, 2) / expected).ToArray();

            return normalizedSquaredError.Sum();
        }

        public static double IndexOfCoincidence(string text)
        {
            var normalized = Normalize(text);
            int n = normalized.Length;

            if (n < 2)
                return 0.0;

            var letterCount = LetterCount(normalized);

            // Compute IC
            double numerator = letterCount.Sum(f => f * (f - 1));
            double denominator = n * (n - 1);
            return numerator / denominator;
        }

        public static double OverlappingBigramIoC(string text)
        {
            var normalized = Normalize(text).AsSpan();
           
            Span<int> counts = stackalloc int[676];

            for (int i = 0; i < normalized.Length - 1; i++)
            {
                int index = (normalized[i] - 'A') * 26 + (normalized[i + 1] - 'A');
                counts[index]++;
            }

            // Compute IC
            long n = normalized.Length - 1;

            long numerator = 0;

            foreach (int count in counts)
            {
                numerator += (long)count * (count - 1);
            }
                       
            double denominator = n * (n - 1);

            return numerator / denominator;
        }

        public static double NonOverlappingBigramIoC(string text)
        {
            var normalized = NormalizeWithDigits(text).AsSpan();

            Span<int> counts = stackalloc int[676];

            for (int i = 0; i < normalized.Length - 1; i += 2)
            {
                int index = (normalized[i] - 'A') * 26 + (normalized[i + 1] - 'A');
                counts[index]++;
            }

            // Compute IC
            long n = normalized.Length / 2;

            long numerator = 0;

            foreach (int count in counts)
            {
                numerator += (long)count * (count - 1);
            }

            double denominator = n * (n - 1);

            return numerator / denominator;
        }
    }
}
