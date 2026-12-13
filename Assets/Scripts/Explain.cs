using System;
using System.Collections.Generic;
using UnityEngine;

// Объяснение показом. Создаётся только по нажатию кнопки, из чисел и сцены той задачи, что открыта.
public class Explain
{
    enum View { Given, Graph, Forces, Energy, Momentum, Formula, Result }
    class Page { public View view; public string head; public int step; }

    readonly Stories.Story story;
    readonly double[] values;
    readonly Scene2D scene;
    readonly List<Page> pages = new List<Page>();
    int page;
    float since;

    public int Pages => pages.Count;
    public void Go(int p) { page = Mathf.Clamp(p, 0, pages.Count - 1); since = Time.time; Sfx.Tone(400 + 80 * page, 700 + 80 * page, .12f); }

    public Explain(Stories.Story story, double[] values)
    {
        this.story = story; this.values = values;
        scene = story.scene(values);
        pages.Add(new Page { view = View.Given, head = "Что нам дано" });
        for (int i = 0; i < story.steps.Length; i++)
        {
            var q = story.steps[i];
            var visual = VisualFor(story.id, q.unit);
            if (visual != View.Formula) pages.Add(new Page { view = visual, head = "Смотри, что происходит: " + q.ask.TrimEnd('?'), step = i });
            pages.Add(new Page { view = View.Formula, head = "Считаем: " + q.ask, step = i });
        }
        pages.Add(new Page { view = View.Result, head = "Что получилось" });
        since = Time.time;
    }

    static View VisualFor(string id, string unit)
    {
        int chapter = int.Parse(id.Split('.')[0]);
        if (unit == "Дж" || unit == "кДж" || unit == "Вт" || unit == "л.с." || unit == "%") return View.Energy;
        if (chapter == 7) return View.Momentum;
        if (chapter == 4 && (unit == "Н" || unit == "кг" || unit == "")) return View.Forces;
        return View.Graph;
    }

