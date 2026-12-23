namespace TownOfUs.Modules.PolusYule;

/// <summary>Polus 2026.9.29. The coordinates refer to the untrimmed source sheets, from the top left.</summary>
internal sealed class YuleFabric
{
    // Do not touch task art, animations or unrelated sprites packed in the same texture.
    internal static bool Supports(string textureName, int width, int height, string spriteName) =>
        (textureName, width, height) switch
        {
            ("PlanetSprites", 1024, 1180) => spriteName is "room_electric" or "rockblock1" or "rockblock2"
                or "blockrock" or "rock1" or "rock2" or "rock3" or "snowman" or "storagebox" or "fencebot"
                or "medcurtain" or "medcurtainrod" or "commstable" or "barrier",
            ("PlanetSprites2", 820, 684) => spriteName is "room_tunnel1" or "treetop",
            ("PlanetSprites3", 1412, 1132) => spriteName is "room_admin" or "caftable" or "outsideboxes1"
                or "outsideboxes2" or "storage_middlewall" or "admintable" or "sciencetable",
            ("Lobby", 1656, 1008) => spriteName == "Dropship",
            ("bridge_sab", 167, 438) or ("ramp", 496, 197) => spriteName == textureName,
            ("room_O2", 717, 1196) or ("room_broadcast", 423, 673) or ("room_science", 1673, 722)
                or ("room_specimen", 611, 553) or ("room_storage", 612, 415) or ("room_tunnel2", 211, 908)
                or ("room_weapon", 598, 606) => spriteName == textureName,
            _ => false
        };

    // The ground has no texture coordinates. Only change the rock and snow vertex palette.
    internal static void Frost(Span<byte> rgba)
    {
        for (int i = 0; i < rgba.Length; i += 4)
        {
            int color = Rgb(rgba, i) switch
            {
                0x745387 => 0x7197b1, 0x50345f => 0x415f81, 0xa37ba8 => 0xadcbdc,
                0x4a3f72 => 0x354968, 0x573c66 => 0x446582, 0x795f7e => 0x64879a,
                0x8b6a98 => 0x8bacc3, 0x654a69 => 0x52748b, 0xa48fb1 => 0xb9d4e5,
                0x432f46 => 0x293f5d, 0x271b2e => 0x162739, 0x201725 => 0x101d32,
                0xcddfec => 0xeffbff, 0x7d9db4 => 0x93b8d5, 0xbacfe6 => 0xcde6ef,
                0x725f7e => 0x57839b, 0x584a69 => 0x436782, 0x6c4b79 => 0x577e99,
                0x876798 => 0x739bb9, 0x47304a => 0x263954, 0x392643 => 0x203144,
                0x3f2d5b => 0x2d4164, 0x5b3b6d => 0x4d718c,
                _ => -1
            };
            if (color >= 0) Set(rgba, i, color);
        }
    }

    // YuleTiles.bin contains eight swatches in this order, each prefixed by Int32 width and height.
    private const int Fir = 0, Lights = 1, Runner = 2, Candy = 3, Tree = 4, Wreath = 5, Cocoa = 6, Gift = 7;

    private readonly record struct Tile(int Width, int Height, byte[] Pixels);
    private readonly Tile[] tiles = new Tile[8];

    internal YuleFabric(byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        for (var i = 0; i < tiles.Length; i++)
        {
            int w = reader.ReadInt32(), h = reader.ReadInt32();
            tiles[i] = new Tile(w, h, reader.ReadBytes(checked(w * h * 4)));
        }
    }

    private static int Rgb(ReadOnlySpan<byte> p, int i) => p[i] << 16 | p[i + 1] << 8 | p[i + 2];

    private static void Set(Span<byte> p, int i, int color)
    {
        p[i] = (byte)(color >> 16);
        p[i + 1] = (byte)(color >> 8);
        p[i + 2] = (byte)color;
    }

    private static int Add(int color, int delta) =>
        Math.Clamp((color >> 16) + delta, 0, 255) << 16 |
        Math.Clamp(((color >> 8) & 255) + delta, 0, 255) << 8 |
        Math.Clamp((color & 255) + delta, 0, 255);

