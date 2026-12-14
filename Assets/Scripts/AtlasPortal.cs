using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Scripting;

// The browser owns the active book, so a change of class also changes the Unity save slot.
internal static class AtlasSave
{
    public static bool Connected { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int AtlasConnected();
    [DllImport("__Internal")] static extern int AtlasReadInt(string key);
    [DllImport("__Internal")] static extern string AtlasReadString(string key);
    [DllImport("__Internal")] static extern void AtlasWriteInt(string key, int value);
    [DllImport("__Internal")] static extern void AtlasWriteString(string key, string value);
    [DllImport("__Internal")] static extern void AtlasReset();
    [DllImport("__Internal")] static extern void AtlasEvent(string kind, double value, int detail);

    public static int GetInt(string key) => Connected ? AtlasReadInt(key) : UnityEngine.PlayerPrefs.GetInt(key);
    public static string GetString(string key, string fallback) =>
        Connected ? AtlasReadString(key) : UnityEngine.PlayerPrefs.GetString(key, fallback);

    public static void SetInt(string key, int value)
    {
        if (Connected) AtlasWriteInt(key, value);
        else UnityEngine.PlayerPrefs.SetInt(key, value);
    }

    public static void SetString(string key, string value)
    {
        if (Connected) AtlasWriteString(key, value);
        else UnityEngine.PlayerPrefs.SetString(key, value);
    }

    public static void Save()
    {
        if (!Connected) UnityEngine.PlayerPrefs.Save();
    }

    public static void DeleteAll()
    {
        if (Connected) AtlasReset();
        else UnityEngine.PlayerPrefs.DeleteAll();
    }
#endif

    public static bool Connect()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        Connected = AtlasConnected() != 0;
        if (Connected) WebGLInput.captureAllKeyboardInput = false;
#endif
        return Connected;
    }

    public static void Notify(string kind, double value = 0, int detail = 0)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Connected) AtlasEvent(kind, value, detail);
#endif
    }
}

public partial class Game
{
    [Serializable, Preserve]
    public class AtlasRequest
    {
        public string mode;
        public int exercise;
        public int subject, redD, redV, blueD, delay;
        public float blueV;
        public bool sound;
    }

    public AtlasRequest TrainLesson { get; private set; }
    public float TouchMove { get; private set; }
    public bool TouchJump { get; private set; }
    bool atlasPaused;
    int lastStars = -1;
    Screen_? lastScreen;

    [Preserve]
    public void AtlasOpen(string json)
    {
        if (!AtlasSave.Connected) return;
        var request = JsonUtility.FromJson<AtlasRequest>(json);
        if (request == null) return;

        atlasPaused = false;
        Time.timeScale = 1;
        Application.targetFrameRate = 60;
        AudioListener.pause = !request.sound;
        TouchMove = 0;
        TouchJump = false;
        lastScreen = null;
        lastStars = -1;
        showThings = confirmReset = false;
        Book.Close();
        Quests.Close();
        TrainLesson = null;
        section = Mathf.Clamp(request.subject, 0, Levels.All.Count - 1);
        fade = 0;
        switch (request.mode)
        {
            case "practice":
                if (request.exercise < 0 || request.exercise >= 5) return;
                Show(Screen_.Level);
                int levelIndex = Mathf.Min(2, request.exercise);
                level = new LevelView(this, root, cam, section, levelIndex, request.exercise);
                break;
            case "trains":
                if (request.redD <= 0 || request.blueD <= 0 || request.redV <= 0 ||
                    request.delay < 0 || request.redD <= request.delay * request.redV) return;
                TrainLesson = request;
                Play(0, 0);
                break;
            case "section": Show(Screen_.Section); break;
            case "arcade": Show(Screen_.Arcade); break;
            case "quests": Show(Screen_.Quests); break;
            case "machine":
                Machine.Open();
                Show(Screen_.Machine);
                break;
            default: Show(Screen_.Menu); break;
        }
        SyncAtlas();
    }

    [Preserve]
    public void AtlasSuspend()
    {
        if (!AtlasSave.Connected) return;
        TouchMove = 0;
        TouchJump = false;
        atlasPaused = true;
        Time.timeScale = 0;
        Application.targetFrameRate = 3;
        AudioListener.pause = true;
    }

    [Preserve]
    public void AtlasAudio(int active)
    {
        if (AtlasSave.Connected && !atlasPaused) AudioListener.pause = active == 0;
    }

    [Preserve]
    public void AtlasControl(string command)
    {
        if (atlasPaused || !AtlasSave.Connected || level == null) return;
        switch (command)
        {
            case "left": TouchMove = -1; break;
            case "right": TouchMove = 1; break;
            case "jump": TouchJump = true; break;
            case "stop": TouchMove = 0; break;
        }
    }

    void LateUpdate()
    {
        if (!AtlasSave.Connected || atlasPaused) return;
        TouchJump = false;
        if (lastScreen != screen || Time.frameCount % 15 == 0) SyncAtlas();
    }

    void SyncAtlas()
    {
        if (lastScreen != screen)
        {
            lastScreen = screen;
            AtlasSave.Notify("screen", (int)screen, section);
        }
        int stars = Progress.Stars;
        if (stars == lastStars) return;
        lastStars = stars;
        AtlasSave.Notify("stars", stars);
    }

    public Problem TrainProblem()
    {
        var t = TrainLesson;
        double totalTime = (double)t.redD / t.redV;
        double available = totalTime - t.delay;
        string start = t.delay == 0 ? "Старт вместе." : $"Синий ждёт {t.delay} с.";
        return new Problem
        {
            title = "Два поезда",
            given = $"Красный — {t.redD} м до флажка, {t.redV} м/с. Синий — {t.blueD} м. {start}",
            goal = "Подбери скорость синего. Поезда должны встретиться у флажка.",
            formula = t.delay == 0 ? "s = v · t" : "s = v · (t − t ожидания)",
            hint = "Узнай, сколько секунд едет красный. Сколько времени есть у синего?",
            min = 1, max = 8, step = t.redD == 4 ? 1 : 0.5, start = t.blueV,
            param = "Скорость синего", unit = "м/с", outName = "Путь синего к финишу красного",
            outUnit = "м", target = t.blueD, tol = 0.00001,
            answer = t.blueD / available, result = speed => available * speed
        };
    }
}