    // ---------- рисование ----------
    static void Fill(Rect r, Color c) => Lab.Fill(r, c);
    static void Text(float x, float y, string s, Color c, int size = 16, float width = 700) =>
        GUI.Label(new Rect(x - width / 2, y - 40, width, 80), $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{s}</color>", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = size, richText = true, wordWrap = true });
    static void Line(float x1, float y1, float x2, float y2, float th, Color c)
    {
        var m = GUI.matrix;
        float len = Mathf.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
        GUIUtility.RotateAroundPivot(Mathf.Atan2(y2 - y1, x2 - x1) * Mathf.Rad2Deg, new Vector2(x1, y1));
        Fill(new Rect(x1, y1 - th / 2, len, th), c);
        GUI.matrix = m;
    }
    static void Arrow(float x, float y, float dx, float dy, Color c, float th = 8)
    {
        float l = Mathf.Sqrt(dx * dx + dy * dy);
        if (l < 3) return;
        float ux = dx / l, uy = dy / l, ex = x + dx, ey = y + dy;
        Line(x, y, ex, ey, th, c);
        Line(ex, ey, ex - ux * 18 - uy * 11, ey - uy * 18 + ux * 11, th, c);
        Line(ex, ey, ex - ux * 18 + uy * 11, ey - uy * 18 - ux * 11, th, c);
    }
    static string Num(double v) => (Math.Abs(v) >= 100 ? Math.Round(v).ToString("0") : Math.Abs(v) >= 1 ? Math.Round(v, 2).ToString("0.##") : v.ToString("0.#####")).Replace('.', ',');

    public void Draw(Rect r, Action close)
    {
        var p = pages[page];
        float k = Time.time - since;
        Fill(r, Art.Paper);
        Fill(new Rect(r.x, r.y, r.width, 44), Art.Ink);
        Text(r.center.x, r.y + 22, $"<b>{p.head}</b>", Color.white, 18, r.width - 20);
        var a = new Rect(r.x + 10, r.y + 52, r.width - 20, r.height - 110);
        switch (p.view)
        {
            case View.Given: Given(a, k); break;
            case View.Graph: Graph(a, k, story.steps[p.step]); break;
            case View.Forces: Forces(a, k, story.steps[p.step]); break;
            case View.Energy: Energy(a, k, story.steps[p.step]); break;
            case View.Momentum: Momentum(a, k); break;
            case View.Formula: Formula(a, k, story.steps[p.step]); break;
            case View.Result:
                for (int i = 0; i < story.steps.Length; i++)
                    if (k > i * .5f) Text(a.center.x, a.y + 40 + i * 48, $"✓ {story.steps[i].ask}  <b>{Num(story.steps[i].f(values))} {story.steps[i].unit}</b>", Art.Ink, 18, a.width);
                if (k > story.steps.Length * .5f) Text(a.center.x, a.yMax - 40, "Главная мысль: " + story.idea, Art.Red, 18, a.width);
                break;
        }
        float by = r.yMax - 48;
        if (Ui.Btn(new Rect(r.x + 10, by, 130, 40), "◀ назад", page > 0)) Go(page - 1);
        if (Ui.Btn(new Rect(r.x + 148, by, 130, 40), "ещё раз ↻")) since = Time.time;
        if (page < pages.Count - 1) { if (Ui.Btn(new Rect(r.x + 286, by, 150, 40), "дальше ▶", true, true)) Go(page + 1); }
        Text(r.x + 500, by + 20, $"{page + 1} / {pages.Count}", Art.Ink, 15, 80);
        if (Ui.Btn(new Rect(r.xMax - 190, by, 180, 40), "Закрыть показ")) close();
    }

    // Величины задачи прилетают по одной.
    void Given(Rect a, float k)
    {
        for (int i = 0; i < story.vars.Length; i++)
        {
            float u = Mathf.Clamp01((k - i * .6f) * 2);
            if (u <= 0) continue;
            float y = a.y + 20 + i * 54;
            var chip = new Rect(Mathf.Lerp(a.xMax, a.center.x - 210, u), y, 420, 44);
            Fill(chip, i % 2 == 0 ? Art.Marker : Art.Water);
            Text(chip.center.x, chip.center.y, $"{story.vars[i].name}:  <b>{Num(values[i])} {story.vars[i].unit}</b>", Art.Ink, 19, 420);
        }
        if (k > story.vars.Length * .6f + .3f) Text(a.center.x, a.yMax - 30, "Идея решения: " + story.idea, Art.Red, 18, a.width);
    }

    // Графики движения, построенные из сцены этой задачи: растут вместе с движением.
    void Graph(Rect a, float k, Stories.Step q)
    {
        float u = Mathf.Clamp01(k / 3.5f);
        var actors = scene.actors;
        bool speed = q.unit == "м/с²" || q.unit == "м/с" || q.unit == "км/ч" || q.unit == "Н" || q.unit == "";
        const int n = 80;
        double Value(Scene2D.Actor act, int i)
        {
            double t = scene.T * i / n;
            if (!speed) return scene.vertical && story.id.StartsWith("2.8") ? act.y(t) : act.x(t);
            // узкое окно внутрь отрезка движения: на краях значения не «смазываются»
            double h = scene.T * 1e-4, t0 = Math.Max(0, Math.Min(t, scene.T - h) - h / 2), t1 = t0 + h;
            double vx = (act.x(t1) - act.x(t0)) / (t1 - t0), vy = (act.y(t1) - act.y(t0)) / (t1 - t0);
            return Math.Abs(vy) > Math.Abs(vx) ? Math.Abs(vy) : Math.Abs(vx);
        }
        double lo = 0, hi = 1e-9;
        foreach (var act in actors) for (int i = 0; i <= n; i++) { var v = Value(act, i); if (double.IsNaN(v) || double.IsInfinity(v)) continue; lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
        float left = a.x + 70, right = a.xMax - 200, top = a.y + 24, bottom = a.yMax - 34;
        float X(int i) => Mathf.Lerp(left, right, (float)i / n);
        float Y(double v) => Mathf.Lerp(bottom, top, (float)((v - lo) / (hi - lo)));
        Line(left, Y(0), right + 20, Y(0), 3, Art.Ink); Line(left, bottom, left, top - 14, 3, Art.Ink);
        Text(left + 60, top - 12, speed ? $"скорость, {scene.du}/{scene.tu}" : $"путь, {scene.du}", Art.Ink, 14, 200);
        Text(right + 30, Y(0) + 16, $"время, {scene.tu}", Art.Ink, 14, 160);
        Text(left - 34, Y(hi), Num(hi), Art.Ink, 13, 70);
        Text(right, bottom + 18, Num(scene.T), Art.Ink, 13, 90);
        var colors = new[] { Art.Red, Art.Water, Sc.Green };
        int last = (int)(u * n);
        for (int j = 0; j < actors.Count && j < 3; j++)
        {
            // под графиком скорости закрашивается площадь — это и есть путь
            if (speed && j == 0) for (int i = 0; i < last; i++) { var v = Value(actors[j], i); Fill(new Rect(X(i), Mathf.Min(Y(v), Y(0)), (right - left) / n + 1, Mathf.Abs(Y(0) - Y(v))), new Color(1, .8f, .2f, .35f)); }
            for (int i = 1; i <= last; i++) Line(X(i - 1), Y(Value(actors[j], i - 1)), X(i), Y(Value(actors[j], i)), 5, colors[j]);
            if (last > 0) Fill(new Rect(X(last) - 6, Y(Value(actors[j], last)) - 6, 12, 12), colors[j]);
            Fill(new Rect(a.xMax - 180, a.y + 30 + j * 56, 16, 16), colors[j]);
            Text(a.xMax - 90, a.y + 38 + j * 56, $"{actors[j].name}\n<b>{Num(Value(actors[j], last))}</b>", Art.Ink, 14, 140);
        }
        string lesson = !speed ? "Чем круче линия, тем больше скорость. Высота линии — пройденный путь."
            : q.unit == "м/с²" || q.unit == "Н" || q.unit == "" ? "Наклон линии скорости — это ускорение." : "Жёлтая площадь под скоростью — это пройденный путь.";
        Text(a.center.x, a.yMax - 6, lesson, Art.Red, 15, a.width);
    }

    // Силы появляются по одной: сначала тело, потом что на него действует.
    void Forces(Rect a, float k, Stories.Step q)
    {
        float cx = a.center.x, cy = a.center.y + 10, slide = Mathf.Sin(Mathf.Min(k, 8) * .9f) * 20;
        Fill(new Rect(a.x + 40, cy + 40, a.width - 80, 6), Art.Wood);
        Fill(new Rect(cx - 50 + slide, cy - 40, 100, 80), Art.Red);
        float Grow(float from) => Mathf.Clamp01((k - from) * 1.6f);
        if (story.id == "4.23")
        {
            double f2 = q.f(values);
            float s = 120f / (float)Math.Max(values[2], f2);
            Arrow(cx, cy, (float)values[2] * s * Grow(.3f), 0, Art.Ink);
            Arrow(cx, cy, 0, -(float)f2 * s * Grow(1.3f), Sc.Green);
            Arrow(cx, cy, (float)values[2] * s * Grow(2.6f), -(float)f2 * s * Grow(2.6f), Art.Marker);
            Text(cx + 160, cy + 16, "F₁", Art.Ink, 18, 60); Text(cx - 30, cy - 120, "F₂ = ?", Sc.Green, 18, 90);
            if (k > 3) Text(cx + 190, cy - 100, "общая F = m·a\n(диагональ)", Art.Ink, 16, 220);
            return;
        }
        if (k > .3f) { Arrow(cx, cy + 6, 0, 70 * Grow(.3f), Art.Ink); Text(cx + 60, cy + 74, "тяжесть mg", Art.Ink, 15, 130); }
        if (k > 1.1f) { Arrow(cx, cy - 6, 0, -90 * Grow(1.1f), Sc.Green); Text(cx + 64, cy - 96, "опора N", Sc.Green, 15, 120); }
        bool brake = story.id == "4.24" || story.id.StartsWith("4.5");
        if (k > 2)
        {
            Arrow(cx + (brake ? -55 : 55), cy + 12, (brake ? -170 : 170) * Grow(2), 0, Art.Marker, 10);
            Text(cx + (brake ? -200 : 200), cy - 12, brake ? "трение (тормозит)" : "сила тяги", Art.Ink, 16, 190);
        }
        if (k > 3) Text(a.center.x, a.y + 12, "Вверх и вниз силы гасят друг друга. Движение меняет только горизонтальная: F = m·a", Art.Red, 16, a.width);
    }

    // Энергия «переливается» из одного сосуда в другой.
    void Energy(Rect a, float k, Stories.Step q)
    {
        float u = Mathf.Clamp01(k / 3f);
        string from = "работа силы", to = "движение (Eк)";
        switch (story.id)
        {
            case "6.19": from = "порох"; to = "Eк пули"; break;
            case "6.20": from = "Eк капли"; to = "скорость"; break;
            case "6.28": case "6.29": from = "Eк тела"; to = "тепло от трения"; break;
            case "6.35": case "6.41": from = "высота (Eп)"; to = "скорость (Eк)"; break;
            case "6.48": case "6.55": from = "сжатие / натяжение"; to = "запас энергии"; break;
            case "6.64": case "6.68": from = "мотор / мышцы"; to = "высота (Eп)"; break;
            case "6.70": from = "затрачено"; to = "полезная работа"; break;
        }
        float share = story.id == "6.70" ? (float)(values[0] * 10 * values[1] / values[3]) : 1;
        var left = new Rect(a.x + 90, a.y + 30, 130, a.height - 70);
        var right = new Rect(a.xMax - 220, a.y + 30, 130, a.height - 70);
        foreach (var c in new[] { left, right }) { Fill(new Rect(c.x - 4, c.y, c.width + 8, c.height + 4), Art.Ink); Fill(c, Color.white); }
        Fill(new Rect(left.x, left.yMax - left.height * (1 - u), left.width, left.height * (1 - u)), Art.Marker);
        Fill(new Rect(right.x, right.yMax - right.height * u * share, right.width, right.height * u * share), Sc.Green);
        if (u < 1) for (int i = 0; i < 9; i++)
        {
            float s = Mathf.Repeat(k * .9f + i / 9f, 1);
            Fill(new Rect(Mathf.Lerp(left.xMax, right.x, s), a.center.y - 40 * Mathf.Sin(s * Mathf.PI) + (share < 1 && i % 3 == 0 ? 90 * s * s : 0), 14, 14), share < 1 && i % 3 == 0 ? Art.Red : Art.Marker);
        }
        if (share < 1) Text(a.center.x, a.center.y + 80, "часть уходит в потери", Art.Red, 15, 260);
        Text(left.center.x, a.yMax - 18, from, Art.Ink, 17, 220);
        Text(right.center.x, a.yMax - 18, to, Art.Ink, 17, 220);
        if (q.unit == "Вт" || q.unit == "л.с.") Text(a.center.x, a.y + 16, $"Мощность — это сколько переливается за 1 секунду: секунда {Num(Math.Floor(u * scene.T))} из {Num(scene.T)}", Art.Ink, 16, a.width);
    }

    // Толчок: два тела разлетаются, стрелки импульса равны и противоположны.
    void Momentum(Rect a, float k)
    {
        float cx = a.center.x, y = a.center.y + 30, u = Mathf.Clamp01((k - 1.2f) / 2f);
        bool hit = story.id == "7.8";
        Fill(new Rect(a.x + 20, y + 34, a.width - 40, 6), Art.Wood);
        if (story.id == "7.10" || story.id == "7.17")
        {
            // мяч падает на пол и отскакивает: стрелка импульса разворачивается вверх
            float floor = a.yMax - 30, fall = Mathf.Clamp01(k / 1.5f), rise = Mathf.Clamp01((k - 1.8f) / 1.5f);
            float by = k < 1.5f ? Mathf.Lerp(a.y + 110, floor - 22, fall * fall) : Mathf.Lerp(floor - 22, a.y + 150, 1 - (1 - rise) * (1 - rise));
            Fill(new Rect(a.x + 20, floor, a.width - 40, 6), Art.Wood);
            Fill(new Rect(cx - 22, by - 22, 44, 44), Art.Red);
            if (k < 1.5f) Arrow(cx + 60, by - 50, 0, 90, Art.Water);
            if (k > 1.8f) Arrow(cx + 60, by + 40, 0, -75, Sc.Green);
            if (k > 1.5f && k < 2.2f) Text(cx - 120, floor - 30, "УДАР!", Art.Red, 28, 200);
            Text(a.center.x, a.y + 20, "Пол разворачивает импульс: вниз был mv, вверх стал mu. Изменение = mv + mu = F·Δt", Art.Ink, 16, a.width);
            return;
        }
        if (hit)
        {
            // до удара — в одну сторону, после — в другую
            float before = Mathf.Clamp01(k / 1.5f), after = Mathf.Clamp01((k - 1.8f) / 1.5f);
            float bx = k < 1.5f ? Mathf.Lerp(cx - 260, cx, before) : Mathf.Lerp(cx, cx - 220, after);
            Fill(new Rect(cx + 34, y - 60, 22, 94), Art.Ink);
            Fill(new Rect(bx - 30, y - 26, 60, 60), Art.Red);
            if (k < 1.5f) Arrow(bx - 30, y - 50, 110, 0, Art.Water);
            if (k > 1.8f) Arrow(bx + 30, y - 50, -110, 0, Sc.Green);
            if (k > 1.5f && k < 2.2f) Text(cx, y - 100, "УДАР!", Art.Red, 28, 200);
            Text(a.center.x, a.y + 20, "Удар разворачивает импульс: изменение импульса = сила × время удара (F·Δt)", Art.Ink, 16, a.width);
            return;
        }
        float d = u * 230;
        Fill(new Rect(cx - 70 - d * .45f, y - 40, 70, 74), Art.Red);
        Fill(new Rect(cx + d, y - 8, 42, 42), Art.Water);
        if (k > 1.2f) { Arrow(cx - 40 - d * .45f, y - 70, -130, 0, Art.Red); Arrow(cx + 20 + d, y - 40, 130, 0, Art.Water); }
        Text(cx - 80 - d * .45f, y + 58, story.id.StartsWith("7.6") && story.id != "7.63" ? "ракета (тяжёлая, медленная)" : "бросающий (тяжёлый, медленный)", Art.Ink, 14, 260);
        Text(cx + 30 + d, y + 58, "выброшенное (лёгкое, быстрое)", Art.Ink, 14, 240);
        Text(a.center.x, a.y + 20, k < 1.2f ? "До толчка всё стоит: общий импульс равен нулю." : "После: стрелки равны и смотрят в разные стороны — в сумме по-прежнему ноль.", Art.Ink, 17, a.width);
    }

    // Формула, затем числа, затем ответ — по очереди.
    void Formula(Rect a, float k, Stories.Step q)
    {
        Text(a.center.x, a.y + 40, q.ask, Art.Ink, 20, a.width);
        if (k > .6f) { Fill(new Rect(a.center.x - 260, a.y + 90, 520, 60), Art.Marker); Text(a.center.x, a.y + 120, $"<b>{q.how}</b>", Art.Ink, 24, 520); }
        if (k > 1.8f)
        {
            var list = "";
            for (int i = 0; i < story.vars.Length; i++) list += $"{story.vars[i].name} = <b>{Num(values[i])}</b> {story.vars[i].unit}     ";
            Text(a.center.x, a.y + 188, "подставляем:  " + list, Art.Ink, 16, a.width);
        }
        if (k > 3f) Text(a.center.x, a.y + 250, $"<b>= {Num(q.f(values))} {q.unit}</b>", Art.Red, 34, a.width);
    }
}
