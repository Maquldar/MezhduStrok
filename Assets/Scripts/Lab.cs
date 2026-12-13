using System;
using System.Collections.Generic;
using UnityEngine;

// Живые опыты: величины меняются ползунками, силы видны стрелками, движение считается в реальном времени.
// Один и тот же опыт служит и уровнем аркады (с целью), и песочницей для задачи из книги.
public abstract class Lab
{
    public class Var
    {
        public string name, unit;
        public double v, min, max, step;
        public bool locked;
    }

    public readonly List<Var> vars = new List<Var>();
    public string title, task, hint, result = "";
    public bool goal;                    // есть цель (аркада); без цели — свободный опыт (задачник)
    public bool running, over, won;
    protected double t;
    public const double g = 10;

    protected Var Add(string name, string unit, double v, double min, double max, double step, bool locked = false)
    {
        min = Math.Min(min, v); max = Math.Max(max, v);
        var x = new Var { name = name, unit = unit, v = v, min = min, max = max, step = step, locked = locked };
        vars.Add(x);
        return x;
    }

    public static string N(double v) => Solver.N(v);

    public void Launch()
    {
        if (running) return;
        Reset();
        running = true; over = won = false; result = "";
        Sfx.Tone(200, 600, .2f);
    }
    public virtual void Reset() { t = 0; running = over = won = false; result = ""; }

    protected void End(bool win, string why)
    {
        running = false; over = true; won = win && goal; result = why;
        if (goal) { if (win) Sfx.Fanfare(); else Sfx.Tone(200, 70, .45f); }
    }

    public virtual void Tick(float dt)
    {
        if (!running) { Idle(dt); return; }
        // мелкими шагами, чтобы физика не зависела от частоты кадров
        for (int i = 0; i < 8 && running; i++) { t += dt / 8; Step(dt / 8); }
    }

    protected virtual void Idle(float dt) { }
    protected abstract void Step(double dt);
    public abstract void Draw(Rect r);
    // Выставить победные значения — для кнопки «показать» и автопроверки.
    public virtual void Cheat() { }
    // Автопроверка «держит штурвал», пока идёт опыт.
    public virtual void AutoDrive() { }
    // Управление во время полёта (тормоз, насос). auto — автопроверка.
    public virtual void Control(bool space, bool up, bool down) { }
    public virtual bool AutoSpace => false;
    public virtual string Keys => "";

    // ---------- рисование ----------
    static Texture2D disc;
    protected static Matrix4x4 baseM;
    public static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }
    protected static void Line(float x1, float y1, float x2, float y2, float th, Color c)
    {
        float len = Mathf.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
        if (len < .5f) return;
        var old = GUI.matrix;
        GUI.matrix = old * Matrix4x4.TRS(new Vector3(x1, y1, 0), Quaternion.Euler(0, 0, Mathf.Atan2(y2 - y1, x2 - x1) * Mathf.Rad2Deg), Vector3.one);
        Fill(new Rect(0, -th / 2, len, th), c);
        GUI.matrix = old;
    }
    protected static void Disc(float x, float y, float d, Color c)
    {
        if (disc == null)
        {
            disc = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int a = 0; a < 64; a++)
                for (int b = 0; b < 64; b++) disc.SetPixel(a, b, new Color(1, 1, 1, Mathf.Clamp01(32 - new Vector2(a - 31.5f, b - 31.5f).magnitude)));
            disc.Apply();
        }
        var old = GUI.color; GUI.color = c;
        GUI.DrawTexture(new Rect(x - d / 2, y - d / 2, d, d), disc);
        GUI.color = old;
    }
    protected static void Text(float x, float y, string s, Color c, int size = 15) =>
        GUI.Label(new Rect(x - 450, y - 11, 900, 22), $"<color=#{ColorUtility.ToHtmlStringRGB(c)}><size={size}><b>{s}</b></size></color>", Ui.Center);
    // Стрелка силы: длина растёт с величиной, но не бесконечно.
    protected static void Force(float x, float y, float dx, float dy, Color c, string label)
    {
        float len = Mathf.Sqrt(dx * dx + dy * dy);
        if (len < 2) return;
        float ux = dx / len, uy = dy / len, l = Mathf.Min(len, 120);
        float ex = x + ux * l, ey = y + uy * l;
        Line(x, y, ex, ey, 5, c);
        Line(ex, ey, ex - ux * 14 - uy * 8, ey - uy * 14 + ux * 8, 5, c);
        Line(ex, ey, ex - ux * 14 + uy * 8, ey - uy * 14 - ux * 8, 5, c);
        Text(ex + ux * 44, ey + uy * 16, label, c);
    }
    protected static float Len(double force, double reference) => force <= 0 ? 0 : 30 + 80 * Mathf.Clamp01((float)(force / Math.Max(1, reference)));
    protected static void Sky(Rect r, float ground)
    {
        for (int i = 0; i < 12; i++) Fill(new Rect(r.x, r.y + i * r.height / 12, r.width, r.height / 12 + 1), Color.Lerp(new Color(.66f, .84f, .97f), new Color(.93f, .97f, 1), i / 11f));
        Fill(new Rect(r.x, ground, r.width, r.yMax - ground), Art.Wood);
        Fill(new Rect(r.x, ground, r.width, 6), Sc.Green);
    }
    protected static void Flag(float x, float ground, string label)
    {
        Fill(new Rect(x, ground - 62, 4, 62), Art.Ink);
        Fill(new Rect(x + 4, ground - 62, 30, 18), Art.Red);
        Text(x, ground - 74, label, Art.Ink);
    }
    protected static void Zone(float x1, float x2, float ground) => Fill(new Rect(x1, ground - 8, x2 - x1, 8), Art.Marker);
}

// Машина: разгон, трение, тормоз. Режимы: «тяга», «тормози вовремя», свободное движение.
public class CarLab : Lab
{
    public enum Mode { Thrust, Brake, Free }
    readonly Mode mode;
    public double x, v, goalX, tol, goalT;
    double x2, spin;
    bool braking;
    readonly string du, tu;

    public CarLab(Mode m, string distanceUnit = "м", string timeUnit = "с") { mode = m; du = distanceUnit; tu = timeUnit; }

