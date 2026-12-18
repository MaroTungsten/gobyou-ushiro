using UnityEngine;

public sealed partial class EchoStage
{
    private const int ToriiWidth = 64;
    private const int ToriiHeight = 56;
    private const int GateWidth = 52;
    private const int GateHeight = 72;
    private const int RoofWidth = 72;
    private const int RoofHeight = 24;
    private const int StoneTileSize = 48;

    private static readonly Color32 TimberShadow = new Color32(57, 34, 43, 255);
    private static readonly Color32 TimberRed = new Color32(132, 62, 55, 255);
    private static readonly Color32 TimberMid = new Color32(176, 81, 63, 255);
    private static readonly Color32 TimberLight = new Color32(216, 115, 79, 255);
    private static readonly Color32 TileDark = new Color32(37, 32, 46, 255);
    private static readonly Color32 TileMid = new Color32(62, 49, 61, 255);
    private static readonly Color32 TileLight = new Color32(94, 68, 75, 255);
    private static readonly Color32 Brass = new Color32(235, 188, 112, 255);

    private Texture2D toriiArt;
    private Texture2D openGateArt;
    private Texture2D closedGateArt;
    private Texture2D shrineRoofArt;
    private Texture2D stoneTile;

    private void CreateShrineTiles()
    {
        toriiArt = BuildTexture(ToriiWidth, ToriiHeight, ToriiPixels());
        openGateArt = BuildTexture(GateWidth, GateHeight, GatePixels(true));
        closedGateArt = BuildTexture(GateWidth, GateHeight, GatePixels(false));

        var roof = new Color32[RoofWidth * RoofHeight];
        PaintRoof(roof, RoofWidth, RoofHeight);
        shrineRoofArt = BuildTexture(RoofWidth, RoofHeight, roof);

        stoneTile = BuildTexture(StoneTileSize, StoneTileSize, StonePixels(), TextureWrapMode.Repeat);
    }

