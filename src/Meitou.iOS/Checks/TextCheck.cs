using System.Buffers.Binary;
using System.Text;
using FreeTypeSharp;
using Meitou.Game.Rendering.Ui;
using static FreeTypeSharp.FT;

namespace Meitou.Ios.Checks;

/// <summary>
/// Checks that the app's FreeType opens a font the way the game does and draws a glyph. The font is made here, one square: no font file is needed.
/// </summary>
internal static unsafe class TextCheck
{
    /// <summary>
    /// The units of the font's em square, and the square glyph's near and far edge in them.
    /// </summary>
    private const short UnitsPerEm = 1000, Near = 100, Far = 900;

    /// <summary>
    /// The size it is drawn at, in pixels per em, and the square's side at that size.
    /// </summary>
    private const int Pixels = 10, Side = 8;

    /// <summary>
    /// Opens the font and draws its letter A, which has to be a full square in the right place.
    /// </summary>
    public static void Glyph(CheckLog log)
    {
        string path = Path.Combine(Path.GetTempPath(), "meitou-check.ttf");
        File.WriteAllBytes(path, SquareFont());

        FreeTypeFace face = null!;
        log.Write("  open " + Timing.Once(() => face = FreeTypeFace.Open(path)));
        log.Write("  native library " + Version(face));

        FT_FaceRec_* native = face.Face;
        Require(FT_Set_Char_Size(native, 0, Pixels * 64, 72, 72), "set the size");
        Require(FT_Load_Glyph(native, FT_Get_Char_Index(native, 'A'), FT_LOAD.FT_LOAD_NO_HINTING), "load the glyph");
        Require(FT_Render_Glyph(native->glyph, FT_Render_Mode_.FT_RENDER_MODE_NORMAL), "draw the glyph");

        RequireSquare(native->glyph);
        log.Write("  drew a square of " + Side + " x " + Side + " pixels");
    }

    /// <summary>
    /// The version of the FreeType that <paramref name="face"/> was opened with.
    /// </summary>
    private static string Version(FreeTypeFace face)
    {
        int major, minor, patch;
        FT_Library_Version(face.Face->glyph->library, &major, &minor, &patch);
        return major + "." + minor + "." + patch;
    }

    /// <summary>
    /// Fails unless the drawn glyph is the square: its size, its place and every pixel full.
    /// </summary>
    private static void RequireSquare(FT_GlyphSlotRec_* glyph)
    {
        FT_Bitmap_ bitmap = glyph->bitmap;
        EngineChecks.Require(bitmap.width == Side && bitmap.rows == Side, "The square is " + bitmap.width + " x " + bitmap.rows + " pixels.");
        EngineChecks.Require(glyph->bitmap_left == 1 && glyph->bitmap_top == 9, "The square is at " + glyph->bitmap_left + ", " + glyph->bitmap_top + ".");

        for (int y = 0; y < Side; y++)
        {
            for (int x = 0; x < Side; x++)
            {
                byte pixel = bitmap.buffer[y * bitmap.pitch + x];
                EngineChecks.Require(pixel == 255, "Pixel " + x + ", " + y + " is " + pixel + ".");
            }
        }
    }

    /// <summary>
    /// Fails the check unless FreeType reports success.
    /// </summary>
    private static void Require(FT_Error error, string step) =>
        EngineChecks.Require(error == FT_Error.FT_Err_Ok, "FreeType could not " + step + ": " + error + ".");

    #region The font

    /// <summary>
    /// A TrueType font of two glyphs: the empty one for unknown characters, and the square for the letter A.
    /// </summary>
    private static byte[] SquareFont()
    {
        byte[] square = Words(1, Near, Near, Far, Far, 3, 0, 0x0101, 0x0101, Near, 0, Far - Near, 0, Near, Far - Near, 0, Near - Far);
        (string Tag, byte[] Data)[] tables =
        [
            ("cmap", Words(0, 1, 3, 1, 0, 12, 4, 32, 0, 4, 4, 1, 0, 'A', -1, 0, 'A', -1, 1 - 'A', 1, 0, 0)),
            ("glyf", square),
            ("head", Words(1, 0, 1, 0, 0, 0, 0x5F0F, 0x3CF5, 0, UnitsPerEm, 0, 0, 0, 0, 0, 0, 0, 0, Near, Near, Far, Far, 0, 8, 2, 0, 0)),
            ("hhea", Words(1, 0, UnitsPerEm, 0, 0, UnitsPerEm, Near, Near, Far, 1, 0, 0, 0, 0, 0, 0, 0, 2)),
            ("hmtx", Words(UnitsPerEm, 0, UnitsPerEm, Near)),
            ("loca", Words(0, 0, square.Length / 2)),
            ("maxp", Words(1, 0, 2, 4, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0)),
        ];

        return Assemble(tables);
    }

    /// <summary>
    /// The font file: the table directory, then the tables, each at a multiple of four bytes. The checksums stay 0: FreeType does not read them.
    /// </summary>
    private static byte[] Assemble((string Tag, byte[] Data)[] tables)
    {
        using MemoryStream directory = new(), data = new();
        directory.Write(Words(1, 0, tables.Length, 64, 2, tables.Length * 16 - 64));
        int start = 12 + tables.Length * 16;
        foreach ((string tag, byte[] bytes) in tables)
        {
            int offset = start + (int)data.Length;
            directory.Write(Encoding.ASCII.GetBytes(tag));
            directory.Write(Words(0, 0, offset >> 16, offset & 0xFFFF, 0, bytes.Length));

            data.Write(bytes);
            data.Write(new byte[-bytes.Length & 3]);
        }

        data.WriteTo(directory);
        return directory.ToArray();
    }

    /// <summary>
    /// The low 16 bits of each value, big-endian, as font files store them.
    /// </summary>
    private static byte[] Words(params int[] values)
    {
        byte[] bytes = new byte[values.Length * 2];
        for (int i = 0; i < values.Length; i++) BinaryPrimitives.WriteInt16BigEndian(bytes.AsSpan(i * 2), unchecked((short)values[i]));

        return bytes;
    }

    #endregion
}