    public static CarLab Thrust(System.Random rng, int level)
    {
        var c = new CarLab(Mode.Thrust) { goal = true, title = "Разгон ровно к флагу" };
        double m = 2 + rng.Next(5), mu = level < 3 ? 0 : .1 * (1 + rng.Next(3)), T = 4 + rng.Next(3), a = 1 + rng.Next(1 + Math.Min(level, 4));
        double F = m * (a + mu * g);
        c.goalT = T; c.goalX = a * T * T / 2; c.tol = c.goalX * Math.Max(.02, .08 - level * .006);
        c.Add("Тяга двигателя F", "Н", 1, 0, Math.Ceiling(F * 2.2), 1);
        c.Add("Масса m", "кг", m, m, m, 1, true);
        c.Add("Коэффициент трения μ", "", mu, mu, mu, .1, true);
        c.task = $"Машина должна проехать {N(c.goalX)} м ровно за {T} с. Подбери тягу.";
        c.hint = "a = 2s / t²,  затем  F − μmg = ma";
        c.answer = F;
        return c;
    }

    public static CarLab Braking(System.Random rng, int level)
    {
        var c = new CarLab(Mode.Brake) { goal = true, title = "Тормози вовремя" };
        double v0 = 8 + rng.Next(6 + level), mu = .2 + .1 * rng.Next(4);
        double stop = v0 * v0 / (2 * mu * g), wall = Math.Round(stop + 20 + rng.Next(30));
        c.goalX = wall; c.tol = Math.Max(1.5, 4 - level * .25);
        c.Add("Скорость v₀", "м/с", v0, v0, v0, 1, true);
        c.Add("Коэффициент трения μ", "", mu, mu, mu, .1, true);
        c.task = $"Встань у флага ({N(wall)} м). Нажми ПРОБЕЛ в нужный момент: колёса заблокируются.";
        c.hint = "тормозной путь s = v² / (2μg) — жми, когда до флага осталось столько";
        c.answer = wall - stop;
        return c;
    }

    double answer;
    double Get(int i) => vars[i].v;

    public override void Reset() { base.Reset(); x = 0; v = mode == Mode.Free ? Get(0) : mode == Mode.Brake ? Get(0) : 0; x2 = vars.Count > 3 ? Get(3) : 0; braking = false; }

    public override void Control(bool space, bool up, bool down)
    {
        if (running && mode == Mode.Brake && space && !braking) { braking = true; Sfx.Tone(900, 200, .5f); }
    }
    public override bool AutoSpace => mode == Mode.Brake && running && x >= answer - .05;
    public override string Keys => mode == Mode.Brake ? "ПУСК, затем ПРОБЕЛ — тормоз" : "";

    protected override void Step(double dt)
    {
        if (mode == Mode.Thrust)
        {
            double F = Get(0), m = Get(1), fr = Get(2) * m * g;
            double a = F > fr ? (F - fr) / m : 0;
            v += a * dt; x += v * dt; spin += v * dt;
            if (t >= goalT) End(Math.Abs(x - goalX) <= tol, $"За {N(goalT)} с проехал {N(Math.Round(x, 1))} м, нужно {N(goalX)} м.");
        }
        else if (mode == Mode.Brake)
        {
            if (braking) v = Math.Max(0, v - Get(1) * g * dt);
            x += v * dt; spin += braking ? 0 : v * dt;
            if (v <= 0) End(Math.Abs(x - goalX) <= tol, $"Остановка на {N(Math.Round(x, 1))} м, флаг на {N(goalX)} м.");
            else if (x > goalX + tol) End(false, "Проехал мимо флага.");
        }
        else
        {
            // свободный опыт: v₀, a, t (и, если есть, второй участник: x0₂, v₂, a₂, старт)
            double a = Get(1);
            v += a * dt; if (a < 0 && Get(0) > 0 && v < 0) v = 0;
            x += v * dt; spin += v * dt;
            if (vars.Count > 3 && t >= Get(6))
            {
                double v2 = Get(4) + Get(5) * (t - Get(6));
                if (Get(5) < 0 && Get(4) > 0 && v2 < 0) v2 = 0;
                x2 += v2 * dt;
            }
            if (t >= Get(2)) { t = Get(2); End(false, "Опыт окончен."); }
        }
    }

    double FreeEnd(double x0, double v0, double a, double time)
    {
        if (a < 0 && v0 > 0) time = Math.Min(time, -v0 / a);
        return x0 + v0 * time + a * time * time / 2;
    }

    public override void Draw(Rect r)
    {
        float ground = r.yMax - 66;
        Sky(r, ground);
        double span = mode == Mode.Free
            ? Math.Max(1e-6, Math.Max(Math.Abs(FreeEnd(0, Get(0), Get(1), Get(2))), vars.Count > 3 ? Math.Abs(FreeEnd(Get(3), Get(4), Get(5), Math.Max(0, Get(2) - Get(6)))) : 0))
            : goalX * 1.25;
        float X(double s) => r.x + 230 + (float)(s / span) * (r.width - 340);
        for (int i = 0; i <= 8; i++)
        {
            double s = span * i / 8;
            Fill(new Rect(X(s), ground + 6, 2, 8), Color.white);
            Text(X(s), ground + 24, N(Math.Round(s, span < 10 ? 2 : 0)) + " " + du, Color.white, 12);
        }
        if (goal) { Zone(X(goalX - tol), X(goalX + tol), ground); Flag(X(goalX), ground, N(goalX) + " м"); }

        void Draw1(double pos, float y, Color body, string tag)
        {
            float cx = Mathf.Clamp(X(pos), r.x + 50, r.xMax - 50);
            Fill(new Rect(cx - 44, y - 44, 88, 24), body);
            Fill(new Rect(cx - 24, y - 64, 46, 22), body);
            Fill(new Rect(cx - 18, y - 60, 16, 14), Color.white); Fill(new Rect(cx + 2, y - 60, 16, 14), Color.white);
            foreach (var dx in new[] { -26f, 26f })
            {
                Disc(cx + dx, y - 16, 30, Color.black); Disc(cx + dx, y - 16, 12, Art.Line);
                float a = (float)spin * 1.5f;
                Line(cx + dx, y - 16, cx + dx + Mathf.Cos(a) * 13, y - 16 + Mathf.Sin(a) * 13, 3, Color.white);
            }
            Text(cx, y - 76, tag, Art.Ink);
        }

        float car = Mathf.Clamp(X(x), r.x + 50, r.xMax - 50);
        if (mode == Mode.Free && vars.Count > 3) { Fill(new Rect(r.x, ground - 110, r.width, 5), Art.Wood); Draw1(x2, ground - 110, Art.Water, "второй"); }
        Draw1(x, ground, Art.Red, mode == Mode.Free && vars.Count > 3 ? "первый" : "");

        if (mode == Mode.Thrust)
        {
            double F = Get(0), m = Get(1), fr = Get(2) * m * g, big = Math.Max(F, m * g);
            Force(car + 46, ground - 32, Len(F, big), 0, Art.Red, $"F = {N(F)} Н");
            Force(car - 46, ground - 8, -Len(Math.Min(fr, F), big), 0, Art.Ink, $"Fтр = {N(Math.Min(fr, F))} Н");
            Force(car, ground - 40, 0, -Len(m * g, big) * .8f, Sc.Green, $"N = {N(m * g)} Н");
            Force(car, ground - 30, 0, Len(m * g, big) * .4f, Art.Marker, $"mg = {N(m * g)} Н");
        }
        else if (mode == Mode.Brake && braking && v > 0)
        {
            Force(car - 46, ground - 8, -90, 0, Art.Red, $"Fтр: a = {N(Get(1) * g)} м/с²");
            for (int i = 0; i < 6; i++) Disc(car - 60 - i * 16, ground - 6 - i % 2 * 5, 16 - i * 2, new Color(.5f, .5f, .5f, .6f));
        }
        if (mode != Mode.Thrust && v > 0) Force(car, ground - 90, Mathf.Min(120, 20 + (float)v * 4), 0, Sc.Green, $"v = {N(Math.Round(v, 1))}");
        if (running || over) Text(r.center.x, r.y + 18, $"t = {N(Math.Round(t, t < 1 ? 4 : 2))} {tu}   ·   s = {N(Math.Round(x, 2))} {du}   ·   v = {N(Math.Round(v, 2))} {du}/{tu}", Art.Ink, 18);
    }

