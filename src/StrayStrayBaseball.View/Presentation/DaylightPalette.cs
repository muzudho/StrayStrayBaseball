using Microsoft.Xna.Framework;
namespace StrayStrayBaseball.Presentation;
internal static class DaylightPalette
{
    public static Color Zenith(int phase)=>phase switch{0=>new(99,166,207),1=>new(56,137,206),3=>new(12,17,47),_=>DuskPalette.Zenith};
    public static Color Horizon(int phase)=>phase switch{0=>new(247,211,181),1=>new(181,217,235),3=>new(39,45,82),_=>DuskPalette.Horizon};
    public static Vector3 Light(int phase)=>phase switch{0=>new(1,.96f,.89f),1=>Vector3.One,3=>new(.46f,.53f,.73f),_=>new(1,.89f,.94f)};
}
