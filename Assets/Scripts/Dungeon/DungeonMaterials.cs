using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Makes the dungeon's textures (stone bricks, flagstones, wood planks) from code and
/// the materials that use them.
///  - In the editor (Build Dungeon menu) they are saved as files under Assets/Materials/Dungeon.
///  - While the game runs (a new dungeon after the final boss) files cannot be saved,
///    so they are made once and kept in memory.
///
/// Textured materials are "tiled" by object size, so a 24 m wall repeats the bricks
/// 12 times instead of stretching one picture across it. One texture tile = 2 m.
/// </summary>
public static class DungeonMaterials
{
    const string Folder = "Assets/Materials/Dungeon";
    const int Size = 256;

    static Texture2D bricks, flagstones, planks, fireSprite;
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static bool inMemory; // true when the textures were made while the game runs

    /// <summary>Call before using any material.</summary>
    public static void Prepare()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            inMemory = false;
            cache.Clear();
            Directory.CreateDirectory(Folder + "/Textures");
            bricks = SaveTexture("StoneBricks", MakeBricks());
            flagstones = SaveTexture("Flagstones", MakeFlagstones());
            planks = SaveTexture("WoodPlanks", MakePlanks());
            fireSprite = SaveTexture("FireParticle", MakeSoftBlob(64), 64, true);
            return;
        }
