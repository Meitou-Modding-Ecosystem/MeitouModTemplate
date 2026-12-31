namespace LookExport;

/// <summary>
/// The command line: <c>--race</c>, <c>--sex</c>, <c>--item</c> (repeated), <c>--mods</c>, <c>--sheathed</c>, <c>--kenshi</c>, <c>--out</c>.
/// </summary>
sealed record Options
{
    /// <summary>
    /// The usage line printed for bad arguments.
    /// </summary>
    public const string Usage =
        "LookExport --race <name or id> [--sex male|female] [--item <name or id>]... [--mods <mod,...>] [--sheathed] [--kenshi <folder>] --out <look.json>";

    /// <summary>
    /// The RACE (or CHARACTER) record, by name or string id.
    /// </summary>
    public required string Race { get; init; }

    /// <summary>
    /// Whether the body is the race's female one.
    /// </summary>
    public bool Female { get; init; }

    /// <summary>
    /// The items worn and carried, by name or string id, in order: the first weapon is held in hand unless <see cref="Sheathed"/>.
    /// </summary>
    public IReadOnlyList<string> Items { get; init; } = [];

    /// <summary>
    /// The mods to load, by folder name or code mod id, in load order; null: the install's <c>mods.cfg</c>.
    /// </summary>
    public IReadOnlyList<string>? Mods { get; init; }

    /// <summary>
    /// Weapons stay in their sheaths and on the back.
    /// </summary>
    public bool Sheathed { get; init; }

    /// <summary>
    /// The Kenshi folder; null: KENSHI_PATH, meitou.local.json or Steam's.
    /// </summary>
    public string? Kenshi { get; init; }

    /// <summary>
    /// The look.json to write.
    /// </summary>
    public required string Out { get; init; }

    /// <summary>
    /// Reads <paramref name="args"/>; throws <see cref="ArgumentException"/> with the reason when they are wrong.
    /// </summary>
    public static Options Parse(IReadOnlyList<string> args)
    {
        string? race = null, sex = null, mods = null, kenshi = null, output = null;
        var items = new List<string>();
        bool sheathed = false;
        for (int i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--race": race = Value(args, ref i); break;
                case "--sex": sex = Value(args, ref i); break;
                case "--item": items.Add(Value(args, ref i)); break;
                case "--mods": mods = Value(args, ref i); break;
                case "--kenshi": kenshi = Value(args, ref i); break;
                case "--out": output = Value(args, ref i); break;
                case "--sheathed": sheathed = true; break;
                default: throw new ArgumentException($"unknown argument '{args[i]}'");
            }
        }

        if (string.IsNullOrWhiteSpace(race)) throw new ArgumentException("--race is required");
        if (string.IsNullOrWhiteSpace(output)) throw new ArgumentException("--out is required");
        if (sex is not (null or "male" or "female")) throw new ArgumentException($"--sex is male or female, not '{sex}'");

        return new Options
        {
            Race = race,
            Female = sex == "female",
            Items = items,
            Mods = mods is null ? null : Split(mods),
            Sheathed = sheathed,
            Kenshi = kenshi,
            Out = output,
        };
    }

    /// <summary>
    /// The value after the option at <paramref name="i"/>, which moves past it.
    /// </summary>
    static string Value(IReadOnlyList<string> args, ref int i)
    {
        if (i + 1 >= args.Count) throw new ArgumentException($"{args[i]} needs a value");
        return args[++i];
    }

    /// <summary>
    /// A comma-separated list, entries trimmed, empty ones left out.
    /// </summary>
    static List<string> Split(string list) =>
        [.. list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
}
