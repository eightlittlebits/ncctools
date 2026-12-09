using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NCCTools.Ciphers;

namespace NCCTools
{
    internal class NgramScoring : IScoringMethod
    {
        private readonly int _ngramLength;
        private readonly double[] _ngrams;
        private readonly double _minNgramProbability;

        public NgramScoring(string dictionaryPath = "tetragrams.txt", int ngramLength = 4)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(ngramLength, 6, nameof(ngramLength));

            _ngramLength = ngramLength;
            _ngrams = LoadNgramDictionary(dictionaryPath);
            _minNgramProbability = _ngrams.Where(x => x != 0).Min();
        }

        private static int EncodeNgram(ReadOnlySpan<char> ngram)
        {
            int index = 0;

            foreach (char c in ngram)
            {
                index = index * 26 + (c - 'A');
            }

            return index;
        }

        public double ScoreText(string text)
        {
            double totalScore = 0;

            var normalized = Analysis.Normalize(text).AsSpan();

            for (int i = 0; i < normalized.Length - _ngramLength - 1; i++)
            {
                var ngramIndex = EncodeNgram(normalized.Slice(i, _ngramLength));

                var score = _ngrams[ngramIndex];

                totalScore += score != 0 ? score : _minNgramProbability;
            }

            return totalScore / text.Length;
        }

        public static void GenerateNgramDictionaryFromTextCorpus(string corpusPath, string outputPath, int ngramLength)
        {
            var textCorpus = File.ReadAllText(corpusPath);

            var cleanedCorpus = Analysis.Normalize(textCorpus);

            //Console.WriteLine(cleanedCorpus);

            var totalTetragrams = 0;
            Dictionary<string, int> tetragramCount = new();

            for (int i = 0; i < cleanedCorpus.Length - ngramLength - 1; i++)
            {
                var tetragram = cleanedCorpus.Substring(i, ngramLength);

                var count = tetragramCount.GetValueOrDefault(tetragram);

                tetragramCount[tetragram] = ++count;

                totalTetragrams++;
            }

            Dictionary<string, double> scores = new();

            foreach (var (tetragram, count) in tetragramCount)
            {
                double frequency = (double)count / totalTetragrams;
                var score = Math.Log(frequency);
                scores[tetragram] = score;
            }

            using (var writer = new StreamWriter(outputPath, false))
            {
                foreach (var (tetragram, score) in scores)
                {
                    writer.WriteLine("{0}:{1}", tetragram, score);
                }
            }
        }

        private double[] LoadNgramDictionary(string filePath)
        {
            var result = new double[(int)Math.Pow(26, _ngramLength)];

            foreach (string line in File.ReadLines(filePath))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string[] parts = line.Split([':'], 2);

                if (parts.Length != 2)
                    continue;

                if (!double.TryParse(
                        parts[1].Trim(),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out double value))
                {
                    continue;
                }

                if (parts[0].Trim().Length != _ngramLength)
                    continue;

                result[EncodeNgram(parts[0].Trim())] = value;
            }

            return result;
        }
    }

    //internal class NgramScoring : IScoringMethod
    //{
    //    private readonly int _ngramLength;
    //    private readonly Dictionary<string, double> _ngrams;
    //    private readonly double _minNgramProbability;

    //    public NgramScoring(string dictionaryPath = "tetragrams.txt", int ngramLength = 4)
    //    {
    //        _ngramLength = ngramLength;
    //        _ngrams = LoadNgramDictionary(dictionaryPath);
    //        _minNgramProbability = _ngrams.Values.Min();
    //    }

    //    public double ScoreText(string text)
    //    {
    //        double totalScore = 0;

    //        var normalized = Analysis.Normalize(text);

    //        for (int i = 0; i < normalized.Length - _ngramLength - 1; i++)
    //        {
    //            var tetragram = normalized.Substring(i, _ngramLength);

    //            var score = _ngrams.GetValueOrDefault(tetragram, _minNgramProbability);

    //            totalScore += score;
    //        }

    //        return totalScore / text.Length;
    //    }

    //    public static void GenerateNgramDictionaryFromTextCorpus(string corpusPath, string outputPath, int ngramLength)
    //    {
    //        var textCorpus = File.ReadAllText(corpusPath);

    //        var cleanedCorpus = Analysis.Normalize(textCorpus);

    //        //Console.WriteLine(cleanedCorpus);

    //        var totalTetragrams = 0;
    //        Dictionary<string, int> tetragramCount = new();

    //        for (int i = 0; i < cleanedCorpus.Length - ngramLength - 1; i++)
    //        {
    //            var tetragram = cleanedCorpus.Substring(i, ngramLength);

    //            var count = tetragramCount.GetValueOrDefault(tetragram);

    //            tetragramCount[tetragram] = ++count;

    //            totalTetragrams++;
    //        }

    //        Dictionary<string, double> scores = new();

    //        foreach (var (tetragram, count) in tetragramCount)
    //        {
    //            double frequency = (double)count / totalTetragrams;
    //            var score = Math.Log(frequency);
    //            scores[tetragram] = score;
    //        }

    //        using (var writer = new StreamWriter(outputPath, false))
    //        {
    //            foreach (var (tetragram, score) in scores)
    //            {
    //                writer.WriteLine("{0}:{1}", tetragram, score);
    //            }
    //        }
    //    }

    //    private static Dictionary<string, double> LoadNgramDictionary(string filePath)
    //    {
    //        var result = new Dictionary<string, double>();

    //        foreach (string line in File.ReadLines(filePath))
    //        {
    //            if (string.IsNullOrWhiteSpace(line))
    //                continue;

    //            string[] parts = line.Split([':'], 2);

    //            if (parts.Length != 2)
    //                continue;

    //            if (!double.TryParse(
    //                    parts[1].Trim(),
    //                    NumberStyles.Float,
    //                    CultureInfo.InvariantCulture,
    //                    out double value))
    //            {
    //                continue;
    //            }

    //            result[parts[0].Trim()] = value;
    //        }

    //        return result;
    //    }
    //}
}
