#if UNITY_WEBGL && !UNITY_EDITOR
using PlayerPrefs = AtlasSave;
#endif
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

// «Оживи задачу»: вставляешь условие из своей книги — страница строится в этот момент.
// Ученик сам собирает «дано», выбирает формулу, считает, а потом видит опыт.
public static class Machine
{
    static int page;                 // 0 ввод, 1 дано, 2 решение, 3 опыт
    static string number = "", text = "", note = "", answer = "";
    static Task task;
    static List<Step> path;
    static int step, misses, mistakes;
    static bool formulaOk;
    static float time, guess = float.NaN;
    static List<string> options;
    static Vector2 scroll;

    static readonly string[] Examples =
    {
        "Автомобиль, движущийся со скоростью 72 км/ч, начинает тормозить и останавливается через 5 с. Какой путь он пройдёт до остановки?",
        "Камень падает без начальной скорости с высоты 45 м. g = 10 м/с². Сколько времени он будет падать?",
        "A 4 kg box is pushed with a force of 30 N on a floor. The coefficient of friction is 0.25. g = 10 m/s2. Find the acceleration of the box.",
        "Мяч массой 500 г летит со скоростью 12 м/с. Найдите его кинетическую энергию.",
    };

    public static void Open() { page = 0; note = ""; Book.Close(); }
    static string wanted = "21";

    static string SavedList => PlayerPrefs.GetString("book", "");
    static List<(string n, string t)> Saved() => SavedList.Split(new[] { '\u001e' }, StringSplitOptions.RemoveEmptyEntries)
        .Select(x => x.Split('\u001f')).Where(x => x.Length == 2).Select(x => (x[0], x[1])).ToList();
    static void Save()
    {
        var list = Saved().Where(x => x.t != text).ToList();
        list.Insert(0, (number.Trim(), text));
        PlayerPrefs.SetString("book", string.Join("\u001e", list.Take(30).Select(x => x.n + "\u001f" + x.t)));
        PlayerPrefs.Save();
    }

    public static void Load(string n, string t) { number = n; text = t; Build(); }

    static void Build()
    {
        note = "";
        if (text.Trim().Length < 10) { note = "Сначала вставь условие задачи."; return; }
        task = Solver.Parse(text);
        if (task.given.Count == 0) { note = "Не вижу ни одного числа с единицей измерения. Пиши, например: 20 м/с, 5 с, 4 кг."; return; }
        Save();
        page = 1; mistakes = 0;
        Sfx.Tone(300, 900, .5f);
    }

    public static void Begin()
    {
        path = Solver.Solve(task);
        if (path == null)
        {
            note = task.given.Any(q => q.sym == task.target) ? "Эта величина уже дана. Выбери другое «Найти»."
                : task.brake && !task.stops && task.target == "s" && !task.given.Any(q => q.sym == "v" || q.sym == "a")
                ? "Недостаточно данных. Укажи конечную скорость, замедление или уточни, что тело остановилось."
                : "Из такого «дано» пути нет. Проверь буквы: щёлкай по карточкам. Задачи с двумя телами, углами и кругами машина пока не умеет.";
            Sfx.Tone(200, 90, .3f);
            return;
        }
        page = 2; step = 0; NextStep();
    }

    static void NextStep()
    {
        formulaOk = false; misses = 0; answer = ""; note = "";
        var right = path[step].rule;
        var wrong = Solver.Rules.Where(r => r.text != right.text && !r.text.Contains("("+"падение") && r.text.Length > 4)
            .OrderBy(r => r.target == right.target ? 0 : r.need.Intersect(right.need).Any() ? 1 : 2)
            .ThenBy(r => (r.text.GetHashCode() ^ text.GetHashCode()) & 0xffff).Select(r => r.text).Distinct().Take(3).ToList();
        int at = Math.Abs(text.GetHashCode() + step * 7) % (wrong.Count + 1);
        wrong.Insert(at, right.text);
        options = wrong;
    }

    public static bool Check(double value)
    {
        var p = path[step];
        if (Math.Abs(value - p.value) > Math.Max(.011, Math.Abs(p.value) * .02))
        {
            misses++; mistakes++;
            note = misses < 2 ? (value > p.value ? "Многовато. Проверь числа и действия." : "Маловато. Проверь числа и действия.") : "Подстановка: " + Substitute(p);
            Sfx.Tone(200, 90, .3f);
            return false;
        }
        Sfx.Tone(700, 1200, .25f);
        if (++step < path.Count) { NextStep(); return true; }
        guess = (float)value; page = 3; time = 0;
        Reward();
        return true;
    }