    private static int Gingham(int x, int y, int size = 58)
    {
        int u = (x + y) % size, v = (x - y + size * 32) % size;
        return ((u < size / 2 ? 1 : 0) + (v < size / 2 ? 1 : 0)) switch
        {
            0 => 0xf6e6c6,
            1 => 0xe9e5c7,
            _ => 0xd7e3c3
        };
    }

    // Work on load only. Preserve the source alpha except inside the old tree canopy.
    internal void Weave(string textureName, int width, Span<byte> rgba)
    {
        var sheet = new Sheet(rgba, width, tiles);
        switch (textureName)
        {
            case "PlanetSprites3": Office(sheet); break;
            case "PlanetSprites": Electrical(sheet); break;
            case "PlanetSprites2": Tunnel(sheet); break;
            case "room_O2": Oxygen(sheet); break;
            case "room_tunnel2": Passage(sheet); break;
            case "room_science": Lab(sheet); break;
            case "room_specimen": Specimen(sheet); break;
            case "room_weapon": Weapons(sheet); break;
            case "room_storage": Storage(sheet); break;
            case "room_broadcast": Communications(sheet); break;
            case "Lobby": Dropship(sheet); break;
            case "bridge_sab": Bridge(sheet); break;
            case "ramp":
                sheet.Print(Candy, 32, 0, 14, 190, 2, true, -22);
                sheet.Print(Candy, 450, 0, 14, 190, 2, true, 22);
                sheet.Print(Runner, 228, 0, 40, 190, 1, true);
                break;
        }
    }

    private readonly ref struct Sheet
    {
        private readonly Span<byte> pixels;
        private readonly Tile[] tiles;
        private readonly int width;
        private readonly int height;

        internal Sheet(Span<byte> buffer, int w, Tile[] materials)
        {
            pixels = buffer;
            width = w;
            height = buffer.Length / (4 * w);
            tiles = materials;
        }

        // Restrict each material change to pixels in the relevant palette and part of the sheet.
        internal void Dye(int left, int top, int right, int bottom, Func<int, int, int, int, int, int> map)
        {
            for (var y = top; y < bottom; y++)
            {
                int i = ((height - 1 - y) * width + left) * 4;
                for (var x = left; x < right; x++, i += 4)
                {
                    if (pixels[i + 3] == 0) continue;
                    int rgb = map(x, y, pixels[i], pixels[i + 1], pixels[i + 2]);
                    if (rgb >= 0) Set(pixels, i, rgb);
                }
            }
        }

        internal void Canopy()
        {
            // This mesh is above the interactive wiring. Reproject the upper branches of the
            // tree into it at the same world coordinates as the tree on the back wall.
            var tree = tiles[Tree];
            for (int y = 267; y < 424; y++)
            {
                for (int x = 385; x < 683; x++)
                {
                    int i = ((height - 1 - y) * width + x) * 4;
                    if (pixels[i + 3] == 0 || pixels[i + 1] <= pixels[i] || pixels[i + 1] < pixels[i + 2]) continue;
                    int u = x - 422, v = y - 267;
                    if (u < 0 || u >= 226)
                    {
                        pixels[i + 3] = 0;
                        continue;
                    }
                    int tx = (2 * u + 1) * tree.Width / 452, ty = (2 * v + 1) * tree.Height / 380;
                    int src = (ty * tree.Width + tx) * 4;
                    tree.Pixels.AsSpan(src, 4).CopyTo(pixels.Slice(i, 4));
                }
            }
        }

        // Resample a swatch into the destination texture, never a new renderer or scene object.
        internal void Print(int id, int x, int y, int w, int h, int repeat = 1, bool vertical = false,
            int rise = 0)
        {
            var tile = tiles[id];
            var src = tile.Pixels;
            int length = vertical ? h : w, depth = vertical ? w : h;
            for (int u = 0; u < length; u++)
            {
                var tx = (2 * u + 1) * tile.Width * repeat / (2 * length) % tile.Width;
                int shift = rise * u / length;
                for (int v = 0; v < depth; v++)
                {
                    int ty = (2 * v + 1) * tile.Height / (2 * depth);
                    int s = (ty * tile.Width + tx) * 4;
                    int a = src[s + 3];
                    if (a == 0) continue;
                    int px = x + (vertical ? v + shift : u);
                    int py = y + (vertical ? u : v + shift);
                    int d = ((height - 1 - py) * width + px) * 4;
                    if (pixels[d + 3] == 0) continue;
                    for (int c = 0; c < 3; c++)
                        pixels[d + c] = (byte)((pixels[d + c] * (255 - a) + src[s + c] * a + 127) / 255);
                }
            }
        }
    }

