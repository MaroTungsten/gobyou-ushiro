using System;
using UnityEngine;

public sealed partial class EchoStage
{
    private static readonly Color Wood = new Color32(79, 43, 45, 255);
    private static readonly Color Beam = new Color32(205, 114, 83, 255);
    private static readonly Color Roof = new Color32(43, 34, 51, 255);
    private static readonly Color Stone = new Color32(70, 65, 69, 255);
    private static readonly Color StoneEdge = new Color32(134, 111, 103, 255);
    private static readonly Color Moss = new Color32(85, 94, 77, 255);
    private static readonly Color Rope = new Color32(229, 188, 119, 255);

    private const int ArtPixel = 3;
    private const int PersonSize = 24;

    private static readonly string[] PersonPixels =
    {
        ".........111111.........",
        ".......1122222211.......",
        "......112222222211......",
        ".....11222222222211.....",
        ".....12222211111121.....",
        ".....12221133443121.....",
        ".....12213444444311.....",
        ".....12134444144311.....",
        "......1134444414431.....",
        ".......13444444331......",
        ".......13344443311......",
        "......1778888888771.....",
        "....11777888778881111...",
        "..11115555755517887881..",
        "....11666556555177881...",
        "....1156655555517781....",
        ".....155665655551711....",
        ".....15565665555111.....",
        ".....155555565551.......",
        ".....115555555511.......",
        "......11999199911.......",
        "......11999199911.......",
        ".....1199911999111......",
        "....111911..1119111....."
    };

    private Texture2D sky;
    private Texture2D disk;
    private Texture2D glow;
    private Texture2D triangle;
    private readonly Texture2D[] personSprites = new Texture2D[4];
    private readonly Texture2D[] echoSprites = new Texture2D[4];
    private float echoOpacity;

    private void CreateSceneryTextures()
    {
        sky = CreateDuskSky();
        disk = CreateMask(32, (x, y) => Radius(x, y) < .49f ? 1f : 0f);
        glow = CreateMask(24, (x, y) => Mathf.Floor(Mathf.Clamp01(1f - Radius(x, y) * 2f) * 5f) / 5f);
        triangle = CreateMask(32, (x, y) => Mathf.Abs(x - .5f) < .5f * (1f - y) ? 1f : 0f);
        CreatePersonSprites();
        CreateShrineTiles();
    }

    private static Texture2D CreateDuskSky()
    {
        const int width = (int)LayoutWidth / ArtPixel;
        const int height = (int)PlayHeight / ArtPixel;
        var palette = new Color32[]
        {
            new Color32(245, 171, 131, 255), new Color32(232, 145, 119, 255),
            new Color32(214, 130, 119, 255), new Color32(191, 114, 121, 255),
            new Color32(168, 100, 122, 255), new Color32(142, 86, 119, 255),
            new Color32(117, 76, 113, 255), new Color32(93, 67, 103, 255),
            new Color32(73, 61, 96, 255), new Color32(58, 53, 86, 255)
        };
        int[] dither = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            float shade = y * (palette.Length - 1f) / (height - 1f);
            int lower = Mathf.FloorToInt(shade);
            int upper = Mathf.Min(lower + 1, palette.Length - 1);
            for (int x = 0; x < width; x++)
            {
                float threshold = (dither[(y % 4) * 4 + x % 4] + .5f) / 16f;
                pixels[y * width + x] = palette[shade - lower > threshold ? upper : lower];
            }
        }

        var texture = CreatePixelTexture(width, height);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static float Radius(float x, float y)
    {
        return new Vector2(x - .5f, y - .5f).magnitude;
    }

    private static Texture2D CreatePixelTexture(int width, int height)
    {
        return new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
    }