    static void Reward()
    {
        var key = "book_" + text.GetHashCode();
        if (PlayerPrefs.GetInt(key) == 1) { note = "Эту задачу ты уже оживлял."; return; }
        PlayerPrefs.SetInt(key, 1);
        Progress.AddExtra(mistakes == 0 ? 3 : 1);
        note = $"+{(mistakes == 0 ? 3 : 1)} ★";
        Sfx.Fanfare();
    }

    static string Substitute(Step p)
    {
        var values = Solver.Values(task, path);
        values["sg"] = task.Sign;
        return p.rule.text + "   при   " + string.Join(", ", p.rule.need.Where(n => n != "sg").Select(n => $"{(n == "g" ? "g" : Solver.Vars[n].sym)} = {Solver.N(values.TryGetValue(n, out var v) ? v : 0)}"));
    }

    static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

    static Texture2D white;
    public static GUIStyle Paper(int size, TextAnchor anchor)
    {
        if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        var st = new GUIStyle(GUI.skin.textArea) { fontSize = size, alignment = anchor, wordWrap = true, padding = new RectOffset(8, 8, 4, 4) };
        foreach (var state in new[] { st.normal, st.hover, st.focused, st.active }) { state.background = white; state.textColor = Art.Ink; }
        GUI.skin.settings.cursorColor = Art.Ink;
        return st;
    }

    // Возвращает true, когда игрок уходит.
    public static bool Draw(float w)
    {
        float mid = w / 2;
        if (Book.Active) { Book.Draw(w); return false; }
        Fill(new Rect(0, 0, w, 900), Art.Deep);
        GUI.Label(new Rect(0, 8, w, 58), "ОЖИВИ ЗАДАЧУ", Ui.Title);
        if (page == 0) return Input(mid);
        Ui.Box(new Rect(mid - 560, 72, 1120, 96), Ui.Card, (number.Trim() != "" ? $"<b>№ {number}.</b> " : "") + (task.text.Length > 330 ? task.text.Substring(0, 330) + "…" : task.text));
        var names = new[] { "1. Дано и найти", "2. Решение", "3. Опыт" };
        for (int i = 0; i < 3; i++) Ui.Box(new Rect(mid - 330 + i * 224, 176, 214, 32), page == i + 1 ? Ui.Gold : Ui.Dark, names[i]);
        if (page == 1) Dano(mid);
        else if (page == 2) Solve(mid);
        else Show(mid);
        if (Ui.Btn(new Rect(16, 668, 220, 40), "← Другая задача")) Open();
        return false;
    }

