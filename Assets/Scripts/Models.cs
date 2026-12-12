using UnityEngine;

// Модели из примитивов: Учитель и восемь артефактов. Всё своё, без чужих ассетов.
public static class Models
{
    static readonly Color Suit = new Color(0.20f, 0.33f, 0.30f);
    static readonly Color Grey = new Color(0.75f, 0.75f, 0.78f);
    static readonly Color Black = new Color(0.07f, 0.07f, 0.09f);
    public static readonly Color Gold = new Color(1.0f, 0.76f, 0.22f);

    // Учитель: мантия, галстук, седина, очки, усы, академическая шапочка и указка.
    public static Transform Teacher(Transform parent, Vector3 feet)
    {
        var t = Art.Group(parent, "Teacher", feet);
        Art.Box(t, new Vector3(-0.14f, 0.2f, 0), new Vector3(0.16f, 0.42f, 0.18f), Black);
        Art.Box(t, new Vector3(0.14f, 0.2f, 0), new Vector3(0.16f, 0.42f, 0.18f), Black);
        Art.Box(t, new Vector3(0, 0.72f, 0), new Vector3(0.58f, 0.68f, 0.34f), Suit);
        Art.Box(t, new Vector3(0, 0.88f, -0.18f), new Vector3(0.18f, 0.3f, 0.02f), Color.white);
        Art.Box(t, new Vector3(0, 0.82f, -0.20f), new Vector3(0.07f, 0.34f, 0.02f), Art.Red);
        Art.Ball(t, new Vector3(0, 1.34f, 0), 0.52f, Art.Skin);
        Art.Ball(t, new Vector3(-0.23f, 1.36f, 0), 0.2f, Grey);
        Art.Ball(t, new Vector3(0.23f, 1.36f, 0), 0.2f, Grey);
        foreach (float x in new[] { -0.11f, 0.11f })
        {
            Art.Box(t, new Vector3(x, 1.45f, -0.26f), new Vector3(0.19f, 0.03f, 0.02f), Black);
            Art.Box(t, new Vector3(x, 1.31f, -0.26f), new Vector3(0.19f, 0.03f, 0.02f), Black);
            Art.Box(t, new Vector3(x - 0.085f, 1.38f, -0.26f), new Vector3(0.025f, 0.15f, 0.02f), Black);
            Art.Box(t, new Vector3(x + 0.085f, 1.38f, -0.26f), new Vector3(0.025f, 0.15f, 0.02f), Black);
            Art.Ball(t, new Vector3(x, 1.38f, -0.25f), 0.05f, Black);
        }
        Art.Box(t, new Vector3(0, 1.38f, -0.26f), new Vector3(0.05f, 0.025f, 0.02f), Black);
        Art.Box(t, new Vector3(0, 1.22f, -0.25f), new Vector3(0.22f, 0.06f, 0.05f), Grey);
        Art.Box(t, new Vector3(0, 1.6f, 0), new Vector3(0.36f, 0.12f, 0.36f), Black);
        var cap = Art.Box(t, new Vector3(0, 1.69f, 0), new Vector3(0.7f, 0.05f, 0.55f), Black);
        cap.transform.localRotation = Quaternion.Euler(-10, 0, 0);
        Art.Bar(t, new Vector3(0.2f, 1.7f, -0.2f), new Vector3(0.36f, 1.45f, -0.28f), 0.03f, Gold);
        var arm = Art.Group(t, "Arm", new Vector3(-0.3f, 0.95f, -0.1f));
        Art.Bar(arm, Vector3.zero, new Vector3(-0.35f, -0.1f, 0), 0.13f, Suit);
        Art.Ball(arm, new Vector3(-0.38f, -0.11f, 0), 0.14f, Art.Skin);
        Art.Bar(arm, new Vector3(-0.38f, -0.11f, 0), new Vector3(-0.95f, 0.45f, 0), 0.045f, Art.Wood);
        Art.Bar(t, new Vector3(0.3f, 0.95f, 0), new Vector3(0.42f, 0.55f, 0), 0.13f, Suit);
        Art.Label(t, new Vector3(0, 2.05f, -0.2f), "Учитель", 0.3f, Art.Red);
        return t;
    }