    private static void Office(Sheet s)
    {
        s.Dye(32, 33, 1300, 340, static (x, y, r, g, b) =>
        {
            if (x < 782 && y is >= 98 and < 333 && b > r + 42 && b > g + 28)
            {
                if (y <= 120 && x >= 630 || x < 64 && y is > 111 and < 167) return -1;
                // Keep the elongated shadow under the emergency table.
                if ((x - 392) * (x - 392) + (y - 184) * (y - 184) * 31 < 33856)
                    return Add(Gingham(x, y, 80), -60 + (g - 54) / 3);
                return Add(Gingham(x, y, 80), (g - 96) / 12);
            }
            if (x >= 824 && y is > 97 and < 331 && r > 110 && g > 80 && b + 12 < g && r > g + 12)
                return Add(0xe4b77a, r - 164);
            if (y <= 94 && x is > 208 and < 600 && b > r + 20) return -1;
            if (y < 98 && x >= 788 && r >= 67 && g >= 70 && g - b >= 7)
                return Add(0x15704e, (g - 121) / 2);
            if ((y < 100 || y > 274 && x < 820) && r >= 126 && g >= 118 && r - b >= 10 && r - g < 25)
                return Add(0x116346, (g - 165) / 2);
            return -1;
        });
        s.Dye(32, 340, 975, 517, static (x, y, r, g, b) =>
            b > r + 48 && b > g + 35 && r > 60 ? Add(0xf1d6a5, (r - 92) / 2) : -1);
        s.Dye(195, 520, 975, 1032, static (x, y, r, g, b) =>
        {
            if (x <= 400 && b > r + 24 && g < 92) return Add(0x215b4c, r - 57);
            if (x <= 400 && y <= 750 && r > 90 && b - r <= 24) return Add(0xd3c5a5, r - 119);
            if (x >= 413 && r > g + 15 && b > r + 8 && g > 27)
                return Add((x + y) / 32 % 2 == (x - y + 2048) / 32 % 2 ? 0x983044 : 0x9f3244, g - 61);
            if (x >= 709 && y >= 856 && r > 115 && r >= b + 8 && g >= b + 8)
                return Add(0x2a866d, g - 158);
            return -1;
        });

        s.Print(Fir, 34, 27, 744, 32, 3);
        s.Print(Lights, 34, 87, 744, 15, 5);
        s.Print(Fir, 790, 26, 510, 34, 2);
        s.Print(Wreath, 894, 40, 50, 51);
        s.Print(Wreath, 1196, 40, 50, 51);
        s.Print(Lights, 227, 262, 371, 20, 2);
        s.Print(Lights, 729, 262, 88, 16);
        s.Print(Runner, 34, 378, 936, 32, 4);
        s.Print(Runner, 269, 409, 20, 100, 1, true);
        s.Print(Runner, 522, 409, 20, 100, 1, true);
        s.Print(Candy, 33, 435, 197, 10, 2);
        s.Print(Candy, 364, 435, 107, 10);
        s.Print(Candy, 604, 435, 366, 10, 3);
        s.Print(Lights, 409, 509, 190, 18);
        s.Print(Lights, 651, 509, 320, 18, 2);
        s.Print(Fir, 720, 456, 182, 30);
        s.Print(Wreath, 663, 467, 43, 44);
        s.Print(Runner, 422, 814, 273, 20, 2);
        s.Print(Fir, 714, 790, 52, 18);
        s.Print(Fir, 893, 790, 80, 18);
        s.Print(Lights, 4, 506, 156, 20);
        s.Print(Lights, 1005, 325, 319, 20, 2);
        s.Print(Lights, 166, 808, 215, 19);
        s.Print(Lights, 384, 1086, 617, 22, 3);
        s.Print(Fir, 1012, 1026, 199, 31);
        s.Dye(1008, 496, 1377, 572, static (x, y, r, g, b) =>
        {
            if (r <= 53 || r > 185) return -1;
            float dx = (x - 1192f) / 174, dy = (y - 531f) / 27;
            float radius = dx * dx + dy * dy;
            if (radius is > 0.905f and < 1.025f) return 0xffecb4;
            if (g < 79) return 0x681227;
            return Add(0xb31f31, r - 125);
        });
        s.Print(Cocoa, 1060, 504, 52, 45);
        s.Print(Gift, 1224, 506, 42, 42);
        s.Print(Lights, 1200, 850, 168, 17);
        s.Print(Candy, 197, 1092, 172, 9);
        s.Print(Cocoa, 269, 1042, 35, 32);

        // Ribbon bands follow the projected edges of each existing crate, including those under snow.
        s.Dye(1008, 571, 1380, 801, static (x, y, r, g, b) =>
        {
            if (x < 1200)
            {
                if (x < 1104 && y >= 684 && (x < 1080 || y > 712))
                    return Wrap(x - 1054, y - 732, r, g, b, true);
                if (x > 1101 && y >= 621) return Wrap(x - 1148, y - 681, r, g, b, false);
                if (x > 1043) return Wrap(x - 1095, y - 621, r, g, b, true);
            }
            if (x >= 1200 && y <= 771)
            {
                if (x < 1300 && y > 648) return Wrap(x - 1254, y - 703, r, g, b, true);
                if (y < 641) return Wrap(x - 1295, y - 613, r, g, b, false);
                return Wrap(x - 1323, y - 673, r, g, b, true);
            }
            return -1;
        });
    }