    private static Texture2D CreateMask(int size, Func<float, float, float> opacity)
    {
        var texture = CreatePixelTexture(size, size);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                byte alpha = (byte)(255f * opacity((x + .5f) / size, (y + .5f) / size));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void CreatePersonSprites()
    {
        Color32[] playerPalette =
        {
            new Color32(0, 0, 0, 0), new Color32(39, 27, 42, 255), new Color32(79, 50, 60, 255),
            new Color32(197, 129, 115, 255), new Color32(255, 219, 176, 255), new Color32(126, 73, 93, 255),
            new Color32(187, 112, 126, 255), new Color32(188, 104, 73, 255), new Color32(255, 183, 102, 255),
            new Color32(91, 67, 94, 255)
        };
        Color32[] echoPalette =
        {
            new Color32(0, 0, 0, 0), new Color32(52, 112, 121, 255), new Color32(84, 151, 156, 255),
            new Color32(149, 202, 195, 255), new Color32(219, 255, 237, 255), new Color32(111, 170, 169, 255),
            new Color32(162, 217, 205, 255), new Color32(110, 184, 177, 255), new Color32(180, 253, 225, 255),
            new Color32(88, 152, 161, 255)
        };

        for (int turn = 0; turn < personSprites.Length; turn++)
        {
            personSprites[turn] = CreatePersonSprite(playerPalette, turn);
            echoSprites[turn] = CreatePersonSprite(echoPalette, turn);
        }
    }

    private static Texture2D CreatePersonSprite(Color32[] palette, int turn)
    {
        var texture = CreatePixelTexture(PersonSize, PersonSize);
        texture.SetPixels32(PersonBitmap(palette, turn));
        texture.Apply(false, true);
        return texture;
    }

    private static Color32[] PersonBitmap(Color32[] palette, int turn)
    {
        var pixels = new Color32[PersonSize * PersonSize];
        for (int row = 0; row < PersonSize; row++)
        {
            for (int col = 0; col < PersonSize; col++)
            {
                char index = PersonPixels[row][col];
                if (index == '.') continue;
                int x = col;
                int y = PersonSize - 1 - row;
                for (int i = 0; i < turn; i++)
                {
                    int oldX = x;
                    x = y;
                    y = PersonSize - 1 - oldX;
                }
                pixels[y * PersonSize + x] = palette[index - '0'];
            }
        }
        return pixels;
    }

    private void DestroySceneryTextures()
    {
        if (sky != null) Destroy(sky);
        if (disk != null) Destroy(disk);
        if (glow != null) Destroy(glow);
        if (triangle != null) Destroy(triangle);
        DestroyShrineTiles();
        foreach (Texture2D sprite in personSprites)
            if (sprite != null) Destroy(sprite);
        foreach (Texture2D sprite in echoSprites)
            if (sprite != null) Destroy(sprite);
    }

    private void DrawWorld()
    {
        DrawHills();
        if (Layout.HasShuttle) DrawStream();
        if (stage.Chapter == 0) DrawShrine(2.3f, 0f, 6.35f);
        DrawTorii(stage.Chapter == 0 ? 8.65f : 3.8f, 0f, 1f);
        DrawTorii(LastChapter ? EchoStageLayout.LastToriiX : Layout.Exit.center.x, Layout.Exit.yMin, LastChapter ? 1.2f : .78f);
        if (LastChapter) DrawHome();

        foreach (Rect ground in Layout.Ground) DrawGround(ground);
        foreach (Rect block in Layout.Platforms) DrawStone(block);
        DrawMilestones();

        if (opening)
        {
            DrawGatehouse(Layout.WoodGate, false, false);
            DrawPerson(renderPlayer, stage.Gravity, false);
            return;
        }

        if (Layout.HasWoodGate)
        {
            DrawGatehouse(Layout.WoodGate, stage.WoodGateOpen);
            DrawPlate(Layout.WoodPlate, Orange, stage.PlayerOnWoodPlate || stage.EchoOnWoodPlate, "踏み石", -50f);
        }
        DrawGatehouse(Layout.ExitGate, stage.ExitGateOpen);
        if (Layout.ClimbLane.width > 0) DrawClimb();
        if (Layout.HasGravityField) DrawGravityField();
        DrawPlate(Layout.EchoSwitch, Cyan, stage.EchoOnSwitch || stage.PlayerOnEchoSwitch,
            "青い灯籠", Layout.EchoSwitchOnCeiling ? 13f : -54f);
        if (Layout.HasShuttle)
            DrawShuttle();
        else
            DrawPlate(Layout.PlayerSwitch, Orange, stage.PlayerOnSwitch, "橙の灯籠", -54f);
        DrawCheckpoints();

        if (stage.EchoVisible)
        {
            if (stage.WoodGatePassed && !stage.Cleared) DrawTrail();
            DrawPerson(renderEcho, stage.Echo.Gravity, true);
        }
        DrawPerson(renderPlayer, stage.Gravity, false);
        if (stage.Riding)
        {
            Vector2 contact = WorldPoint((renderPlayer + renderEcho) * .5f);
            PaintPixelRect(new Rect(contact.x - 10, contact.y - 1, 20, 3), Cyan);
        }
    }

    private void DrawMilestones()
    {
        switch (stage.Chapter)
        {
            case 0:
                DrawLantern(4.5f, 0f);
                DrawLantern(9.8f, 0f);
                DrawLantern(14.4f, 0f);
                DrawRouteMarker(16.5f, 0f, "帰り道  →");
                DrawLantern(23.15f, Layout.ClimbLane.yMin);
                DrawLantern(32.75f, Layout.ClimbLane.yMax);
                DrawLantern(38.95f, Layout.GravityField.yMin);
                break;
            case 1:
                DrawLantern(5.3f, 0f);
                DrawLantern(15.1f, .45f);
                DrawLantern(21.15f, .9f);
                DrawLantern(27.25f, 0f);
                DrawRouteMarker(33.85f, 0f, "うち  →");
                break;
            case 2:
                DrawLantern(5.7f, 0f);
                DrawLantern(11.5f, 1f);
                DrawLantern(16.9f, 1f);
                DrawLantern(33.4f, .8f);
                DrawRouteMarker(34.65f, .8f, "うち  →");
                break;
            case 3:
                DrawLantern(5.2f, 0f);
                DrawLantern(10.65f, .7f);
                DrawLantern(12.55f, Layout.ClimbLane.yMin);
                DrawLantern(23.35f, Layout.ClimbLane.yMax);
                DrawRouteMarker(28.25f, Layout.PlayerSwitch.yMin, "この先  →");
                break;
            case 4:
                DrawLantern(4.5f, 0f);
                DrawLantern(9.8f, .65f);
                DrawLantern(14.8f, Layout.GravityField.yMin);
                DrawLantern(28.3f, Layout.GravityField.yMin);
                DrawRouteMarker(EchoStageLayout.LastToriiX + 1.9f, Layout.Exit.yMin, "うち  →");
                break;
        }
        DrawLantern(Layout.ExitGate.xMin - .75f, Layout.ExitGate.yMin);
    }

    private void DrawHome()
    {
        float floor = Layout.Exit.yMin;
        float x = Layout.Exit.center.x;
        Rect house = WorldRect(Rect.MinMaxRect(x - 2.65f, floor, x + 3.3f, floor + 3.47f));
        if (!OnScreen(house, 65)) return;

        var plaster = new Color32(140, 105, 99, 255);
        var siding = new Color32(106, 69, 67, 255);
        PaintPixelRect(house, siding);
        PaintPixelRect(new Rect(house.x + 12, house.y + 12, house.width - 24, house.height - 44), plaster);
        PaintPixelRect(new Rect(house.x + 9, house.yMax - 47, house.width - 18, 43), Wood);
        for (int y = 9; y <= 37; y += 9)
            PaintPixelRect(new Rect(house.x + 7, house.yMax - y, house.width - 14, 3), siding);
        PaintPixelRect(new Rect(house.x, house.yMax - 9, house.width, 9), Stone);

        DrawRoof(house.center.x, house.y - 40, house.width + 26, 77);
        DrawHomeWindow(new Rect(house.x + 28, house.y + 74, 66, 53));
        DrawHomeWindow(new Rect(house.xMax - 98, house.y + 74, 66, 53));

        Vector2 entrance = WorldPoint(new Vector2(x, floor));
        var door = new Rect(entrance.x - 32, entrance.y - 118, 64, 118);
        Stamp(new Rect(entrance.x - 98, entrance.y - 167, 196, 196), glow, new Color32(255, 176, 95, 143));
        PaintPixelRect(door, Roof);
        Rect inside = new Rect(door.x + 7, door.y + 8, door.width - 14, door.height - 8);
        PaintPixelRect(inside, stage.Cleared ? Orange : Wood);
        PaintPixelRect(new Rect(inside.x + 5, inside.y + 7, inside.width - 10, 30), new Color32(245, 179, 97, 255));
        PaintPixelRect(new Rect(inside.center.x - 2, inside.y + 6, 4, inside.height - 3), Beam);
        PaintPixelRect(new Rect(inside.x + 2, inside.y + 42, inside.width - 4, 4), Beam);
        PaintPixelRect(new Rect(inside.center.x + 6, inside.y + 68, 5, 8), Rope);
        PaintPixelRect(new Rect(door.x - 13, door.yMax - 6, door.width + 26, 6), StoneEdge);

        PaintPixelRect(new Rect(door.x - 13, door.y - 11, door.width + 38, 8), Roof);
        DrawRedChime(new Vector2(door.xMax + 13, door.y - 7), 1f);
    }

    private void DrawHomeWindow(Rect bounds)
    {
        Stamp(new Rect(bounds.center.x - 87, bounds.center.y - 87, 174, 174), glow, new Color32(255, 177, 100, 121));
        PaintPixelRect(bounds, Roof);
        Rect panes = new Rect(bounds.x + 5, bounds.y + 5, bounds.width - 10, bounds.height - 10);
        PaintPixelRect(panes, new Color32(235, 166, 96, 255));
        PaintPixelRect(new Rect(panes.x + 3, panes.y + 3, panes.width - 6, 15), new Color32(255, 203, 123, 255));
        PaintPixelRect(new Rect(panes.center.x - 2, panes.y, 4, panes.height), Wood);
        PaintPixelRect(new Rect(panes.x, panes.center.y - 2, panes.width, 4), Wood);
        PaintPixelRect(new Rect(bounds.x - 5, bounds.yMax - 1, bounds.width + 10, 6), StoneEdge);
    }

    private void DrawRedChime(Vector2 nail, float scale)
    {
        var red = new Color32(192, 75, 58, 255);
        var rim = new Color32(248, 155, 101, 255);
        PaintPixelRect(new Rect(nail.x - scale, nail.y, 2 * scale, 12 * scale), Rope);
        PaintPixelRect(new Rect(nail.x - 6 * scale, nail.y + 11 * scale, 12 * scale, 9 * scale), red);
        PaintPixelRect(new Rect(nail.x - 4 * scale, nail.y + 12 * scale, 4 * scale, 3 * scale), rim);
        PaintPixelRect(new Rect(nail.x - 8 * scale, nail.y + 19 * scale, 16 * scale, 3 * scale), rim);
        Bar(nail + new Vector2(0, 21 * scale), nail + new Vector2(2 * scale, 33 * scale), 2 * scale, Rope);
        PaintPixelRect(new Rect(nail.x - scale, nail.y + 31 * scale, 7 * scale, 15 * scale), red);
        PaintPixelRect(new Rect(nail.x - scale, nail.y + 36 * scale, 2 * scale, 7 * scale), rim);
    }

    private void DrawOldPhoto(Rect frame)
    {
        PaintPixelRect(frame, Wood);
        OutlinePixels(frame, Beam);
        var print = new Rect(frame.x + 9, frame.y + 9, frame.width - 18, frame.height - 18);
        PaintPixelRect(print, new Color32(206, 167, 123, 255));
        var oldWood = new Color32(127, 91, 77, 255);
        var oldShadow = new Color32(92, 66, 67, 255);
        Stamp(new Rect(print.x + 2, print.y + 1, print.width - 4, 31), shrineRoofArt, new Color32(196, 159, 126, 255));
        PaintPixelRect(new Rect(print.x + 18, print.y + 31, print.width - 36, print.height - 38), oldWood);
        PaintPixelRect(new Rect(print.x + 39, print.y + 37, 38, print.height - 44), oldShadow);
        DrawRedChime(new Vector2(print.x + 79, print.y + 30), .57f);
        float childX = print.center.x - 8;
        float childY = print.yMax - 18;
        PaintPixelRect(new Rect(childX - 9, childY - 30, 18, 7), oldShadow);
        PaintPixelRect(new Rect(childX - 8, childY - 24, 17, 11), new Color32(230, 191, 140, 255));
        PaintPixelRect(new Rect(childX - 11, childY - 15, 22, 16), oldShadow);
        PaintPixelRect(new Rect(childX - 10, childY - 15, 22, 4), new Color32(175, 92, 73, 255));
        PaintPixelRect(new Rect(childX - 7, childY, 5, 7), oldShadow);
        PaintPixelRect(new Rect(childX + 3, childY, 5, 7), oldShadow);
    }

    private void DrawStream()
    {
        Rect water = WorldRect(Rect.MinMaxRect(Layout.Shuttle.xMin - .1f, -4.2f,
            Layout.ShuttleDestination + Layout.Shuttle.width, -2f));
        if (!OnScreen(water)) return;
        Color surface = new Color32(43, 69, 85, 255);
        PaintPixelRect(water, surface);
        PaintPixelRect(new Rect(water.x, water.y, water.width, 5), new Color32(89, 120, 127, 255));
        for (int i = 0; i < 19; i++)
        {
            float x = water.x + 15f + i * 40f;
            float y = water.y + 14f + i % 3 * 14f;
            PaintPixelRect(new Rect(x, y, 16f + (i % 4) * 3f, 3f), new Color32(70, 97, 107, 255));
        }
    }

    private void DrawShuttle()
    {
        Rect deck = WorldRect(stage.ShuttleBounds);
        if (!OnScreen(deck, 45)) return;

        PaintPixelRect(new Rect(deck.x + 4, deck.yMax - 2, deck.width - 8, 7), Roof);
        PaintPixelRect(deck, Wood);
        PaintPixelRect(new Rect(deck.x, deck.y, deck.width, 4), Beam);
        for (float x = deck.x + 8; x < deck.xMax - 5; x += 18)
        {
            PaintPixelRect(new Rect(x, deck.y + 4, 3, deck.height - 7), Roof);
            PaintPixelRect(new Rect(x + 4, deck.center.y, 7, 3), Beam);
        }
        PaintPixelRect(new Rect(deck.x + 3, deck.y + 4, 7, deck.height - 5), Rope);
        PaintPixelRect(new Rect(deck.xMax - 10, deck.y + 4, 7, deck.height - 5), Rope);
        Write(new Rect(deck.x, deck.y - 27, deck.width, 23), "渡し台", 14, White, TextAnchor.MiddleCenter, true);
    }

    private void DrawRouteMarker(float x, float y, string message)
    {
        Vector2 foot = WorldPoint(new Vector2(x, y));
        Rect board = new Rect(foot.x - 40, foot.y - 64, 80, 28);
        if (!OnScreen(board)) return;
        PaintPixelRect(new Rect(foot.x - 4, board.yMax, 9, foot.y - board.yMax), Wood);
        PaintPixelRect(board, Wood);
        OutlinePixels(board, Line);
        PaintPixelRect(new Rect(board.x + 11, board.y + 3, 4, 3), Rope);
        Write(board, message, 14, Mist, TextAnchor.MiddleCenter);
    }

    private void DrawHills()
    {
        float dusk = stage.Chapter / (float)(EchoStageLayout.Chapters.Length - 1);
        Color skyTint = Color.Lerp(Color.white, new Color(.57f, .64f, .85f), dusk);
        Stamp(new Rect(0, 0, LayoutWidth, PlayHeight), sky, skyTint);
        float altitude = (view.y - 2.35f) * 13f;
        float sunX = 835f - view.x * 5.5f;
        if (LastChapter)
        {
            Stamp(new Rect(sunX - 70, 60 + altitude, 140, 140), glow, new Color32(180, 192, 251, 130));
            Stamp(new Rect(sunX - 34, 94 + altitude, 68, 68), disk, new Color32(225, 220, 246, 255));
        }
        else
        {
            float sunsetY = altitude + dusk * 226f;
            Stamp(new Rect(sunX - 137, 5 + sunsetY, 274, 274), glow, new Color32(255, 194, 129, 145));
            Stamp(new Rect(sunX - 54, 89 + sunsetY, 108, 108), disk, new Color32(255, 216, 163, 245));
        }
        for (int i = 0; i < 5; i++)
        {
            float cloudX = 45 + 269 * i - view.x * 8f;
            float cloudY = 109 + (i % 3) * 38 + altitude;
            PaintPixelRect(new Rect(cloudX, cloudY, 180 - 19 * i, 2), new Color32(255, 198, 161, 68));
            PaintPixelRect(new Rect(cloudX + 38, cloudY + 7, 116, 2), new Color32(255, 198, 161, 43));
        }

        DrawRidge(.10f, 365f, 328f + altitude, 160f, new Color32(129, 82, 109, 255));
        DrawRidge(.23f, 297f, 368f + altitude, 113f, new Color32(85, 66, 90, 255));
        DrawForest(.35f, 88f, 449f + altitude, new Color32(60, 49, 68, 255));
        DrawForest(.54f, 109f, 484f + altitude, new Color32(44, 39, 56, 255));
        if (LastChapter && view.x > 10f)
            DrawStreetLights(413 + altitude);
    }

    private void DrawRidge(float speed, float spacing, float baseY, float height, Color color)
    {
        float scroll = view.x * WorldScale * speed;
        int start = Mathf.FloorToInt(scroll / spacing) - 2;
        for (int i = start; i <= start + Mathf.CeilToInt(LayoutWidth / spacing) + 4; i++)
        {
            float x = i * spacing - scroll;
            float rise = height * (.78f + .28f * Mathf.Sin(i * 2.17f));
            Stamp(new Rect(x, baseY - rise, spacing * 2.1f, rise + 9), triangle, color);
        }
        if (baseY < PlayHeight)
            PaintPixelRect(new Rect(0, baseY, LayoutWidth, PlayHeight - baseY), color);
    }

    private void DrawForest(float speed, float spacing, float baseY, Color color)
    {
        float scroll = view.x * WorldScale * speed;
        int start = Mathf.FloorToInt(scroll / spacing) - 1;
        for (int i = start; i <= start + Mathf.CeilToInt(LayoutWidth / spacing) + 2; i++)
        {
            float x = i * spacing - scroll + 13 * Mathf.Sin(i * 3.1f);
            float height = 137 + 42 * Mathf.Sin(i * 2.41f);
            PaintPixelRect(new Rect(x - 4, baseY - height * .65f, 8, height * .65f), color);
            for (int branch = 0; branch < 3; branch++)
            {
                float width = height * (.34f + branch * .12f);
                Stamp(new Rect(x - width * .5f, baseY - height + branch * height * .19f, width, height * .48f), triangle, color);
            }
        }
        if (baseY < PlayHeight)
            PaintPixelRect(new Rect(0, baseY, LayoutWidth, PlayHeight - baseY), color);
    }

    private void DrawStreetLights(float y)
    {
        for (int i = 0; i < 9; i++)
        {
            float x = 799 + i * 56 - (view.x - 10f) * 14;
            float roofY = y + Mathf.Sin(i * 2.61f) * 21;
            PaintPixelRect(new Rect(x, roofY + 17, 47, 55), Roof);
            Stamp(new Rect(x - 9, roofY - 8, 66, 39), triangle, Ink);
            PaintPixelRect(new Rect(x + 9, roofY + 31, 8, 10), Orange);
            PaintPixelRect(new Rect(x + 29, roofY + 31, 8, 10), Mist);
        }
    }

    private void DrawShrine(float x, float floor, float width)
    {
        Rect house = WorldRect(Rect.MinMaxRect(x - width * .5f, floor, x + width * .5f, floor + 3.55f));
        if (!OnScreen(house, 80)) return;
        PaintPixelRect(new Rect(house.x, house.y + 38, house.width, house.height - 38), Wood);
        PaintPixelRect(new Rect(house.x + 13, house.y + 68, house.width - 26, house.height - 81), new Color32(159, 97, 77, 255));
        float entryWidth = house.width * .38f;
        PaintPixelRect(new Rect(house.center.x - entryWidth * .5f, house.y + 71, entryWidth, house.height - 70), Ink);
        PaintPixelRect(new Rect(house.center.x - entryWidth * .5f, house.y + 72, 4, house.height - 72), Beam);
        PaintPixelRect(new Rect(house.center.x + entryWidth * .5f - 4, house.y + 72, 4, house.height - 72), Beam);
        for (int i = 0; i < 4; i++)
        {
            float y = house.y + 105 + i * 11;
            PaintPixelRect(new Rect(house.x + 23, y, entryWidth * .47f, 3), Wood);
            PaintPixelRect(new Rect(house.xMax - 23 - entryWidth * .47f, y, entryWidth * .47f, 3), Wood);
        }
        DrawRoof(house.center.x, house.y - 19, house.width + 57, 105);
        for (int i = 0; i < 3; i++)
            PaintPixelRect(new Rect(house.x - (i + 1) * 7, house.yMax - 18 + i * 6, house.width + (i + 1) * 14, 5), StoneEdge);
    }

    private void DrawRoof(float x, float y, float width, float height)
    {
        Stamp(new Rect(x - width * .5f, y, width, height), shrineRoofArt, Color.white);
    }

    private void DrawTorii(float x, float floor, float scale)
    {
        Vector2 foot = WorldPoint(new Vector2(x, floor));
        float width = ToriiWidth * ArtPixel * scale;
        float height = ToriiHeight * ArtPixel * scale;
        Rect rect = new Rect(foot.x - width * .5f, foot.y - height, width, height);
        if (OnScreen(rect)) Stamp(rect, toriiArt, Color.white);
    }

    private void DrawStone(Rect block)
    {
        Rect surface = WorldRect(block);
        if (!OnScreen(surface)) return;
        PaintPixelRect(surface, Stone);
        PaintPixelRect(new Rect(surface.x, surface.y, surface.width, 4), StoneEdge);
        PaintPixelRect(new Rect(surface.x, surface.yMax - 3, surface.width, 3), Ink);
        for (float offset = 0; offset < surface.width; offset += 38)
        {
            float width = Mathf.Min(surface.width - offset, 38);
            float x = surface.x + offset;
            if (width < 4 || x + width < 0 || x > LayoutWidth) continue;
            PaintPixelRect(new Rect(x + 2, surface.y + 5, width - 3, Mathf.Min(8, surface.height - 6)), Moss);
            PaintPixelRect(new Rect(x + width - 1, surface.y + 4, 1, surface.height - 6), new Color32(48, 43, 50, 255));
            PaintPixelRect(new Rect(x + 5, surface.center.y + 4, width * .29f, 2), StoneEdge);
        }
    }

    private void DrawLantern(float x, float y)
    {
        Vector2 foot = WorldPoint(new Vector2(x, y));
        if (foot.x < -80 || foot.x > LayoutWidth + 80) return;
        Vector2 lamp = foot - new Vector2(0, 36);
        Stamp(new Rect(lamp.x - 60, lamp.y - 59, 120, 120), glow, new Color32(255, 173, 89, 191));
        PaintPixelRect(new Rect(foot.x - 11, foot.y - 5, 22, 5), StoneEdge);
        PaintPixelRect(new Rect(foot.x - 5, foot.y - 25, 10, 22), Stone);
        PaintPixelRect(new Rect(lamp.x - 10, lamp.y - 10, 20, 19), Roof);
        PaintPixelRect(new Rect(lamp.x - 5, lamp.y - 6, 10, 10), Orange);
        PaintPixelRect(new Rect(lamp.x - 2, lamp.y - 4, 4, 6), White);
        Stamp(new Rect(lamp.x - 18, lamp.y - 25, 36, 18), triangle, StoneEdge);
    }

    private void DrawGatehouse(Rect bounds, bool open, bool showLabel = true)
    {
        Rect gate = WorldRect(bounds);
        const int width = GateWidth * ArtPixel;
        const int height = GateHeight * ArtPixel;
        Rect rect = new Rect(gate.center.x - width * .5f, gate.yMax - height, width, height);
        if (!OnScreen(rect)) return;
        Stamp(rect, open ? openGateArt : closedGateArt, Color.white);
        if (showLabel)
            Write(new Rect(gate.center.x - 45, gate.y - 27, 90, 23), "木戸", 13, White, TextAnchor.MiddleCenter, true);
    }

    private void DrawPlate(Rect plate, Color color, bool active, string text, float labelOffset)
    {
        Rect surface = WorldRect(plate);
        if (!OnScreen(surface, 45)) return;
        Stamp(new Rect(surface.center.x - 53, surface.center.y - 53, 106, 106), glow,
            new Color(color.r, color.g, color.b, active ? .78f : .22f));
        PaintPixelRect(new Rect(surface.x, surface.y - 1, surface.width, 5), active ? White : color);
        Write(new Rect(surface.center.x - 73, surface.y + labelOffset, 146, 27), text,
            15, active ? White : color, TextAnchor.MiddleCenter, true);
    }

    private void DrawClimb()
    {
        Rect lane = WorldRect(Layout.ClimbLane);
        if (!OnScreen(lane)) return;
        PaintPixelRect(lane, new Color32(147, 216, 200, 17));
        Write(new Rect(lane.x, lane.y + 6, lane.width, 25), "崩れた石段", 16, White, TextAnchor.MiddleCenter, true);
    }

    private void DrawGravityField()
    {
        Rect field = WorldRect(Layout.GravityField);
        if (!OnScreen(field)) return;
        PaintPixelRect(field, new Color32(167, 115, 211, (byte)(stage.InsideGravityField ? 48 : 30)));
        OutlinePixels(field, new Color(Violet.r, Violet.g, Violet.b, .52f));
        PaintPixelRect(new Rect(field.x - 5, field.y + 2, 10, field.height), Wood);
        PaintPixelRect(new Rect(field.xMax - 5, field.y + 2, 10, field.height), Wood);
        PaintPixelRect(new Rect(field.x - 3, field.y + 2, 2, field.height), Beam);
        PaintPixelRect(new Rect(field.xMax - 3, field.y + 2, 2, field.height), Beam);

        Vector2 previous = new Vector2(field.x, field.y + 12);
        const int spans = 18;
        for (int i = 1; i <= spans; i++)
        {
            float ratio = i / (float)spans;
            Vector2 next = new Vector2(field.x + field.width * ratio, field.y + 12 + 76 * ratio * (1f - ratio));
            Bar(previous, next, 5, Rope);
            if (i % 3 == 0 && i < spans)
            {
                Bar(next, next + new Vector2(-7, 13), 5, White);
                Bar(next + new Vector2(-7, 13), next + new Vector2(-3, 16), 5, White);
                Bar(next + new Vector2(-3, 16), next + new Vector2(-10, 25), 5, White);
            }
            previous = next;
        }
        Write(new Rect(field.x + 10, field.center.y - 18, field.width - 20, 30), "しめ縄の内側だけ重力切替",
            16, Violet, TextAnchor.MiddleCenter, true);
    }

    private void DrawCheckpoints()
    {
        for (int i = 1; i < Layout.Checkpoints.Length; i++)
        {
            Vector2 foot = WorldPoint(Layout.Checkpoints[i] - new Vector2(0, EchoStageSimulation.Size * .5f));
            if (foot.x < -25 || foot.x > LayoutWidth + 25) continue;
            Color color = stage.Checkpoint >= i ? Cyan : Mist;
            PaintPixelRect(new Rect(foot.x - 8, foot.y - 5, 16, 5), StoneEdge);
            PaintPixelRect(new Rect(foot.x - 4, foot.y - 13, 8, 8), Stone);
            PaintPixelRect(new Rect(foot.x - 2, foot.y - 11, 4, 3), color);
        }
    }

    private void DrawTrail()
    {
        Vector2 last = renderEcho;
        for (int age = EchoStageSimulation.DelaySteps - 1; age > 6; age -= 6)
        {
            Vector2 point = stage.PastPosition(age);
            if ((point - last).sqrMagnitude < .18f) continue;
            last = point;
            Vector2 dot = WorldPoint(point);
            if (dot.x > 0 && dot.x < LayoutWidth && dot.y > 0 && dot.y < PlayHeight)
                PaintPixelRect(new Rect(dot.x - 1, dot.y - 1, 3, 3), new Color(Cyan.r, Cyan.g, Cyan.b, .26f));
        }
    }

    private void DrawPerson(Vector2 position, Vector2 gravity, bool ghost)
    {
        Vector2 center = WorldPoint(position);
        if (center.x < -40 || center.x > LayoutWidth + 40 || center.y < -40 || center.y > PlayHeight + 40) return;

        float alpha = ghost ? .26f + echoOpacity * .52f : 1f;
        if (ghost && LastChapter && stage.Cleared) alpha *= echoOpacity;
        if (ghost)
            Stamp(new Rect(center.x - 33, center.y - 33, 66, 66), glow, new Color(Cyan.r, Cyan.g, Cyan.b, alpha * .58f));

        // All four bitmaps share their square pivot, so selecting an orientation
        // never changes the draw position or the surrounding GUI transform.
        Texture2D sprite = (ghost ? echoSprites : personSprites)[PersonOrientation(gravity)];
        Stamp(PersonRect(center), sprite, new Color(1, 1, 1, alpha));

        if (ghost && stage.WoodGatePassed && !stage.Cleared && (renderEcho - renderPlayer).sqrMagnitude > .18f)
            Write(new Rect(center.x - 27, center.y + 17, 54, 20), "−5秒", 12, Cyan, TextAnchor.MiddleCenter);
    }

    private static int PersonOrientation(Vector2 gravity)
    {
        if (gravity == Vector2.left) return 1;
        if (gravity == Vector2.up) return 2;
        if (gravity == Vector2.right) return 3;
        return 0;
    }

    private static Rect PersonRect(Vector2 center)
    {
        const float extent = 36f;
        return PixelRect(new Rect(center.x - extent * .5f, center.y - extent * .5f, extent, extent));
    }

    private static void Bar(Vector2 start, Vector2 finish, float width, Color color)
    {
        Vector2 delta = finish - start;
        int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) / ArtPixel));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 point = Vector2.Lerp(start, finish, i / (float)steps);
            PaintPixelRect(new Rect(point.x - width * .5f, point.y - width * .5f, width, width), color);
        }
    }

    private static void Stamp(Rect rect, Texture2D texture, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(PixelRect(rect), texture);
    }

    private static void PaintPixelRect(Rect rect, Color color)
    {
        if (rect.width > 0f && rect.height > 0f) Fill(PixelRect(rect), color);
    }

    private static void OutlinePixels(Rect rect, Color color)
    {
        Outline(PixelRect(rect), color, ArtPixel);
    }

    private static Rect PixelRect(Rect rect)
    {
        float left = Mathf.Round(rect.xMin / ArtPixel) * ArtPixel;
        float top = Mathf.Round(rect.yMin / ArtPixel) * ArtPixel;
        float right = Mathf.Round(rect.xMax / ArtPixel) * ArtPixel;
        float bottom = Mathf.Round(rect.yMax / ArtPixel) * ArtPixel;
        return new Rect(left, top, Mathf.Max(ArtPixel, right - left), Mathf.Max(ArtPixel, bottom - top));
    }

    private static bool OnScreen(Rect rect, float margin = 12)
    {
        return rect.xMax >= -margin && rect.xMin <= LayoutWidth + margin &&
            rect.yMax >= -margin && rect.yMin <= PlayHeight + margin;
    }
}
