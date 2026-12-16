using P131;

// Artificial documents only; this executable has no product reference.
try
{
    if (args.Length != 3 || DateTimeOffset.UtcNow >= DateTimeOffset.Parse(args[2])) return 9;
    return Terminal.FromArtificialReceipt(args[0], args[1]);
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    return 9;
}