    private static int Wrap(int x, int y, int r, int g, int b, bool red)
    {
        if (b > g + 5 && b - r > 26 && r > 40 && r < 110)
            return Math.Abs(y % 36) < 5 ? 0xf3bd49 : Add(0x126746, g - 92);
        if (r > 126 || g < r + 7 || g < b + 1 || g < 48) return -1;
        int offset = Math.Abs(x);
        bool band = g >= 115
            ? Math.Abs(x + (y + 22) * 2) < 9 || Math.Abs(x - (y + 22) * 2) < 9
            : Math.Abs(offset - 23) < 6 || y is >= 20 and <= 25;
        if (band) return Add(red ? 0xffc448 : 0xd51b30, (g - 114) / 2);
        if (g > 82 && (offset + y * y) % 17 < 2 && offset % 13 < 2)
            return red ? 0xffb779 : 0x95c998;
        return Add(red ? 0xb61e32 : 0x13754a, (g - 102) * 4 / 5);
    }

    private static void Electrical(Sheet s)
    {
        s.Dye(31, 32, 995, 579, static (x, y, r, g, b) =>
        {
            if (y >= 352 && x >= 535) return -1;
            if (y >= 111 && x > 805 && g > 48 && r < 74 && b > g + 15)
                return Add(0x903143, r - 59);
            if (y >= 99 && r > 79 && b > r + 12 && b - g < 27 && r <= 140 && g > r)
                return Add(Gingham(x, y, 72), (r - 124) * 2);
            if (x < 315 && y > 282 && r > g + 32 && b > g + 12)
                return Add(0x176047, r - 123);
            if (y <= 99 && r > 105 && r > b && g > b) return Add(0x146244, g - 150);
            if (y <= 112 && x is > 640 and < 849 && b > r + 20) return Add(0x9d293b, r - 62);
            if (x >= 696 && y >= 276 && r > 39 && g > 60 && r < 96) return Add(0x9d2537, r - 55);
            return -1;
        });
        s.Print(Fir, 34, 28, 602, 34, 2);
        s.Print(Lights, 637, 27, 345, 20, 2);
        s.Print(Wreath, 151, 46, 35, 36);
        s.Print(Candy, 109, 82, 519, 9, 6);
        s.Print(Runner, 111, 160, 694, 29, 3);
        s.Print(Runner, 404, 189, 29, 387, 2, true);
        s.Print(Fir, 194, 245, 121, 24);
        s.Print(Lights, 33, 302, 155, 16);
        s.Print(Fir, 694, 289, 307, 36);
        s.Print(Lights, 6, 557, 310, 21, 2);
        s.Print(Candy, 351, 606, 10, 479, 6, true);
        s.Print(Candy, 478, 606, 10, 479, 6, true);
        s.Print(Lights, 550, 602, 463, 17, 3);
        s.Print(Candy, 60, 916, 36, 7, rise: -17);
        s.Print(Cocoa, 185, 644, 32, 30);
        s.Dye(208, 1079, 328, 1179, static (x, y, r, g, b) =>
            x < 245 ? Wrap(x - 222, y - 1115, r, g, b, false) : Wrap(x - 285, y - 1126, r, g, b, true));
        s.Dye(552, 357, 1002, 598, Ice);
        s.Dye(929, 686, 1012, 751, Ice);
        s.Dye(335, 596, 498, 1095, static (_, _, r, g, b) =>
            r > 87 && b > r + 29 ? Add(0xc8e1eb, r - 131) : -1);
        s.Dye(519, 686, 844, 827, Ice);
        s.Dye(612, 829, 791, 994, Ice);
        s.Dye(111, 805, 220, 874, Ice);
        s.Print(Fir, 602, 490, 112, 26, rise: -26);
        s.Print(Fir, 715, 464, 110, 26, rise: 35);
        s.Print(Lights, 537, 745, 157, 17, rise: 18);
        s.Print(Lights, 695, 764, 116, 17, rise: -32);
        s.Print(Wreath, 700, 925, 42, 43);
        s.Dye(558, 355, 835, 426, static (_, _, r, g, b) =>
            b > g + 32 && r < 115 ? Add(0xa1253d, g - 72) : -1);
        s.Dye(864, 957, 912, 981, static (x, y, r, g, b) =>
        {
            if (r <= 75) return -1;
            var edge = 960 - (x - 887) * (x - 887) / 160;
            if (y < edge || y >= edge + 8 && (x is < 890 or > 896 || y > 977)) return -1;
            if (y == edge || y == edge + 7) return 0x681525;
            return (x + y / 3) % 12 < 8 ? 0xc52c36 : 0xffc954;
        });
    }

