using System;
using System.Collections.Generic;
using UnityEngine;

// Аркада «Башня книг»: как в швейцарской системе — решил, противник сильнее; ошибся, слабее.
public static class Arcade
{
    public class Puzzle
    {
        public string text, unit;
        public double answer;
        public double[] options;
    }

    static readonly System.Random Rng = new System.Random();
    static int R(int a, int b) => Rng.Next(a, b + 1);
    static T One<T>(params T[] a) => a[Rng.Next(a.Length)];

    public static Puzzle Make(int level)
    {
        double a, b, c, d;
        bool alt = Rng.Next(2) == 0;
        switch (level)
        {
            case 1:
                a = R(2, 15); b = R(3, 20);
                return P($"Велосипедист едет {a} м/с. Какой путь он проедет за {b} с?", a * b, "м");
            case 2:
                if (alt) { a = R(2, 12); b = R(3, 9); return P($"Тело массой {a} кг разгоняется с ускорением {b} м/с². Какая сила на него действует?", a * b, "Н"); }
                a = R(3, 20); b = R(4, 12); return P($"За {b} с пройдено {a * b} м. Найди скорость.", a, "м/с");
            case 3:
                a = R(2, 8); b = R(2, 6); c = R(0, 10);
                return P($"Скорость выросла с {c} м/с до {c + a * b} м/с за {b} с. Найди ускорение.", a, "м/с²");
            case 4:
                if (alt) { a = R(2, 8) * 2; b = R(2, 10); return P($"Мяч массой {a * 100} г летит со скоростью {b} м/с. Найди кинетическую энергию.", a / 10 * b * b / 2, "Дж"); }
                a = One(36, 54, 72, 90, 108); b = R(2, 9) * 10; return P($"Машина едет {a} км/ч. Сколько метров она проедет за {b} с?", a / 3.6 * b, "м");
            case 5:
                if (alt) { a = R(2, 7); return P($"Камень отпустили, он падает {a} с. С какой высоты? g = 10 м/с².", 5 * a * a, "м"); }
                a = R(2, 20); b = R(1, 6) / 10.0; return P($"Ящик {a} кг тащат по полу, μ = {b:0.0}. Найди силу трения. g = 10.", a * b * 10, "Н");
            case 6:
                if (alt) { a = R(2, 6); b = R(3, 8); return P($"Из состояния покоя с ускорением {a} м/с². Какой путь за {b} с?", a * b * b / 2, "м"); }
                a = R(2, 9) * 20; b = R(2, 5); return P($"На коротком плече 0,5 м лежит груз {a} кг. Длинное плечо {b * .5} м. Какой силой удержать? g = 10.", a * 10 / b, "Н");
            case 7:
                a = R(2, 8) * 5; b = One(.2, .4, .5);
                return P($"Машина тормозит с {a} м/с юзом, μ = {b:0.0}. g = 10. Какой тормозной путь?", a * a / (2 * b * 10), "м");
            case 8:
                a = R(2, 10); b = R(1, 4) / 10.0; c = R(1, 5); d = a * b * 10 + a * c;
                return P($"Ящик {a} кг толкают силой {d} Н, μ = {b:0.0}, g = 10. Найди ускорение.", c, "м/с²");
            case 9:
                if (alt) { a = One(5, 20, 45, 80, 125); return P($"Горка высотой {a} м, трения нет. Какая скорость внизу? g = 10.", Math.Sqrt(20 * a), "м/с"); }
                a = R(2, 6); b = R(2, 5); c = a * R(2, 4); return P($"Тележка {c} кг со скоростью {b} м/с сцепилась с такой же по массе, стоящей на месте, а на них упал груз {a} кг. Найди общую скорость.", c * b / (2 * c + a), "м/с");
            default:
                if (alt) { a = R(2, 6); b = R(2, 5); c = R(1, 3); d = R(3, 6); return P($"Сани {a} кг из покоя тянут силой {a * (b + c)} Н, трение {a * c} Н. Какой путь за {d} с?", b * d * d / 2.0, "м"); }
                a = One(5, 20, 45); b = One(.2, .25, .5); return P($"Санки съехали с гладкой горки высотой {a} м на снег с μ = {b}. Сколько метров проедут по снегу?", a / b, "м");
        }
    }

    static Puzzle P(string text, double answer, string unit)
    {
        answer = Math.Round(answer, 2);
        var set = new List<double> { answer };
        var traps = new List<double> { answer * 2, answer / 2, answer * 10, answer + 2, answer * 1.5, Math.Abs(answer - 3), answer / 10, answer + 5 };
        while (set.Count < 4)
        {
            int i = Rng.Next(traps.Count);
            var v = Math.Round(traps[i], 2);
            traps.RemoveAt(i);
            if (v > 0 && !set.Exists(x => Math.Abs(x - v) < .011)) set.Add(v);
        }
        for (int i = 3; i > 0; i--) { int j = Rng.Next(i + 1); (set[i], set[j]) = (set[j], set[i]); }
        return new Puzzle { text = text, answer = answer, unit = unit, options = set.ToArray() };
    }

    static Puzzle now;
    static int level = 1, hearts, score, floors, streak;
    static float time, fall;
    static string note = "";

    public static void Open() { now = null; note = ""; }

