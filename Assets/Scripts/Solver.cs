using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

// Понимает условие задачи обычными словами (русский и английский) и сам находит путь решения.
// Без интернета и нейросетей: числа с единицами → «дано», ключевые слова → «найти», цепочка формул.
public class Given
{
    public string dim, sym, raw;
    public double si;
    public int at;
}

public class Rule
{
    public string target, text;
    public string[] need;
    public Func<double[], double> f;
    public Func<Task, bool> when;
}

public class Step
{
    public Rule rule;
    public double value;
}

public class Task
{
    public string text, target;
    public List<Given> given = new List<Given>();
    public bool fall, brake, stops, rest, accel, lever;
    public bool AssumeZeroFinal => stops && !given.Any(q => q.sym == "v");
    public double g = 10;

    public bool Uniform => !accel;
    public double Sign => brake ? -1 : 1;
}

public static class Solver
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static readonly Dictionary<string, (string sym, string name, string unit)> Vars = new Dictionary<string, (string, string, string)>
    {
        { "s", ("s", "путь", "м") }, { "t", ("t", "время", "с") }, { "v0", ("v₀", "начальная скорость", "м/с") }, { "v", ("v", "скорость", "м/с") },
        { "a", ("a", "ускорение", "м/с²") }, { "m", ("m", "масса", "кг") }, { "F", ("F", "сила", "Н") }, { "Ftr", ("Fтр", "сила трения", "Н") },
        { "mu", ("μ", "коэффициент трения", "") }, { "h", ("h", "высота", "м") }, { "A", ("A", "работа", "Дж") }, { "Ek", ("Eк", "кинетическая энергия", "Дж") },
        { "Ep", ("Eп", "потенциальная энергия", "Дж") }, { "P", ("N", "мощность", "Вт") }, { "p", ("p", "импульс", "кг·м/с") }, { "k", ("k", "жёсткость", "Н/м") },
        { "x", ("x", "удлинение", "м") }, { "rho", ("ρ", "плотность", "кг/м³") }, { "V", ("V", "объём", "м³") }, { "Fa", ("Fа", "сила Архимеда", "Н") },
        { "F1", ("F₁", "первая сила", "Н") }, { "F2", ("F₂", "вторая сила", "Н") }, { "l1", ("l₁", "первое плечо", "м") }, { "l2", ("l₂", "второе плечо", "м") },
        { "W", ("P", "вес", "Н") },
    };

    // Какие роли может играть число с такой единицей — по ним игрок переключает «дано».
    public static readonly Dictionary<string, string[]> Roles = new Dictionary<string, string[]>
    {
        { "len", new[] { "s", "h", "x", "l1", "l2" } }, { "speed", new[] { "v0", "v" } }, { "acc", new[] { "a" } }, { "time", new[] { "t" } },
        { "mass", new[] { "m" } }, { "force", new[] { "F", "Ftr", "F1", "F2", "Fa", "W" } }, { "energy", new[] { "A", "Ek", "Ep" } },
        { "power", new[] { "P" } }, { "stiff", new[] { "k" } }, { "density", new[] { "rho" } }, { "volume", new[] { "V" } }, { "mu", new[] { "mu" } },
    };

    static readonly (string pattern, string dim, double k)[] Units =
    {
        (@"км\s*/\s*ч|km\s*/\s*h(?:r)?", "speed", 1 / 3.6), (@"м\s*/\s*с\s*(?:²|\^?2)|m\s*/\s*s\s*(?:²|\^?2)", "acc", 1),
        (@"м\s*/\s*с|m\s*/\s*s", "speed", 1), (@"г\s*/\s*см\s*(?:³|\^?3)|g\s*/\s*cm\s*(?:³|\^?3)", "density", 1000),
        (@"кг\s*/\s*м\s*(?:³|\^?3)|kg\s*/\s*m\s*(?:³|\^?3)", "density", 1), (@"Н\s*/\s*м|N\s*/\s*m", "stiff", 1),
        (@"см\s*(?:³|\^3|3)|cm\s*(?:³|\^3|3)", "volume", 1e-6), (@"м\s*(?:³|\^3|3)|m\s*(?:³|\^3|3)", "volume", 1), (@"литр(?:а|ов)?|л|litres?|liters?|L", "volume", .001),
        (@"кДж|kJ", "energy", 1000), (@"Дж|J", "energy", 1), (@"кВт|kW", "power", 1000), (@"Вт|W", "power", 1),
        (@"кН|kN", "force", 1000), (@"ньютон(?:а|ов)?|newtons?|Н|N", "force", 1),
        (@"километр(?:а|ов)?|kilomet(?:er|re)s?|км|km", "len", 1000), (@"сантиметр(?:а|ов)?|centimet(?:er|re)s?|см|cm", "len", .01), (@"мм|mm", "len", .001),
        (@"минут[аы]?|мин|minutes?|min", "time", 60), (@"час(?:а|ов)?|ч|hours?|h", "time", 3600), (@"секунд[аыу]?|сек|с|seconds?|sec|s", "time", 1),
        (@"метр(?:а|ов)?|met(?:er|re)s?|м|m", "len", 1),
        (@"килограмм(?:а|ов)?|kilograms?|кг|kg", "mass", 1), (@"тонн[аы]?|tons?|tonnes?|т", "mass", 1000), (@"грамм(?:а|ов)?|grams?|г|g", "mass", .001),
    };

    static bool Has(string s, string pattern) => Regex.IsMatch(s, pattern, RegexOptions.IgnoreCase);

    public static Task Parse(string source)
    {
        var t = new Task { text = source.Trim() };
        var s = Regex.Replace(t.text, @"(\d),(\d)", "$1.$2").Replace(' ', ' ');

        var g = Regex.Match(s, @"(?<![\p{L}])g\s*[=≈]\s*(\d+(?:\.\d+)?)(\s*(?:м|m)\s*/\s*(?:с|s)\s*(?:²|\^?2))?");
        if (g.Success) { t.g = double.Parse(g.Groups[1].Value, Inv); s = s.Remove(g.Index, g.Length).Insert(g.Index, new string(' ', g.Length)); }

        var mu = Regex.Match(s, @"(?:μ|коэффициент[^.\d]{0,30}|coefficient[^.\d]{0,45})\s*(?:=|равен|is|of)?\s*(0\.\d+)", RegexOptions.IgnoreCase);
        if (mu.Success) t.given.Add(new Given { dim = "mu", sym = "mu", si = double.Parse(mu.Groups[1].Value, Inv), raw = mu.Groups[1].Value, at = mu.Groups[1].Index });

        string all = string.Join("|", Units.Select((u, i) => $"(?<u{i}>(?:{u.pattern}))"));
        foreach (Match m in Regex.Matches(s, @"(?<![\p{L}\d.])(\d+(?:\.\d+)?)\s*(?:" + all + @")(?![\p{L}\d/²³])"))
            for (int i = 0; i < Units.Length; i++)
                if (m.Groups["u" + i].Success)
                {
                    t.given.Add(new Given { dim = Units[i].dim, si = double.Parse(m.Groups[1].Value, Inv) * Units[i].k, raw = m.Value.Trim(), at = m.Index });
                    break;
                }
        t.given = t.given.OrderBy(x => x.at).ToList();

        t.fall = Has(s, @"пада|свободн\w* паден|уронил|роня|сбросил|fall|drop");
        // Торможение задаёт направление ускорения, но само по себе не означает остановку.
        t.stops = Has(s, @"\b(?:до\s+(?:полной\s+)?остановки|останови(?:тся|ться|лся|лась|лось|лись)|остановятся|останавлива(?:ется|ются|лся|лась|лись)|stops|stopped|(?:comes?|came)\s+to\s+rest|to\s+(?:a\s+)?(?:full\s+)?stop)\b")
            && !Has(s, @"\b(?:не\s+(?:полностью\s+)?останов|не\s+останавлива|без\s+останов|not\s+stop|without\s+stopping)");
        t.brake = t.stops || Has(s, @"тормоз|замедл|brak|decelerat|slows? down");
        t.rest = Has(s, @"из состояния покоя|с места|из покоя|без начальной скорости|from rest|starts? at rest");
        t.lever = Has(s, @"рычаг|качел|плеч|lever|seesaw|pivot|fulcrum");
        t.accel = t.fall || t.brake || t.rest || t.given.Any(x => x.dim == "acc") || Has(s, @"ускор|разгон|разгоня|accelerat|speeds? up");

        AssignRoles(t, s);
        t.target = FindTarget(t, s);
        return t;
    }

    static void AssignRoles(Task t, string s)
    {
        int speeds = t.given.Count(x => x.dim == "speed"), arms = 0, forces = 0;
        foreach (var q in t.given)
        {
            if (q.dim == "mu") continue;
            int from = Math.Max(0, q.at - 45);
            var before = s.Substring(from, q.at - from);
            var clause = before.Split('.', ';', '!', '?').Last();
            var around = clause + s.Substring(q.at, Math.Min(s.Length - q.at, 25)).Split('.', ';', '!', '?')[0];
            switch (q.dim)
            {
                case "speed":
                    if (Has(clause, @"конечн|final|до скорости|to (a )?(speed|velocity)|reach|достиг") ||
                        (t.brake && Has(clause, @"\b(?:до|to)\s*$"))) q.sym = "v";
                    else if (Has(clause, @"начальн|initial") && speeds == 1) q.sym = "v0";
                    else if (speeds > 1) q.sym = q == t.given.First(x => x.dim == "speed") ? "v0" : "v";
                    else q.sym = t.brake ? "v0" : t.rest || t.fall ? "v" : t.accel ? "v0" : "v";
                    break;
                case "len":
                    if (t.lever) q.sym = arms++ == 0 ? "l1" : "l2";
                    else if (Has(around, @"растян|растяг|сжат|сжима|удлин|compress|stretch|extension")) q.sym = "x";
                    else q.sym = t.fall || Has(around, @"высот|height|high|вертикал|поднят|поднима|lift|raise") ? "h" : "s";
                    break;
                case "force":
                    if (t.lever) q.sym = forces++ == 0 ? "F1" : "F2";
                    else q.sym = Has(clause, @"трени|friction") ? "Ftr" : Has(clause, @"архимед|выталкив|buoyan") ? "Fa" : "F";
                    break;
                case "energy":
                    q.sym = Has(clause, @"кинетич|kinetic") ? "Ek" : Has(clause, @"потенц|potential") ? "Ep" : "A";
                    break;
                default: q.sym = Roles[q.dim][0]; break;
            }
        }
    }

    static string FindTarget(Task t, string s)
    {
        var q = Regex.Match(s, @"(найд|найти|определ|вычисл|рассчит|чему|как(ое|ая|ой|ова|ую|ово)\b|сколько|за какое|на какую|find|calculate|determine|what|how)", RegexOptions.IgnoreCase);
        var ask = q.Success ? s.Substring(q.Index) : s;
        (string pattern, string sym)[] words =
        {
            (@"начальн\w* скорост|initial (speed|velocity)", "v0"), (@"сил\w* трения|friction(al)? force|force of friction", "Ftr"),
            (@"сил\w* архимеда|выталкивающ|buoyant|upthrust", "Fa"), (@"кинетическ|kinetic", "Ek"), (@"потенциальн|potential", "Ep"),
            (@"коэффициент|coefficient", "mu"), (@"ускорени|acceleration", "a"), (@"мощност|power", "P"), (@"работ|work", "A"), (@"импульс|momentum", "p"),
            (@"жёсткост|жесткост|stiffness|spring constant", "k"), (@"удлин|растян|растяж|сжат|extension|compress", "x"),
            (@"плотност|density", "rho"), (@"объ[её]м|volume", "V"), (@"скорост|speed|velocity|how fast", "v"),
            (@"врем[яе]|за сколько|как долго|how long|time", "t"), (@"высот|глубин|height|how high|how deep", t.lever ? "l2" : "h"),
            (@"плеч|на каком расстоянии|arm", t.lever ? "l2" : "s"), (@"путь|расстояни|как далеко|пройд|distance|how far", "s"),
            (@"масс|mass|how heavy", "m"), (@"вес\b|weight", "W"), (@"сил|force", t.lever ? "F2" : "F"), (@"энерги|energy", "Ek"),
        };
        string best = null; int at = int.MaxValue;
        foreach (var w in words)
        {
            var m = Regex.Match(ask, w.pattern, RegexOptions.IgnoreCase);
            if (m.Success && m.Index < at) { at = m.Index; best = w.sym; }
        }
        if (best == "F" && t.lever) best = "F2";
        return best ?? "s";
    }

    static Rule R(string target, string text, string need, Func<double[], double> f, Func<Task, bool> when = null) =>
        new Rule { target = target, text = text, need = need.Split(' '), f = f, when = when };

    // need может содержать "g" и "sg" (+1 разгон, −1 торможение).
    public static readonly Rule[] Rules =
    {
        R("s", "s = v · t", "v t", x => x[0] * x[1], t => t.Uniform), R("v", "v = s / t", "s t", x => x[0] / x[1], t => t.Uniform), R("t", "t = s / v", "s v", x => x[0] / x[1], t => t.Uniform),
        R("h", "h = s (падение)", "s", x => x[0], t => t.fall), R("s", "s = h", "h", x => x[0], t => t.fall),
        R("a", "a = g", "g", x => x[0], t => t.fall), R("a", "a = μg", "mu g", x => x[0] * x[1], t => t.brake && !t.given.Any(q => q.sym == "F")),
        R("a", "a = F / m", "F m", x => x[0] / x[1], t => !t.given.Any(q => q.sym == "mu" || q.sym == "Ftr")),
        R("a", "a = (F − Fтр) / m", "F Ftr m", x => (x[0] - x[1]) / x[2]), R("F", "F = ma + Fтр", "m a Ftr", x => x[0] * x[1] + x[2]),
        R("F", "F = m · a", "m a", x => x[0] * x[1], t => !t.given.Any(q => q.sym == "mu" || q.sym == "Ftr")),
        R("m", "m = F / a", "F a", x => x[0] / x[1]),
        R("Ftr", "Fтр = μmg", "mu m g", x => x[0] * x[1] * x[2]), R("mu", "μ = Fтр / (mg)", "Ftr m g", x => x[0] / (x[1] * x[2])), R("m", "m = Fтр / (μg)", "Ftr mu g", x => x[0] / (x[1] * x[2])),
        R("W", "P = mg", "m g", x => x[0] * x[1]),
        R("a", "a = (v − v₀) / t", "v v0 t", x => Math.Abs(x[0] - x[1]) / x[2]), R("a", "a = (v² − v₀²) / 2s", "v v0 s", x => Math.Abs(x[0] * x[0] - x[1] * x[1]) / (2 * x[2])),
        R("a", "a = 2(s − v₀t) / t²", "s v0 t", x => Math.Abs(2 * (x[0] - x[1] * x[2])) / (x[2] * x[2]), t => t.accel),
        R("v", "v = v₀ ± at", "v0 a t sg", x => x[0] + x[3] * x[1] * x[2]), R("v0", "v₀ = v ∓ at", "v a t sg", x => x[0] - x[3] * x[1] * x[2]),
        R("v", "v = √(v₀² ± 2as)", "v0 a s sg", x => Math.Sqrt(x[0] * x[0] + x[3] * 2 * x[1] * x[2]), t => t.accel),
        R("v0", "v₀ = √(v² ∓ 2as)", "v a s sg", x => Math.Sqrt(x[0] * x[0] - x[3] * 2 * x[1] * x[2]), t => t.accel),
        R("t", "t = (v − v₀) / a", "v v0 a", x => Math.Abs(x[0] - x[1]) / x[2]),
        R("t", "t = √(2s / a)", "s a v0", x => x[2] == 0 ? Math.Sqrt(2 * x[0] / x[1]) : double.NaN, t => t.accel && !t.brake),
        R("s", "s = v₀t ± at²/2", "v0 a t sg", x => x[0] * x[2] + x[3] * x[1] * x[2] * x[2] / 2, t => t.accel),
        R("s", "s = (v² − v₀²) / ±2a", "v v0 a", x => Math.Abs(x[0] * x[0] - x[1] * x[1]) / (2 * x[2]), t => t.accel),
        R("s", "s = (v₀ + v) t / 2", "v0 v t", x => (x[0] + x[1]) * x[2] / 2, t => t.accel),
        R("A", "A = F · s", "F s", x => x[0] * x[1]), R("s", "s = A / F", "A F", x => x[0] / x[1]), R("F", "F = A / s", "A s", x => x[0] / x[1]),
        R("A", "A = mgh", "m g h", x => x[0] * x[1] * x[2], t => !t.given.Any(q => q.sym == "F")),
        R("P", "N = A / t", "A t", x => x[0] / x[1]), R("A", "A = N · t", "P t", x => x[0] * x[1]), R("t", "t = A / N", "A P", x => x[0] / x[1]),
        R("Ek", "Eк = mv² / 2", "m v", x => x[0] * x[1] * x[1] / 2), R("v", "v = √(2Eк / m)", "Ek m", x => Math.Sqrt(2 * x[0] / x[1])), R("m", "m = 2Eк / v²", "Ek v", x => 2 * x[0] / (x[1] * x[1])),
        R("Ep", "Eп = mgh", "m g h", x => x[0] * x[1] * x[2]), R("h", "h = Eп / mg", "Ep m g", x => x[0] / (x[1] * x[2])), R("m", "m = Eп / gh", "Ep g h", x => x[0] / (x[1] * x[2])),
        R("v", "v = √(2gh)", "g h", x => Math.Sqrt(2 * x[0] * x[1]), t => t.fall), R("h", "h = v² / 2g", "v g", x => x[0] * x[0] / (2 * x[1]), t => t.fall || !t.given.Any(q => q.dim == "len")),
        R("p", "p = m · v", "m v", x => x[0] * x[1]), R("v", "v = p / m", "p m", x => x[0] / x[1]), R("m", "m = p / v", "p v", x => x[0] / x[1]),
        R("F", "F = k · x", "k x", x => x[0] * x[1]), R("k", "k = F / x", "F x", x => x[0] / x[1]), R("x", "x = F / k", "F k", x => x[0] / x[1]),
        R("Ep", "Eп = kx² / 2", "k x", x => x[0] * x[1] * x[1] / 2),
        R("rho", "ρ = m / V", "m V", x => x[0] / x[1]), R("m", "m = ρ · V", "rho V", x => x[0] * x[1]), R("V", "V = m / ρ", "m rho", x => x[0] / x[1]),
        R("Fa", "Fа = ρgV", "rho g V", x => x[0] * x[1] * x[2]), R("V", "V = Fа / ρg", "Fa rho g", x => x[0] / (x[1] * x[2])),
        R("F2", "F₂ = F₁l₁ / l₂", "F1 l1 l2", x => x[0] * x[1] / x[2]), R("l2", "l₂ = F₁l₁ / F₂", "F1 l1 F2", x => x[0] * x[1] / x[2]),
        R("F1", "F₁ = m·g", "m g", x => x[0] * x[1], t => t.lever),
    };

    // Путь от «дано» к «найти»; null — машина такую задачу пока не умеет.
    public static List<Step> Solve(Task t)
    {
        var known = new Dictionary<string, double> { { "g", t.g }, { "sg", t.Sign } };
        foreach (var q in t.given) if (!known.ContainsKey(q.sym)) known[q.sym] = q.si;
        if (known.ContainsKey(t.target)) return null;
        if ((t.rest || t.fall) && !known.ContainsKey("v0")) known["v0"] = 0;
        if (t.AssumeZeroFinal) known["v"] = 0;

        var from = new Dictionary<string, Step>();
        bool moved = true;
        while (moved && !known.ContainsKey(t.target))
        {
            moved = false;
            foreach (var r in Rules)
            {
                if (known.ContainsKey(r.target) || (r.when != null && !r.when(t)) || !r.need.All(known.ContainsKey)) continue;
                double v = r.f(r.need.Select(n => known[n]).ToArray());
                if (double.IsNaN(v) || double.IsInfinity(v) || v < 0) continue;
                known[r.target] = v;
                from[r.target] = new Step { rule = r, value = v };
                moved = true;
                if (r.target == t.target) break;
            }
        }
        if (!from.ContainsKey(t.target)) return null;

        var path = new List<Step>();
        void Walk(string sym)
        {
            if (!from.TryGetValue(sym, out var step) || path.Contains(step)) return;
            foreach (var n in step.rule.need) Walk(n);
            path.Add(step);
        }
        Walk(t.target);
        return path;
    }

    // Все величины задачи после решения — для анимации опыта.
    public static Dictionary<string, double> Values(Task t, List<Step> path)
    {
        var d = new Dictionary<string, double> { { "g", t.g } };
        foreach (var q in t.given) d[q.sym] = q.si;
        if (t.rest || t.fall) { if (!d.ContainsKey("v0")) d["v0"] = 0; }
        if (t.AssumeZeroFinal) d["v"] = 0;
        foreach (var p in path) d[p.rule.target] = p.value;
        return d;
    }

    public static string N(double v) => Math.Round(v, Math.Abs(v) < 1 ? 3 : 2).ToString("0.###", new CultureInfo("ru-RU"));
}
