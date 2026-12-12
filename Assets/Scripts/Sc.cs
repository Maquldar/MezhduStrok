using System;
using UnityEngine;

// Конструктор сцены одной задачи. Пол — y = 0, место для опыта: x от −6 до 6, y до 6.
public class Sc
{
    public readonly Transform root;
    public Vector2? ride;              // куда посадить человечка на этом кадре
    public bool live;                  // игрок прямо сейчас меняет значение
    public static readonly Color Gray = new Color(.55f, .57f, .62f), Green = new Color(.27f, .62f, .33f),
        Dark = new Color(.16f, .17f, .2f), White = new Color(.97f, .98f, 1f), Night = new Color(.09f, .11f, .24f),
        Sand = new Color(.87f, .72f, .45f), Ice = new Color(.82f, .93f, .97f), Pink = new Color(.93f, .55f, .62f);

    public Sc(Transform root) { this.root = root; }

    public Transform G(float x, float y, Transform p = null) => Art.Group(p ?? root, "G", new Vector3(x, y, 0));
    public Transform Box(float x, float y, float w, float h, Color c, Transform p = null, float z = 0, float d = .5f) =>
        Art.Box(p ?? root, new Vector3(x, y, z), new Vector3(w, h, d), c).transform;
    public Transform Ball(float x, float y, float d, Color c, Transform p = null, float z = 0) =>
        Art.Ball(p ?? root, new Vector3(x, y, z), d, c).transform;
    public Transform Wheel(float x, float y, float d, Color c, Transform p = null, float z = -.3f)
    {
        var g = G(x, y, p);
        g.localPosition = new Vector3(x, y, z);
        Art.Box(g, Vector3.zero, new Vector3(d, .08f, d), c, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90, 0, 0);
        Art.Box(g, new Vector3(0, 0, -.1f), new Vector3(d * .8f, .08f, .04f), Art.Paper);
        Art.Box(g, new Vector3(0, 0, -.1f), new Vector3(.08f, d * .8f, .04f), Art.Paper);
        return g;
    }
    public Transform Bar(float x1, float y1, float x2, float y2, float thick, Color c, Transform p = null, float z = 0) =>
        Art.Bar(p ?? root, new Vector3(x1, y1, z), new Vector3(x2, y2, z), thick, c).transform;
    // Нить, которую можно растягивать каждый кадр.
    public Action<float, float, float, float> Rope(Color c, float thick = .06f, float z = 0)
    {
        var t = Box(0, 0, 1, thick, c, null, z, thick);
        return (x1, y1, x2, y2) =>
        {
            var a = new Vector3(x1, y1, z); var b = new Vector3(x2, y2, z);
            t.localPosition = (a + b) / 2;
            t.localScale = new Vector3((b - a).magnitude, thick, thick);
            t.localRotation = Quaternion.FromToRotation(Vector3.right, b - a);
        };
    }
    public TextMesh Text(float x, float y, string s, float size, Color c, Transform p = null, float z = -.45f) =>
        Art.Label(p ?? root, new Vector3(x, y, z), s, size, c);
    public Transform Person(float x, float y, Color c, float scale = 1, Transform p = null)
    {
        var s = Stickman.Create(p ?? root, c);
        s.transform.localPosition = new Vector3(x, y, 0);
        s.transform.localScale = Vector3.one * scale;
        return s.transform;
    }
    // Машинка: точка отсчёта — под колёсами.
    public Transform Cart(float x, float w, float h, Color c, float y = 0)
    {
        var g = G(x, y);
        Box(0, .25f + h / 2, w, h, c, g);
        Wheel(-w * .3f, .22f, .44f, Dark, g);
        Wheel(w * .3f, .22f, .44f, Dark, g);
        return g;
    }
    public void Flag(float x, float y = 0, Color? c = null)
    {
        Bar(x, y, x, y + 1.7f, .08f, Art.Wood, null, .2f);
        Box(x + .35f, y + 1.45f, .65f, .4f, c ?? Art.Red, null, .2f, .05f);
    }
    public void Ride(float x, float y) => ride = new Vector2(x, y);
    public static void Move(Transform t, float x, float y) => t.localPosition = new Vector3(x, y, t.localPosition.z);
    public static void Turn(Transform t, float deg) => t.localRotation = Quaternion.Euler(0, 0, deg);
}