    private static int Ice(int x, int y, int r, int g, int b)
    {
        if (b > r && r > g + 5 && b < 160) return Add(0x506581, r - 110);
        if (b > 170 && r > 145) return Add(0xedf8ff, r - 204);
        return -1;
    }

    private static void Passage(Sheet s)
    {
        s.Dye(25, 62, 195, 707, static (x, y, r, g, b) =>
        {
            if (b > r + 30 && g > 85) return Add(0xc8e1eb, r - 133);
            if (r > 36 && g > r && b - r < 24) return Add(0x285753, r - 69);
            return -1;
        });
        s.Print(Lights, 18, 75, 16, 612, 4, true);
        s.Print(Lights, 190, 75, 16, 612, 4, true);
        s.Print(Candy, 36, 207, 151, 9, 2);
        s.Print(Candy, 36, 454, 151, 9, 2);
        s.Print(Runner, 92, 219, 35, 231, 1, true);
    }

    private static void Tunnel(Sheet s)
    {
        s.Dye(0, 0, 819, 683, static (x, y, r, g, b) =>
        {
            if (x < 140 && y < 396 || x >= 326 && y >= 263) return -1;
            if (r > 90 && b > r + 31 && g > r + 4)
                return Add(0xc8e1eb, r - 131);
            if (r >= 37 && b > r + 11 && b < 136)
                return Add(y < 172 || y > 585 ? 0x165740 : 0x98253c, r - 77);
            return -1;
        });
        s.Print(Fir, 182, 13, 635, 31, 3);
        s.Print(Lights, 178, 69, 639, 18, 4);
        s.Print(Lights, 361, 233, 456, 20, 3);
        s.Print(Lights, 6, 585, 283, 19, 2);
        s.Print(Candy, 152, 100, 11, 360, 4, true);
        s.Print(Candy, 296, 196, 11, 359, 4, true);
        s.Print(Candy, 348, 164, 467, 10, 5);
        s.Print(Candy, 14, 470, 121, 10);
        // Only the foliage in the tight canopy mesh. The panel and wires are separate sprites.
        s.Canopy();
    }

