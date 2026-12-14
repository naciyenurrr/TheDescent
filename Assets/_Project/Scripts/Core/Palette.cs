using UnityEngine;

namespace TheDescent.Core
{
    /// <summary>
    /// THE DESCENT art bible — the single source of every colour in the game.
    ///
    /// Style : Grounded brutalist underground. Raw board-formed concrete and oxidised steel,
    ///         hard pools of cold light inside deep blue-black shadow.
    /// Mood  : No sun, ever. Cold fluorescent strips are the main light; sodium-amber marks
    ///         everything that matters (the elevator, interactables, the player's number).
    ///         Red appears only for danger (alarms, guards). Shadows stay blue, never pure black.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Concrete = Hex("6E6C68");      // walls
        public static readonly Color WetConcrete = Hex("4A4B4D");   // floors
        public static readonly Color Steel = Hex("50565E");         // metal fixtures
        public static readonly Color Rust = Hex("5B4A3E");          // oxidised frames
        public static readonly Color Canvas = Hex("B8B2A6");        // prisoner uniforms
        public static readonly Color Graphite = Hex("23272D");      // dark accents
        public static readonly Color Abyss = Hex("14181E");         // shadow / fog / camera clear
        public static readonly Color Amber = Hex("E0A33A");         // ACCENT: elevator, interaction
        public static readonly Color ColdLight = Hex("CFE3F2");     // fluorescent light
        public static readonly Color Danger = Hex("C2412D");         // alarms, guards
        public static readonly Color Wood = Hex("4A3A2C");
        public static readonly Color Paper = Hex("D9D2C0");
        public static readonly Color Ink = Hex("1E1F22");
        public static readonly Color Skin = Hex("C9B8A6");
        public static readonly Color PlayerSuit = Hex("3E5560");    // the player reads apart from the crowd
        public static readonly Color RegistrarSuit = Hex("1E2126");
        public static readonly Color Moss = Hex("4F6B45");

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }
    }
}
