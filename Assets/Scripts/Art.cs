using System.Collections.Generic;
using UnityEngine;

// 2.5D: всё объёмное строится кодом из примитивов, физика остаётся на плоскости XY.
public static class Art
{
    static Material baseMat;
    static Font font;
    static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
    public static Font Font
    {
        get
        {
            if (font == null)
                font = Resources.Load<Font>("DejaVuSans") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static readonly Color Paper = new Color(0.96f, 0.92f, 0.80f);
    public static readonly Color Ink = new Color(0.12f, 0.17f, 0.36f);
    public static readonly Color Marker = new Color(1.00f, 0.78f, 0.12f);
    public static readonly Color Red = new Color(0.84f, 0.18f, 0.15f);
    public static readonly Color Line = new Color(0.62f, 0.71f, 0.82f);
    public static readonly Color Deep = new Color(0.07f, 0.11f, 0.27f);
    public static readonly Color Skin = new Color(0.95f, 0.76f, 0.60f);
    public static readonly Color Water = new Color(0.45f, 0.72f, 0.88f);
    public static readonly Color Wood = new Color(0.45f, 0.29f, 0.17f);

    public static Material Mat(Color c)
    {
        if (mats.TryGetValue(c, out var m) && m != null) return m;
        if (baseMat == null) baseMat = Resources.Load<Material>("Base");
        return mats[c] = new Material(baseMat) { color = c };
    }

    public static GameObject Box(Transform parent, Vector3 center, Vector3 size, Color color, PrimitiveType type = PrimitiveType.Cube)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = Mat(color);
        return go;
    }

    public static GameObject Ball(Transform parent, Vector3 center, float d, Color color) =>
        Box(parent, center, Vector3.one * d, color, PrimitiveType.Sphere);

    // Отрезок заданной толщины между двумя точками плоскости.
    public static GameObject Bar(Transform parent, Vector3 a, Vector3 b, float thick, Color color)
    {
        var go = Box(parent, (a + b) / 2, new Vector3((b - a).magnitude, thick, thick), color);
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.right, b - a);
        return go;
    }

    public static Transform Group(Transform parent, string name, Vector3 pos = default)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    public static TextMesh Label(Transform parent, Vector3 pos, string text, float height, Color color)
    {
        var t = Group(parent, "Label", pos);
        var tm = t.gameObject.AddComponent<TextMesh>();
        tm.font = Font;
        t.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
        tm.text = text;
        tm.fontSize = 96;
        tm.characterSize = height * 10f / 96f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        return tm;
    }
}
