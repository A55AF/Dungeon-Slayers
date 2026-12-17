using UnityEngine;
using static DungeonShapes;

/// <summary>
/// Dresses rooms and corridors so they look like a dungeon:
/// pillars, wall torches, barrels and crates, rubble, banners, and the boss throne.
/// Nothing here affects gameplay.
///
/// Room coordinates: the room is 24 x 24 m, centered on (0, 0); the entrance is at -Z (south).
/// The exit is north (+Z), east (+X) or west (-X). Doorways are 6 m wide around the middle
/// of a wall, so decorations stay away from them to keep the path clear.
/// </summary>
public static class DungeonDecor
{
    public static void DecorateRoom(Transform room, bool isBossRoom, DungeonGenerator.Side exit, System.Random random)
    {
        Transform decor = Empty(room, "Decor", Vector3.zero);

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

            // Keep the doorway clear if the exit is on this side wall.
            bool doorOnThisSide = (side > 0 && exit == DungeonGenerator.Side.East) ||
                                  (side < 0 && exit == DungeonGenerator.Side.West);
            if (doorOnThisSide && Mathf.Abs(z) < 4f) continue;

            GameObject stone = Box(decor, "Rubble", DungeonMaterials.Rubble, new Vector3(x, s / 2f, z), Vector3.one * s, false);
            stone.transform.localRotation = Quaternion.Euler(random.Next(0, 45), random.Next(0, 360), random.Next(0, 45));
        }

        // Banners on the far (north) wall: purple for the boss, red or blue for the others.
        Material cloth = isBossRoom ? DungeonMaterials.PurpleCloth
                       : random.Next(2) == 0 ? DungeonMaterials.RedCloth : DungeonMaterials.BlueCloth;
        foreach (float x in new[] { -7.5f, 7.5f })
            Banner(decor, new Vector3(x, 0f, 11.9f), cloth);

