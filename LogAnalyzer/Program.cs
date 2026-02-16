using System.Collections.Concurrent;
using System.Diagnostics;

var filePath = @"C:\Users\mo\Downloads\log.txt";
var topN = 5;
var maxParallelism = Environment.ProcessorCount;

foreach (var arg in args)
{
    if (arg.StartsWith("--file="))
        filePath = arg.Replace("--file=", "");

    else if (arg.StartsWith("--top="))
        int.Parse(arg.Replace("--top=", ""));

    else if (arg.StartsWith("--parallelism="))
        int.Parse(arg.Replace("--parallelism=", ""));
}
if (!File.Exists(filePath))
{
    Console.WriteLine("File not found!");
    return;
}
Console.WriteLine($"File: {filePath}");
Console.WriteLine($"Top: {topN}");
Console.WriteLine($"Parallelism: {maxParallelism}");
Console.WriteLine("Press Ctrl + C to cancel.\n");

var cts = new CancellationTokenSource();

Console.CancelKeyPress += (s, e) =>
{
    Console.WriteLine("Cancellation requested...");
    cts.Cancel();
    e.Cancel = true;
};

var stopWatch = Stopwatch.StartNew();

var ipCounts = new ConcurrentDictionary<string, long>();

var longFileSize = new FileInfo(filePath).Length;
long processedBytes = 0;

var parallelOptions = new ParallelOptions
{
    MaxDegreeOfParallelism = maxParallelism,
    CancellationToken = cts.Token
};

try
{
    Parallel.ForEach(File.ReadLines(filePath), parallelOptions, line =>
    {
        parallelOptions.CancellationToken.ThrowIfCancellationRequested();

        int ipStart = line.IndexOf("ip:") + 3;

        int ipEnd = line.IndexOf(";", ipStart);

        if (ipStart >= 3 && ipEnd > ipStart)
        {
            string ip = line.Substring(ipStart, ipEnd - ipStart);
            ipCounts.AddOrUpdate(ip, 1, (key, oldValue) => oldValue + 1);
        }

        Interlocked.Add(ref processedBytes, line.Length + Environment.NewLine.Length);

        double percent = (double)processedBytes / longFileSize * 100;

        if (processedBytes % (longFileSize / 100) < line.Length + Environment.NewLine.Length)
        {
            Console.Write($"\rProgress: {percent:F2}%");
        }
    });
}

catch (OperationCanceledException)
{
    Console.WriteLine("\nProcessing cancelled.");
}
stopWatch.Stop();

Console.WriteLine("\n\nTop IP Addresses :\n");
foreach (var entry in ipCounts.OrderByDescending(kvp => kvp.Value).Take(topN))
{
    Console.WriteLine($"{entry.Key} - {entry.Value}");
}

Console.WriteLine($"\nTime Taken: {stopWatch.Elapsed}");
Console.WriteLine($"Total Unique IPs: {ipCounts.Count}");

