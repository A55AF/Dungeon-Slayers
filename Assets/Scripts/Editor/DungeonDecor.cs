using UnityEngine;
using static DungeonShapes;

/// <summary>
/// Dresses rooms and corridors so they look like a dungeon:
/// pillars, wall torches, barrels and crates, rubble, banners, and the boss throne.
/// Nothing here affects gameplay.
///
/// Room coordinates: the room is 24 x 24 m, centered on (0, 0); the entrance is at -Z (south)
/// and the exit at +Z (north). The doorways are 6 m wide around x = 0, so decorations
/// stay away from the middle to keep the path clear.
/// </summary>
public static class DungeonDecor
{
    public static void DecorateRoom(Transform room, int roomNumber, bool isBossRoom)
    {
        Transform decor = Empty(room, "Decor", Vector3.zero);
        var random = new System.Random(roomNumber * 1000); // same layout every rebuild

        // Four pillars.
        foreach (float x in new[] { -9f, 9f })
        foreach (float z in new[] { -9f, 9f })
            Pillar(decor, new Vector3(x, 0f, z));

        // Torches: two on each side wall, and one on each side of both doorways.
        foreach (float z in new[] { -4f, 4f })
        {
            Torch(decor, new Vector3(-11.75f, 3.2f, z), Vector3.right);
            Torch(decor, new Vector3(11.75f, 3.2f, z), Vector3.left);
        }
        foreach (float x in new[] { -5f, 5f })
        {
            Torch(decor, new Vector3(x, 3.2f, -11.75f), Vector3.forward);
            Torch(decor, new Vector3(x, 3.2f, 11.75f), Vector3.back);
        }

        // Barrels and crates piled in the four corners.
        foreach (float x in new[] { -1f, 1f })
        foreach (float z in new[] { -1f, 1f })
            CornerPile(decor, new Vector3(x * 11.2f, 0f, z * 11.2f), random);

        // Loose rubble along the side walls.
        for (int i = 0; i < 10; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (10.5f + (float)random.NextDouble() * 1.2f);
            float z = -10f + (float)random.NextDouble() * 20f;
            float s = 0.15f + (float)random.NextDouble() * 0.35f;
            GameObject stone = Box(decor, "Rubble", DungeonMaterials.Rubble, new Vector3(x, s / 2f, z), Vector3.one * s, false);
            stone.transform.localRotation = Quaternion.Euler(random.Next(0, 45), random.Next(0, 360), random.Next(0, 45));
        }

        // Banners on the far (north) wall.
        Material cloth = isBossRoom ? DungeonMaterials.PurpleCloth : DungeonMaterials.RedCloth;
        foreach (float x in new[] { -7.5f, 7.5f })
            Banner(decor, new Vector3(x, 0f, 11.9f), cloth);

        if (isBossRoom) Throne(decor);
    }

    public static void DecorateCorridor(Transform corridor, float width)
    {
        Transform decor = Empty(corridor, "Decor", Vector3.zero);
        float wallX = width / 2f - 0.25f;
        Torch(decor, new Vector3(-wallX, 3.2f, 0f), Vector3.right);
        Torch(decor, new Vector3(wallX, 3.2f, 2.5f), Vector3.left);
    }

    // ---------- Pieces ----------

    static void Pillar(Transform parent, Vector3 at)
    {
        Transform pillar = Empty(parent, "Pillar", at);
        Box(pillar, "Base", DungeonMaterials.Pillar, new Vector3(0f, 0.2f, 0f), new Vector3(1.7f, 0.4f, 1.7f));
        Box(pillar, "Shaft", DungeonMaterials.Pillar, new Vector3(0f, 3f, 0f), new Vector3(1.1f, 5.2f, 1.1f));
        Box(pillar, "Top", DungeonMaterials.Pillar, new Vector3(0f, 5.8f, 0f), new Vector3(1.7f, 0.4f, 1.7f));
    }