        if (isBossRoom) Throne(decor);
    }

    /// <summary>
    /// The safe starter room: a camp with a fire pit, benches, a weapon rack, and an anvil
    /// that marks where the upgrade station will go later.
    /// </summary>
    public static void DecorateStarterRoom(Transform room, float size)
    {
        Transform decor = Empty(room, "Decor", Vector3.zero);
        var random = new System.Random(7);
        float wall = size / 2f - 0.25f;

        // Torches: two on each side wall, two on the back wall, two beside the doorway.
        foreach (float z in new[] { -3.5f, 3.5f })
        {
            Torch(decor, new Vector3(-wall, 3.2f, z), Vector3.right);
            Torch(decor, new Vector3(wall, 3.2f, z), Vector3.left);
        }
        foreach (float x in new[] { -4.5f, 4.5f })
        {
            Torch(decor, new Vector3(x, 3.2f, -wall), Vector3.forward);
            Torch(decor, new Vector3(x, 3.2f, wall), Vector3.back);
        }

        // Blue banners on the back (south) wall.
        foreach (float x in new[] { -2f, 2f })
            Banner(decor, new Vector3(x, 0f, -size / 2f + 0.1f), DungeonMaterials.BlueCloth, true);

        // Camp on the left: fire pit with benches. The middle stays clear for walking.
        FirePit(decor, new Vector3(-3.5f, 0f, 0.5f));
        Bench(decor, new Vector3(-6.2f, 0f, 0.5f), 90f);
        Bench(decor, new Vector3(-3.5f, 0f, -2.2f), 0f);

        // Weapon rack and a shield on the left wall.
        WeaponRack(decor, new Vector3(-size / 2f + 0.4f, 0f, -4.5f));
        GameObject shield = Cylinder(decor, "Shield", DungeonMaterials.Iron, new Vector3(-size / 2f + 0.06f, 2.6f, -2.2f), 0.9f, 0.08f, false);
        shield.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Sphere(decor, "Shield Boss", DungeonMaterials.Gold, new Vector3(-size / 2f + 0.12f, 2.6f, -2.2f), 0.22f, false);

        // Smithing corner on the right: this is where upgrades will happen.
        Anvil(decor, new Vector3(5f, 0f, 1.5f));
        Empty(decor, "Upgrade Station (future)", new Vector3(5f, 0f, 1.5f));
        CoinTable(decor, new Vector3(6.3f, 0f, -1.8f));

        // Barrels and crates in three corners (the fourth has the weapon rack).
        float corner = size / 2f - 0.8f;
        CornerPile(decor, new Vector3(-corner, 0f, corner), random);
        CornerPile(decor, new Vector3(corner, 0f, corner), random);
        CornerPile(decor, new Vector3(corner, 0f, -corner), random);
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

    /// <summary>
    /// A wall torch: an iron plate on the wall, an arm holding a ring, and a wooden stick
    /// with a burnt tip and a fire on top. Local +Z points away from the wall.
    /// </summary>
    static void Torch(Transform parent, Vector3 at, Vector3 awayFromWall)
    {
        Transform torch = Empty(parent, "Torch", at);
        torch.localRotation = Quaternion.LookRotation(awayFromWall);

        Box(torch, "Wall Plate", DungeonMaterials.Iron, new Vector3(0f, -0.15f, -0.22f), new Vector3(0.2f, 0.3f, 0.04f), false);
        Box(torch, "Arm", DungeonMaterials.Iron, new Vector3(0f, -0.2f, -0.05f), new Vector3(0.04f, 0.04f, 0.32f), false);
        Cylinder(torch, "Ring", DungeonMaterials.Iron, new Vector3(0f, -0.18f, 0.1f), 0.13f, 0.08f, false);

        // The stick leans 15 degrees away from the wall; its burnt tip sits at the top.
        GameObject stick = Cylinder(torch, "Stick", DungeonMaterials.Wood, new Vector3(0f, 0f, 0.15f), 0.07f, 0.55f, false);
        stick.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
        GameObject tip = Cylinder(torch, "Burnt Tip", DungeonMaterials.Char, new Vector3(0f, 0.27f, 0.22f), 0.1f, 0.12f, false);
        tip.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);

        DungeonFire.Fire(torch, new Vector3(0f, 0.33f, 0.24f), 1f, 1.8f, 10f);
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

    static void Banner(Transform parent, Vector3 wallPoint, Material cloth, bool onSouthWall = false)
    {
        Transform banner = Empty(parent, "Banner", wallPoint);
        if (onSouthWall) banner.localRotation = Quaternion.Euler(0f, 180f, 0f); // face into the room
        GameObject rod = Cylinder(banner, "Rod", DungeonMaterials.Iron, new Vector3(0f, 5.2f, -0.05f), 0.08f, 2.2f, false);
        rod.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Box(banner, "Cloth", cloth, new Vector3(0f, 3.7f, -0.05f), new Vector3(1.8f, 3f, 0.04f), false);
        Box(banner, "Emblem", DungeonMaterials.Gold, new Vector3(0f, 4.1f, -0.08f), new Vector3(0.6f, 0.6f, 0.02f), false)
            .transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    static void FirePit(Transform parent, Vector3 at)
    {
        Transform pit = Empty(parent, "Fire Pit", at);
        BoxCollider blocker = pit.gameObject.AddComponent<BoxCollider>();
        blocker.center = new Vector3(0f, 0.5f, 0f);
        blocker.size = new Vector3(2.2f, 1f, 2.2f);

        // A ring of stones.
        for (int i = 0; i < 10; i++)
        {
            float angle = i * 36f * Mathf.Deg2Rad;
            Box(pit, "Stone", DungeonMaterials.Rubble, new Vector3(Mathf.Cos(angle), 0.15f, Mathf.Sin(angle)), new Vector3(0.4f, 0.3f, 0.35f), false)
                .transform.localRotation = Quaternion.Euler(0f, -i * 36f, 0f);
        }
        // Crossed logs.
        foreach (float yaw in new[] { 0f, 60f, 120f })
        {
            GameObject log = Cylinder(pit, "Log", DungeonMaterials.Wood, new Vector3(0f, 0.15f, 0f), 0.2f, 1.4f, false);
            log.transform.localRotation = Quaternion.Euler(0f, yaw, 90f);
        }
        // Glowing coals under the logs.
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f * Mathf.Deg2Rad;
            Sphere(pit, "Coal", DungeonMaterials.Coals, new Vector3(Mathf.Cos(angle) * 0.35f, 0.05f, Mathf.Sin(angle) * 0.35f), 0.22f, false);
        }

        DungeonFire.Fire(pit, new Vector3(0f, 0.2f, 0f), 2.5f, 2.4f, 12f);
    }

    static void Bench(Transform parent, Vector3 at, float yaw)
    {
        Transform bench = Empty(parent, "Bench", at);
        bench.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Box(bench, "Seat", DungeonMaterials.Wood, new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 0.12f, 0.5f));
        Box(bench, "Leg Left", DungeonMaterials.Wood, new Vector3(-0.9f, 0.2f, 0f), new Vector3(0.12f, 0.4f, 0.45f), false);
        Box(bench, "Leg Right", DungeonMaterials.Wood, new Vector3(0.9f, 0.2f, 0f), new Vector3(0.12f, 0.4f, 0.45f), false);
    }

    /// <summary>A wooden rack against a west wall holding three swords.</summary>
    static void WeaponRack(Transform parent, Vector3 at)
    {
        Transform rack = Empty(parent, "Weapon Rack", at);
        Box(rack, "Post Left", DungeonMaterials.Wood, new Vector3(0f, 1f, -1f), new Vector3(0.14f, 2f, 0.14f));
        Box(rack, "Post Right", DungeonMaterials.Wood, new Vector3(0f, 1f, 1f), new Vector3(0.14f, 2f, 0.14f));
        Box(rack, "Top Bar", DungeonMaterials.Wood, new Vector3(0f, 1.7f, 0f), new Vector3(0.12f, 0.12f, 2.1f), false);
        Box(rack, "Bottom Bar", DungeonMaterials.Wood, new Vector3(0.15f, 0.35f, 0f), new Vector3(0.12f, 0.12f, 2.1f), false);

        foreach (float z in new[] { -0.55f, 0f, 0.55f })
        {
            Transform sword = Empty(rack, "Sword", new Vector3(0.12f, 0.95f, z));
            sword.localRotation = Quaternion.Euler(0f, 0f, -8f); // leaning on the rack
            Box(sword, "Blade", DungeonMaterials.Iron, new Vector3(0f, 0f, 0f), new Vector3(0.04f, 1.1f, 0.1f), false);
            Box(sword, "Guard", DungeonMaterials.Gold, new Vector3(0f, 0.58f, 0f), new Vector3(0.06f, 0.06f, 0.35f), false);
            Box(sword, "Handle", DungeonMaterials.Wood, new Vector3(0f, 0.75f, 0f), new Vector3(0.05f, 0.28f, 0.05f), false);
        }
    }

    static void Anvil(Transform parent, Vector3 at)
    {
        Transform anvil = Empty(parent, "Anvil", at);
        Cylinder(anvil, "Stump", DungeonMaterials.Wood, new Vector3(0f, 0.3f, 0f), 0.9f, 0.6f);
        Box(anvil, "Anvil Base", DungeonMaterials.Iron, new Vector3(0f, 0.75f, 0f), new Vector3(0.45f, 0.3f, 0.35f), false);
        Box(anvil, "Anvil Top", DungeonMaterials.Iron, new Vector3(0f, 0.98f, 0f), new Vector3(0.95f, 0.2f, 0.42f), false);
        GameObject horn = Cylinder(anvil, "Anvil Horn", DungeonMaterials.Iron, new Vector3(-0.6f, 0.98f, 0f), 0.16f, 0.35f, false);
        horn.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Box(anvil, "Hammer Head", DungeonMaterials.Iron, new Vector3(0.2f, 1.14f, 0.05f), new Vector3(0.12f, 0.1f, 0.25f), false);
        Box(anvil, "Hammer Handle", DungeonMaterials.Wood, new Vector3(0.2f, 1.13f, -0.25f), new Vector3(0.04f, 0.04f, 0.45f), false);
    }

    static void CoinTable(Transform parent, Vector3 at)
    {
        Transform table = Empty(parent, "Table", at);
        Box(table, "Top", DungeonMaterials.Wood, new Vector3(0f, 0.8f, 0f), new Vector3(1.4f, 0.08f, 0.9f));
        foreach (float x in new[] { -0.6f, 0.6f })
        foreach (float z in new[] { -0.35f, 0.35f })
            Box(table, "Leg", DungeonMaterials.Wood, new Vector3(x, 0.38f, z), new Vector3(0.08f, 0.76f, 0.08f), false);

        // Stacks of gold coins (gold will pay for upgrades).
        float[] heights = { 0.12f, 0.2f, 0.08f };
        for (int i = 0; i < heights.Length; i++)
            Cylinder(table, "Coins", DungeonMaterials.Gold, new Vector3(-0.35f + i * 0.35f, 0.84f + heights[i] / 2f, 0.1f), 0.18f, heights[i], false);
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