    public override void Cheat() { if (mode == Mode.Thrust) vars[0].v = Math.Round(answer); }
}

// Пушка и падение: скорость и угол, тяжесть тянет вниз.
public class CannonLab : Lab
{
    double x, y, vx, vy, target, tol, wallX, wallH, best;
    readonly List<Vector2> trail = new List<Vector2>();

    public static CannonLab Arcade(System.Random rng, int level)
    {
        var c = new CannonLab { goal = true, title = "Навесной огонь" };
        double v = 14 + rng.Next(8), angle = level >= 4 ? 45 + 5 * rng.Next(1, 5) : 45 - 5 * rng.Next(0, 4);
        c.target = Math.Round(v * v * Math.Sin(2 * angle * Math.PI / 180) / g, 1);
        c.tol = Math.Max(.8, 2.6 - level * .2);
        c.Add("Скорость ядра v", "м/с", 8, 5, 30, 1);
        c.Add("Угол α", "°", level >= 4 ? angle : 45, 10, 80, 5, level >= 4);
        c.Add("Высота h", "м", 0, 0, 0, 1, true);
        if (level >= 4)
        {
            c.wallX = c.target * .5; c.wallH = c.wallX * Math.Tan(angle * Math.PI / 180) / 2 * .7;
            c.task = $"Перекинь стену и попади в цель на {N(c.target)} м. Угол уже выставлен — подбери скорость.";
        }
        else c.task = $"Попади в цель на {N(c.target)} м. Меняй скорость и угол.";
        c.hint = "дальность L = v²·sin 2α / g";
        c.answerV = v; c.answerA = angle;
        return c;
    }
    double answerV, answerA;

    public static CannonLab Free(double v, double angle, double h)
    {
        var c = new CannonLab { title = "Бросок и падение" };
        c.Add("Скорость v", "м/с", v, 0, Math.Max(60, v * 2), 1);
        c.Add("Угол α (−90 вниз, 90 вверх)", "°", angle, -90, 90, 5);
        c.Add("Высота h", "м", h, 0, Math.Max(100, h * 2), 1);
        return c;
    }

    public override void Reset()
    {
        base.Reset();
        double a = vars[1].v * Math.PI / 180;
        x = 0; y = vars[2].v; vx = vars[0].v * Math.Cos(a); vy = vars[0].v * Math.Sin(a); best = y; trail.Clear();
    }

    protected override void Step(double dt)
    {
        vy -= g * dt; double was = x; x += vx * dt; y += vy * dt; best = Math.Max(best, y);
        if (trail.Count == 0 || (trail[trail.Count - 1] - new Vector2((float)x, (float)y)).sqrMagnitude > .2f) trail.Add(new Vector2((float)x, (float)y));
        if (wallH > 0 && was < wallX && x >= wallX && y < wallH) { End(false, "Ядро врезалось в стену."); return; }
        if (y <= 0 && vy < 0)
        {
            y = 0;
            End(Math.Abs(x - target) <= tol, goal ? $"Упало на {N(Math.Round(x, 1))} м, цель {N(target)} м." : $"Время {N(Math.Round(t, 2))} с · дальность {N(Math.Round(x, 1))} м · наибольшая высота {N(Math.Round(best, 1))} м · скорость у земли {N(Math.Round(Math.Sqrt(vx * vx + vy * vy), 1))} м/с");
        }
    }

