using System.Collections.Generic;
using UnityEngine;

// Интерфейс на IMGUI: скруглённые «бумажные» карточки. Макет в точках 1280×720.
public static class Ui
{
    public static GUIStyle Card, Dark, Button, Gold, Title, Head, Text, Small, Center, White;
    static bool ready;

    static Texture2D Round(Color fill, Color edge)
    {
        const int n = 32; const float r = 10;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(r - x - 0.5f, x + 0.5f - (n - r), 0), dy = Mathf.Max(r - y - 0.5f, y + 0.5f - (n - r), 0);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                bool border = d > r - 2.5f || x < 2 || y < 2 || x >= n - 2 || y >= n - 2;
                var c = border ? edge : fill;
                c.a *= Mathf.Clamp01(r - d + 0.5f);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    static GUIStyle Panel(Color fill, Color edge, Color text, int size)
    {
        var s = new GUIStyle { font = Art.Font, fontSize = size, wordWrap = true, alignment = TextAnchor.MiddleCenter, richText = true, border = new RectOffset(12, 12, 12, 12), padding = new RectOffset(10, 10, 6, 6) };
        s.normal.background = Round(fill, edge);
        s.normal.textColor = text;
        return s;
    }

    static GUIStyle Label(int size, Color c, TextAnchor a = TextAnchor.UpperLeft, FontStyle f = FontStyle.Normal)
    {
        var s = new GUIStyle { font = Art.Font, fontSize = size, wordWrap = true, alignment = a, richText = true, fontStyle = f };
        s.normal.textColor = c;
        return s;
    }

    public static void Begin(out float width)
    {
        if (GUI.skin.font != Art.Font) GUI.skin.font = Art.Font;
        if (!ready || Card.normal.background == null)
        {
            ready = true;
            var cream = new Color(0.99f, 0.96f, 0.87f, 0.97f);
            Card = Panel(cream, Art.Ink, Art.Ink, 18);
            Dark = Panel(new Color(0.07f, 0.09f, 0.22f, 0.93f), Art.Marker, Color.white, 18);
            Button = Panel(cream, Art.Ink, Art.Ink, 17);
            Button.hover.background = Round(Art.Marker, Art.Ink);
            Button.hover.textColor = Art.Ink;
            Button.fontStyle = FontStyle.Bold;
            Gold = new GUIStyle(Button);
            Gold.normal.background = Round(Art.Marker, Art.Ink);
            Gold.hover.background = Round(Color.white, Art.Red);
            Title = Label(42, Art.Marker, TextAnchor.MiddleCenter, FontStyle.Bold);
            Head = Label(22, Art.Red, TextAnchor.UpperLeft, FontStyle.Bold);
            Text = Label(17, Art.Ink);
            Small = Label(15, Art.Ink);
            Center = Label(20, Art.Ink, TextAnchor.MiddleCenter);
            White = Label(18, Color.white, TextAnchor.MiddleCenter);
        }
        float k = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        width = Screen.width / k;
    }

    public static bool Btn(Rect r, string text, bool enabled = true, bool gold = false)
    {
        var old = GUI.color;
        if (!enabled) GUI.color = new Color(1, 1, 1, 0.45f);
        bool hit = GUI.Button(r, text, gold ? Gold : Button);
        GUI.color = old;
        if (hit && enabled) Sfx.Tone(520, 780, 0.07f);
        return hit && enabled;
    }

    public static void Box(Rect r, GUIStyle s, string text = "") => GUI.Box(r, text, s);
}