    private static Texture2D BuildTexture(int width, int height, Color32[] pixels, TextureWrapMode wrap = TextureWrapMode.Clamp)
    {
        Texture2D texture = CreatePixelTexture(width, height);
        texture.wrapMode = wrap;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void DestroyShrineTiles()
    {
        if (toriiArt != null) Destroy(toriiArt);
        if (openGateArt != null) Destroy(openGateArt);
        if (closedGateArt != null) Destroy(closedGateArt);
        if (shrineRoofArt != null) Destroy(shrineRoofArt);
        if (stoneTile != null) Destroy(stoneTile);
    }

    private static Color32[] ToriiPixels()
    {
        var pixels = new Color32[ToriiWidth * ToriiHeight];
        for (int y = 9; y < 51; y++)
        {
            int left = 14 - (y - 9) / 14;
            int right = ToriiWidth - left - 7;
            Paint(pixels, ToriiWidth, left, y, 7, 1, TimberShadow);
            Paint(pixels, ToriiWidth, left + 1, y, 5, 1, TimberMid);
            Paint(pixels, ToriiWidth, left + 1, y, 1, 1, TimberLight);
            Paint(pixels, ToriiWidth, right, y, 7, 1, TimberShadow);
            Paint(pixels, ToriiWidth, right + 1, y, 5, 1, TimberRed);
            Paint(pixels, ToriiWidth, right + 1, y, 1, 1, TimberMid);
        }

        Paint(pixels, ToriiWidth, 10, 49, 11, 7, TileDark);
        Paint(pixels, ToriiWidth, 43, 49, 11, 7, TileDark);
        Paint(pixels, ToriiWidth, 11, 49, 9, 2, TileLight);
        Paint(pixels, ToriiWidth, 44, 49, 9, 2, TileLight);
        Paint(pixels, ToriiWidth, 4, 16, 56, 6, TimberShadow);
        Paint(pixels, ToriiWidth, 5, 16, 54, 3, TimberMid);
        Paint(pixels, ToriiWidth, 7, 16, 50, 1, TimberLight);
        Paint(pixels, ToriiWidth, 28, 8, 8, 15, TimberShadow);
        Paint(pixels, ToriiWidth, 29, 10, 6, 7, TileMid);
        Paint(pixels, ToriiWidth, 31, 11, 2, 1, Brass);
        Paint(pixels, ToriiWidth, 31, 13, 2, 2, Brass);

        Paint(pixels, ToriiWidth, 0, 2, 64, 4, TileDark);
        Paint(pixels, ToriiWidth, 0, 0, 7, 3, TileDark);
        Paint(pixels, ToriiWidth, 57, 0, 7, 3, TileDark);
        Paint(pixels, ToriiWidth, 3, 2, 58, 2, TileMid);
        Paint(pixels, ToriiWidth, 2, 6, 60, 4, TimberShadow);
        Paint(pixels, ToriiWidth, 5, 6, 54, 2, TimberLight);
        Paint(pixels, ToriiWidth, 8, 8, 48, 1, TimberMid);
        Paint(pixels, ToriiWidth, 15, 25, 1, 3, TimberRed);
        Paint(pixels, ToriiWidth, 16, 37, 1, 4, TimberRed);
        Paint(pixels, ToriiWidth, 47, 29, 1, 4, TimberShadow);
        Paint(pixels, ToriiWidth, 48, 44, 1, 3, TimberShadow);
        return pixels;
    }

    private static Color32[] GatePixels(bool open)
    {
        var pixels = new Color32[GateWidth * GateHeight];
        PaintRoof(pixels, GateWidth, 17);
        Paint(pixels, GateWidth, 14, 15, 24, 4, TimberShadow);
        Paint(pixels, GateWidth, 16, 15, 20, 1, TimberLight);
        PaintGatePost(pixels, 13);
        PaintGatePost(pixels, 34);

        if (open)
        {
            Paint(pixels, GateWidth, 17, 21, 2, 48, TimberShadow);
            Paint(pixels, GateWidth, 33, 21, 2, 48, TimberShadow);
        }
        else
        {
            Paint(pixels, GateWidth, 19, 19, 14, 52, TimberShadow);
            for (int x = 19; x < 33; x += 3)
            {
                int width = Mathf.Min(3, 33 - x);
                Paint(pixels, GateWidth, x, 20, width - 1, 50, TimberRed);
                Paint(pixels, GateWidth, x, 23 + x % 6, 1, 20, TimberMid);
                Paint(pixels, GateWidth, x, 50 + x % 4, 1, 8, TimberMid);
            }
            Paint(pixels, GateWidth, 25, 19, 2, 52, TimberShadow);
            for (int y = 27; y <= 59; y += 16)
            {
                Paint(pixels, GateWidth, 19, y, 5, 2, TileDark);
                Paint(pixels, GateWidth, 28, y, 5, 2, TileDark);
                Paint(pixels, GateWidth, 20, y, 1, 1, TileLight);
                Paint(pixels, GateWidth, 31, y, 1, 1, TileLight);
            }
            Paint(pixels, GateWidth, 23, 44, 2, 3, Brass);
            Paint(pixels, GateWidth, 27, 44, 2, 3, Brass);
        }
        return pixels;
    }

    private static void PaintGatePost(Color32[] pixels, int x)
    {
        Paint(pixels, GateWidth, x, 17, 5, 54, TimberShadow);
        Paint(pixels, GateWidth, x + 1, 18, 3, 49, TimberRed);
        Paint(pixels, GateWidth, x + 1, 19, 1, 44, TimberMid);
        Paint(pixels, GateWidth, x - 1, 67, 7, 5, TileDark);
        Paint(pixels, GateWidth, x, 67, 5, 2, TileLight);
    }

    private static void PaintRoof(Color32[] pixels, int width, int height)
    {
        for (int y = 0; y < height - 3; y++)
        {
            float slope = (y + 1f) / (height - 3);
            int inset = Mathf.RoundToInt((1f - Mathf.Pow(slope, 1.35f)) * width * .42f);
            Paint(pixels, width, inset, y, width - 2 * inset, 1, TileDark);
            Paint(pixels, width, inset + 1, y, width - 2 * inset - 2, 1, y % 4 == 0 ? TileLight : TileMid);
            for (int x = inset + 2; x < width - inset - 2; x++)
            {
                if ((x + y / 2) % 7 == 0) Paint(pixels, width, x, y, 1, 1, TileDark);
            }
        }
        Paint(pixels, width, 0, height - 4, width, 3, TileDark);
        Paint(pixels, width, 1, height - 4, width - 2, 1, TileLight);
        Paint(pixels, width, 3, height - 1, width - 6, 1, TimberMid);
    }

    private static Color32[] StonePixels()
    {
        const int size = StoneTileSize;
        var pixels = new Color32[size * size];
        var colors = new[]
        {
            new Color32(50, 41, 49, 255), new Color32(58, 48, 54, 255),
            new Color32(64, 53, 57, 255), new Color32(72, 59, 62, 255),
            new Color32(80, 65, 65, 255)
        };
        for (int y = 0; y < size; y++)
        {
            int row = y / 6;
            int shift = row * 5 % 12;
            for (int x = 0; x < size; x++)
            {
                int column = ((x + shift) % size) / 12;
                int shade = 1 + (row * 7 + column * 3 + row * column) % 3;
                int seam = (x + shift) % 12;
                if (seam == 0 || y % 6 == 5) shade = 0;
                else if ((y % 6 == 0 && seam < 9) || (x * 31 + y * 13) % 19 == 0)
                    shade++;
                pixels[(size - 1 - y) * size + x] = colors[shade];
            }
        }
        return pixels;
    }

    private static void Paint(Color32[] pixels, int stride, int x, int y, int width, int height, Color32 color)
    {
        int rows = pixels.Length / stride;
        for (int row = y; row < y + height; row++)
        {
            int offset = (rows - 1 - row) * stride;
            for (int column = x; column < x + width; column++)
                pixels[offset + column] = color;
        }
    }

    private void DrawGround(Rect ground)
    {
        Rect surface = WorldRect(ground);
        if (!OnScreen(surface)) return;

        // Clip the artwork to each solid block, keeping the open gap between the ledges.
        Rect visible = Rect.MinMaxRect(Mathf.Max(0, surface.xMin), Mathf.Max(0, surface.yMin),
            Mathf.Min(LayoutWidth, surface.xMax), Mathf.Min(PlayHeight, surface.yMax));
        if (visible.width > 0 && visible.height > 0)
        {
            visible = PixelRect(visible);
            const float repeat = StoneTileSize * ArtPixel;
            float textureX = (visible.xMin + view.x * WorldScale) / repeat;
            float textureY = (PlayHeight * .5f - visible.yMax + view.y * WorldScale) / repeat;
            var slice = new Rect(textureX, textureY, visible.width / repeat, visible.height / repeat);
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(visible, stoneTile, slice);
        }

        const float surfaceDepth = .62f;
        DrawStone(Rect.MinMaxRect(ground.xMin, ground.yMax - surfaceDepth, ground.xMax, ground.yMax));
    }
}
