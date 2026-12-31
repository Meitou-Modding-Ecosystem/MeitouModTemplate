using System.Numerics;
using System.Reflection;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Data.Ogre;
using Meitou.Game.Rendering.Objects;

namespace LookExport;

/// <summary>
/// Dresses a race with the chosen items through Meitou's <see cref="CharacterAppearance"/> and describes every mesh it draws as look.json: the
/// same parts, bones, offsets and textures the game's renderer uses (CharacterContent.AttachToBone, ItemMaterial).
/// </summary>
sealed class LookBuilder(GameLoad game)
{
    /// <summary>
    /// The record types an item may be (CharacterAppearance's <c>--equip</c>).
    /// </summary>
    static readonly FcsRecordType[] ItemTypes =
    [
        FcsRecordType.Armour, FcsRecordType.Weapon, FcsRecordType.Crossbow, FcsRecordType.Attachment, FcsRecordType.Container,
        FcsRecordType.LimbReplacement, FcsRecordType.Item,
    ];

    /// <summary>
    /// The body regions by name, single regions only, in the engine's order.
    /// </summary>
    static readonly (string Name, BodyRegions Region)[] RegionNames =
    [
        .. BodyRegionNames.All
            .Select(n => (Name: n, Region: BodyRegionNames.Parse(n, out _)))
            .Where(r => r.Region != 0 && BitOperations.IsPow2((uint)r.Region)),
    ];

    /// <summary>
    /// Weapon textures the way the renderer finds them for a mesh without a material record.
    /// </summary>
    readonly Lazy<MaterialResolver> _resolver = new(() => new MaterialResolver(game.Data, game.Assets.Materials, game.Assets));

    /// <summary>
    /// The look of <see cref="Options.Race"/> wearing <see cref="Options.Items"/>; throws when the race or an item isn't found.
    /// </summary>
    public LookFile Build(Options options)
    {
        var items = FindItems(options.Items);
        var look = CharacterAppearance.Build(game.Data, game.Install.Root, options.Race, new CharacterOptions
        {
            Female = options.Female,
            Equip = [.. items.Select(i => i.StringId)],
            WeaponDrawn = !options.Sheathed,
        });
        foreach (string note in look.Notes) Console.Error.WriteLine($"look: {note}");

        var parts = new List<LookPart> { BodyPart(look) };
        foreach (var part in look.Parts.Where(p => Shown(p, options.Sheathed)))
            if (Describe(look, part, items) is { } described) parts.Add(described);

        return new LookFile
        {
            Meitou = EngineVersion(),
            Kenshi = game.Install.Root,
            Mods = game.Mods,
            Race = new LookRace(look.Race.StringId, look.Race.Name, look.Female ? "female" : "male", Skeleton(look)),
            PartMap = FindFile(look.PartMap),
            HiddenParts = look.HiddenParts,
            Parts = parts,
            HiddenRegions = Regions(look.HiddenRegions),
        };
    }

    #region Items and parts

    /// <summary>
    /// The item records named, each by string id or name.
    /// </summary>
    HashSet<GameRecord> FindItems(IReadOnlyList<string> names)
    {
        var found = new HashSet<GameRecord>();
        foreach (string name in names)
            found.Add(CharacterAppearance.Find(game.Data, name, ItemTypes) ?? throw new InvalidOperationException($"no item '{name}' in the loaded data"));
        return found;
    }

    /// <summary>
    /// Whether a weapon's mesh shows with the weapons drawn or sheathed; everything else always shows.
    /// </summary>
    static bool Shown(CharacterPart part, bool sheathed) => part.Shown switch
    {
        WeaponShown.Always => true,
        WeaponShown.Sheathed or WeaponShown.BackSheathed or WeaponShown.RangedSheathed => sheathed,
        _ => !sheathed,
    };

    /// <summary>
    /// The race's body mesh, the head's textures with it.
    /// </summary>
    LookPart BodyPart(CharacterAppearance look) => new()
    {
        Kind = "body",
        Mesh = FindMesh(look.BodyMesh),
        Textures = new LookTextures(FindFile(look.BodyTexture), FindFile(look.BodyNormal), null)
        {
            HeadDiffuse = FindFile(Field(look.Head, "texture map")),
            HeadNormal = FindFile(Field(look.Head, "normal map")),
        },
    };

    /// <summary>
    /// One part: skinned or attached for an item and for anything hung from a bone, body for the race's own skinned parts (hair, beard). A part held
    /// at a binding-pose placement (a carried lantern's meshes) is left out, said on standard error.
    /// </summary>
    LookPart? Describe(CharacterAppearance look, CharacterPart part, HashSet<GameRecord> items)
    {
        if (part.BindPose is not null)
        {
            Console.Error.WriteLine($"look: {part.Record.Name}'s {part.Field} hangs at a binding-pose placement; left out");
            return null;
        }

        bool attached = part.Mode == AttachMode.Bone;
        bool item = items.Contains(part.Record);
        string? mesh = FindMesh(part.Mesh);
        var described = new LookPart
        {
            Kind = attached ? "attached" : item ? "skinned" : "body",
            Item = item || attached ? part.Record.Name : null,
            ItemId = item || attached ? part.Record.StringId : null,
            Slot = part.Slot?.ToString().ToLowerInvariant(),
            Mesh = mesh,
            Textures = Textures(look, part, mesh),
            Tint = part.Colour is { } dye ? Vector(CharacterAppearance.Rgb(dye.GetInt("color 1"))) : null,
            HideParts = part.Record.GetInt("hide parts"),
            HideBody = Regions(BodyRegionNames.Parse(part.Record.GetString("hide body"), out _)),
        };
        return attached ? Attach(look, part, described) : described;
    }

