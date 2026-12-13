using System;
using UnityEngine;

// Ответ не выбирают из списка: его выставляют руками. У каждой величины свой инструмент со своим движением.
public static class AnswerTool
{
    public enum Kind { Stopwatch, Tape, Speedometer, Pedal, Slingshot, Battery, Crank, Scales, Pie, Hammer }

    public static Kind Of(string unit)
    {
        switch (unit)
        {
            case "с": case "ч": case "мин": return Kind.Stopwatch;
            case "м": case "км": return Kind.Tape;
            case "м/с": case "км/ч": return Kind.Speedometer;
            case "м/с²": return Kind.Pedal;
            case "Н": return Kind.Slingshot;
            case "Дж": case "кДж": return Kind.Battery;
            case "Вт": case "л.с.": return Kind.Crank;
            case "кг": return Kind.Scales;
            case "Н·с": case "кг·м/с": return Kind.Hammer;
            default: return Kind.Pie;
        }
    }

    public static double Value { get; private set; }
    public static string Unit { get; private set; } = "";
    public static double Max { get; private set; } = 10;
    public static double Snap { get; private set; } = .1;
    static Kind kind;
    static bool drag;
    static float lastAngle;
    static double pumping;

    static double Nice(double v)
    {
        double p = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(1e-9, v))));
        double m = v / p;
        return (m <= 1 ? 1 : m <= 2 ? 2 : m <= 2.5 ? 2.5 : m <= 5 ? 5 : 10) * p;
    }

    // Шкала с запасом, и запас каждый раз разный — по положению стрелки ответ не угадать.
    public static void Reset(string unit, double answer, int seed)
    {
        Unit = unit; kind = Of(unit);
        double a = Math.Abs(answer) < 1e-9 ? 5 : Math.Abs(answer);
        Max = Nice(a * (1.6 + (seed % 5) * .45));
        Snap = Nice(a / 200);
        Value = 0; drag = false; pumping = 0;
    }

    public static void Set(double v) => Value = Math.Round(Math.Max(-Max, Math.Min(Max, v)) / Snap) * Snap;
    static void Fill(Rect r, Color c) => Lab.Fill(r, c);
    static void Text(float x, float y, string s, Color c, int size = 15) =>
        GUI.Label(new Rect(x - 300, y - 14, 600, 28), $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{s}</color>", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = size, richText = true, fontStyle = FontStyle.Bold });
    static void Line(float x1, float y1, float x2, float y2, float th, Color c)
    {
        var m = GUI.matrix;
        float len = Mathf.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
        GUIUtility.RotateAroundPivot(Mathf.Atan2(y2 - y1, x2 - x1) * Mathf.Rad2Deg, new Vector2(x1, y1));
        Fill(new Rect(x1, y1 - th / 2, len, th), c);
        GUI.matrix = m;
    }
    static Texture2D dot;
    static void Disc(float x, float y, float d, Color c)
    {
        if (dot == null)
        {
            dot = new Texture2D(64, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < 64; i++) for (int j = 0; j < 64; j++)
                dot.SetPixel(i, j, new Color(1, 1, 1, Mathf.Clamp01(32 - Vector2.Distance(new Vector2(i + .5f, j + .5f), new Vector2(32, 32)))));
            dot.Apply();
        }
        var old = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(x - d / 2, y - d / 2, d, d), dot); GUI.color = old;
    }

    static bool Grab(Rect zone)
    {
        var e = Event.current;
        if (e.type == EventType.MouseDown && zone.Contains(e.mousePosition)) { drag = true; lastAngle = float.NaN; }
        if (e.rawType == EventType.MouseUp) drag = false;
        return drag;
    }

    public static string Hint
    {
        get
        {
            switch (kind)
            {
                case Kind.Stopwatch: return "Секундомер: крути стрелку мышью. Полный круг — вся шкала.";
                case Kind.Tape: return "Рулетка: тяни человечка и разматывай ленту до нужного расстояния.";
                case Kind.Speedometer: return "Спидометр: поверни стрелку на нужную скорость.";
                case Kind.Pedal: return "Педаль газа: тяни вверх — ускорение растёт.";
                case Kind.Slingshot: return "Рогатка силы: оттяни груз — чем дальше, тем больше сила.";
                case Kind.Battery: return "Насос энергии: держи кнопку насоса. Кнопки ± подправят заряд.";
                case Kind.Crank: return "Ворот мотора: крути рукоятку по кругу, каждый оборот добавляет мощность.";
                case Kind.Scales: return "Весы: клади гири на чашу, лишнее снимай.";
                case Kind.Hammer: return "Молот: каждый удар даёт порцию импульса — крупную, среднюю или мелкую.";
                default: return "Круг долей: закрась нужную часть, крутя мышью.";
            }
        }
    }

    public static void Draw(Rect r)
    {
        var e = Event.current;
        float cx = r.center.x, cy = r.center.y;
        double share = Max <= 0 ? 0 : Math.Abs(Value) / Max;
        float sign = Value < 0 ? -1 : 1;
        Fill(r, Art.Paper);
        switch (kind)
        {
            case Kind.Stopwatch:
            case Kind.Speedometer:
            case Kind.Pie:
            {
                float rad = Mathf.Min(r.height * .46f, 80);
                float from = kind == Kind.Speedometer ? -135 : 0, sweep = kind == Kind.Speedometer ? 270 : 360;
                Disc(cx, cy, rad * 2 + 10, Art.Ink); Disc(cx, cy, rad * 2, Color.white);
                Vector2 At(float deg, float len) => new Vector2(cx + Mathf.Sin(deg * Mathf.Deg2Rad) * len, cy - Mathf.Cos(deg * Mathf.Deg2Rad) * len);
                if (kind == Kind.Pie) for (float d = 0; d < sweep * share; d += 2) { var p = At(d, rad - 4); Line(cx, cy, p.x, p.y, 4, Art.Marker); }
                for (int i = 0; i <= 10; i++)
                {
                    var a = At(from + sweep * i / 10, rad - 10); var b = At(from + sweep * i / 10, rad - 2);
                    Line(a.x, a.y, b.x, b.y, 3, Art.Ink);
                }
                var tip = At(from + sweep * (float)share, rad - 12);
                Line(cx, cy, tip.x, tip.y, 5, Art.Red); Disc(cx, cy, 16, Art.Ink); Disc(tip.x, tip.y, 14, Art.Red);
                if (kind == Kind.Stopwatch) Fill(new Rect(cx - 9, cy - rad - 16, 18, 12), Art.Ink);
                if (Grab(new Rect(cx - rad - 20, cy - rad - 8, rad * 2 + 40, rad * 2 + 16)))
                {
                    float deg = Mathf.Atan2(e.mousePosition.x - cx, cy - e.mousePosition.y) * Mathf.Rad2Deg;
                    float u = Mathf.Repeat(deg - from, 360) / sweep;
                    if (u > 1) u = u > 1.1666f ? 0 : 1;
                    // не перескакивать через ноль, когда ведут по кругу
                    if (!float.IsNaN(lastAngle) && Mathf.Abs(u - lastAngle) > .5f) u = lastAngle > .5f ? 1 : 0;
                    lastAngle = u; Set(sign * u * Max);
                }
                Text(cx + rad + 110, cy, $"шкала до {Lab.N(Max)}", Art.Ink, 14);
                break;
            }
            case Kind.Tape:
            {
                float x0 = r.x + 50, x1 = r.xMax - 60, y = cy + 34, px = x0 + (float)share * (x1 - x0);
                Fill(new Rect(r.x + 10, y + 16, r.width - 20, 6), Art.Wood);
                Fill(new Rect(x0, y + 4, px - x0, 10), Art.Marker);
                for (int i = 0; i <= 10; i++) { float tx = x0 + (x1 - x0) * i / 10; Fill(new Rect(tx, y + 22, 2, 8), Art.Ink); Text(tx, y + 40, Lab.N(Max * i / 10), Art.Ink, 12); }
                Disc(x0, y + 8, 30, Art.Ink); Disc(x0, y + 8, 12, Art.Marker);
                float leg = Mathf.Sin((float)share * 60) * 9;
                Disc(px, y - 58, 20, Art.Ink); Line(px, y - 50, px, y - 24, 6, Art.Ink); Line(px, y - 24, px - 9 - leg, y, 5, Art.Ink); Line(px, y - 24, px + 9 + leg, y, 5, Art.Ink); Line(px, y - 42, x0 + (px - x0) * .98f, y + 6, 3, Art.Red);
                if (Grab(new Rect(r.x, y - 75, r.width, 110))) Set(sign * Mathf.Clamp01((e.mousePosition.x - x0) / (x1 - x0)) * Max);
                break;
            }
            case Kind.Pedal:
            {
                float a = (float)share * 70, px = cx - 60, py = r.yMax - 30;
                float tx = px + Mathf.Cos((10 + a) * Mathf.Deg2Rad) * 130, ty = py - Mathf.Sin((10 + a) * Mathf.Deg2Rad) * 130;
                Fill(new Rect(px - 40, py + 4, 220, 10), Art.Ink);
                Line(px, py, tx, ty, 18, Art.Red); Disc(px, py, 26, Art.Ink); Disc(tx, ty, 30, Art.Ink);
                // стрелки разгона: чем сильнее нажали, тем их больше
                for (int i = 0; i < 8; i++) { var c = i < share * 8 - .01 ? Art.Marker : new Color(0, 0, 0, .12f); float ax = cx + 100 + i * 34; Line(ax, cy - 14, ax + 18, cy, 7, c); Line(ax, cy + 14, ax + 18, cy, 7, c); }
                if (Grab(new Rect(r.x, r.y, 360 + (cx - r.x - 180), r.height))) Set(sign * Mathf.Clamp01((py - e.mousePosition.y) / 120) * Max);
                break;
            }
            case Kind.Slingshot:
            {
                float x0 = r.x + 90, y = cy, px = x0 + 40 + (float)share * (r.width - 220);
                Line(x0, y + 60, x0, y + 8, 12, Art.Wood); Line(x0, y + 8, x0 - 22, y - 40, 10, Art.Wood); Line(x0, y + 8, x0 + 22, y - 40, 10, Art.Wood);
                float thick = 8 - 5 * (float)share;
                Line(x0 - 22, y - 40, px, y, thick, Art.Red); Line(x0 + 22, y - 40, px, y, thick, Art.Red);
                Fill(new Rect(px, y - 18, 36, 36), Art.Ink);
                Text(px + 18, y + 34, "тяни", Art.Ink, 13);
                if (Grab(new Rect(r.x, y - 50, r.width, 100))) Set(sign * Mathf.Clamp01((e.mousePosition.x - x0 - 58) / (r.width - 220)) * Max);
                break;
            }
            case Kind.Battery:
            {
                var body = new Rect(cx - 190, cy - 44, 320, 88);
                Fill(new Rect(body.x - 4, body.y - 4, body.width + 8, body.height + 8), Art.Ink);
                Fill(body, Color.white); Fill(new Rect(body.xMax + 4, cy - 16, 14, 32), Art.Ink);
                Fill(new Rect(body.x, body.y, body.width * (float)share, body.height), Sc.Green);
                for (int i = 1; i < 10; i++) Fill(new Rect(body.x + body.width * i / 10, body.y, 2, 14), Art.Ink);
                var pump = new Rect(cx + 180, cy - 40, 130, 80);
                bool held = Grab(pump);
                Fill(pump, held ? Art.Marker : Art.Water); Text(pump.center.x, pump.center.y, "ДЕРЖИ НАСОС", Art.Ink, 14);
                if (e.type == EventType.Repaint)
                {
                    // разгон насоса: сначала точно, потом быстро
                    if (held) { pumping += Time.deltaTime; Set(sign * Math.Min(Max, Math.Abs(Value) + Math.Max(Snap, Max * .08 * pumping * pumping) * Math.Min(1, Time.deltaTime * 12))); }
                    else pumping = 0;
                }
                Text(body.center.x, body.yMax + 20, $"полный бак — {Lab.N(Max)}", Art.Ink, 13);
                break;
            }
            case Kind.Crank:
            {
                float rad = 62;
                float turn = (float)(share * 4 * Math.PI * 2);
                Disc(cx, cy, rad * 2, Art.Wood); Disc(cx, cy, rad * 2 - 24, Art.Paper); Disc(cx, cy, 24, Art.Ink);
                float hx = cx + Mathf.Sin(turn) * (rad - 4), hy = cy - Mathf.Cos(turn) * (rad - 4);
                Line(cx, cy, hx, hy, 10, Art.Ink); Disc(hx, hy, 30, Art.Red);
                // лампа разгорается вместе с мощностью
                Disc(cx + 190, cy - 8, 56 + 30 * (float)share, new Color(1, .85f, .2f, .15f + .35f * (float)share)); Disc(cx + 190, cy - 8, 50, Color.Lerp(Color.gray, Art.Marker, (float)share)); Fill(new Rect(cx + 178, cy + 18, 24, 18), Art.Ink);
                if (Grab(new Rect(cx - rad - 20, cy - rad - 20, rad * 2 + 40, rad * 2 + 40)) && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown))
                {
                    float deg = Mathf.Atan2(e.mousePosition.x - cx, cy - e.mousePosition.y) * Mathf.Rad2Deg;
                    if (!float.IsNaN(lastAngle)) Set(sign * Math.Max(0, Math.Abs(Value) + Mathf.DeltaAngle(lastAngle, deg) / 1440 * Max));
                    lastAngle = deg;
                }
                break;
            }
            case Kind.Scales:
            case Kind.Hammer:
            {
                double unit = Nice(Max / 12);
                var parts = new[] { unit, unit / 10, Snap };
                var names = kind == Kind.Scales ? new[] { "гиря", "гирька", "крошка" } : new[] { "сильный удар", "удар", "щелчок" };
                for (int i = 0; i < 3; i++)
                {
                    float y = r.y + 14 + i * 46;
                    if (Ui.Btn(new Rect(r.x + 16, y, 190, 40), $"{names[i]} +{Lab.N(parts[i])}")) { Set(sign * (Math.Abs(Value) + parts[i])); Sfx.Tone(160 + i * 160, 90, .12f); pumping = Time.time; }
                    if (Ui.Btn(new Rect(r.x + 212, y, 60, 40), "−")) Set(sign * Math.Max(0, Math.Abs(Value) - parts[i]));
                }
                float kick = Mathf.Max(0, 1 - (Time.time - (float)pumping) * 4);
                if (kind == Kind.Scales)
                {
                    float y = cy + 20 + 24 * (float)share;
                    Line(cx + 40, cy + 50 - 24 * (float)share, cx + 320, y - 20 + 24 * (float)share, 8, Art.Wood);
                    Disc(cx + 180, cy + 44, 20, Art.Ink); Fill(new Rect(cx + 176, cy + 44, 8, 30), Art.Ink);
                    int heap = (int)Math.Min(12, Math.Round(share * Max / unit));
                    for (int i = 0; i < heap; i++) Fill(new Rect(cx + 270 + (i % 3) * 24, y - 34 - i / 3 * 22, 22, 20), Art.Ink);
                }
                else
                {
                    float a = -60 + 75 * kick;
                    float hx = cx + 90 + Mathf.Sin(a * Mathf.Deg2Rad) * 100, hy = cy + 50 - Mathf.Cos(a * Mathf.Deg2Rad) * 100;
                    Line(cx + 90, cy + 50, hx, hy, 9, Art.Wood); Fill(new Rect(hx - 22, hy - 16, 44, 32), Art.Ink);
                    float ball = cx + 180 + (float)share * 140 - 30 * kick;
                    Disc(ball, cy + 34, 40, Art.Red); Line(ball + 26, cy + 34, ball + 26 + 90 * (float)share, cy + 34, 7, Art.Ink);
                    Fill(new Rect(cx + 60, cy + 56, 340, 5), Art.Ink);
                }
                break;
            }
        }

        // общая для всех инструментов строка: значение, точная подстройка, знак
        float by = r.yMax + 6;
        if (Ui.Btn(new Rect(r.x, by, 56, 36), "−")) Set(Value - Snap);
        Fill(new Rect(r.x + 62, by, 210, 36), Color.white);
        Text(r.x + 167, by + 18, $"{Value.ToString("0.#####").Replace('.', ',')} {Unit}", Art.Ink, 20);
        if (Ui.Btn(new Rect(r.x + 278, by, 56, 36), "+")) Set(Value + Snap);
        if (Ui.Btn(new Rect(r.x + 340, by, 64, 36), "±")) Value = -Value;
    }
}