    public override void Draw(Rect r)
    {
        float ground = r.yMax - 36;
        Sky(r, ground);
        double v = vars[0].v, a = vars[1].v * Math.PI / 180, h = vars[2].v;
        double flight = (v * Math.Sin(a) + Math.Sqrt(Math.Pow(v * Math.Sin(a), 2) + 2 * g * h)) / g;
        double wantW = goal ? target * 1.4 : Math.Max(10, v * Math.Cos(a) * flight * 1.2);
        double wantH = Math.Max(5, h + Math.Pow(Math.Max(0, v * Math.Sin(a)), 2) / 20) * 1.15;
        if (goal) wantH = Math.Max(target * .7, wallH * 1.6);
        float k = (float)Math.Min((r.width - 110) / wantW, (ground - r.y - 40) / wantH);
        float X(double s) => r.x + 60 + (float)s * k;
        float Y(double s) => ground - (float)s * k;
        if (h > 0) Fill(new Rect(X(0) - 40, Y(h), 40, ground - Y(h)), Art.Line);
        if (wallH > 0) { Fill(new Rect(X(wallX) - 8, Y(wallH), 16, ground - Y(wallH)), Art.Red); Text(X(wallX), Y(wallH) - 14, $"стена {N(Math.Round(wallH, 1))} м", Art.Ink); }
        if (goal) { Zone(X(target - tol), X(target + tol), ground); Flag(X(target), ground, N(target) + " м"); }
        // ствол
        Line(X(0), Y(h) - 6, X(0) + (float)Math.Cos(a) * 46, Y(h) - 6 - (float)Math.Sin(a) * 46, 16, Art.Ink);
        Disc(X(0), Y(h) - 6, 28, Art.Wood);
        foreach (var p in trail) Disc(X(p.x), Y(p.y), 6, new Color(.1f, .15f, .35f, .5f));
        if (running || over)
        {
            float bx = X(x), by = Y(y);
            Disc(bx, by, 22, Color.black);
            Force(bx, by, 0, 55, Art.Red, "mg");
            if (running)
            {
                Force(bx, by, (float)vx * 3, 0, Sc.Green, $"vx = {N(Math.Round(vx, 1))}");
                Force(bx, by, 0, (float)-vy * 3, Art.Ink, $"vy = {N(Math.Round(vy, 1))}");
            }
            Text(r.center.x, r.y + 18, $"t = {N(Math.Round(t, 2))} с   ·   x = {N(Math.Round(x, 1))} м   ·   y = {N(Math.Round(y, 1))} м", Art.Ink, 18);
        }
    }

    public override void Cheat() { vars[0].v = answerV; if (!vars[1].locked) vars[1].v = answerA; }
}

// Пружина толкает брусок по шершавому полу (или по гладкому — до конца).
public class SpringLab : Lab
{
    double pos, v, target, tol, answer;

    public static SpringLab Arcade(System.Random rng, int level)
    {
        var s = new SpringLab { goal = true, title = "Пружинный запуск" };
        double k = 100 * (2 + rng.Next(6)), m = 1 + rng.Next(3), mu = .2 + .1 * rng.Next(4);
        double x = .05 * (4 + rng.Next(5));
        s.target = Math.Round(k * x * x / (2 * mu * m * g), 2);
        s.tol = Math.Max(s.target * .04, s.target * (.12 - level * .008));
        s.Add("Сжатие пружины x", "м", .1, .05, 1, .05);
        s.Add("Жёсткость k", "Н/м", k, k, k, 10, true);
        s.Add("Масса m", "кг", m, m, m, 1, true);
        s.Add("Коэффициент трения μ", "", mu, mu, mu, .1, true);
        s.task = $"Запусти брусок так, чтобы он остановился на отметке {N(s.target)} м. Насколько сжать пружину?";
        s.hint = "kx²/2 = μmg·L";
        s.answer = x;
        return s;
    }

    public static SpringLab Free(double k, double x, double m, double mu)
    {
        var s = new SpringLab { title = "Пружина" };
        s.Add("Сжатие x", "м", x, .01, Math.Max(1, x * 2), .05);
        s.Add("Жёсткость k", "Н/м", k, 10, Math.Max(1000, k * 2), 10);
        s.Add("Масса m", "кг", m, .1, Math.Max(10, m * 2), .5);
        s.Add("Коэффициент трения μ", "", mu, 0, 1, .05);
        return s;
    }

    public override void Reset() { base.Reset(); pos = -vars[0].v; v = 0; }

    protected override void Step(double dt)
    {
        double k = vars[1].v, m = vars[2].v, mu = vars[3].v;
        double a = pos < 0 ? -k * pos / m : 0;          // пружина толкает, пока сжата
        if (pos >= 0) a -= mu * g;
        v += a * dt; pos += v * dt;
        if (pos >= 0 && v <= 0) { v = 0; End(Math.Abs(pos - target) <= tol, goal ? $"Остановился на {N(Math.Round(pos, 2))} м, нужно {N(target)} м." : $"Путь по полу {N(Math.Round(pos, 2))} м · энергия пружины была {N(vars[1].v * vars[0].v * vars[0].v / 2)} Дж"); }
        else if (t > 6 || pos > Span()) End(false, goal ? "Улетел далеко за отметку." : $"Трения почти нет: скорость {N(Math.Round(v, 2))} м/с, энергия пружины {N(vars[1].v * vars[0].v * vars[0].v / 2)} Дж");
    }

    double Span()
    {
        double x = vars[0].v, mu = vars[3].v;
        if (goal) return target * 1.6;
        return mu > 0 ? Math.Max(1, vars[1].v * x * x / (2 * mu * vars[2].v * g) * 1.3) : 4;
    }

    public override void Draw(Rect r)
    {
        float ground = r.yMax - 46;
        Sky(r, ground);
        double span = Math.Max(1e-3, Span());
        float zero = r.x + 250;
        float X(double s) => zero + (float)(s / span) * (r.xMax - zero - 70);
        for (int i = 0; i <= 6; i++) { Fill(new Rect(X(span * i / 6), ground + 6, 2, 8), Color.white); Text(X(span * i / 6), ground + 24, N(Math.Round(span * i / 6, 2)) + " м", Color.white, 12); }
        if (goal) { Zone(X(target - tol), X(target + tol), ground); Flag(X(target), ground, N(target) + " м"); }
        double x = running || over ? pos : -vars[0].v;
        float squeeze = (float)Math.Min(1, Math.Max(0, -x) / Math.Max(.01, vars[0].max));
        float wall = r.x + 40, end = zero - 30 - squeeze * 150;
        if (x >= 0 && (running || over)) end = zero - 30;
        Fill(new Rect(wall - 20, ground - 90, 20, 90), Art.Ink);
        for (int i = 0; i < 14; i++) Line(wall + (end - wall) * i / 14, ground - 40 + (i % 2 == 0 ? -18 : 18), wall + (end - wall) * (i + 1) / 14, ground - 40 + (i % 2 == 0 ? 18 : -18), 5, Art.Ink);
        float bx = x >= 0 ? X(x) - 26 : end;
        Fill(new Rect(bx, ground - 56, 56, 56), Art.Red);
        Text(bx + 28, ground - 28, $"{N(vars[2].v)} кг", Color.white);
        double k = vars[1].v, m = vars[2].v, mu = vars[3].v;
        if (x < 0) Force(bx + 56, ground - 28, Len(k * -x, k * vars[0].max), 0, Art.Red, $"Fупр = kx = {N(Math.Round(k * -x, 1))} Н");
        else if (running && mu > 0) Force(bx, ground - 8, -70, 0, Art.Ink, $"Fтр = {N(mu * m * g)} Н");
        Text(r.center.x, r.y + 18, $"энергия пружины kx²/2 = ?    x = {N(vars[0].v)} м" + (running || over ? $"    v = {N(Math.Round(v, 2))} м/с" : ""), Art.Ink, 18);
    }