    /// <summary>
    /// An attached part's bone, point and offset (<see cref="Placement"/>); a point the race lacks puts it on the root, as the game does.
    /// </summary>
    static LookPart Attach(CharacterAppearance look, CharacterPart part, LookPart described)
    {
        var point = part.Point is { } name && look.AttachmentPoints.TryGetValue(name, out var p) ? p : null;
        var (position, rotation, scale) = Placement.Split(Placement.Offset(point, part.PointOffset, part.Local));
        return described with { Bone = point?.Bone, Point = part.Point, Position = position, Rotation = rotation, Scale = scale };
    }

    #endregion

    #region Textures

    /// <summary>
    /// A part's textures as the renderer picks them (CharacterContent.ItemMaterial): hair's own map; the clothing material; a loadout's weapon
    /// model; else the material resolver's first candidate for the mesh.
    /// </summary>
    LookTextures Textures(CharacterAppearance look, CharacterPart part, string? mesh)
    {
        var record = part.Record;
        string female = look.Female ? " female" : "";
        if (record.Type == FcsRecordType.Attachment)
            return new LookTextures(FindFile(Field(record, "texture map" + female) ?? Field(record, "texture map")), null, null);

        if (ClothingSpec(look, part) is { } spec) return Maps(spec);
        if (part.Material is { Type: FcsRecordType.MaterialSpecsWeapon } model && Field(model, "texture map") is not null) return Maps(model);

        return Resolved(mesh);
    }

    /// <summary>
    /// A material record's texture, normal and metalness maps.
    /// </summary>
    LookTextures Maps(GameRecord spec) =>
        new(FindFile(Field(spec, "texture map")), FindFile(Field(spec, "normal map")), FindFile(Field(spec, "metalness map")));

    /// <summary>
    /// The clothing material (CharacterContent.ClothingSpec): <c>material female</c> for a woman when set, else <c>material</c>, the heaviest weight
    /// first; a generated loadout's choice wins unless there is a female list. Null: none.
    /// </summary>
    GameRecord? ClothingSpec(CharacterAppearance look, CharacterPart part)
    {
        var femaleRefs = look.Female ? part.Record.GetReferences("material female") : null;
        bool hasFemale = femaleRefs is { Count: > 0 };
        var refs = hasFemale ? femaleRefs! : part.Record.GetReferences("material");
        GameRecord? spec = null;
        int best = int.MinValue;
        foreach (var r in refs)
        {
            if (spec is not null && r.Values.Value0 <= best) continue;
            if (game.Data.Find(r.TargetStringId) is not { Type: FcsRecordType.MaterialSpecsClothing or FcsRecordType.MaterialSpec or FcsRecordType.MaterialSpecsWeapon } candidate)
                continue;

            spec = candidate;
            best = r.Values.Value0;
        }

        return part.Material is { Type: FcsRecordType.MaterialSpecsClothing } chosen && !hasFemale ? chosen : spec;
    }

    /// <summary>
    /// The resolver's best material for the mesh's first submesh (weapons: the manufacturers' models, own textures, the material script).
    /// </summary>
    LookTextures Resolved(string? mesh)
    {
        if (mesh is null) return new LookTextures(null, null, null);

        var first = OgreMeshReader.ReadFile(mesh).SubMeshes.FirstOrDefault();
        if (first is null) return new LookTextures(null, null, null);

        var best = _resolver.Value.Candidates(mesh, new OgreSubMesh { MaterialName = first.MaterialName }).FirstOrDefault();
        return new LookTextures(FindFile(best?.Diffuse), FindFile(best?.Normal), FindFile(best?.Metal));
    }

    #endregion

    #region Files

    /// <summary>
    /// A mesh named in the data (<c>.\data\...\x.mesh</c>) as the game finds it: by bare name through the resource folders, else by path.
    /// </summary>
    string? FindMesh(string? name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        return game.Assets.Configured.Find(Path.GetFileName(name.Replace('\\', '/'))) ?? game.Assets.Find(name);
    }

    /// <summary>
    /// A texture or image named in the data, as the game finds it; null for no name or a file not found.
    /// </summary>
    string? FindFile(string? name) => string.IsNullOrEmpty(name) ? null : game.Assets.Find(name);

    /// <summary>
    /// The skeleton the body mesh links to; null when the mesh or skeleton isn't found.
    /// </summary>
    string? Skeleton(CharacterAppearance look) =>
        FindMesh(look.BodyMesh) is { } body && OgreMeshReader.ReadFile(body).SkeletonName is { Length: > 0 } skeleton ? FindMesh(skeleton) : null;

    /// <summary>
    /// A record's file field; null when empty or the record is missing.
    /// </summary>
    static string? Field(GameRecord? record, string field) => record?.GetPath(field) is { Length: > 0 } path ? path : null;

    #endregion

    /// <summary>
    /// The single regions in <paramref name="regions"/>, by name.
    /// </summary>
    static List<string> Regions(BodyRegions regions) => [.. RegionNames.Where(r => (regions & r.Region) != 0).Select(r => r.Name)];

    /// <summary>
    /// A colour as an array.
    /// </summary>
    static float[] Vector(Vector3 v) => [v.X, v.Y, v.Z];

    /// <summary>
    /// The engine assembly's version.
    /// </summary>
    static string EngineVersion() =>
        typeof(GameDatabase).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? typeof(GameDatabase).Assembly.GetName().Version?.ToString() ?? "unknown";
}
