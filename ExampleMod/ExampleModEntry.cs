using GutenStructure.Localisation;
using GutenStructure.WhatsNew;
using Meitou.Modding;

namespace ExampleMod;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: registers what the mod adds (engine docs/modding.md "Registration surface").
/// </summary>
public sealed class ExampleModEntry : IMod
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "example.mod";

    /// <summary>
    /// Gives the engine the mod's translations (Locale/), then registers the settings with the What's new window. Each text a player sees goes
    /// through ModText (GutenStructure docs/translations.md); replace the example line with the mod's own.
    /// </summary>
    public void Initialize(ModContext context)
    {
        ModText.Register(context);
        WhatsNewWindow.Add(context, context.AddSettings(new ExampleModSettings()));
        context.Log(ModText.Get("Example Mod is loaded."));
    }
}