    public override void Cheat() => vars[0].v = answer;
}

// Архимед: выталкивающая сила против тяжести, вода тормозит.
public class BuoyLab : Lab
{
    double y = .5, v, held, answer, depth;
    bool pump;

    public static BuoyLab Arcade(System.Random rng, int level)
    {
        var b = new BuoyLab { goal = true, pump = true, title = "Подводная лодка", depth = .35 + rng.Next(4) * .1 };
        double V = .1 * (2 + rng.Next(5));
        b.Add("Балласт (вся масса лодки) m", "кг", 1000 * V - 60, 0, Math.Ceiling(1000 * V * 1.6), 5);
        b.Add("Объём V", "м³", V, V, V, .1, true);
        b.Add("Плотность воды ρ", "кг/м³", 1000, 1000, 1000, 10, true);
        b.task = "Удержи лодку в жёлтой полосе 3 секунды. W/S — насос во время погружения. Когда лодка зависает?";
        b.hint = "зависнет, когда mg = ρgV";
        b.answer = 1000 * V;
        return b;
    }

    public static BuoyLab Free(double m, double V, double rho)
    {
        var b = new BuoyLab { title = "Тело в жидкости" };
        b.Add("Масса тела m", "кг", m, 0, Math.Max(10, m * 3), Math.Max(.1, Math.Round(m / 20, 2)));
        b.Add("Объём V", "м³", V, V / 10, V * 3, V / 20);
        b.Add("Плотность жидкости ρ", "кг/м³", rho, 100, 13600, 100);
        return b;
    }

    public override void Reset() { base.Reset(); y = goal ? .08 : .5; v = 0; held = 0; }

    public override void Control(bool space, bool up, bool down)
    {
        if (!running || !pump) return;
        var m = vars[0];
        double d = (down ? 1 : 0) - (up ? 1 : 0);
        m.v = Math.Max(m.min, Math.Min(m.max, m.v + d * m.max * .004));
    }
    public override string Keys => pump ? "S — набрать воды (тяжелее), W — продуть (легче)" : "";

    protected override void Step(double dt)
    {
        double m = Math.Max(1e-6, vars[0].v), V = vars[1].v, rho = vars[2].v;
        double under = y <= .02 ? 0 : 1;
        double a = (m * g - rho * g * V * under) / Math.Max(m, rho * V * .2);
        v += (a * .08 - v * 2.2) * dt; y += v * dt;
        if (y > .95) { y = .95; v = 0; }
        if (y < .02) { y = .02; v = 0; }
        if (goal)
        {
            bool inside = Math.Abs(y - depth) < .09;
            held = inside ? held + dt : 0;
            if (held >= 3) End(true, "Лодка держит глубину!");
            else if (t > 30) End(false, "Время вышло.");
        }
        else if (t > 7) End(false, "");
    }

    // погрузиться тяжелее равновесия, у нужной глубины уравнять силы
    public override void AutoDrive() => vars[0].v = Math.Max(vars[0].min, Math.Min(vars[0].max, answer * (1 + (depth - y) * 1.5 - v * 4)));

    public override void Draw(Rect r)
    {
        Fill(r, new Color(.86f, .93f, 1));
        float top = r.y + 110, bottom = r.yMax - 16;
        Fill(new Rect(r.x, top, r.width, r.yMax - top), Art.Water);
        for (float x = r.x; x < r.xMax - 20; x += 40) Disc(x + 20, top + Mathf.Sin(Time.time * 3 + x * .05f) * 4, 18, Art.Water);
        Fill(new Rect(r.x, bottom, r.width, r.yMax - bottom), new Color(.87f, .72f, .45f));
        float Y(double d) => top + (float)d * (bottom - top);
        if (goal)
        {
            Fill(new Rect(r.x, Y(depth - .09), r.width, Y(depth + .09) - Y(depth - .09)), new Color(1, .8f, .1f, .35f));
            Fill(new Rect(r.center.x - 100, r.y + 34, (float)(200 * held / 3), 12), Art.Marker);
        }
        float cx = r.center.x, cy = Y(y);
        double m = vars[0].v, V = vars[1].v, rho = vars[2].v, mg = m * g, fa = rho * g * V * (y <= .02 ? .5 : 1);
        if (pump)
        {
            Disc(cx - 70, cy, 56, Art.Ink); Disc(cx + 70, cy, 56, Art.Ink); Fill(new Rect(cx - 70, cy - 28, 140, 56), Art.Ink);
            Fill(new Rect(cx - 12, cy - 50, 30, 24), Art.Ink);
            Disc(cx - 40, cy, 18, Art.Paper); Disc(cx, cy, 18, Art.Paper); Disc(cx + 40, cy, 18, Art.Paper);
        }
        else { Fill(new Rect(cx - 60, cy - 36, 120, 72), Art.Wood); Text(cx, cy, $"{N(m)} кг", Color.white); }
        double big = Math.Max(mg, fa);
        Force(cx - 24, cy, 0, -Len(fa, big), Art.Red, $"Fа = ρgV = {N(Math.Round(fa))} Н");
        Force(cx + 24, cy, 0, Len(mg, big), Art.Ink, $"mg = {N(Math.Round(mg))} Н");
        Text(cx, r.y + 18, mg > fa + 1 ? "тяжелее — тонет" : mg < fa - 1 ? "легче — всплывает" : "силы равны — висит", Art.Ink, 18);
    }

    public override void Cheat() => vars[0].v = answer;
}

// Наклонная плоскость.
public class InclineLab : Lab
{
    double s, v, want, tol, answer;

