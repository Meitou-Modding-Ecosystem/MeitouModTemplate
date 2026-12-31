using System.Numerics;
using System.Text.Json;
using Meitou.Content;
using Meitou.Data.Characters;

namespace LookExport.Tests;

public class PlacementTests
{
    /// <summary>
    /// A made-up race's hip point: turned a quarter about y and moved; an item offset along z adds in the bone's frame, before the turn is applied.
    /// </summary>
    [Fact]
    public void HipPointTurnsThenMovesWithTheItemOffset()
    {
        var hip = new AttachmentPoint("hip", "Bip01 Pelvis", new Vector3(1, 2, 3), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2));

        var (position, rotation, scale) = Placement.Split(Placement.Offset(hip, new Vector3(0, 0, 0.5f), null));

        Assert.Equal([1f, 2f, 3.5f], position, Close);
        Assert.Equal([MathF.Sqrt(0.5f), 0f, MathF.Sqrt(0.5f), 0f], rotation, Close);
        Assert.Equal([1f, 1f, 1f], scale, Close);
    }

    /// <summary>
    /// The part's own placement (a weapon's scale) comes first: a point at the bone's origin keeps the scale, and a local move is turned by the point.
    /// </summary>
    [Fact]
    public void LocalPlacementGoesBeforeThePoint()
    {
        var back = new AttachmentPoint("back", "Bip01 Spine2", new Vector3(0, 0, -2), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI));
        var local = Matrix4x4.CreateScale(1.5f) * Matrix4x4.CreateTranslation(1, 0, 0);

        var (position, _, scale) = Placement.Split(Placement.Offset(back, Vector3.Zero, local));

        Assert.Equal([-1f, 0f, -2f], position, Close);
        Assert.Equal([1.5f, 1.5f, 1.5f], scale, Close);
    }

    /// <summary>
    /// The hands point (Bip01 Prop2, no offset) and a missing point both leave the part on the bone's origin, unturned.
    /// </summary>
    [Fact]
    public void HandsAndMissingPointsSitOnTheBone()
    {
        var hands = new AttachmentPoint("hands", "Bip01 Prop2", Vector3.Zero, Quaternion.Identity);

        Assert.Equal(Matrix4x4.Identity, Placement.Offset(hands, Vector3.Zero, null));
        Assert.Equal(Matrix4x4.Identity, Placement.Offset(null, Vector3.Zero, null));
    }

    static readonly FloatComparer Close = new(1e-5f);

    sealed class FloatComparer(float tolerance) : IEqualityComparer<float>
    {
        public bool Equals(float a, float b) => MathF.Abs(a - b) <= tolerance;

        public int GetHashCode(float value) => 0;
    }
}

public class OptionsTests
{
    [Fact]
    public void ReadsEveryOption()
    {
        var o = Options.Parse(["--race", "Shek", "--sex", "female", "--item", "Katana", "--item", "Samurai Helmet", "--mods", "a, b", "--sheathed",
            "--out", "look.json"]);

        Assert.Equal("Shek", o.Race);
        Assert.True(o.Female);
        Assert.Equal(["Katana", "Samurai Helmet"], o.Items);
        Assert.Equal(["a", "b"], o.Mods!);
        Assert.True(o.Sheathed);
    }

    [Fact]
    public void ModsLeftOutMeanTheInstallsAndEmptyMeansNone()
    {
        Assert.Null(Options.Parse(["--race", "Shek", "--out", "x.json"]).Mods);
        Assert.Empty(Options.Parse(["--race", "Shek", "--mods", "", "--out", "x.json"]).Mods!);
    }

    [Theory]
    [InlineData("--out", "x.json")]
    [InlineData("--race", "Shek")]
    [InlineData("--race", "Shek", "--out", "x.json", "--sex", "other")]
    [InlineData("--race", "Shek", "--out", "x.json", "--colour")]
    public void RefusesWrongArguments(params string[] args) => Assert.Throws<ArgumentException>(() => Options.Parse(args));
}

public class LookFileTests
{
    /// <summary>
    /// The file Blendshi reads: format and version first, camelCase names, every field written, nulls included.
    /// </summary>
    [Fact]
    public void WritesEveryFieldOfFormatOne()
    {
        var look = new LookFile
        {
            Meitou = "1.0.0",
            Kenshi = "K",
            Mods = [],
            Race = new LookRace("17-gamedata.quack", "Greenlander", "male", null),
            Parts = [new LookPart { Kind = "body", Textures = new LookTextures("d.dds", null, null) }],
            HiddenRegions = [],
        };

        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(look, LookFile.Json));
        var root = doc.RootElement;
        Assert.Equal("blendshi-look", root.GetProperty("format").GetString());
        Assert.Equal(1, root.GetProperty("version").GetInt32());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("partMap").ValueKind);
        var part = root.GetProperty("parts")[0];
        foreach (string field in new[] { "kind", "item", "itemId", "slot", "mesh", "submeshes", "textures", "tint", "bone", "point", "position",
                     "rotation", "scale", "hideParts", "hideBody" })
            Assert.True(part.TryGetProperty(field, out _), field);
        Assert.False(part.GetProperty("textures").TryGetProperty("headDiffuse", out _));
    }
}

public class VanillaLookTests
{
    /// <summary>
    /// A Greenlander with a drawn katana: the blade in the right hand's prop bone, the sheath at the hip, the armour skinned; the game's files.
    /// </summary>
    [Fact]
    public void GreenlanderWithKatana()
    {
        Assert.SkipWhen(GameInstall.Locate() is null, "needs the Kenshi install (KENSHI_PATH)");

        var game = GameLoad.Open(null, []);
        var look = new LookBuilder(game).Build(Options.Parse(["--race", "Greenlander", "--item", "Samurai Armour", "--item", "Katana", "--out", "x"]));

        Assert.Equal("body", look.Parts[0].Kind);
        Assert.EndsWith("male_skeleton.skeleton", look.Race.Skeleton);
        Assert.Contains(look.Parts, p => p is { Kind: "skinned", Item: "Samurai Armour" } && File.Exists(p.Mesh));
        Assert.Contains(look.Parts, p => p is { Kind: "attached", Point: "hands", Bone: "Bip01 Prop2" } && File.Exists(p.Mesh));
        Assert.Contains(look.Parts, p => p is { Kind: "attached", Point: "hip" });
    }
}
