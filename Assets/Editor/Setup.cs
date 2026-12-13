using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Setup
{
    [MenuItem("Между строк/1. Создать сцену")]
    public static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Resources");
        if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Base.mat") == null)
        {
            var mat = new Material(Shader.Find("Standard"));
            mat.SetFloat("_Glossiness", 0.1f);
            AssetDatabase.CreateAsset(mat, "Assets/Resources/Base.mat");
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.08f, 0.10f);
        cam.transform.position = new Vector3(9, 7, -19);
        var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 0.75f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.45f;
        sun.transform.rotation = Quaternion.Euler(35, -25, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
        new GameObject("Game", typeof(Game));
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        PlayerSettings.productName = "Между строк";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // открывается с любого простого сервера
        AssetDatabase.SaveAssets();
    }

    // Перебирает все значения каждой задачи: выигрывать должно ровно одно.
    [MenuItem("Между строк/2. Самопроверка задач")]
    public static void SelfCheck()
    {
        int bad = 0, total = 0;
        foreach (var sec in Levels.All)
            foreach (var group in new[] { sec.train, sec.boss })
                foreach (var p in group)
                {
                    total++;
                    var found = new System.Collections.Generic.List<double>();
                    int n = (int)System.Math.Round((p.max - p.min) / p.step);
                    for (int i = 0; i <= n; i++) { double v = System.Math.Round(p.min + i * p.step, 3); if (p.Wins(v)) found.Add(v); }
                    if (found.Count != 1 || System.Math.Abs(found[0] - p.answer) > 1e-6 || p.Wins(p.start))
                    { bad++; Debug.Log($"SELFCHECK ОШИБКА {sec.name} / {p.title}: выигрывают [{string.Join("; ", found)}], ожидалось {p.answer}"); }
                }
        Debug.Log($"SELFCHECK задач: {total}, ошибок: {bad}");
    }

    [MenuItem("Между строк/3. Собрать WebGL")]
    public static void BuildWeb() => Build("Build/WebGL", BuildTarget.WebGL);

    public static void BuildMac() => Build("Build/Mac/MezhduStrok.app", BuildTarget.StandaloneOSX);

    static void Build(string path, BuildTarget target)
    {
        var r = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, path, target, BuildOptions.None);
        Debug.Log("BUILD " + target + " " + r.summary.result);
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
    }

    // Машина «Оживи задачу» и генератор аркады.
    public static void CheckMachine()
    {
        var cases = new (string text, string target, double answer)[]
        {
            ("Автомобиль, движущийся со скоростью 72 км/ч, начинает тормозить и останавливается через 5 с. Какой путь он пройдёт до остановки?", "s", 50),
            ("Камень падает без начальной скорости с высоты 45 м. g = 10 м/с². Сколько времени он будет падать?", "t", 3),
            ("A 4 kg box is pushed with a force of 30 N on a floor. The coefficient of friction is 0.25. g = 10 m/s2. Find the acceleration of the box.", "a", 5),
            ("Мяч массой 500 г летит со скоростью 12 м/с. Найдите его кинетическую энергию.", "Ek", 36),
            ("Поезд движется со скоростью 20 м/с. Какой путь он пройдёт за 2 мин?", "s", 2400),
            ("Автобус трогается с места и за 10 с разгоняется до скорости 15 м/с. Найдите ускорение.", "a", 1.5),
            ("A car starts from rest and accelerates at 3 m/s2 for 4 s. How far does it travel?", "s", 24),
            ("Найдите силу, которая телу массой 5 кг сообщает ускорение 2 м/с².", "F", 10),
            ("Шайба скользит по льду и тормозит, начальная скорость 10 м/с, коэффициент трения 0,1. Какой путь она пройдёт до остановки? g = 10", "s", 50),
            ("Тело массой 2 кг подняли на высоту 10 м. Найдите потенциальную энергию. g = 10 м/с²", "Ep", 200),
            ("Подъёмный кран поднял груз массой 100 кг на высоту 12 м за 20 с. Найдите мощность. g = 10", "P", 600),
            ("Найдите выталкивающую силу, действующую на тело объёмом 0,002 м³ в воде плотностью 1000 кг/м³. g = 10", "Fa", 20),
            ("На рычаге сила 200 Н приложена на расстоянии 0,5 м от опоры. Какую силу надо приложить на расстоянии 2 м?", "F2", 50),
            ("Пружину жёсткостью 200 Н/м растянули на 5 см. Найдите силу упругости.", "F", 10),
            ("Велосипедист проехал 3 км за 10 минут. Найдите его скорость.", "v", 5),
            ("Автомобиль движется со скоростью 20 м/с, тормозит 5 с и остановился. Какой путь он проедет за это время?", "s", 50),
            ("Автомобиль движется со скоростью 20 м/с и тормозит до 10 м/с за 5 с. Какой путь он проедет за это время?", "s", 75),
            ("Автомобиль со скоростью 20 м/с тормозит с замедлением 2 м/с² в течение 5 с. Какой путь он проедет?", "s", 75),
        };
        int bad = 0;
        foreach (var c in cases)
        {
            var t = Solver.Parse(c.text);
            var path = t.target == c.target ? Solver.Solve(t) : null;
            double got = path == null ? double.NaN : path[path.Count - 1].value;
            if (!(System.Math.Abs(got - c.answer) < .01))
            {
                bad++;
                Debug.Log($"SELFCHECK МАШИНА ОШИБКА: «{c.text}» найти {t.target}, получено {got}; дано " + string.Join(", ", t.given.ConvertAll(q => q.sym + "=" + q.si)));
            }
        }
        var partial = Solver.Parse("Автомобиль движется со скоростью 20 м/с и равномерно тормозит 5 с. Какой путь он проедет за это время?");
        if (partial.target != "s" || partial.AssumeZeroFinal || Solver.Solve(partial) != null)
        { bad++; Debug.LogError("SELFCHECK торможение без конечной скорости или замедления"); }
        // каждый уровень аркады должен проходиться: выставляем верные величины и честно моделируем
        for (int kind = 0; kind < Arcade.Kinds; kind++)
            for (int level = 1; level <= 10; level++)
                for (int i = 0; i < 20; i++)
                {
                    var lab = Arcade.Make(kind, level);
                    lab.Reset(); lab.Cheat(); lab.Launch();
                    for (int frame = 0; frame < 4000 && lab.running; frame++) { lab.Control(lab.AutoSpace, false, false); lab.AutoDrive(); lab.Tick(1f / 60); }
                    if (!lab.won) { bad++; Debug.Log($"SELFCHECK АРКАДА ОШИБКА {lab.title} уровень {level}: {lab.result} | {lab.task}"); break; }
                }
        Debug.Log($"SELFCHECK машина и аркада: задач {cases.Length + 1}, ошибок {bad}");
    }

    // Ответы каждой сцены задачника против ключа из личной копии книги (если она подготовлена).
    public static void CheckBook()
    {
        var path = System.IO.Path.Combine(Book.Folder, "problems.tsv");
        var key = new System.Collections.Generic.Dictionary<string, string>();
        if (System.IO.File.Exists(path))
            foreach (var line in System.IO.File.ReadAllLines(path)) { var f = line.Split('\t'); if (f.Length >= 3) key[f[0]] = f[2]; }
        if (key.Count == 0) Debug.Log("SELFCHECK книга не подготовлена, ответы с ключом не сверялись");
        bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
        bool CheckScene(Scene2D sc)
        {
            for (int i = 0; i <= 10; i++)
            {
                double t = sc.T * i / 10;
                if (sc.actors.Any(a => !Finite(a.x(t)) || !Finite(a.y(t))) || sc.bars.Any(b => !Finite(b.value(t)))) return false;
            }
            return sc.marks.All(mark => Finite(mark.a) && Finite(mark.b));
        }
        int agree = 0, differ = 0;
        foreach (var s in Stories.All.Values)
        {
            var lab = new StoryLab(s);
            if (!CheckScene(lab.Current)) Debug.LogError("SELFCHECK сцена сломана " + s.id);
            foreach (var q in s.steps)
                if (q.value != 0 && Book.MatchesAnswer(-q.value, q.value)) Debug.LogError("SELFCHECK принят неверный знак " + s.id);
            // крайние положения ползунков не должны ломать сцену
            for (int i = 0; i < lab.vars.Count; i++)
                foreach (var end in new[] { lab.vars[i].min, lab.vars[i].max })
                {
                    double keep = lab.vars[i].v; lab.vars[i].v = end;
                    try { if (!CheckScene(lab.Current)) Debug.LogError($"SELFCHECK сцена {s.id}, параметр {i}, граница {end}"); }
                    catch (System.Exception e) { Debug.LogError($"SELFCHECK сцена падает {s.id}: {e.Message}"); }
                    lab.vars[i].v = keep;
                }
            if (!key.TryGetValue(s.id, out var answer)) continue;
            var numbers = new System.Collections.Generic.List<double>();
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(answer ?? "", @"\d+(?:[.,]\d+)?"))
                numbers.Add(double.Parse(m.Value.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture));
            foreach (var q in s.steps)
            {
                double v = System.Math.Abs(q.value);
                // ключ может быть в других единицах: кДж, ×10⁵
                bool ok = numbers.Exists(n => new[] { 1.0, 10, 100, 1000, 10000, 100000, .001 }.Any(k => System.Math.Abs(n * k - v) <= System.Math.Max(.006, v * .02)));
                if (v == 0 && (answer ?? "").Contains("zero")) ok = true;
                if (ok) agree++; else { differ++; Debug.Log($"SELFCHECK расхождение {s.id} «{q.ask}» у меня {q.value:0.###} | ключ: {answer}"); }
            }
        }
        int missions = 0, none = 0, broken = 0;
        foreach (var s in Stories.All.Values)
            for (int seed = 0; seed < 30; seed++)
            {
                var lab = new StoryLab(s);
                var m = Book.MakeMission(s, lab, new System.Random(seed));
                if (m == null) { if (seed == 0) { none++; Debug.Log("SELFCHECK нет испытания " + s.id); } break; }
                missions++;
                // выставленный верно ответ должен давать цель
                var v = System.Array.ConvertAll(s.vars, x => x.v); v[m.var] = m.answer;
                double got = s.steps[m.step].f(v);
                if (!Finite(got) || !CheckScene(s.scene(v)) || System.Math.Abs(got - m.target) > System.Math.Max(.006, System.Math.Abs(m.target) * .03)) { broken++; Debug.LogError($"SELFCHECK испытание сломано {s.id}"); }
            }
        Debug.Log($"SELFCHECK испытания: создано {missions}, задач без испытания {none}, сломано {broken}");
        Debug.Log($"SELFCHECK задачник: сцен {Stories.All.Count}, ответов совпало {agree}, не совпало {differ}");
    }

    public static void CheckAll() { SelfCheck(); CheckMachine(); CheckBook(); }

    public static void CreateAndCheck() { CreateScene(); SelfCheck(); }
}