    public static InclineLab Arcade(System.Random rng, int level)
    {
        var c = new InclineLab { goal = true, title = "Горка" };
        double mu = .1 * (1 + rng.Next(3)), L = 8 + rng.Next(7), angle = 25 + 5 * rng.Next(6);
        double a = g * (Math.Sin(angle * Math.PI / 180) - mu * Math.Cos(angle * Math.PI / 180));
        c.want = Math.Round(Math.Sqrt(2 * a * L), 1); c.tol = Math.Max(.25, .8 - level * .06);
        c.Add("Угол горки α", "°", 15, 5, 60, 5);
        c.Add("Коэффициент трения μ", "", mu, mu, mu, .05, true);
        c.Add("Длина L", "м", L, L, L, 1, true);
        c.task = $"Ящик должен приехать вниз со скоростью {N(c.want)} м/с (±{N(Math.Round(c.tol, 2))}). Подбери угол.";
        c.hint = "v² = 2aL,  a = g(sin α − μ cos α)";
        c.answer = angle;
        return c;
    }

    public static InclineLab Free(double angle, double mu, double L)
    {
        var c = new InclineLab { title = "Наклонная плоскость" };
        c.Add("Угол α", "°", angle, 0, 80, 1);
        c.Add("Коэффициент трения μ", "", mu, 0, 1.2, .05);
        c.Add("Длина L", "м", L, 1, Math.Max(20, L * 2), 1);
        return c;
    }

    public override void Reset() { base.Reset(); s = 0; v = 0; }

    protected override void Step(double dt)
    {
        double al = vars[0].v * Math.PI / 180, mu = vars[1].v, a = g * (Math.Sin(al) - mu * Math.Cos(al));
        if (a <= 0 && v <= 0) { if (t > 1) End(false, "Трение держит: ящик не едет (tg α ≤ μ)."); return; }
        v += a * dt; s += v * dt;
        if (s >= vars[2].v) { s = vars[2].v; End(Math.Abs(v - want) <= tol, goal ? $"Скорость внизу {N(Math.Round(v, 2))} м/с, нужно {N(want)}." : $"Внизу: v = {N(Math.Round(v, 2))} м/с за {N(Math.Round(t, 2))} с, a = {N(Math.Round(a, 2))} м/с²"); }
    }

    public override void Draw(Rect r)
    {
        float ground = r.yMax - 30;
        Sky(r, ground);
        float al = (float)vars[0].v * Mathf.Deg2Rad, mu = (float)vars[1].v;
        float len = Mathf.Min((ground - r.y - 80) / Mathf.Max(.1f, Mathf.Sin(al)), (r.width - 300) / Mathf.Cos(al));
        float x0 = r.x + 140, y0 = ground - Mathf.Sin(al) * len, x1 = x0 + Mathf.Cos(al) * len;
        for (float x = x0; x < x1; x += 4) Fill(new Rect(x, y0 + (x - x0) * Mathf.Tan(al), 4, ground - y0 - (x - x0) * Mathf.Tan(al)), Art.Line);
        Line(x0, y0, x1, ground, 7, Art.Ink);
        Line(x1, ground, r.xMax - 40, ground, 7, Art.Ink);
        float k = (float)(s / vars[2].v);
        float bx = Mathf.Lerp(x0, x1, k), by = Mathf.Lerp(y0, ground, k);
        float ux = Mathf.Cos(al), uy = Mathf.Sin(al), nx = uy, ny = -ux;
        float cx = bx + nx * 24 + ux * 10, cy = by + ny * 24 + uy * 10;
        var old = GUI.matrix;
        GUI.matrix = old * Matrix4x4.TRS(new Vector3(cx, cy, 0), Quaternion.Euler(0, 0, al * Mathf.Rad2Deg), Vector3.one);
        Fill(new Rect(-26, -22, 52, 44), Art.Wood);
        GUI.matrix = old;
        float N0 = Mathf.Cos(al), drive = Mathf.Sin(al);
        Force(cx, cy, 0, 90, Art.Marker, "mg");
        Force(cx, cy, nx * 90 * N0, ny * 90 * N0, Sc.Green, "N = mg·cos α");
        Force(cx, cy, -ux * 90 * Mathf.Min(drive, mu * N0), -uy * 90 * Mathf.Min(drive, mu * N0), Art.Ink, "Fтр");
        Force(cx, cy, ux * 90 * drive, uy * 90 * drive, Art.Red, "mg·sin α");
        Text(x0 + 70, ground - 12, $"α = {N(vars[0].v)}°", Art.Ink, 18);
        Text(r.center.x, r.y + 18, $"L = {N(vars[2].v)} м   ·   v = {(running || over ? N(Math.Round(v, 2)) : "0")} м/с", Art.Ink, 18);
    }

    public override void Cheat() => vars[0].v = answer;
}

// Столкновение двух тележек.
public class CollideLab : Lab
{
    double x1, x2, u1, u2, want, tol, answer;
    bool hit;

    public static CollideLab Arcade(System.Random rng, int level)
    {
        var c = new CollideLab { goal = true, title = "Таран" };
        double m1 = 1 + rng.Next(4), m2 = 1 + rng.Next(5), v1 = 3 + rng.Next(8);
        c.want = Math.Round(m1 * v1 / (m1 + m2), 2); c.tol = .12;
        c.Add("Скорость красной v₁", "м/с", 1, 0, 25, .5);
        c.Add("Масса красной m₁", "кг", m1, m1, m1, 1, true);
        c.Add("Скорость синей v₂", "м/с", 0, 0, 0, 1, true);
        c.Add("Масса синей m₂", "кг", m2, m2, m2, 1, true);
        c.task = $"Тележки сцепятся. Вместе они должны поехать со скоростью {N(c.want)} м/с. Как разогнать красную?";
        c.hint = "m₁v₁ = (m₁ + m₂)·u";
        c.answer = c.want * (m1 + m2) / m1;
        return c;
    }

    public bool elastic;
    public static CollideLab Free(double m1, double v1, double m2, double v2)
    {
        var c = new CollideLab { title = "Столкновение" };
        c.Add("Скорость красной v₁", "м/с", v1, -20, Math.Max(20, v1 * 2), .5);
        c.Add("Масса красной m₁", "кг", m1, .1, Math.Max(10, m1 * 2), .5);
        c.Add("Скорость синей v₂", "м/с", v2, -20, 20, .5);
        c.Add("Масса синей m₂", "кг", m2, .1, Math.Max(10, m2 * 2), .5);
        c.Add("Удар: 0 слипание, 1 упругий", "", 0, 0, 1, 1);
        return c;
    }

    public override void Reset() { base.Reset(); x1 = 0; x2 = 10; u1 = vars[0].v; u2 = vars[2].v; hit = false; }

