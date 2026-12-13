using System;
using System.Globalization;
using UnityEngine;

// Общая панель управления опытом: ползунки, ПУСК, клавиши.
public static class LabUi
{
    public static void Sliders(Lab lab, Rect r)
    {
        int shown = lab.vars.Count;
        float rowH = Mathf.Min(34, r.height / Mathf.CeilToInt(shown / 2f));
        for (int i = 0; i < shown; i++)
        {
            var v = lab.vars[i];
            float w = r.width / 2 - 6, x = r.x + i % 2 * (w + 12), y = r.y + i / 2 * rowH;
            Ui.Box(new Rect(x, y, w, rowH - 3), v.locked ? Ui.Dark : Ui.Card);
            GUI.Label(new Rect(x + 8, y + 5, w * .42f, 22), $"<size=13>{(v.locked ? "<color=#ffffff>" : "")}{v.name}{(v.locked ? "</color>" : "")}</size>", Ui.Small);
            var value = $"<b>{Lab.N(Math.Round(v.v, 3))} {v.unit}</b>";
            GUI.Label(new Rect(x + w - 108, y + 4, 104, 22), v.locked ? $"<color=#ffc71f>{value}</color>" : value, Ui.Small);
            if (v.locked) continue;
            bool was = GUI.enabled; GUI.enabled = !lab.running;
            double nv = v.v;
            bool changed = false;
            if (GUI.Button(new Rect(x + w * .42f + 8, y + 3, 24, rowH - 9), "−")) { nv -= v.step; changed = true; }
            float before = (float)v.v;
            float after = GUI.HorizontalSlider(new Rect(x + w * .42f + 38, y + 10, w * .58f - 182, 18), before, (float)v.min, (float)v.max);
            if (GUI.Button(new Rect(x + w - 138, y + 3, 24, rowH - 9), "+")) { nv += v.step; changed = true; }
            GUI.enabled = was;
            // значение меняет только сам игрок: иначе ползунок «подравнивал» бы его и стирал итог опыта
            if (after != before && v.step > 0) { nv = Math.Round(after / v.step) * v.step; changed = true; }
            if (!changed || lab.running) continue;
            v.v = Math.Round(Math.Max(v.min, Math.Min(v.max, nv)), 4);
            lab.Reset();
        }
    }

    public static void Keys(Lab lab)
    {
        lab.Control(Input.GetKeyDown(KeyCode.Space), Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow), Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow));
    }
}
