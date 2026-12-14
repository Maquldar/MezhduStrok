#if UNITY_WEBGL && !UNITY_EDITOR
using PlayerPrefs = AtlasSave;
#endif
using System;
using UnityEngine;

// Аркада «Полигон»: каждый уровень — живой опыт с целью. Считаешь, выставляешь величины, запускаешь.
public static class Arcade
{
    static readonly System.Random Rng = new System.Random();
    static Lab lab;
    static int level, hearts, score, kind, tries;
    static bool hinted, paid;
    public static Lab Current => lab;
    public static int Level => level;
    public static int Hearts => hearts;

    public const int Kinds = 8;
    public static Lab Make(int k, int lvl) => k switch
    {
        0 => CarLab.Braking(Rng, lvl),
        1 => CannonLab.Arcade(Rng, lvl),
        2 => SpringLab.Arcade(Rng, lvl),
        3 => BuoyLab.Arcade(Rng, lvl),
        4 => LeverLab.Arcade(Rng, lvl),
        5 => CarLab.Thrust(Rng, lvl),
        6 => InclineLab.Arcade(Rng, lvl),
        _ => CollideLab.Arcade(Rng, lvl),
    };

    public static void Open() { lab = null; }

    public static void Begin() { level = 1; hearts = 5; score = 0; kind = Rng.Next(Kinds); Next(); }

    static void Next()
    {
        kind = (kind + (level == 1 ? 0 : 1 + Rng.Next(2) * 2)) % Kinds;      // соседние уровни всегда разные
        lab = Make(kind, level);
        lab.Reset(); tries = 0; hinted = paid = false;
    }

    public static void Tick(float dt)
    {
        if (lab == null) return;
        LabUi.Keys(lab);
        bool was = lab.running;
        lab.Tick(dt);
        if (was && !lab.running) Finished();
    }

    static void Finished()
    {
        if (lab.won)
        {
            if (paid) return;
            paid = true;
            score += level * 100 - (hinted ? 30 : 0) - Math.Min(50, (tries - 1) * 20);
            if (level % 3 == 0) Progress.AddExtra(3);
        }
        else
        {
            hearts--;
            if (hearts <= 0 && score > PlayerPrefs.GetInt("arcadeBest")) { PlayerPrefs.SetInt("arcadeBest", score); PlayerPrefs.Save(); }
        }
    }

    public static void Fire() { if (lab != null && !lab.running && hearts > 0 && !lab.won) { tries++; lab.Launch(); } }
    public static void Advance()
    {
        if (lab == null || !lab.won) return;
        level++;
        Next();
    }

    public static void Draw(float w, Action leave)
    {
        float mid = w / 2;
        Lab.Fill(new Rect(0, 0, w, 900), Art.Deep);
        if (lab == null || hearts <= 0 && !lab.running)
        {
            GUI.Label(new Rect(0, 60, w, 60), "АРКАДА · ФИЗИЧЕСКИЙ ПОЛИГОН", Ui.Title);
            Ui.Box(new Rect(mid - 360, 160, 720, 330), Ui.Card);
            GUI.Label(new Rect(mid - 335, 176, 670, 210), lab != null
                ? $"<size=34><b>Жизни кончились</b></size>\n\nДошёл до уровня {level}   ·   очки: {score}"
                : "Торможение, пушка, пружина, подлодка, качели, разгон, горка, таран.\n\nКаждый уровень — настоящий опыт: силы нарисованы стрелками, движение идёт в реальном времени.\nПосчитай, выставь величины ползунками и жми ПУСК. Промах — минус жизнь, всего их пять.\nС каждым уровнем допуск меньше.", Ui.Center);
            GUI.Label(new Rect(mid - 335, 392, 670, 26), $"Рекорд: {PlayerPrefs.GetInt("arcadeBest")}", Ui.Center);
            if (Ui.Btn(new Rect(mid - 130, 424, 260, 54), lab != null ? "Ещё раз" : "Начать", true, true)) Begin();
        }
        else
        {
            Ui.Box(new Rect(14, 8, w - 28, 70), Ui.Card, $"<size=15>Уровень {level} · <b>{lab.title}</b>     {new string('♥', Mathf.Max(0, hearts))}     очки {score}</size>\n<size=20>{lab.task}</size>");
            lab.Draw(new Rect(14, 84, w - 28, 384));
            LabUi.Sliders(lab, new Rect(14, 474, w - 28, 108));
            string say = lab.result != "" ? (lab.won ? "<color=#8dff9a>ПОПАЛ!</color> " : "<color=#ff8a80>Мимо.</color> ") + lab.result : hinted ? lab.hint : lab.Keys;
            Ui.Box(new Rect(14, 586, w - 28, 40), Ui.Dark, $"<size=17>{say}</size>");
            if (lab.won) { if (Ui.Btn(new Rect(mid - 150, 634, 300, 50), "Дальше ▶", true, true)) Advance(); }
            else if (Ui.Btn(new Rect(mid - 150, 634, 300, 50), lab.running ? "идёт опыт…" : "ПУСК ▶", !lab.running, true)) Fire();
            if (Ui.Btn(new Rect(mid + 170, 642, 200, 36), "Формула (−30)", !hinted)) hinted = true;
        }
        if (Ui.Btn(new Rect(w - 246, 674, 230, 38), "← В зал артефактов")) { lab = null; leave(); }
    }
}
