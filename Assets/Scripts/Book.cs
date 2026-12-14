#if UNITY_WEBGL && !UNITY_EDITOR
using PlayerPrefs = AtlasSave;
#endif
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

// Задачник из личного экземпляра книги. Tools/import_book.sh кладёт страницы задач в ~/MezhduStrokBook;
// в игре и в репозитории самой книги нет.
public static class Book
{
    class Item { public string id, answer, text; public int page; }
    class Part { public string label, raw; }

    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "MezhduStrokBook");
    static Dictionary<string, Item> items;
    public static bool Active { get; private set; }
    public static int chapter = 2;
    static string number = "", note = "", explain = "";
    static Item item;
    static Stories.Story card;
    static List<Part> parts;
    static int step, mistakes, wrong;
    static string typed = "";
    static Lab lab;
    static bool done;
    static Texture2D picture;
    static Explain show;           // объяснение строится только по кнопке

    // Испытание: обратная задача, которая собирается из формул этой задачи в момент открытия.
    // Ответ уже известен — теперь цель задана, а одну из данных величин надо подобрать самому.
    public class Mission { public int var, step; public double target, answer; public int tries; public string last = ""; public bool won, lost; }
    static Mission mission;
    public static Mission Current => mission;
    static int mode;               // 0 — прогноз, 1 — испытание, 2 — свободный опыт
    static bool wasRunning;
    static readonly System.Random dice = new System.Random();

    static bool Ok(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    public static Mission MakeMission(Stories.Story s, Lab l, System.Random rng)
    {
        var v0 = Array.ConvertAll(s.vars, x => x.v);
        var found = new List<Mission>();
        double[] ratios = { .5, .6, .7, .75, .8, 1.25, 1.4, 1.5, 1.6, 1.75 };
        for (int j = 0; j < s.steps.Length; j++)
        {
            double f0 = s.steps[j].f(v0);
            if (!Ok(f0) || Math.Abs(f0) < 1e-9) continue;
            for (int i = 0; i < v0.Length; i++)
            {
                var lv = l.vars[i];
                if (v0[i] <= 0 || lv.step <= 0) continue;
                foreach (var r in ratios)
                {
                    double nv = Math.Round(Math.Round(v0[i] * r / lv.step) * lv.step, 4);
                    if (nv <= 0 || nv == v0[i] || nv > lv.max || nv < lv.min) continue;
                    var v = (double[])v0.Clone(); v[i] = nv;
                    double f = s.steps[j].f(v);
                    // цель должна заметно отличаться, сохранять смысл (знак) и давать живую сцену
                    if (!Ok(f) || Math.Sign(f) != Math.Sign(f0) || Math.Abs(f - f0) < Math.Abs(f0) * .08) continue;
                    var sc = s.scene(v);
                    if (!Ok(sc.T) || sc.T <= 0) continue;
                    found.Add(new Mission { var = i, step = j, target = f, answer = nv, tries = 3 });
                }
            }
        }
        return found.Count == 0 ? null : found[rng.Next(found.Count)];
    }
    static string Round3(double v) => Lab.N(double.Parse(v.ToString("G3", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));

    static void Mode(int m)
    {
        mode = m; lab = Build(); lab.Reset(); wasRunning = false;
        if (m == 1 && mission != null) for (int i = 0; i < lab.vars.Count; i++) lab.vars[i].locked = i != mission.var;
    }
    public static void NewMission()
    {
        mission = card == null ? null : MakeMission(card, Build(), dice);
        Mode(1);
    }
    // Итог прогона в испытании: сколько вышло на самом деле при выбранной величине.
    public static void Judge()
    {
        if (mission == null || mission.won || mission.lost) return;
        var v = new double[lab.vars.Count];
        for (int i = 0; i < v.Length; i++) v[i] = lab.vars[i].v;
        var q = card.steps[mission.step];
        double got = q.f(v);
        if (Ok(got) && Math.Abs(got - mission.target) <= Math.Max(.006, Math.Abs(mission.target) * .03))
        {
            mission.won = true;
            mission.last = $"Есть! Вышло {Round3(got)} {q.unit}. Ты решил обратную задачу.";
            var key = "zmis" + chapter + "." + number;
            if (PlayerPrefs.GetInt(key) == 0) { PlayerPrefs.SetInt(key, 1); Progress.AddExtra(2); mission.last += "  +2 ★"; }
            Sfx.Fanfare();
            return;
        }
        mission.tries--;
        string side = !Ok(got) ? "опыт не получился" : got > mission.target ? "перебор" : "недобор";
        mission.last = $"Вышло {(Ok(got) ? Round3(got) : "—")} {q.unit}, а нужно {Round3(mission.target)}: {side}.";
        if (mission.tries <= 0)
        {
            mission.lost = true;
            mission.last += $"  Ответ: {card.vars[mission.var].name} = {Lab.N(mission.answer)} {card.vars[mission.var].unit}. Ход: {q.how} — подставь цель и вырази эту величину.";
        }
        Sfx.Tone(200, 90, .3f);
    }
    public static Explain Show => show;
    public static void AskShow()
    {
        if (card == null) return;
        var v = new double[card.vars.Length];
        for (int i = 0; i < v.Length; i++) v[i] = lab != null ? lab.vars[i].v : card.vars[i].v;
        show = new Explain(card, v);
    }

    static void Arm()
    {
        if (card == null || step >= card.steps.Length) return;
        AnswerTool.Reset(card.steps[step].unit, card.steps[step].value, int.Parse(number) + step * 2);
    }
    static string shown;

    public static Dictionary<string, int> Stats => Load().Values.GroupBy(i => i.id.Split('.')[0]).ToDictionary(g => g.Key, g => g.Count());
    static Dictionary<string, Item> Load()
    {
        if (items != null) return items;
        var d = new Dictionary<string, Item>();
        try
        {
            foreach (var line in File.ReadAllLines(Path.Combine(Folder, "problems.tsv")))
            {
                var f = line.Split('\t');
                if (f.Length == 4) d[f[0]] = new Item { id = f[0], page = int.Parse(f[1]), answer = f[2], text = f[3] };
            }
        }
        catch (Exception) { }          // книга не подготовлена или это веб-сборка
        return items = d;
    }

    public static void Close() { Active = false; note = ""; show = null; }
    public static string Note => Active ? "" : note;

    static readonly Dictionary<int,int[]> chapterNumbers = new Dictionary<int,int[]>();
    static int[] Available(int ch)
    {
        if (chapterNumbers.TryGetValue(ch, out var list)) return list;
        var prefix = ch.ToString(CultureInfo.InvariantCulture) + ".";
        return chapterNumbers[ch] = Stories.All.Keys.Concat(Load().Keys)
            .Where(k => k.StartsWith(prefix, StringComparison.Ordinal))
            .Select(k => int.TryParse(k.Substring(prefix.Length), out int n) ? n : 0)
            .Where(n => n > 0).Distinct().OrderBy(n => n).ToArray();
    }
    public static string FirstAvailable(int ch)
    {
        var list = Available(ch);
        return list.Length == 0 ? "" : list[0].ToString();
    }
    public static string Options(int ch)
    {
        var list = Available(ch);
        return list.Length == 0 ? "Нет задач в этой главе. Встроенные опыты есть в главах 2, 4, 6 и 7."
            : "Доступны номера  " + string.Join(", ", list.Take(25)) + (list.Length > 25 ? " …" : "");
    }

    public static bool Open(int ch, string num)
    {
        if (ch < 1 || ch > 9 || !int.TryParse(num, out var parsed) || parsed < 1)
        { note = "Введи номер задачи."; return false; }
        num = parsed.ToString(CultureInfo.InvariantCulture);
        var id = ch + "." + num;
        // A missing number must not invalidate the currently open lab.
        Load().TryGetValue(id, out var nextItem);
        Stories.All.TryGetValue(id, out var nextCard);
        if (nextItem == null && nextCard == null)
        {
            note = Options(ch);
            return false;
        }
        item = nextItem;
        card = nextCard;
        chapter = ch; number = num;
        // Если номер над рисунком не распознался, задача лежит на картинке предыдущей.
        var image = id;
        for (int back = 0; back < 3 && !File.Exists(Path.Combine(Folder, "img", image + ".jpg")); back++) image = ch + "." + (int.Parse(num) - back - 1);
        ShowPicture(image);
        step = 0; mistakes = 0; wrong = 0; typed = ""; done = false; explain = ""; note = "";
        parts = card == null ? Parts(item.answer) : null;
        lab = Build();
        lab?.Reset();
        show = null; Arm();
        mode = 0; mission = card == null ? null : MakeMission(card, lab, dice);
        Active = true;
        Sfx.Tone(300, 900, .4f);
        return true;
    }

    static void ShowPicture(string image)
    {
        var path = Path.Combine(Folder, "img", image + ".jpg");
        if (shown == path) return;
        if (picture != null) UnityEngine.Object.Destroy(picture);
        picture = null; shown = path;
        if (!File.Exists(path)) return;
        picture = new Texture2D(2, 2);
        picture.LoadImage(File.ReadAllBytes(path));
    }

    static readonly Regex Number = new Regex(@"-?\d+(?:[.,]\d+)?");
    static string Clean(string s) => Regex.Replace(Regex.Replace(s, @"m/s\s?[?*₴≥'°%]", "m/s²"), @"[x×]\s?10(\d)", "·10^$1").Replace("V½", "v₂").Replace("v, =", "v₁ =");

    // Ключ «a) 4 s; b) 40 m/s» → вопросы по частям.
    static List<Part> Parts(string answer)
    {
        if (string.IsNullOrWhiteSpace(answer)) return new List<Part>();
        return Regex.Split(Clean(answer), @"(?:(?<=^)|(?<=[;,]\s))(?=[a-h]\)\s)").Select(x => x.Trim(' ', ';', ',')).Where(x => x.Length > 0)
            .Select(piece =>
            {
                var m = Regex.Match(piece, @"^([a-h])\)\s*");
                return new Part { label = m.Success ? m.Groups[1].Value + ")" : "", raw = m.Success ? piece.Substring(m.Length) : piece };
            }).ToList();
    }

    static double[] Numbers(string s) => Number.Matches(Regex.Replace(s.Replace('−', '-'), @"·10\^\d", "")).Cast<Match>().Select(m => double.Parse(m.Value.Replace(',', '.'), CultureInfo.InvariantCulture)).ToArray();
    public static bool MatchesAnswer(double a, double b) =>
        Ok(a) && Ok(b) && (b == 0 || Math.Sign(a) == Math.Sign(b)) &&
        Math.Abs(a - b) <= Math.Max(.006, Math.Abs(b) * .02);
    static bool Right(string typed)
    {
        var mine = Numbers(typed);
        if (card != null) return mine.Length > 0 && (MatchesAnswer(mine[0], card.steps[step].value) || MatchesAnswer(mine[0], card.steps[step].alt));
        var key = Numbers(parts[step].raw);
        if (key.Length == 0) return false;
        // в ответе несколько чисел (например, две скорости) — нужны все
        return key.All(k => mine.Any(m => MatchesAnswer(m, k)));
    }

    public static void Answer(string typed)
    {
        if (done || Count == 0) return;
        if (!Right(typed))
        {
            wrong++; mistakes++;
            var first = card != null ? card.steps[step].value : Numbers(parts[step].raw).DefaultIfEmpty(double.NaN).First();
            var mine = Numbers(typed);
            note = mine.Length == 0 ? "Напиши число." : double.IsNaN(first) ? "Здесь ответ словами: реши и открой ответ."
                : first * mine[0] < 0 ? "Проверь знак ответа. Для смены знака нажми ± или введи минус."
                : mine[0] > first ? "Многовато. Убавь." : "Маловато. Добавь.";
            if (card != null && wrong >= 2) note += " Нажми «Объясни показом».";
            Sfx.Tone(200, 90, .3f);
            return;
        }
        Accept();
    }
    public static void Reveal()
    {
        if (done || Count == 0) return;
        mistakes++; Accept();
    }
    static void Accept()
    {
        explain += card != null ? $"✓ {card.steps[step].how}  =  {card.steps[step].value.ToString("0.###", CultureInfo.InvariantCulture)} {card.steps[step].unit}\n" : $"✓ {parts[step].label} {parts[step].raw}\n";
        note = "Верно!"; typed = ""; wrong = 0; Sfx.Tone(600, 1000, .2f);
        if (++step < Count) { Arm(); return; }
        done = true;
        var key = "zbook" + chapter + "." + number;
        if (PlayerPrefs.GetInt(key) == 0)
        {
            int stars = mistakes == 0 ? 3 : 1;
            PlayerPrefs.SetInt(key, 1); Progress.AddExtra(stars);
            note = $"Задача решена!  +{stars} ★";
        }
        else note = "Задача решена!";
        Sfx.Fanfare();
    }
    static int Count => card != null ? card.steps.Length : parts.Count;

    // Правильный ход для автопроверки.
    public static void Auto()
    {
        if (done || Count == 0) return;
        if (card != null) Answer(card.steps[step].value.ToString(CultureInfo.InvariantCulture));
        else if (Numbers(parts[step].raw).Length > 0) Answer(parts[step].raw);
        else Reveal();
    }
    public static bool Done => done;
    public static Lab Sandbox => lab;

    // Опыт собирается только сейчас, когда задачу открыли, — и только если для неё написана своя сцена.
    static Lab Build() => card == null ? null : new StoryLab(card);

    // Формулы темы — общее объяснение для задач, к которым нет отдельного разбора.
    static readonly string[] Topic =
    {
        "Единицы и векторы: переведи всё в СИ; векторы складывай по осям.\nDx = D·cos θ,  Dy = D·sin θ,  D = √(Dx² + Dy²)",
        "Движение по прямой: выпиши s, t, v, a и выбери формулу без лишней буквы.\ns = vt   v = v₀ + at   s = v₀t + at²/2   v² = v₀² + 2as   падение: a = g",
        "Движение на плоскости: горизонталь и вертикаль считаются отдельно, время общее.\nx = v₀cos θ·t    y = v₀sin θ·t − gt²/2",
        "Законы Ньютона: нарисуй все силы, сложи по осям и приравняй к ma.\nΣF = ma    Fтр = μN    P = mg",
        "Равновесие: сумма сил равна нулю и сумма моментов равна нулю.\nτ = F·l    F₁l₁ = F₂l₂",
        "Работа и энергия: чего было, столько и осталось, минус потери на трение.\nA = F s cos θ   Ek = mv²/2   Ep = mgh   E = kx²/2   N = A/t",
        "Импульс: до и после удара сумма mv одна и та же.\np = mv    J = FΔt = Δp    m₁v₁ + m₂v₂ = m₁u₁ + m₂u₂",
        "Окружность и тяготение: направленная к центру сила равна mv²/r.\nv = ωr    a = v²/r    F = GMm/r²",
        "Колебания и волны: период зависит от системы, а не от размаха.\nT = 2π√(m/k)    T = 2π√(l/g)    v = λf",
    };

    static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

    public static void Draw(float w)
    {
        Fill(new Rect(0, 0, w, 900), Art.Deep);
        GUI.Label(new Rect(0, 4, w, 56), $"ЗАДАЧА {chapter}.{number}" + (card != null ? " · " + card.title : ""), Ui.Title);

        // слева — сама задача из книги
        Ui.Box(new Rect(14, 66, 440, 590), Ui.Card);
        if (picture != null)
        {
            float k = Mathf.Min(420f / picture.width, 556f / picture.height);
            GUI.DrawTexture(new Rect(234 - picture.width * k / 2, 76, picture.width * k, picture.height * k), picture);
            GUI.Label(new Rect(14, 632, 440, 20), $"из твоей книги, стр. {item?.page}", Ui.Center);
        }
        else if (card != null)
        {
            string given = string.Join("\n", card.vars.Select(v => $"{v.name} = {Lab.N(v.v)} {v.unit}"));
            string questions = string.Join("\n", card.steps.Select((q,i) => $"{i+1}. {q.ask}"));
            GUI.Label(new Rect(34, 86, 400, 550), "<b>Дано</b>\n" + given + "\n\n<b>Найди</b>\n" + questions, Ui.Text);
        }
        else GUI.Label(new Rect(34, 90, 400, 500), string.IsNullOrWhiteSpace(item?.text)
            ? "Открой условие в своей книге." : item.text, Ui.Text);

        float x = 470, width = w - x - 14;
        if (card != null) DrawCard(x, width);
        else DrawPlain(x, width);

        if (Ui.Btn(new Rect(14, 668, 200, 40), "← К задачнику")) Close();
        int n = int.TryParse(number, out var num) ? num : 1;
        var available = Available(chapter);
        int index = Array.IndexOf(available, n);
        bool prev = index > 0, next = index >= 0 && index + 1 < available.Length;
        if (Ui.Btn(new Rect(w - 430, 668, 200, 40), "◀ предыдущая", prev)) Open(chapter, available[index - 1].ToString());
        if (Ui.Btn(new Rect(w - 214, 668, 200, 40), "следующая ▶", next)) Open(chapter, available[index + 1].ToString());
    }

    // Задача со сценой: опыт сверху; снизу — прогноз (инструмент ответа), испытание или свободный опыт.
    static void DrawCard(float x, float width)
    {
        if (show != null) { show.Draw(new Rect(x, 66, width, 596), () => show = null); return; }
        lab.Draw(new Rect(x, 66, width, 260));
        if (Ui.Btn(new Rect(x, 332, 90, 36), lab.running ? "идёт…" : "ПУСК ▶", !lab.running, true)) lab.Launch();
        if (Ui.Btn(new Rect(x + 94, 332, 90, 36), "Заново")) Mode(mode);
        string[] tabs = { "Прогноз", "Испытание", "Опыт" };
        for (int t = 0; t < 3; t++)
            if (Ui.Btn(new Rect(x + 192 + t * 134, 332, 130, 36), tabs[t], t != 1 || mission != null, mode == t)) Mode(t);
        if (Ui.Btn(new Rect(x + 600, 332, width - 600, 36), "Объясни показом")) AskShow();

        Ui.Box(new Rect(x, 374, width, 288), Ui.Card);
        if (mode == 2)
        {
            GUI.Label(new Rect(x + 12, 380, width - 24, 26), "<size=15>Свободный опыт: меняй любые величины и жми ПУСК. Что изменится? Опыт всегда идёт 3 секунды.</size>", Ui.Small);
            LabUi.Sliders(lab, new Rect(x + 12, 412, width - 24, 180));
            return;
        }
        if (mode == 1 && mission != null)
        {
            var q = card.steps[mission.step]; var name = card.vars[mission.var];
            GUI.Label(new Rect(x + 12, 378, width - 24, 50), $"<size=16><b>Испытание.</b> Пусть теперь «{q.ask.TrimEnd('?')}» = <b>{Round3(mission.target)} {q.unit}</b>. Какой для этого должна быть величина «<b>{name.name}</b>»? Выставь её, запусти опыт — и проверь.</size>", Ui.Small);
            LabUi.Sliders(lab, new Rect(x + 12, 432, width - 24, 120));
            GUI.Label(new Rect(x + 12, 556, width - 24, 56), $"<size=14>{(mission.won ? "<color=#2e8b3a>" : "<color=#c0392b>")}<b>{mission.last}</b></color>{(mission.won || mission.lost ? "" : $"   попыток: {mission.tries}")}</size>", Ui.Small);
            if (Ui.Btn(new Rect(x + 12, 616, 230, 38), "Новое испытание ↻", true, mission.won || mission.lost)) NewMission();
            return;
        }
        if (done) { GUI.Label(new Rect(x + 12, 384, width - 24, 270), $"<size=16><b>{note}</b>\n\n{explain.Trim()}\n\n{card.idea}\n\n{(mission != null ? "Дальше — вкладка «Испытание»: обратная задача из тех же формул." : "")}</size>", Ui.Small); return; }
        var p = card.steps[step];
        GUI.Label(new Rect(x + 12, 378, width - 24, 26), $"<size=17><b>Шаг {step + 1} из {Count}.</b> {p.ask}</size>", Ui.Small);
        GUI.Label(new Rect(x + 12, 404, width - 24, 22), $"<size=13>{AnswerTool.Hint}</size>", Ui.Small);
        AnswerTool.Draw(new Rect(x + 12, 428, width - 24, 172));
        if (Ui.Btn(new Rect(x + 430, 606, 160, 36), "Проверить", true, true)) Answer(AnswerTool.Value.ToString(CultureInfo.InvariantCulture));
        if (wrong >= 2) if (Ui.Btn(new Rect(x + 598, 606, width - 610, 36), "Открыть ответ")) Reveal();
        GUI.Label(new Rect(x + 12, 644, width - 24, 20), $"<size=13><color=#c0392b>{note}</color></size>", Ui.Small);
    }

    // Задача без своей сцены: только вопрос и ответ по ключу.
    static void DrawPlain(float x, float width)
    {
        Ui.Box(new Rect(x, 66, width, 454), Ui.Card, "<size=22><b>Для этой задачи отдельная сцена ещё не сделана.</b></size>\n\nЧтобы не показывать опыт, который ей не соответствует, здесь только проверка ответа по ключу книги.\n\nЗадачи со своей сценой: 2.21–2.25, 2.49–2.57, 2.80–2.89, 4.23–4.29, 6.19–6.70, 7.8–7.66.");
        Ui.Box(new Rect(x, 526, width, 140), Ui.Card);
        GUI.Label(new Rect(x + 10, 530, width - 20, 40), $"<size=13>{Topic[chapter - 1]}</size>", Ui.Small);
        if (Count == 0) GUI.Label(new Rect(x + 10, 580, width - 20, 60), "В ключе книги нет ответа к этой задаче. Обсуди её с учителем.", Ui.Center);
        else if (!done)
        {
            GUI.Label(new Rect(x + 10, 574, width - 20, 26), $"<size=17><b>Шаг {step + 1} из {Count}.</b> Вопрос {parts[step].label} — твой ответ по задаче из книги:</size>", Ui.Small);
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            typed = GUI.TextField(new Rect(x + 10, 604, 260, 36), typed, 40, Machine.Paper(22, TextAnchor.MiddleLeft));
            if (Ui.Btn(new Rect(x + 370, 604, 150, 36), "Проверить", true, true) || enter) Answer(typed);
            if (wrong >= 2 || Numbers(parts[step].raw).Length == 0) if (Ui.Btn(new Rect(x + 528, 604, 170, 36), "Показать ответ")) Reveal();
            GUI.Label(new Rect(x + 10, 642, width - 20, 22), $"<size=14><color=#c0392b>{note}</color></size>", Ui.Small);
        }
        else GUI.Label(new Rect(x + 10, 570, width - 20, 94), $"<size=14><b>{note}</b>\n{explain.Trim()}</size>", Ui.Small);
    }

    public static void Tick(float dt)
    {
        if (!Active || lab == null) return;
        LabUi.Keys(lab);
        lab.Tick(dt);
        if (mode == 1 && wasRunning && !lab.running) Judge();
        wasRunning = lab.running;
    }
}
