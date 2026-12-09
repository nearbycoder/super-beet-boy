using UnityEngine;

namespace SuperBeetBoy
{
    /// <summary>Per-world presentation colors (sky gradient + hill tint). Gameplay data lives in Sim/WorldCatalog.</summary>
    public static class WorldPalette
    {
        public struct Entry
        {
            public Color skyTop, skyMid, skyHorizon, hill;
        }

        private static readonly string[,] Hexes =
        {
            { "#38A3F1", "#7FD4FF", "#D6F5FF", "#48B85F" },
            { "#1F1612", "#3B281E", "#63412B", "#4A3022" },
            { "#163D2D", "#2B6A4A", "#6BB37B", "#1D4F38" },
            { "#140B29", "#28154E", "#4B227C", "#361C63" },
            { "#7C440F", "#C97B1A", "#FFD66B", "#B86B14" },
            { "#D96B27", "#F5A642", "#FFE6A7", "#C97D38" },
            { "#1EA8D6", "#63D9F0", "#C8FAF2", "#38B2B8" },
            { "#08293D", "#0F4C68", "#1F7E99", "#12475E" },
            { "#28559A", "#69A8E8", "#DDF4FF", "#8EC5F0" },
            { "#290909", "#6E1710", "#DF5B19", "#4B120E" },
            { "#191124", "#2E2440", "#526342", "#2E3A2B" },
            { "#140C24", "#291742", "#4D2A66", "#241538" },
            { "#2B1F16", "#5E432C", "#B8894B", "#4F3722" },
            { "#1A0D2E", "#3A1A61", "#7B3CA6", "#351854" },
            { "#63331D", "#C46B29", "#FFD07A", "#9E4D1F" },
            { "#2F7EE6", "#7BC8FF", "#FFF4D6", "#B8E3FF" },
            { "#12192E", "#24365C", "#5E708A", "#1E2C4A" },
            { "#F279A6", "#FFB3CF", "#FFF0D9", "#E88AB2" },
            { "#2E4A2E", "#638748", "#D6C67A", "#526E3C" },
            { "#0B071C", "#1F1247", "#54217D", "#1D133B" },
        };

        private static Entry[] _cache;

        public static Entry Get(int world)
        {
            if (_cache == null)
            {
                _cache = new Entry[Hexes.GetLength(0)];
                for (int i = 0; i < _cache.Length; i++)
                {
                    _cache[i] = new Entry
                    {
                        skyTop = Hex(Hexes[i, 0]), skyMid = Hex(Hexes[i, 1]), skyHorizon = Hex(Hexes[i, 2]), hill = Hex(Hexes[i, 3])
                    };
                }
            }
            return _cache[Mathf.Clamp(world, 0, _cache.Length - 1)];
        }

        public static bool IsDark(int world)
        {
            Color c = Get(world).skyTop;
            return c.r + c.g + c.b < 0.55f;
        }

        private static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out Color c);
            return c;
        }
    }
}
