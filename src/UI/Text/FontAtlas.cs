// Unminal Engine - Copyright (C) 2026 Dov1ntc
// Licensed under GNU AGPLv3 with No-Misattribution Addendum
// See LICENSE file for details.
namespace Unminal.UI.TextRender.FontAtlas;

using System.Collections.Concurrent;
using Unminal.UI.TextRender.Glyph;
using System.Drawing;
using System.Drawing.Text;
using System.Runtime.InteropServices;

[SupportedOSPlatform("windows")]
public class Atlas : IDisposable {   
    public int TextureID {get; private set;}
    public int Width {get; private set;}
    public int Height {get; private set;}
    private static int CountAtlases = 1;    
    private ConcurrentDictionary<char, GlyphData> _glyphs = new ConcurrentDictionary<char, GlyphData>();

    private const string Charset = Engine.LanguageChars.EN + Engine.LanguageChars.RU + """0123456789 .,!?-_+*/|\=()[]{}<>:;"'@#$%^""";

    public Atlas(Stream fontPath, int fontSize, int atlasSize = 4096) {
        Width = atlasSize;
        Height = atlasSize;
        GenerateAtlas(fontPath, fontSize);
    }

    private void GenerateAtlas(Stream fontFile, int fontSize) {
        using var memoryStream = new MemoryStream();
        fontFile.CopyTo(memoryStream);

        byte[] fontBytes = memoryStream.ToArray();

        var handle = GCHandle.Alloc(fontBytes, GCHandleType.Pinned);

        try {
            using (var pfc = new PrivateFontCollection()) {
                pfc.AddMemoryFont(handle.AddrOfPinnedObject(), fontBytes.Length);

                var family = pfc.Families[0];

                using var drawFont = new Font(family, fontSize);

                using var bitmap = new Bitmap(
                    Width,
                    Height,
                    System.Drawing.Imaging.PixelFormat.Format32bppArgb
                );

                using var graphics = System.Drawing.Graphics.FromImage(bitmap);

                graphics.Clear(Color.Transparent);

                var format = StringFormat.GenericTypographic;
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;

                float currentX = 2;
                float currentY = 2;
                float maxHeightInRow = 0;
                float padding = 4.0f;

                foreach (char c in Charset) {
                    string s = c.ToString();

                    SizeF size = graphics.MeasureString(
                        s,
                        drawFont,
                        PointF.Empty,
                        format
                    );

                    float wPixels = MathF.Ceiling(size.Width);
                    float hPixels = MathF.Ceiling(size.Height);

                    if (currentX + wPixels > Width) {
                        currentX = 2;
                        currentY += MathF.Ceiling(maxHeightInRow) + padding;
                        maxHeightInRow = 0;
                    }

                    if (currentY + hPixels > Height) {
                        Log.Create(
                            Log.LogType.WARNING,
                            LM.Get("FontAtlas.Overflow", [c])
                        );
                        break;
                    }

                    graphics.DrawString(
                        s,
                        drawFont,
                        Brushes.White,
                        currentX,
                        currentY,
                        format
                    );

                    float u = currentX / Width;
                    float v = currentY / Height;
                    float w = wPixels / Width;
                    float h = hPixels / Height;

                    float advance = wPixels;

                    _glyphs.TryAdd(
                        c,
                        new GlyphData(c, u, v, w, h, 0, 0, advance)
                    );

                    currentX += wPixels + padding;

                    if (hPixels > maxHeightInRow)
                        maxHeightInRow = hPixels;
                }

                if (Engine.DebugMode) {
                    string outputPath = $"debug/generated_atlas_{CountAtlases}.png";
                    CountAtlases++;

                    string? dirName = Path.GetDirectoryName(outputPath);

                    if (!string.IsNullOrEmpty(dirName))
                        Directory.CreateDirectory(dirName);

                    bitmap.Save(outputPath, ImageFormat.Png);

                    Log.Create(
                        Log.LogType.DEBUG,
                        LM.Get("FontAtlas.DebugAtlasSaved", outputPath)
                    );
                }

                LoadTextureToOpenGL(bitmap);
            }
        }
        finally {
            handle.Free();
        }
    }

    private void LoadTextureToOpenGL(Bitmap bitmap)
    {
        TextureID = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, TextureID);

        var data = bitmap.LockBits(
            new Rectangle(0, 0, bitmap.Width, bitmap.Height),
            ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);

        GL.TexImage2D(
            TextureTarget.Texture2D,
            0,
            PixelInternalFormat.Rgba,
            bitmap.Width,
            bitmap.Height,
            0,
            PixelFormat.Bgra,
            PixelType.UnsignedByte,
            data.Scan0);

        bitmap.UnlockBits(data);

        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

        GL.BindTexture(TextureTarget.Texture2D, 0);
    }

    public bool TryGetGlyph(char c, out GlyphData glyph)
    {
        return _glyphs.TryGetValue(c, out glyph);
    }

    public void Dispose()
    {
        if (TextureID != 0)
        {
            GL.DeleteTexture(TextureID);
            TextureID = 0;
        }
    }
}