    private static void Oxygen(Sheet s)
    {
        s.Dye(31, 31, 685, 1084, static (x, y, r, g, b) =>
        {
            if (y < 157 && x < 328 && g >= 112 && b < 147) return Add(0x265642, g - 131);
            if (x <= 400 && y <= 388 && g > r + 40 && g > b + 20)
                return Add(0x9ebfb9, g - 126);
            if (y > 389 && y < 901 && r > 93 && r < 136 && b > r + 12 && g > r + 4)
                return Add(Gingham(x, y, 76), (r - 124) * 2);
            if (x < 245 && y >= 399 && y <= 710 && r > 49 && b > g + 13 && r > g)
                return Add(0x982c42, r - 108);
            if (r > b + 9 && r > 128 && y is > 387 and < 745) return Add(0x126347, g - 151);
            if (y >= 902 && b > r + 22 && r > 35) return Add(0x3e7994, r - 86);
            return -1;
        });
        s.Print(Fir, 33, 30, 293, 33);
        s.Print(Tree, 66, 31, 226, 190);
        s.Print(Gift, 64, 164, 64, 65);
        s.Print(Gift, 235, 159, 55, 53);
        s.Print(Gift, 274, 174, 40, 41);
        s.Print(Lights, 33, 382, 209, 19);
        s.Print(Fir, 378, 394, 106, 23);
        s.Print(Fir, 613, 395, 70, 19);
        s.Print(Candy, 244, 459, 9, 251, 3, true);
        s.Print(Runner, 313, 460, 28, 431, 2, true);
        s.Print(Runner, 340, 567, 343, 27, 2);
        s.Print(Lights, 34, 825, 237, 17);
        s.Print(Wreath, 214, 848, 47, 49);
        s.Print(Lights, 466, 828, 58, 14);
        s.Print(Lights, 658, 828, 57, 14);
        s.Print(Fir, 8, 1131, 448, 35, 2);
        s.Dye(32, 702, 82, 755, static (x, y, r, g, b) => Wrap(x - 57, y - 738, r, g, b, true));
    }

