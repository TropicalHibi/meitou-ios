using FreeTypeSharp;
using Meitou.Game.Rendering.Ui;
using static FreeTypeSharp.FT;

namespace Meitou.Ios.Compare;

/// <summary>
/// The glyphs FreeType draws of a font, in the ways the game's text uses.
/// </summary>
internal static unsafe class GlyphOutput
{
    /// <summary>
    /// The sizes, in pixels per em.
    /// </summary>
    private static readonly int[] Sizes = [11, 14, 20, 33];

    /// <summary>
    /// The ways of hinting (<c>UiFont</c>): the font's own, the automatic one, light and none.
    /// </summary>
    private static readonly FT_LOAD[] Hinting =
        [FT_LOAD.FT_LOAD_NO_AUTOHINT, FT_LOAD.FT_LOAD_FORCE_AUTOHINT, (FT_LOAD)((int)FT_Render_Mode_.FT_RENDER_MODE_LIGHT << 16), FT_LOAD.FT_LOAD_NO_HINTING];

    /// <summary>
    /// Writes the font's first glyphs at each size and hinting into one file in <paramref name="folder"/>; the number drawn.
    /// </summary>
    public static int Write(string font, string folder)
    {
        Directory.CreateDirectory(folder);
        FT_FaceRec_* face = FreeTypeFace.Open(font).Face;
        using var file = new BinaryWriter(File.Create(Path.Combine(folder, Path.GetFileName(font) + ".glyphs")));
        int drawn = 0;

        foreach (int size in Sizes)
        {
            Require(FT_Set_Char_Size(face, 0, size * 64, 72, 72), font);
            foreach (FT_LOAD hinting in Hinting)
            {
                for (uint glyph = 0; glyph < Math.Min(400, (int)face->num_glyphs); glyph++)
                {
                    if (Draw(face, glyph, hinting, file)) drawn++;
                }
            }
        }

        return drawn;
    }

    /// <summary>
    /// Writes one glyph's place, advance and pixels, or the error FreeType gives for it; true when it was drawn.
    /// </summary>
    private static bool Draw(FT_FaceRec_* face, uint glyph, FT_LOAD hinting, BinaryWriter file)
    {
        FT_Error error = FT_Load_Glyph(face, glyph, hinting);
        if (error == FT_Error.FT_Err_Ok) error = FT_Render_Glyph(face->glyph, FT_Render_Mode_.FT_RENDER_MODE_NORMAL);
        file.Write((int)error);
        if (error != FT_Error.FT_Err_Ok) return false;

        FT_Bitmap_ bitmap = face->glyph->bitmap;
        file.Write(face->glyph->bitmap_left);
        file.Write(face->glyph->bitmap_top);
        file.Write((long)face->glyph->advance.x);
        file.Write((int)bitmap.width);
        file.Write((int)bitmap.rows);
        for (int y = 0; y < bitmap.rows; y++) file.Write(new ReadOnlySpan<byte>(bitmap.buffer + y * bitmap.pitch, (int)bitmap.width));

        return true;
    }

    /// <summary>
    /// Throws unless FreeType reports success.
    /// </summary>
    private static void Require(FT_Error error, string font)
    {
        if (error != FT_Error.FT_Err_Ok) throw new InvalidDataException("FreeType cannot use " + font + ": " + error + ".");
    }
}
