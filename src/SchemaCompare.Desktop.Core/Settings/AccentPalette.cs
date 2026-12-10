using System.Collections.Generic;
using System.Linq;

namespace SchemaCompare.Desktop.Settings
{
    /// <summary>One selectable accent colour: the bright tone and the deeper one used on buttons.</summary>
    public sealed class AccentOption
    {
        public AccentOption(string name, string hex, string deepHex)
        {
            Name = name;
            Hex = hex;
            DeepHex = deepHex;
        }

        public string Name { get; private set; }

        public string Hex { get; private set; }

        public string DeepHex { get; private set; }
    }

    /// <summary>The accents the user can pick between, and the fallback when the settings file is odd.</summary>
    public static class AccentPalette
    {
        public const string DefaultHex = "#38BDF8";

        private static readonly List<AccentOption> Options = new List<AccentOption>
        {
            new AccentOption("Sky", "#38BDF8", "#1B7FD4"),
            new AccentOption("Emerald", "#34D399", "#0F9D6E"),
            new AccentOption("Amber", "#FBBF24", "#B4791A"),
            new AccentOption("Violet", "#B7A6FF", "#6D5BD0"),
            new AccentOption("Rose", "#F87171", "#C0413F"),
            new AccentOption("Teal", "#0D9488", "#0B7A70")
        };

        public static IReadOnlyList<AccentOption> All
        {
            get { return Options; }
        }

        public static AccentOption Default
        {
            get { return Options[0]; }
        }

        /// <summary>The option for a stored hex value, or the default when it is unknown.</summary>
        public static AccentOption Find(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return Default;
            }

            AccentOption match = Options.FirstOrDefault(
                option => string.Equals(option.Hex, hex.Trim(), System.StringComparison.OrdinalIgnoreCase));
            return match ?? Default;
        }
    }
}
