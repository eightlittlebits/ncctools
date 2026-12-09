
//CombineFiles("C:\\Users\\davidp\\Downloads\\BritishNationalCipherChallenge-master", "*plaintext.txt", "NCC_Plaintexts.txt");

//static void CombineFiles(string rootDirectory, string searchPattern, string outputFile)
//{
//    using (var writer = new StreamWriter(outputFile, false))
//    {
//        foreach (string file in Directory.EnumerateFiles(rootDirectory, searchPattern, SearchOption.AllDirectories))
//        {
//            try
//            {
//                using (var reader = new StreamReader(file))
//                {
//                    writer.Write(reader.ReadToEnd());
//                }
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"[ERROR reading {file}: {ex.Message}]");
//            }
//        }
//    }
//}

using System.Text.RegularExpressions;
using System.Globalization;

var ngrams = LoadNGramDictionary("tetras.txt");
var minValue = ngrams.Values.Min();

Console.WriteLine();


static void GenerateTetragramDictionaryFromTextCorpus(string corpusPath)
{
    var textCorpus = File.ReadAllText(corpusPath);

    var cleanedCorpus = Regex.Replace(textCorpus.ToUpper(), "[^A-Z]", "");   

    Console.WriteLine(cleanedCorpus);

    var totalTetragrams = 0;
    Dictionary<string, int> tetragramCount = new();

    for (int i = 0; i < cleanedCorpus.Length - 3; i++)
    {
        var tetragram = cleanedCorpus.Substring(i, 4);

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

    using (var writer = new StreamWriter("tetras.txt", false))
    {
        foreach (var (tetragram, score) in scores)
        {
            writer.WriteLine("{0}:{1}", tetragram, score);
        }
    }
}

static Dictionary<string, double> LoadNGramDictionary(string filePath)
{
    var result = new Dictionary<string, double>();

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

        result[parts[0].Trim()] = value;
    }

    return result;
}