    /// <summary>A wall torch: iron bracket, wooden stick, glowing flame and a flickering light.</summary>
    static void Torch(Transform parent, Vector3 at, Vector3 awayFromWall)
    {
        Transform torch = Empty(parent, "Torch", at);
        torch.localRotation = Quaternion.LookRotation(awayFromWall);

        Box(torch, "Bracket", DungeonMaterials.Iron, new Vector3(0f, -0.1f, 0.05f), new Vector3(0.12f, 0.12f, 0.35f), false);
        GameObject stick = Cylinder(torch, "Stick", DungeonMaterials.Wood, new Vector3(0f, 0.1f, 0.25f), 0.1f, 0.6f, false);
        stick.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
        Sphere(torch, "Flame", DungeonMaterials.Flame, new Vector3(0f, 0.45f, 0.35f), 0.22f, false);

        Light light = new GameObject("Torch Light").AddComponent<Light>();
        light.transform.SetParent(torch, false);
        light.transform.localPosition = new Vector3(0f, 0.5f, 0.6f);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.62f, 0.3f);
        light.range = 10f;
        light.intensity = 1.8f;
        light.renderMode = LightRenderMode.ForcePixel; // always lit per pixel, so every torch shows
        light.gameObject.AddComponent<TorchFlicker>();
    }

    static void CornerPile(Transform parent, Vector3 corner, System.Random random)
    {
        Transform pile = Empty(parent, "Barrels and Crates", corner);
        // Point the pile's offsets toward the middle of the room.
        float sx = -Mathf.Sign(corner.x), sz = -Mathf.Sign(corner.z);

        Barrel(pile, new Vector3(0f, 0f, 0f));
        Barrel(pile, new Vector3(sx * 1f, 0f, 0f));
        if (random.NextDouble() > 0.4) Barrel(pile, new Vector3(0f, 0f, sz * 1f));

        GameObject crate = Box(pile, "Crate", DungeonMaterials.Wood, new Vector3(0f, 0.5f, sz * 2.6f), Vector3.one);
        crate.transform.localRotation = Quaternion.Euler(0f, random.Next(0, 40), 0f);
        if (random.NextDouble() > 0.5)
        {
            GameObject small = Box(pile, "Small Crate", DungeonMaterials.Wood, crate.transform.localPosition + new Vector3(0f, 0.8f, 0f), Vector3.one * 0.6f);
            small.transform.localRotation = Quaternion.Euler(0f, random.Next(0, 90), 0f);
        }
    }

    static void Barrel(Transform parent, Vector3 at)
    {
        Transform barrel = Empty(parent, "Barrel", at);
        Cylinder(barrel, "Body", DungeonMaterials.Wood, new Vector3(0f, 0.6f, 0f), 0.9f, 1.2f);
        Cylinder(barrel, "Ring Top", DungeonMaterials.Iron, new Vector3(0f, 1f, 0f), 0.94f, 0.08f, false);
        Cylinder(barrel, "Ring Bottom", DungeonMaterials.Iron, new Vector3(0f, 0.2f, 0f), 0.94f, 0.08f, false);
    }

    static void Banner(Transform parent, Vector3 wallPoint, Material cloth)
    {
        Transform banner = Empty(parent, "Banner", wallPoint);
        GameObject rod = Cylinder(banner, "Rod", DungeonMaterials.Iron, new Vector3(0f, 5.2f, -0.05f), 0.08f, 2.2f, false);
        rod.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Box(banner, "Cloth", cloth, new Vector3(0f, 3.7f, -0.05f), new Vector3(1.8f, 3f, 0.04f), false);
        Box(banner, "Emblem", DungeonMaterials.Gold, new Vector3(0f, 4.1f, -0.08f), new Vector3(0.6f, 0.6f, 0.02f), false)
            .transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    /// <summary>The final boss's throne on a raised platform, with a carpet leading to it.</summary>
    static void Throne(Transform parent)
    {
        Transform throne = Empty(parent, "Throne", new Vector3(0f, 0f, 10f));
        Box(throne, "Platform", DungeonMaterials.Pillar, new Vector3(0f, 0.2f, 0.2f), new Vector3(7f, 0.4f, 3.2f));
        Box(throne, "Step", DungeonMaterials.Pillar, new Vector3(0f, 0.1f, -1.7f), new Vector3(4f, 0.2f, 0.8f));
        Box(throne, "Seat", DungeonMaterials.Iron, new Vector3(0f, 0.85f, 0.5f), new Vector3(1.8f, 0.9f, 1.4f));
        Box(throne, "Back", DungeonMaterials.Iron, new Vector3(0f, 2.3f, 1.1f), new Vector3(1.8f, 3f, 0.3f));
        Box(throne, "Arm Left", DungeonMaterials.Iron, new Vector3(-1f, 1.5f, 0.5f), new Vector3(0.25f, 0.5f, 1.4f));
        Box(throne, "Arm Right", DungeonMaterials.Iron, new Vector3(1f, 1.5f, 0.5f), new Vector3(0.25f, 0.5f, 1.4f));
        foreach (float x in new[] { -0.9f, 0f, 0.9f })
            Box(throne, "Spike", DungeonMaterials.Gold, new Vector3(x, 4f, 1.1f), new Vector3(0.18f, 0.5f, 0.18f), false);

        // Red carpet from the entrance to the platform.
        Box(parent, "Carpet", DungeonMaterials.RedCloth, new Vector3(0f, 0.01f, -2.5f), new Vector3(2.6f, 0.02f, 19f), false);
    }
}