    static void Start()
    {
        level = 1; hearts = 3; score = 0; floors = 0; streak = 0; note = "Решай — и башня растёт."; Next();
    }

    static void Next() { now = Make(level); time = 25 + level * 5; }

    public static void Answer(double v)
    {
        if (Math.Abs(v - now.answer) < .011)
        {
            floors++; streak++; score += level * 10 + (int)time;
            note = $"Верно! +{level * 10 + (int)time} очков";
            Sfx.Tone(500 + level * 70, 900 + level * 90, .2f);
            if (level < 10) level++;
            if (floors == 5 || floors == 10 || floors == 20) { Progress.AddExtra(3); note += "   ·   +3 ★"; Sfx.Fanfare(); }
        }
        else Miss($"Нет. Было {now.answer:0.##} {now.unit}.");
        Next();
    }

    static void Miss(string why)
    {
        hearts--; streak = 0; fall = .6f;
        level = Mathf.Max(1, level - 2);
        note = why;
        Sfx.Tone(220, 70, .45f);
        if (hearts > 0) return;
        if (score > PlayerPrefs.GetInt("arcadeBest")) { PlayerPrefs.SetInt("arcadeBest", score); PlayerPrefs.Save(); note += "  Новый рекорд!"; }
    }

    static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

    static readonly string[] Ranks = { "Новичок", "Новичок", "Ученик", "Ученик", "Лаборант", "Лаборант", "Физик", "Физик", "Инженер", "Ньютон" };

    public static bool Draw(float w)
    {
        float mid = w / 2;
        Fill(new Rect(0, 0, w, 900), Art.Deep);
        GUI.Label(new Rect(0, 8, w, 58), "АРКАДА · БАШНЯ КНИГ", Ui.Title);
        bool over = now != null && hearts <= 0;

        if (now != null)
        {
            // башня из книг и человечек на ней
            var colors = new[] { Art.Red, Art.Marker, Art.Water, Sc.Green, Art.Paper };
            int shown = Mathf.Min(floors, 12);
            float wobble = fall > 0 ? Mathf.Sin(fall * 50) * fall * 30 : 0;
            Fill(new Rect(40, 650, 250, 8), Art.Wood);
            for (int i = 0; i < shown; i++) Fill(new Rect(90 + (i * 37 % 30) + wobble * i / 8f, 620 - i * 30, 130, 28), colors[i % 5]);
            float top = 650 - shown * 30, x = 165 + wobble * shown / 8f;
            Fill(new Rect(x - 13, top - 66, 26, 24), Art.Marker);
            Fill(new Rect(x - 5, top - 42, 10, 26), Art.Marker);
            Fill(new Rect(x - 18, top - 38, 36, 6), Art.Red);
            Fill(new Rect(x - 12, top - 18, 8, 18), Art.Marker);
            Fill(new Rect(x + 4, top - 18, 8, 18), Art.Marker);
            GUI.Label(new Rect(20, 664, 300, 30), $"этажей: {floors}", Ui.White);
        }
        if (Event.current.type == EventType.Repaint && fall > 0) fall -= Time.deltaTime;

        if (now == null || over)
        {
            Ui.Box(new Rect(mid - 330, 150, 660, 320), Ui.Card);
            GUI.Label(new Rect(mid - 310, 170, 620, 150), over
                ? $"<size=34><b>Башня рухнула</b></size>\n\nЭтажей: {floors}   ·   очки: {score}\n{note}"
                : "Задачи по всем восьми темам. Каждая решённая делает следующую сложнее: от одного действия до трёх.\nОшибка отнимает жизнь и опускает уровень. Жизней три.", Ui.Center);
            GUI.Label(new Rect(mid - 310, 330, 620, 30), $"Рекорд: {PlayerPrefs.GetInt("arcadeBest")}", Ui.Center);
            if (Ui.Btn(new Rect(mid - 130, 380, 260, 60), over ? "Ещё раз" : "Начать", true, true)) Start();
        }
        else
        {
            if (Event.current.type == EventType.Repaint && (time -= Time.deltaTime) <= 0) { Miss($"Время вышло. Было {now.answer:0.##} {now.unit}."); Next(); }
            GUI.Label(new Rect(mid - 420, 76, 840, 30), $"Уровень {level} из 10 · {Ranks[level - 1]}     {new string('♥', Mathf.Max(0, hearts))}     очки {score}     серия {streak}", Ui.White);
            for (int i = 0; i < 10; i++) Fill(new Rect(mid - 200 + i * 40, 112, 34, 10), i < level ? Art.Marker : Art.Line);
            Ui.Box(new Rect(mid - 300, 140, 760, 180), Ui.Card, $"<size=28>{now.text}</size>");
            Fill(new Rect(mid - 300, 328, 760 * Mathf.Clamp01(time / (25 + level * 5)), 10), time < 10 ? Art.Red : Art.Marker);
            for (int i = 0; i < 4; i++)
                if (Ui.Btn(new Rect(mid - 300 + i % 2 * 386, 360 + i / 2 * 100, 374, 86), $"<size=30>{now.options[i]:0.##} {now.unit}</size>")) { Answer(now.options[i]); break; }
            if (note != "") Ui.Box(new Rect(mid - 300, 580, 760, 54), Ui.Dark, note);
        }
        return Ui.Btn(new Rect(w - 246, 668, 230, 40), "← В зал артефактов");
    }
}
