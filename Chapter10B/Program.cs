using System.Text;
using System.Text.RegularExpressions;
using NCCTools;

//var cipherText = File.ReadAllText("chapter10b.txt");

//var byteValues = BinaryToBytes(Regex.Replace(cipherText, "[^01]", ""), 5);

//Console.WriteLine(string.Join(" ", byteValues));

//Console.WriteLine();

//var frequencies = FrequencyCount(byteValues);

//foreach (var f in frequencies)
//{
//    Console.WriteLine($"{f.Key} {f.Value}");
//}

//Console.WriteLine();


////// permute the values - 024135
////byte[] permuted = new byte[byteValues.Length];

////for (int i = 0; i < byteValues.Length - 5; i += 6)
////{
////    permuted[i]     = byteValues[i];
////    permuted[i + 1] = byteValues[i + 2];
////    permuted[i + 2] = byteValues[i + 4];
////    permuted[i + 3] = byteValues[i + 1];
////    permuted[i + 4] = byteValues[i + 3];
////    permuted[i + 5] = byteValues[i + 5];
////}

//var baudotLookup = new Dictionary<int, char> 
//{
//    {19, 'W'},
//    {29, 'X'},
//    {21, 'Y'},
//    {30, 'V'},
//    {17, 'Z'},
//    {07, 'U'} 
//};

//var letters = new char[byteValues.Length];

//for (int i = 0; i < byteValues.Length; i++)
//{
//    letters[i] = baudotLookup[byteValues[i]];
//}

//for (int i = 0; i < letters.Length - 1; i += 2)
//{
//    Console.Write($"{letters[i]}{letters[i + 1]}");
//    Console.Write(" ");
//}

char[] letters = File.ReadAllText("itadecoded.txt").ToCharArray();

Console.WriteLine("Letter Frequencies");
Console.WriteLine("==================");
Console.WriteLine();

var letterFrequencies = FrequencyCount(letters);

foreach (var f in letterFrequencies.OrderBy(x => x.Key))
{
    Console.WriteLine($"{f.Key} {f.Value}");
}

//Console.WriteLine();
//Console.WriteLine("Test Periodicity Bigram IoC");
//Console.WriteLine("=============");
//Console.WriteLine();

//for (int period = 2; period < 30; period++)
{
    int period = 6;

    StringBuilder sb = new StringBuilder(letters.Length);

    for (int blockStart = 0; blockStart < letters.Length; blockStart += period)
    {
        int blockLength = Math.Min(period, letters.Length - blockStart);
        int half = (blockLength + 1) / 2;

        // Recover the first half
        for (int i = 0; i < blockLength; i += 2)
        {
            sb.Append(letters[blockStart + i]);
        }

        // Recover the second half
        for (int i = 1; i < blockLength; i += 2)
        {
            sb.Append(letters[blockStart + i]);
        }
    }

    string uninterleaved = sb.ToString();

    List<string> testpairs = new List<string>(uninterleaved.Length / 2);

    for (int i = 0; i < uninterleaved.Length - 1; i += 2)
    {
        testpairs.Add($"{uninterleaved[i]}{uninterleaved[i + 1]}");
    }

    Console.WriteLine($"{period} - {Analysis.NonOverlappingBigramIoC(uninterleaved)} - {testpairs.Distinct().Count()} distinct pairs");
    //for (int i = 0; i < uninterleaved.Length - 1; i += 2)
    //{
    //    Console.Write($"{uninterleaved[i]}{uninterleaved[i + 1]}");
    //    Console.Write(" ");
    //}

    letters = uninterleaved.ToCharArray();
}

//return;


List<string> pairs = new List<string>(letters.Length / 2);

for (int i = 0; i < letters.Length - 1; i += 2)
{
    pairs.Add($"{letters[i]}{letters[i+1]}");
}

Console.WriteLine();
Console.WriteLine("Distinct Pairs");
Console.WriteLine("==============");
Console.WriteLine();

Console.WriteLine(string.Join(" ", pairs.Distinct()));

Console.WriteLine();
Console.WriteLine("Pair Frequencies");
Console.WriteLine("================");
Console.WriteLine();

var pairFrequencies = FrequencyCount(pairs);

foreach (var f in pairFrequencies.OrderByDescending(x => x.Value))
//foreach (var f in pairFrequencies.OrderBy(x => x.Key))
{
    Console.WriteLine($"{f.Key} {f.Value}");
}

Console.WriteLine();
Console.WriteLine("Paired Output");
Console.WriteLine("=============");
Console.WriteLine();
Console.WriteLine(string.Join(" ", pairs));
Console.WriteLine();

Console.WriteLine($"Bigram IoC: {Analysis.NonOverlappingBigramIoC(new string(letters))}");



return;

static byte[] BinaryToBytes(string binary, int digitLength)
{
    ArgumentNullException.ThrowIfNull(binary);

    if (binary.Length % digitLength != 0)
        throw new ArgumentException($"Binary string length must be a multiple of {digitLength}.");

    byte[] result = new byte[binary.Length / digitLength];

    for (int i = 0; i < result.Length; i++)
    {
        result[i] = Convert.ToByte(binary.Substring(i * digitLength, digitLength), 2);
    }

    return result;
}

static Dictionary<T, int> FrequencyCount<T>(IEnumerable<T> values) where T : notnull
{
    var dict = new Dictionary<T, int>();

    foreach (var value in values)
    {
        var count = dict.GetValueOrDefault(value);

        dict[value] = count + 1;
    }

    return dict;
}