    public static void Animate(Transform teacher, bool talking)
    {
        var arm = teacher.Find("Arm");
        arm.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * (talking ? 7 : 1.5f)) * (talking ? 14 : 4));
    }

    static void Ring(Transform t, float r, int n, float thick, Color c, float tilt = 0)
    {
        var ring = Art.Group(t, "Ring");
        ring.localRotation = Quaternion.Euler(tilt, 0, 0);
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
            Art.Bar(ring, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r), new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r), thick, c);
        }
    }

    // index — номер раздела; не полученный артефакт виден тёмным силуэтом.
    public static Transform Artifact(Transform parent, int index, Vector3 pos, bool earned)
    {
        var t = Art.Group(parent, "Artifact" + index, pos);
        var dim = new Color(0.22f, 0.23f, 0.30f);
        Color gold = earned ? Gold : dim, red = earned ? Art.Red : dim, blue = earned ? Art.Water : dim,
              light = earned ? Art.Paper : dim, green = earned ? new Color(0.25f, 0.75f, 0.45f) : dim;
        switch (index)
        {
            case 0: // компас
                Ring(t, 0.55f, 16, 0.12f, gold);
                Art.Bar(t, Vector3.zero, new Vector3(0.22f, 0.4f, -0.1f), 0.1f, red);
                Art.Bar(t, Vector3.zero, new Vector3(-0.22f, -0.4f, -0.1f), 0.1f, light);
                Art.Ball(t, new Vector3(0, 0, -0.14f), 0.18f, gold);
                break;
            case 1: // молот
                Art.Bar(t, new Vector3(-0.35f, -0.55f), new Vector3(0.15f, 0.2f), 0.14f, earned ? Art.Wood : dim);
                var head = Art.Box(t, new Vector3(0.22f, 0.3f, 0), new Vector3(0.7f, 0.38f, 0.38f), earned ? Art.Line : dim);
                head.transform.localRotation = Quaternion.Euler(0, 0, -34);
                Art.Ball(t, new Vector3(0.22f, 0.3f, -0.22f), 0.14f, gold);
                break;
            case 2: // кремень
                for (int i = 0; i < 5; i++)
                {
                    var s = Art.Box(t, new Vector3(Mathf.Sin(i * 2.4f) * 0.16f, (i - 2) * 0.17f, 0), Vector3.one * (0.5f - Mathf.Abs(i - 2) * 0.1f), i % 2 == 0 ? red : gold);
                    s.transform.localRotation = Quaternion.Euler(30 + i * 20, i * 37, 45);
                }
                break;
            case 3: // узел
                Ring(t, 0.45f, 14, 0.1f, gold);
                Ring(t, 0.45f, 14, 0.1f, green, 65);
                Ring(t, 0.45f, 14, 0.1f, red, -65);
                break;
            case 4: // сердце-пружина
                Art.Ball(t, new Vector3(-0.2f, 0.22f, 0), 0.52f, red);
                Art.Ball(t, new Vector3(0.2f, 0.22f, 0), 0.52f, red);
                Art.Box(t, new Vector3(0, 0.02f, 0), new Vector3(0.46f, 0.46f, 0.4f), red).transform.localRotation = Quaternion.Euler(0, 0, 45);
                for (int i = 0; i < 6; i++)
                    Art.Bar(t, new Vector3(i % 2 == 0 ? -0.2f : 0.2f, -0.3f - i * 0.07f), new Vector3(i % 2 == 0 ? 0.2f : -0.2f, -0.37f - i * 0.07f), 0.05f, gold);
                break;
            case 5: // две сферы
                Art.Ball(t, new Vector3(-0.32f, 0, 0), 0.56f, blue);
                Art.Ball(t, new Vector3(0.36f, 0.05f, 0), 0.4f, gold);
                Ring(t, 0.7f, 18, 0.04f, light, 70);
                break;
            case 6: // точка опоры
                for (int i = 0; i < 5; i++) Art.Box(t, new Vector3(0, -0.45f + i * 0.1f, 0), new Vector3(0.6f - i * 0.12f, 0.1f, 0.3f), gold);
                Art.Bar(t, new Vector3(-0.65f, 0.25f), new Vector3(0.65f, 0.05f), 0.09f, light);
                Art.Ball(t, new Vector3(-0.55f, 0.45f, 0), 0.26f, red);
                Art.Ball(t, new Vector3(0.5f, 0.24f, 0), 0.2f, blue);
                break;
            default: // корона
                Art.Box(t, new Vector3(0, -0.2f, 0), new Vector3(0.95f, 0.22f, 0.4f), gold);
                for (int i = -2; i <= 2; i++)
                {
                    float h = i % 2 == 0 ? 0.5f : 0.3f;
                    Art.Bar(t, new Vector3(i * 0.21f, -0.1f), new Vector3(i * 0.23f, h - 0.1f), 0.11f, gold);
                    Art.Ball(t, new Vector3(i * 0.23f, h - 0.05f, 0), 0.16f, i % 2 == 0 ? blue : red);
                }
                break;
        }
        return t;
    }
}