    static bool Input(float mid)
    {
        GUI.Label(new Rect(mid - 500, 66, 1000, 30), "Открой свою книгу, перепиши или вставь условие — машина прямо сейчас соберёт из него интерактив.", Ui.White);
        Ui.Box(new Rect(mid - 600, 108, 820, 440), Ui.Card);
        GUI.Label(new Rect(mid - 580, 122, 130, 30), "Номер в книге:", Ui.Text);
        var field = Paper(20, TextAnchor.MiddleLeft);
        number = GUI.TextField(new Rect(mid - 440, 118, 120, 34), number, 8, field);
        var area = Paper(22, TextAnchor.UpperLeft);
        text = GUI.TextArea(new Rect(mid - 580, 164, 780, 220), text, 700, area);
        if (Ui.Btn(new Rect(mid - 580, 398, 380, 62), "ОЖИВИТЬ ▶", true, true)) Build();
        if (Ui.Btn(new Rect(mid - 180, 398, 180, 62), "Вставить из буфера")) text = GUIUtility.systemCopyBuffer;
        if (Ui.Btn(new Rect(mid + 20, 398, 180, 62), "Очистить")) { text = ""; number = ""; note = ""; }
        GUI.Label(new Rect(mid - 580, 468, 300, 24), "Нет книги под рукой? Пример:", Ui.Small);
        for (int i = 0; i < Examples.Length; i++)
            if (Ui.Btn(new Rect(mid - 580 + i * 196, 496, 186, 38), new[] { "Торможение", "Падение", "Friction (EN)", "Энергия" }[i])) { number = ""; text = Examples[i]; Build(); }

        Ui.Box(new Rect(mid + 236, 108, 364, 440), Ui.Card);
        GUI.Label(new Rect(mid + 236, 116, 364, 30), "<b>Мои задачи из книги</b>", Ui.Center);
        var list = Saved();
        if (list.Count == 0) GUI.Label(new Rect(mid + 256, 160, 324, 80), "Пока пусто. Каждая оживлённая задача сохраняется здесь под своим номером.", Ui.Center);
        scroll = GUI.BeginScrollView(new Rect(mid + 248, 152, 340, 386), scroll, new Rect(0, 0, 320, list.Count * 48));
        for (int i = 0; i < list.Count; i++)
        {
            var (n, t) = list[i];
            var label = (n != "" ? "№ " + n + " · " : "") + (t.Length > 24 ? t.Substring(0, 24) + "…" : t);
            if (Ui.Btn(new Rect(0, i * 48, 320, 44), label)) Load(n, t);
        }
        GUI.EndScrollView();
        // задачник из своей книги: глава и номер
        Ui.Box(new Rect(mid - 600, 556, 1200, 62), Ui.Dark);
        GUI.Label(new Rect(mid - 588, 574, 200, 30), "<b>Задачник Zambak:</b>", Ui.White);
        GUI.Label(new Rect(mid - 384, 574, 70, 30), "глава", Ui.White);
        for (int c = 1; c <= 9; c++)
            if (Ui.Btn(new Rect(mid - 310 + (c - 1) * 46, 566, 42, 42), c.ToString(), true, Book.chapter == c))
            { Book.Close(); Book.chapter = c; note = ""; wanted = Book.FirstAvailable(c); }
        GUI.Label(new Rect(mid + 112, 574, 90, 30), "задача №", Ui.White);
        wanted = GUI.TextField(new Rect(mid + 206, 568, 90, 38), wanted, 3, Paper(24, TextAnchor.MiddleCenter));
        if (Ui.Btn(new Rect(mid + 310, 566, 200, 42), "Открыть ▶", true, true)) Book.Open(Book.chapter, wanted);
        var said = Book.Note != "" ? Book.Note : note;
        if (string.IsNullOrEmpty(said)) said = Book.Options(Book.chapter);
        if (said != "") Ui.Box(new Rect(mid - 500, 622, 1000, 42), Ui.Dark, $"<size=15>{said}</size>");
        return Ui.Btn(new Rect(16, 668, 230, 40), "← В зал артефактов");
    }

    static void Dano(float mid)
    {
        GUI.Label(new Rect(0, 218, mid * 2, 28), "Проверь «Дано»: если буква не та — щёлкни по карточке.", Ui.White);
        for (int i = 0; i < task.given.Count && i < 8; i++)
        {
            var q = task.given[i];
            var roles = Solver.Roles[q.dim];
            var info = Solver.Vars[q.sym];
            var r = new Rect(mid - 500 + i % 4 * 252, 254 + i / 4 * 94, 240, 84);
            if (Ui.Btn(r, $"<size=26>{info.sym} = {Solver.N(q.si)} {info.unit}</size>\n<size=14>{info.name} · в тексте: {q.raw}</size>"))
                q.sym = roles[(Array.IndexOf(roles, q.sym) + 1) % roles.Length];
        }
        string extra = $"g = {Solver.N(task.g)} м/с²" + ((task.rest || task.fall) && !task.given.Any(q => q.sym == "v0") ? "   ·   v₀ = 0" : "") + (task.AssumeZeroFinal ? "   ·   v = 0 (остановка)" : "");
        GUI.Label(new Rect(0, 442, mid * 2, 26), "Из слов задачи: " + extra, Ui.White);
        GUI.Label(new Rect(0, 478, mid * 2, 28), "<b>Что найти?</b>", Ui.White);
        var targets = new[] { "s", "t", "v", "v0", "a", "F", "m", "h", "Ftr", "mu", "A", "P", "Ek", "Ep", "p", "k", "x", "rho", "V", "Fa", "F2", "l2", "W" };
        for (int i = 0; i < targets.Length; i++)
        {
            var info = Solver.Vars[targets[i]];
            if (Ui.Btn(new Rect(mid - 506 + i % 12 * 85, 510 + i / 12 * 42, 80, 38), info.sym, true, task.target == targets[i])) { task.target = targets[i]; note = ""; }
        }
        GUI.Label(new Rect(0, 596, mid * 2, 26), "Найти: " + Solver.Vars[task.target].name, Ui.White);
        if (note != "") Ui.Box(new Rect(mid - 480, 624, 960, 46), Ui.Dark, $"<size=15>{note}</size>");
        if (Ui.Btn(new Rect(mid - 150, 674, 300, 42), "Решаем ▶", true, true)) Begin();
    }

