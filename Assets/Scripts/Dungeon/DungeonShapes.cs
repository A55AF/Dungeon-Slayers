using UnityEngine;

/// <summary>
/// Small helpers that place Unity's built-in shapes (cube, cylinder, sphere).
/// All positions are local to the parent.
/// </summary>
public static class DungeonShapes
{
    public static GameObject Box(Transform parent, string name, Material mat, Vector3 position, Vector3 size, bool solid = true)
    {
        return Shape(PrimitiveType.Cube, parent, name, mat, position, size, solid);
    }

    /// <summary>A cylinder: diameter x height (Unity's cylinder is 2 m tall at scale 1).</summary>
    public static GameObject Cylinder(Transform parent, string name, Material mat, Vector3 position, float diameter, float height, bool solid = true)
    {
        return Shape(PrimitiveType.Cylinder, parent, name, mat, position, new Vector3(diameter, height / 2f, diameter), solid);
    }

    public static GameObject Sphere(Transform parent, string name, Material mat, Vector3 position, float diameter, bool solid = true)
    {
        return Shape(PrimitiveType.Sphere, parent, name, mat, position, Vector3.one * diameter, solid);
    }

    public static Transform Empty(Transform parent, string name, Vector3 position)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    static GameObject Shape(PrimitiveType type, Transform parent, string name, Material mat, Vector3 position, Vector3 scale, bool solid)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        // Small decorations have no collider so the knight does not trip on them.
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }
}