    protected override void Step(double dt)
    {
        x1 += u1 * dt; x2 += u2 * dt;
        if (!hit && x1 >= x2 - 2 && u1 > u2)
        {
            hit = true;
            double m1 = vars[1].v, m2 = vars[3].v, a = u1, b = u2;
            if (vars.Count > 4 && vars[4].v > .5) { u1 = ((m1 - m2) * a + 2 * m2 * b) / (m1 + m2); u2 = ((m2 - m1) * b + 2 * m1 * a) / (m1 + m2); }
            else u1 = u2 = (m1 * a + m2 * b) / (m1 + m2);
            Sfx.Tone(160, 60, .3f);
        }
        if (t > 6 || x2 > 34 || x1 < -8 || hit && x1 > 28)
            End(hit && Math.Abs(u2 - want) <= tol, goal ? (hit ? $"Вместе едут {N(Math.Round(u2, 2))} м/с, нужно {N(want)}." : "Красная так и не доехала.") : $"После: u₁ = {N(Math.Round(u1, 2))} м/с, u₂ = {N(Math.Round(u2, 2))} м/с · импульс {N(Math.Round(vars[1].v * u1 + vars[3].v * u2, 2))} кг·м/с");
    }

    public override void Draw(Rect r)
    {
        float ground = r.yMax - 46;
        Sky(r, ground);
        float X(double s) => r.x + 130 + (float)s / 34 * (r.width - 200);
        double a = running || over ? x1 : 0, b = running || over ? x2 : 10;
        double m1 = vars[1].v, m2 = vars[3].v, v1 = running || over ? u1 : vars[0].v, v2 = running || over ? u2 : vars[2].v;
        void Cart(float x, double m, Color c, double vel, float lift)
        {
            float w = 60 + (float)Math.Min(60, m * 8), h = 40 + (float)Math.Min(40, m * 5);
            Fill(new Rect(x - w / 2, ground - 14 - h, w, h), c);
            Disc(x - w / 3, ground - 12, 24, Color.black); Disc(x + w / 3, ground - 12, 24, Color.black);
            Text(x, ground - 14 - h / 2, $"{N(m)} кг", Color.white);
            Force(x, ground - 34 - h - lift, (float)vel * 9, 0, c, $"p = {N(Math.Round(m * vel, 1))}");
        }
        Cart(Mathf.Clamp(X(a), r.x + 60, r.xMax - 60), m1, Art.Red, v1, 30);
        Cart(Mathf.Clamp(X(b), r.x + 60, r.xMax - 60), m2, Art.Ink, v2, 0);
        Text(r.center.x, r.y + 18, $"суммарный импульс m₁v₁ + m₂v₂ = {N(Math.Round(m1 * v1 + m2 * v2, 2))} кг·м/с", Art.Ink, 18);
    }

    public override void Cheat() => vars[0].v = answer;
}

// Рычаг: моменты сил.
public class LeverLab : Lab
{
    double angle, omega, answer;

    public static LeverLab Arcade(System.Random rng, int level)
    {
        var l = new LeverLab { goal = true, title = "Равновесие" };
        double d2 = 1 + rng.Next(4) * .5 + 1, m2 = 2 + rng.Next(6), d1 = 1 + rng.Next(3);
        double m1 = m2 * d2 / d1;
        l.Add("Твоё плечо справа d₂", "м", 1, .5, 4, .1);
        l.Add("Груз справа m₂", "кг", m2, m2, m2, 1, true);
        l.Add("Груз слева m₁", "кг", Math.Round(m1, 2), m1, m1, 1, true);
        l.Add("Плечо слева d₁", "м", d1, d1, d1, .5, true);
        if (d2 > 4) l.vars[0].max = d2 + 1;
        l.task = "Уравновесь качели и убери подпорку: они не должны наклониться.";
        l.hint = "m₁·d₁ = m₂·d₂";
        l.answer = m1 * d1 / m2;
        return l;
    }

    public static LeverLab Free(double m1, double d1, double m2, double d2)
    {
        var l = new LeverLab { title = "Рычаг" };
        l.Add("Плечо справа d₂", "м", d2, .1, Math.Max(5, d2 * 2), .1);
        l.Add("Груз справа m₂", "кг", m2, .1, Math.Max(20, m2 * 2), .5);
        l.Add("Груз слева m₁", "кг", m1, .1, Math.Max(20, m1 * 2), .5);
        l.Add("Плечо слева d₁", "м", d1, .1, Math.Max(5, d1 * 2), .1);
        return l;
    }

    public override void Reset() { base.Reset(); angle = omega = 0; }

    protected override void Step(double dt)
    {
        double d2 = vars[0].v, m2 = vars[1].v, m1 = vars[2].v, d1 = vars[3].v;
        double torque = (m2 * d2 - m1 * d1) * g, inertia = m1 * d1 * d1 + m2 * d2 * d2;
        omega += torque / Math.Max(.1, inertia) * dt * .5; angle += omega * dt;
        if (Math.Abs(angle) > .32) End(false, angle > 0 ? "Правая сторона перевесила." : "Левая сторона перевесила.");
        else if (t > 3.5) End(Math.Abs(angle) < .06, goal ? (Math.Abs(angle) < .06 ? "Равновесие!" : "Медленно, но кренится.") : "Почти равновесие.");
    }

    public override void Draw(Rect r)
    {
        float ground = r.yMax - 30;
        Sky(r, ground);
        double d2 = vars[0].v, m2 = vars[1].v, m1 = vars[2].v, d1 = vars[3].v;
        float cx = r.center.x, cy = ground - 100, scale = (r.width / 2 - 110) / (float)Math.Max(4, Math.Max(d1, Math.Max(d2, vars[0].max)));
        for (int i = 0; i < 50; i++) Fill(new Rect(cx - i * .8f, cy + i * 2, i * 1.6f, 2), Art.Marker);
        float c = Mathf.Cos((float)angle), s = Mathf.Sin((float)angle);
        Line(cx - (float)(d1 * scale) * c - 40, cy - (float)(d1 * scale) * s, cx + (float)(d2 * scale) * c + 40, cy + (float)(d2 * scale) * s, 12, Art.Wood);
        void Load(float d, double m, Color col, string name)
        {
            float x = cx + d * c, y = cy + d * s, size = 34 + (float)Math.Min(46, m * 4);
            Fill(new Rect(x - size / 2, y - size - 6, size, size), col);
            Text(x, y - size / 2 - 6, $"{N(m)} кг", Color.white);
            Force(x, y + 6, 0, Len(m * g, Math.Max(m1, m2) * g) * .7f, col, $"{N(Math.Round(m * g, 1))} Н");
            Line(cx, ground - 8, x, ground - 8, 3, col);
            Text((cx + x) / 2, ground - 20, $"{name} = {N(d / scale * Math.Sign(d))} м", col);
        }
        Load(-(float)d1 * scale, m1, Art.Ink, "d₁");
        Load((float)d2 * scale, m2, Art.Red, "d₂");
        if (!running && !over) Fill(new Rect(cx + (float)(d2 * scale) + 20, cy + 6, 12, ground - cy - 6), Art.Line);
        Text(r.center.x, r.y + 18, "момент силы = сила × плечо", Art.Ink, 18);
    }