    static void Solve(float mid)
    {
        var p = path[step];
        var info = Solver.Vars[p.rule.target];
        for (int i = 0; i < step; i++)
        {
            var done = Solver.Vars[path[i].rule.target];
            GUI.Label(new Rect(mid - 560, 220 + i * 26, 500, 26), $"<color=#ffc71f>✓ {path[i].rule.text}  =  {Solver.N(path[i].value)} {done.unit}</color>", Ui.White);
        }
        Ui.Box(new Rect(mid - 360, 320, 720, 56), Ui.Card, $"Шаг {step + 1} из {path.Count}: находим <b>{info.name}</b>. Какая формула поможет?");
        for (int i = 0; i < options.Count; i++)
        {
            var r = new Rect(mid - 360 + i % 2 * 366, 388 + i / 2 * 62, 354, 54);
            if (Ui.Btn(r, options[i], !formulaOk, formulaOk && options[i] == p.rule.text))
            {
                if (options[i] == p.rule.text) { formulaOk = true; note = "Да! Теперь посчитай."; Sfx.Tone(660, 990, .2f); }
                else { mistakes++; note = "Эта формула не подходит: посмотри, что дано и что нужно найти."; Sfx.Tone(200, 90, .3f); }
            }
        }
        if (formulaOk)
        {
            var field = Paper(30, TextAnchor.MiddleCenter);
            GUI.Label(new Rect(mid - 300, 522, 140, 50), $"<size=26>{info.sym} =</size>", Ui.White);
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            GUI.SetNextControlName("answer");
            answer = GUI.TextField(new Rect(mid - 150, 520, 200, 52), answer, 12, field);
            GUI.Label(new Rect(mid + 58, 522, 90, 50), info.unit, Ui.White);
            if (Ui.Btn(new Rect(mid + 160, 520, 180, 52), "Проверить", true, true) || enter)
                if (double.TryParse(answer.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) Check(v);
                else note = "Введи число.";
        }
        if (note != "") Ui.Box(new Rect(mid - 420, 588, 840, 56), Ui.Dark, $"<size=16>{note}</size>");
    }

    // Опыт по решённой задаче: что движется, зависит от самих величин.
    static void Show(float mid)
    {
        if (Event.current.type == EventType.Repaint) time += Time.deltaTime;
        var d = Solver.Values(task, path);
        float k = Mathf.PingPong(time / 4f, 1.25f); k = Mathf.Min(1, k);
        Ui.Box(new Rect(mid - 560, 218, 1120, 380), Ui.Card);
        float left = mid - 480, width = 960, ground = 520;
        double D(string key, double other = 0) => d.TryGetValue(key, out var v) ? v : other;
        string read;

        if (task.fall || (d.ContainsKey("h") && !d.ContainsKey("s")))
        {
            double h = D("h", D("s")), t = D("t", Math.Sqrt(2 * h / task.g));
            float y = 250 + 250 * k * k;
            Fill(new Rect(left + 180, 250, 90, 270), Art.Line);
            Fill(new Rect(left + 310, y - 20, 40, 40), Art.Red);
            Fill(new Rect(left, ground, width, 6), Art.Wood);
            read = $"высота {Solver.N(h)} м   ·   t = {Solver.N(t * k)} с   ·   v = {Solver.N(task.g * t * k)} м/с";
        }
        else if (task.lever)
        {
            float l1 = (float)D("l1", 1), l2 = (float)D("l2", 1), scale = 380 / Mathf.Max(l1, l2);
            float tilt = Mathf.Sin(time * 3) * 6 * (1 - k);
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(tilt, new Vector2(mid * GUI.matrix.m00, 430 * GUI.matrix.m11));
            Fill(new Rect(mid - l1 * scale, 424, (l1 + l2) * scale, 12), Art.Wood);
            Fill(new Rect(mid - l1 * scale - 30, 364, 60, 60), Art.Red);
            Fill(new Rect(mid + l2 * scale - 30, 364, 60, 60), Art.Ink);
            GUI.matrix = old;
            Fill(new Rect(mid - 20, 440, 40, 80), Art.Marker);
            read = $"{Solver.N(D("F1"))} Н · {Solver.N(l1)} м  =  {Solver.N(D("F2"))} Н · {Solver.N(l2)} м";
        }
        else if (d.ContainsKey("rho") || d.ContainsKey("V"))
        {
            Fill(new Rect(mid - 260, 290, 520, 230), Art.Water);
            double rho = D("rho", 1000);
            float y = rho > 1000 && !d.ContainsKey("Fa") ? 300 + 170 * k : 470 - 180 * k;
            Fill(new Rect(mid - 50, y, 100, 50), Art.Wood);
            if (d.ContainsKey("Fa")) Fill(new Rect(mid - 4, y - 70 * k, 8, 70 * k), Art.Red);
            read = string.Join("   ·   ", d.Where(x => x.Key != "g" && Solver.Vars.ContainsKey(x.Key)).Select(x => $"{Solver.Vars[x.Key].sym} = {Solver.N(x.Value)} {Solver.Vars[x.Key].unit}"));
        }
        else
        {
            double v0 = D("v0"), a = D("a"), v = D("v", v0), s = D("s"), t = D("t");
            if (t <= 0) t = a > 0 ? Math.Abs(v - v0) / a : v > 0 && s > 0 ? s / v : 3;
            if (t <= 0) t = a > 0 && s > 0 ? Math.Sqrt(2 * s / a) : 3;
            if (task.Uniform) v0 = v > 0 ? v : t > 0 ? s / t : 0;
            double Path(double at) => task.Uniform ? v0 * at : v0 * at + task.Sign * a * at * at / 2;
            double end = s > 0 ? s : Math.Max(Path(t), 1);
            double now = t * k;
            float x = left + width * Mathf.Clamp01((float)(Path(now) / end));
            Fill(new Rect(left, ground, width, 6), Art.Wood);
            for (int i = 0; i <= 10; i++)
            {
                Fill(new Rect(left + i * width / 10, ground, 3, 16), Art.Wood);
                GUI.Label(new Rect(left + i * width / 10 - 40, ground + 16, 80, 20), $"<size=13>{Solver.N(end * i / 10)}</size>", Ui.Center);
            }
            Fill(new Rect(x - 50, ground - 58, 90, 36), Art.Red);
            Fill(new Rect(x - 30, ground - 86, 46, 30), Art.Ink);
            Fill(new Rect(x - 40, ground - 24, 22, 22), Color.black);
            Fill(new Rect(x + 8, ground - 24, 22, 22), Color.black);
            double speed = task.Uniform ? v0 : v0 + task.Sign * a * now;
            float arrow = (float)Math.Min(200, speed * 8);
            Fill(new Rect(x + 44, ground - 46, arrow, 6), Art.Marker);
            var push = D("F");
            if (push > 0) { Fill(new Rect(x - 170, ground - 50, 110, 8), Art.Red); GUI.Label(new Rect(x - 200, ground - 80, 170, 24), $"F = {Solver.N(push)} Н", Ui.Center); }
            var friction = D("Ftr", D("mu") * D("m") * task.g);
            if (friction > 0) { Fill(new Rect(x - 170, ground - 30, 110, 8), Art.Ink); GUI.Label(new Rect(x - 200, ground - 112, 170, 24), $"<size=14>Fтр = {Solver.N(friction)} Н</size>", Ui.Center); }
            read = $"t = {Solver.N(now)} с   ·   s = {Solver.N(Math.Max(0, Path(now)))} м   ·   v = {Solver.N(Math.Max(0, speed))} м/с";
        }
        GUI.Label(new Rect(mid - 560, 226, 1120, 30), read, Ui.Center);
        var info = Solver.Vars[task.target];
        Ui.Box(new Rect(mid - 300, 608, 600, 52), Ui.Gold, $"<size=24><b>{info.sym} = {Solver.N(path[path.Count - 1].value)} {info.unit}</b>   {note}</size>");
        if (Ui.Btn(new Rect(mid - 150, 668, 300, 44), "Следующая задача", true, true)) { text = ""; number = ""; Open(); }
    }
}