#endif
        // In the game: make them once, then reuse them for every new dungeon.
        if (inMemory && bricks != null) return;
        inMemory = true;
        cache.Clear();
        bricks = MemoryTexture(MakeBricks(), Size, TextureWrapMode.Repeat);
        flagstones = MemoryTexture(MakeFlagstones(), Size, TextureWrapMode.Repeat);
        planks = MemoryTexture(MakePlanks(), Size, TextureWrapMode.Repeat);
        fireSprite = MemoryTexture(MakeSoftBlob(64), 64, TextureWrapMode.Clamp);
    }

    // ---------- Materials ----------

    /// <summary>Stone bricks for a wall of this size (meters).</summary>
    public static Material Wall(Vector3 size)
    {
        // The visible face of a wall is its long side by its height.
        float length = Mathf.Max(size.x, size.z);
        return Tiled("Wall", bricks, new Color(0.8f, 0.76f, 0.7f), length / 2f, size.y / 2f);
    }

    public static Material Floor(Vector3 size) => Tiled("Floor", flagstones, new Color(0.75f, 0.72f, 0.68f), size.x / 2f, size.z / 2f);
    public static Material Ceiling(Vector3 size) => Tiled("Ceiling", bricks, new Color(0.4f, 0.38f, 0.36f), size.x / 2f, size.z / 2f);
    public static Material Pillar => Tiled("Pillar", bricks, new Color(0.7f, 0.67f, 0.62f), 0.5f, 2.5f);
    public static Material Wood => Tiled("Wood", planks, Color.white, 1f, 1f);

    public static Material Iron => Plain("Iron", new Color(0.18f, 0.18f, 0.2f), 0.85f, 0.45f);
    public static Material Steel => Plain("Steel", new Color(0.8f, 0.82f, 0.85f), 0.9f, 0.8f);
    public static Material Gold => Plain("Gold", new Color(0.8f, 0.62f, 0.2f), 0.9f, 0.6f);
    public static Material Rubble => Plain("Rubble", new Color(0.38f, 0.36f, 0.33f), 0f, 0.1f);
    public static Material RedCloth => Plain("RedCloth", new Color(0.45f, 0.06f, 0.06f), 0f, 0.2f);
    public static Material BlueCloth => Plain("BlueCloth", new Color(0.08f, 0.15f, 0.4f), 0f, 0.2f);
    public static Material PurpleCloth => Plain("PurpleCloth", new Color(0.3f, 0.08f, 0.4f), 0f, 0.2f);
    public static Material Knight => Plain("Knight", new Color(0.2f, 0.45f, 0.9f), 0.3f, 0.5f);
    public static Material Monster => Plain("Monster", new Color(0.85f, 0.2f, 0.2f), 0f, 0.3f);
    public static Material Boss => Plain("Boss", new Color(0.55f, 0.15f, 0.75f), 0.2f, 0.4f);

    /// <summary>Charred cloth wrapped around the top of a torch.</summary>
    public static Material Char => Plain("Char", new Color(0.08f, 0.06f, 0.05f), 0f, 0.05f);

    /// <summary>Glowing embers under the fire.</summary>
    public static Material Coals
    {
        get
        {
            Material mat = Plain("Coals", new Color(0.25f, 0.05f, 0.02f), 0f, 0.1f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1f, 0.25f, 0.05f) * 1.5f);
            return mat;
        }
    }

    /// <summary>Glowing particles: where flames overlap they add up and look brighter.</summary>
    public static Material FireParticles
    {
        get
        {
            Material mat = GetOrCreate("FireParticles", Shader.Find("Legacy Shaders/Particles/Additive"));
            mat.mainTexture = fireSprite;
            return mat;
        }
    }

    static Material Tiled(string name, Texture2D texture, Color tint, float tilesX, float tilesY)
    {
        // Round to halves so similar sizes share one material file.
        tilesX = Mathf.Max(0.5f, Mathf.Round(tilesX * 2f) / 2f);
        tilesY = Mathf.Max(0.5f, Mathf.Round(tilesY * 2f) / 2f);

        Material mat = GetOrCreate(name + "_" + tilesX + "x" + tilesY);
        mat.mainTexture = texture;
        mat.mainTextureScale = new Vector2(tilesX, tilesY);
        mat.color = tint;
        mat.SetFloat("_Glossiness", 0.15f);
        return mat;
    }

    static Material Plain(string name, Color color, float metallic, float smoothness)
    {
        Material mat = GetOrCreate(name);
        mat.color = color;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        return mat;
    }

    static Material GetOrCreate(string name, Shader shader = null)
    {
        if (cache.TryGetValue(name, out Material cached)) return cached;
        if (shader == null) shader = Shader.Find("Standard");

        Material mat;
#if UNITY_EDITOR
        if (!inMemory)
        {
            string path = Folder + "/" + name + ".mat";
            mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            EditorUtility.SetDirty(mat);
            cache[name] = mat;
            return mat;
        }
#endif
        mat = new Material(shader) { name = name };
        cache[name] = mat;
        return mat;
    }

    // ---------- Textures ----------

    static Color[] MakeBricks()
    {
        // 8 rows of bricks per tile (25 cm tall), 4 bricks per row (50 cm wide).
        const int rowHeight = Size / 8, brickWidth = Size / 4, mortar = 3;
        var pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int row = y / rowHeight;
            int shiftedX = (x + (row % 2) * brickWidth / 2) % Size; // every other row is offset
            bool isMortar = shiftedX % brickWidth < mortar || y % rowHeight < mortar;
            int brickId = row * 4 + shiftedX / brickWidth;

            float shade = isMortar
                ? 0.22f + Noise(x, y, 0.3f) * 0.05f
                : 0.5f + Hash(brickId) * 0.18f + Noise(x, y, 0.07f) * 0.15f + Noise(x, y, 0.5f) * 0.08f;
            pixels[y * Size + x] = new Color(shade, shade * 0.95f, shade * 0.88f);
        }
        return pixels;
    }

    static Color[] MakeFlagstones()
    {
        // 2 x 2 large stones per tile (1 m each).
        const int stone = Size / 2, mortar = 5;
        var pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            bool isMortar = x % stone < mortar || y % stone < mortar;
            int stoneId = (y / stone) * 2 + x / stone;
            float shade = isMortar
                ? 0.15f
                : 0.42f + Hash(stoneId + 50) * 0.12f + Noise(x, y, 0.05f) * 0.15f + Noise(x, y, 0.4f) * 0.07f;
            pixels[y * Size + x] = new Color(shade, shade * 0.97f, shade * 0.93f);
        }
        return pixels;
    }

    static Color[] MakePlanks()
    {
        // 8 vertical planks per tile with wood grain.
        const int plank = Size / 8;
        var pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            bool isGap = x % plank < 2;
            float grain = Mathf.PerlinNoise(x * 0.4f, y * 0.02f + Hash(x / plank) * 10f);
            float shade = isGap ? 0.25f : 0.65f + grain * 0.35f + Hash(x / plank + 9) * 0.15f;
            pixels[y * Size + x] = new Color(0.45f * shade, 0.29f * shade, 0.15f * shade);
        }
        return pixels;
    }

    /// <summary>A soft white dot that fades out toward its edges, used for each flame particle.</summary>
    static Color[] MakeSoftBlob(int size)
    {
        var pixels = new Color[size * size];
        float center = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x - center) / center, dy = (y - center) / center;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            float alpha = Mathf.Clamp01(1f - distance);
            alpha *= alpha; // softer edge
            pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
        }
        return pixels;
    }

    static float Noise(int x, int y, float scale) => Mathf.PerlinNoise(x * scale + 13.1f, y * scale + 7.7f);

    static float Hash(int i)
    {
        float s = Mathf.Sin(i * 12.9898f) * 43758.5453f;
        return s - Mathf.Floor(s);
    }

    static Texture2D MemoryTexture(Color[] pixels, int size, TextureWrapMode wrap)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.wrapMode = wrap;
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

#if UNITY_EDITOR
    static Texture2D SaveTexture(string name, Color[] pixels, int size = Size, bool isParticle = false)
    {
        string path = Folder + "/Textures/" + name + ".png";
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path);
        if (isParticle)
        {
            // Particle sprites: keep the transparency and do not repeat at the edges.
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
#endif
}
