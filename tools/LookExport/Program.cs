using LookExport;

// Writes how Meitou dresses a race with items as look.json for Blendshi (docs/look-export.md). tools\Export-Look.ps1 runs it.
Options options;
try
{
    options = Options.Parse(args);
}
catch (ArgumentException e)
{
    Console.Error.WriteLine(e.Message);
    Console.Error.WriteLine(Options.Usage);
    return 2;
}

try
{
    var game = GameLoad.Open(options.Kenshi, options.Mods);
    var look = new LookBuilder(game).Build(options);
    look.Write(options.Out);
    Console.WriteLine($"wrote {Path.GetFullPath(options.Out)}: {look.Race.Name} ({look.Race.Sex}), {look.Parts.Count} parts");
    return 0;
}
catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or IOException)
{
    Console.Error.WriteLine($"Look export failed: {e.Message}");
    return 1;
}
