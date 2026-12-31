using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LookExport;

/// <summary>
/// look.json, format <c>blendshi-look</c> version 1 (docs/look-export.md). Positions and turns are in the game's units and axes (y up), relative to
/// the bone; paths are absolute on the machine that wrote it. A field that can't be filled is null, never left out.
/// </summary>
sealed record LookFile
{
    /// <summary>
    /// Always <c>blendshi-look</c>.
    /// </summary>
    public string Format { get; init; } = "blendshi-look";

    /// <summary>
    /// The format's version.
    /// </summary>
    public int Version { get; init; } = 1;

    /// <summary>
    /// The engine version the look was built with.
    /// </summary>
    public required string Meitou { get; init; }

    /// <summary>
    /// The Kenshi folder.
    /// </summary>
    public required string Kenshi { get; init; }

    /// <summary>
    /// The mods loaded, in load order (their .mod names without the extension).
    /// </summary>
    public required IReadOnlyList<string> Mods { get; init; }

    /// <summary>
    /// The race and body.
    /// </summary>
    public required LookRace Race { get; init; }

    /// <summary>
    /// The race's part map for this sex, as the game resolves it; null: none.
    /// </summary>
    public string? PartMap { get; init; }

    /// <summary>
    /// The OR of the worn armour's <c>hide parts</c> (<see cref="Meitou.Data.Characters.CharacterAppearance.HiddenParts"/>).
    /// </summary>
    public int HiddenParts { get; init; }

    /// <summary>
    /// Every mesh drawn.
    /// </summary>
    public required IReadOnlyList<LookPart> Parts { get; init; }

    /// <summary>
    /// The body regions the shown items hide (engine extension <c>hide body</c>).
    /// </summary>
    public required IReadOnlyList<string> HiddenRegions { get; init; }

    /// <summary>
    /// The JSON options: camelCase names, nulls written, indented, plain characters.
    /// </summary>
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Writes the file, its folder made when missing.
    /// </summary>
    public void Write(string path)
    {
        string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (folder is not null) Directory.CreateDirectory(folder);
        File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
    }
}

/// <summary>
/// The race: its record, the sex and the skeleton the body is skinned to.
/// </summary>
sealed record LookRace(string Id, string Name, string Sex, string? Skeleton);

/// <summary>
/// A part's textures: the diffuse, normal and metalness maps; for the body also the head's (the head sits at v -1..0 of the body mesh).
/// </summary>
sealed record LookTextures(string? Diffuse, string? Normal, string? Metal)
{
    /// <summary>
    /// The head's diffuse, on the body part only.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? HeadDiffuse { get; init; }

    /// <summary>
    /// The head's normal map, on the body part only.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? HeadNormal { get; init; }
}

/// <summary>
/// One mesh drawn: <c>body</c> (the race's body, hair, beard and the like), <c>skinned</c> (worn on the skeleton) or <c>attached</c> (hung from a
/// bone at an offset).
/// </summary>
sealed record LookPart
{
    /// <summary>
    /// body, skinned or attached.
    /// </summary>
    public required string Kind { get; init; }

    /// <summary>
    /// The item's name; null for body parts.
    /// </summary>
    public string? Item { get; init; }

    /// <summary>
    /// The item's string id; null for body parts.
    /// </summary>
    public string? ItemId { get; init; }

    /// <summary>
    /// The slot as the engine names it (<see cref="Meitou.Data.Characters.AttachSlot"/>, lower case); null: none.
    /// </summary>
    public string? Slot { get; init; }

    /// <summary>
    /// The .mesh drawn for this race and sex; null when the game finds none.
    /// </summary>
    public string? Mesh { get; init; }

    /// <summary>
    /// The submeshes drawn; null: all of them.
    /// </summary>
    public IReadOnlyList<int>? Submeshes { get; init; }

    /// <summary>
    /// The textures.
    /// </summary>
    public required LookTextures Textures { get; init; }

    /// <summary>
    /// The dye's first colour (0..1), when the part is dyed; null: undyed.
    /// </summary>
    public float[]? Tint { get; init; }

    /// <summary>
    /// The bone an attached part hangs from; null for the others.
    /// </summary>
    public string? Bone { get; init; }

    /// <summary>
    /// The attachment point (hands, hip, back, back2); null for the others.
    /// </summary>
    public string? Point { get; init; }

    /// <summary>
    /// An attached part's position in its bone's frame; null for the others.
    /// </summary>
    public float[]? Position { get; init; }

    /// <summary>
    /// An attached part's turn in its bone's frame, w x y z; null for the others.
    /// </summary>
    public float[]? Rotation { get; init; }

    /// <summary>
    /// An attached part's scale (a weapon's own scale); null for the others.
    /// </summary>
    public float[]? Scale { get; init; }

    /// <summary>
    /// The item's <c>hide parts</c>.
    /// </summary>
    public int HideParts { get; init; }

    /// <summary>
    /// The regions the item's <c>hide body</c> names.
    /// </summary>
    public IReadOnlyList<string> HideBody { get; init; } = [];
}