    public override void Cheat() => vars[0].v = answer;
}

// Движение по окружности (задачник).
public class CircleLab : Lab
{
    double phi;
    public static CircleLab Free(double m, double v, double radius)
    {
        var c = new CircleLab { title = "Движение по окружности" };
        c.Add("Скорость v", "м/с", v, 0, Math.Max(30, v * 2), .5);
        c.Add("Радиус r", "м", radius, .1, Math.Max(20, radius * 2), .5);
        c.Add("Масса m", "кг", m, .1, Math.Max(20, m * 2), .5);
        return c;
    }
    public override void Reset() { base.Reset(); phi = 0; }
    protected override void Step(double dt) { phi += vars[0].v / vars[1].v * dt; if (t > 8) End(false, ""); }
    public override void Draw(Rect r)
    {
        Fill(r, new Color(.9f, .94f, 1));
        float cx = r.center.x, cy = r.center.y + 10, rad = Mathf.Min(r.height, r.width) * .34f;
        for (int i = 0; i < 60; i++) Disc(cx + Mathf.Cos(i * .1047f) * rad, cy + Mathf.Sin(i * .1047f) * rad, 4, Art.Line);
        float x = cx + Mathf.Cos((float)phi) * rad, y = cy + Mathf.Sin((float)phi) * rad;
        Line(cx, cy, x, y, 3, Art.Ink); Disc(cx, cy, 14, Art.Ink); Disc(x, y, 34, Art.Red);
        double v = vars[0].v, rr = vars[1].v, m = vars[2].v;
        Force(x, y, (cx - x) * .55f, (cy - y) * .55f, Art.Red, $"F = mv²/r = {N(Math.Round(m * v * v / rr, 2))} Н");
        Force(x, y, -(float)Math.Sin(phi) * 90, (float)Math.Cos(phi) * 90, Sc.Green, $"v = {N(v)}");
        Text(cx, r.y + 18, $"a = v²/r = {N(Math.Round(v * v / rr, 3))} м/с²   ·   ω = {N(Math.Round(v / rr, 3))} рад/с   ·   T = {(v > 0 ? N(Math.Round(2 * Math.PI * rr / v, 3)) : "∞")} с", Art.Ink, 17);
    }
}

// Груз на пружине или маятник (задачник).
public class SwingLab : Lab
{
    bool pendulum;
    public static SwingLab Free(bool pendulum, double a, double b)
    {
        var s = new SwingLab { title = pendulum ? "Маятник" : "Груз на пружине", pendulum = pendulum };
        if (pendulum) s.Add("Длина нити l", "м", a, .1, Math.Max(5, a * 2), .1);
        else { s.Add("Жёсткость k", "Н/м", a, 1, Math.Max(500, a * 2), 5); s.Add("Масса m", "кг", b, .05, Math.Max(5, b * 2), .1); }
        s.Add("Амплитуда A", pendulum ? "°" : "м", pendulum ? 20 : .2, pendulum ? 5 : .05, pendulum ? 60 : .5, pendulum ? 5 : .05);
        return s;
    }
    double Period => pendulum ? 2 * Math.PI * Math.Sqrt(vars[0].v / g) : 2 * Math.PI * Math.Sqrt(vars[1].v / vars[0].v);
    protected override void Step(double dt) { if (t > 20) End(false, ""); }
    public override void Draw(Rect r)
    {
        Fill(r, new Color(.9f, .94f, 1));
        double T = Period, amp = vars[vars.Count - 1].v, q = running || over ? Math.Cos(2 * Math.PI * t / T) : 1;
        float cx = r.x + r.width * .3f, top = r.y + 50;
        Fill(new Rect(cx - 70, top - 12, 140, 12), Art.Ink);
        if (pendulum)
        {
            float al = (float)(amp * q) * Mathf.Deg2Rad, len = r.height - 110;
            float x = cx + Mathf.Sin(al) * len, y = top + Mathf.Cos(al) * len;
            Line(cx, top, x, y, 3, Art.Ink); Disc(x, y, 40, Art.Red);
            Force(x, y, 0, 60, Art.Ink, "mg");
        }
        else
        {
            float y = top + 110 + (float)(amp * q) * 180;
            for (int i = 0; i < 12; i++) Line(cx + (i % 2 == 0 ? -16 : 16), top + (y - top) * i / 12, cx + (i % 2 == 0 ? 16 : -16), top + (y - top) * (i + 1) / 12, 4, Art.Ink);
            Fill(new Rect(cx - 34, y, 68, 50), Art.Red);
            Force(cx + 46, y + 25, 0, (float)(-q * amp) * 220, Sc.Green, $"F = kx = {N(Math.Round(vars[0].v * amp * Math.Abs(q), 2))} Н");
        }
        // график колебаний в реальном времени
        float gx = r.x + r.width * .52f, gw = r.width * .44f, gy = r.center.y;
        Fill(new Rect(gx, gy, gw, 2), Art.Ink);
        double shown = running || over ? Math.Min(t, 20) : 0;
        for (int i = 0; i < 200; i++)
        {
            double at = i / 200.0 * 3 * T;
            if (at <= shown) Disc(gx + i * gw / 200, gy - (float)Math.Cos(2 * Math.PI * at / T) * 80, 5, Art.Red);
        }
        Text(r.center.x, r.y + 18, $"период T = {N(Math.Round(T, 3))} с   ·   частота f = {N(Math.Round(1 / T, 3))} Гц", Art.Ink, 18);
    }
}