    private static void Lab(Sheet s)
    {
        s.Dye(0, 0, 1673, 701, static (x, y, r, g, b) =>
        {
            if (y >= 591 && b > r + 30 && r > 33 && r < 77)
                return Add(0x9a2338, r - 54);
            if (x >= 800 && y < 429)
            {
                if (b > r + 67 && b > g + 35 && r > 24) return Add(0xae2539, g - 79);
                if (b > r + 54 && g > r + 36 && r > 50) return Add(0x238461, g - 142);
                if (r >= 145 && g >= r + 8 && g <= r + 28 && b - g is >= -4 and < 14)
                    return Add(0xffefd1, g - 210);
            }
            if (x < 400 && y < 387) return Ice(x, y, r, g, b);
            if (x is > 609 and < 790 && y < 437 && r > 110 && r > g + 13)
                return Add(0xe4b67c, r - 140);
            if (y > 438 && x < 1331 && g > r + 12 && b - g is >= 0 and < 14 && r > 104)
                return Add(0xf5dfb8, r - 154);
            if (x > 1350 && y > 439 && r > 110 && g > b + 8 && r > b + 8)
                return Add(0x2a866d, g - 158);
            if (x < 790 && y > 377 && y < 437 && r > 100 && b < r + 10)
                return Add(0xa41f39, r - 150);
            return -1;
        });
        s.Print(Lights, 19, 110, 367, 17, 2);
        s.Print(Fir, 417, 141, 197, 30);
        s.Print(Fir, 717, 144, 71, 20);
        s.Print(Wreath, 532, 156, 48, 48);
        s.Print(Candy, 621, 187, 91, 8);
        s.Print(Lights, 850, 17, 191, 16);
        s.Print(Fir, 1236, 125, 403, 33, 2);
        s.Print(Candy, 1239, 190, 53, 8);
        s.Print(Candy, 1510, 190, 119, 8);
        s.Print(Fir, 301, 367, 248, 28);
        s.Print(Fir, 802, 370, 280, 25);
        s.Print(Fir, 1355, 365, 285, 32);
        s.Print(Runner, 28, 485, 760, 31, 3);
        s.Print(Runner, 1092, 490, 233, 31);
        s.Print(Lights, 3, 616, 762, 20, 4);
        s.Print(Lights, 773, 658, 602, 21, 3);
        s.Print(Lights, 1515, 659, 152, 20);
    }

    private static void Specimen(Sheet s)
    {
        s.Dye(24, 11, 598, 542, static (x, y, r, g, b) =>
        {
            if (y is >= 234 and <= 285 && x is > 161 and < 452 && r is > 55 and < 110 && b - r < 15)
                return Add(0x9d1c31, r - 83);
            if (r > 82 && g > r && b > g + 20 && y is > 85 and < 455)
                return Add(0xcce7ed, r - 133);
            if (b > r + 50 && b > g + 36) return Add(0x9f1831, r - 87);
            if (g > r + 10 && b > g && r > 46) return Add(0x145640, g - 119);
            return -1;
        });
        s.Print(Fir, 164, 9, 304, 31);
        s.Print(Lights, 163, 447, 309, 22, 2);
        s.Print(Candy, 164, 281, 284, 10, 3);
        s.Print(Cocoa, 323, 246, 30, 28);
        s.Print(Candy, 42, 163, 104, 10, rise: -91);
        s.Print(Candy, 475, 76, 110, 11, rise: 95);
    }

    // Shared corrugated metal in the three small workshops becomes stained wooden boards.
    private static int Boards(int x, int y, int r, int g, int b)
    {
        if (r == 146 && g == 132 && b == 117) return 0x126646;
        if (r == 102 && g == 87 && b == 78) return 0x124837;
        if (b >= r + 39 && g > 88 && r > 88 && b < 190) return Add(0xc8e1eb, r - 133);
        if (r is >= 37 and <= 73 && (g - r) is >= 3 and <= 12 && (b - g) is >= -2 and <= 5)
        {
            if (r < 49) return 0x664332;
            int shift = (y / 14) % 4;
            int joint = (x + 53 * shift) % 193;
            return Add(0xdaac77, (r - 67) * 3 + shift * 3 - (joint == 1 ? 36 : 0));
        }
        if (r == 88 && g == 107 && b == 102) return 0x197358;
        return -1;
    }

    private static void Storage(Sheet s)
    {
        s.Dye(15, 20, 574, 380, Boards);
        s.Dye(35, 21, 569, 325, static (x, y, r, g, b) =>
        {
            if (x <= 135 && y > 213) return Wrap(x - 86, y - 271, r, g, b, true);
            if (x is > 146 and < 250 && y > 215) return Wrap(x - 196, y - 300, r, g, b, false);
            if (x > 480 && y >= 253) return Wrap(x - 526, y - 297, r, g, b, true);
            if (x < 329 || y >= 200) return -1;
            if (x < 409) return Wrap(x - 374, y - 85, r, g, b, true);
            if (x > 485 && y < 95) return Wrap(x - 525, y - 74, r, g, b, false);
            if (x > 490 || y > 90) return Wrap(x - 533, y - 149, r, g, b, true);
            return Wrap(x - 474, y - 89, r, g, b, false);
        });
        s.Print(Fir, 155, 12, 405, 29, 2);
        s.Print(Candy, 143, 191, 411, 10, 4);
        s.Print(Candy, 295, 101, 10, 202, 2, true);
        s.Print(Lights, 160, 306, 398, 19, 2);
        s.Print(Wreath, 201, 328, 45, 47);
        s.Print(Wreath, 464, 328, 45, 47);
    }

    private static void Weapons(Sheet s)
    {
        s.Dye(100, 95, 562, 570, Boards);
        s.Dye(105, 212, 348, 501, static (x, _, r, g, b) =>
        {
            if (b > r + 40 && r is > 31 and < 153) return Add(0x126049, g - 91);
            if (r > g + 45 && b < 103 && r < 160 && x < 215) return Add(0x9d2439, r - 141);
            return -1;
        });
        s.Print(Fir, 108, 151, 261, 32);
        s.Print(Wreath, 261, 168, 51, 52);
        s.Print(Candy, 140, 378, 160, 11, 2);
        s.Print(Runner, 423, 221, 34, 254, 1, true);
        s.Print(Lights, 111, 498, 318, 20, 2);
        s.Print(Candy, 450, 490, 104, 9, rise: -96);
    }

    private static void Communications(Sheet s)
    {
        s.Dye(43, 192, 352, 650, Boards);
        s.Print(Fir, 47, 183, 297, 32);
        s.Print(Wreath, 61, 216, 39, 40);
        s.Print(Candy, 151, 256, 91, 8);
        s.Print(Runner, 101, 267, 32, 262, 1, true);
        s.Print(Lights, 199, 478, 145, 17);
        s.Print(Candy, 59, 560, 9, 83, 1, true);
        s.Print(Candy, 168, 560, 9, 83, 1, true);
    }

    private static void Bridge(Sheet s)
    {
        s.Dye(0, 0, 167, 438, static (_, _, r, g, b) =>
        {
            if (r > 89 && b > g && g > r) return Add(0xbdd4e0, r - 150);
            if (r > 100 && r > g + 38) return Add(0xc22832, r - 164);
            return -1;
        });
        s.Print(Candy, 39, 136, 8, 280, 5, true);
        s.Print(Candy, 117, 136, 8, 280, 5, true);
        s.Print(Runner, 66, 146, 31, 267, 1, true);
    }

    private static void Dropship(Sheet s)
    {
        s.Dye(285, 62, 948, 972, static (x, y, r, g, b) =>
        {
            if (x is >= 340 and < 896 && y is >= 460 and < 940)
            {
                if (r > 98 && r - b >= 15 && g - b >= 12)
                    return Add((x + y) % 24 < 12 ? 0xb60d2c : 0xfff9e1, r - 128);
                if (r >= 72 && b >= r && g >= r)
                    return Add(0x586673, r - 90);
            }
            if (x >= 340 && x < 900 && y < 296 + Math.Max(0, Math.Abs(x - 617) - 102) / 3 && y > 101)
            {
                if (b > r + 35 && b > g && r < 93) return Add(0xab2336, g - 82);
                if (r > 78 && b - r < 20 && r - b < 18) return Add(0x206a53, r - 128);
            }
            if (r is >= 46 and < 72 && b - r <= 24) return Add(0x643040, g - 70);
            return -1;
        });
        s.Print(Fir, 351, 165, 154, 38, rise: -56);
        s.Print(Fir, 510, 102, 213, 41);
        s.Print(Fir, 729, 109, 155, 38, rise: 56);
        s.Print(Wreath, 584, 130, 67, 68);
        s.Print(Lights, 337, 211, 18, 389, 2, true);
        s.Print(Lights, 881, 211, 18, 389, 2, true);
        s.Print(Runner, 604, 297, 28, 137, 1, true);
        s.Print(Candy, 344, 440, 548, 12, 5);
        s.Print(Lights, 370, 938, 495, 20, 3);
        s.Print(Fir, 485, 53, 269, 37);
    }
}
