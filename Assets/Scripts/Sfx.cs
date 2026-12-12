using UnityEngine;

// Свои звуки и музыка, синтезированы кодом: лицензии не нужны.
public static class Sfx
{
    static AudioSource src;
    const int Rate = 44100;

    static AudioSource Source()
    {
        if (src == null) src = new GameObject("Sfx").AddComponent<AudioSource>();
        return src;
    }

    public static void Tone(float from, float to, float seconds, float volume = 0.22f)
    {
        int n = (int)(Rate * seconds);
        var data = new float[n];
        double phase = 0;
        for (int i = 0; i < n; i++)
        {
            float k = (float)i / n;
            phase += 2 * Mathf.PI * Mathf.Lerp(from, to, k) / Rate;
            data[i] = Mathf.Sin((float)phase) * (1 - k) * volume;
        }
        Play(data, Source(), false);
    }

    static void Play(float[] data, AudioSource a, bool loop)
    {
        var clip = AudioClip.Create("c", data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        if (!loop) { a.PlayOneShot(clip); return; }
        a.clip = clip; a.loop = true; a.Play();
    }

    static void Notes(float[] notes, float each, float volume, AudioSource a, bool loop)
    {
        int step = (int)(Rate * each);
        var data = new float[step * notes.Length];
        for (int n = 0; n < notes.Length; n++)
            for (int i = 0; i < step; i++)
            {
                float env = Mathf.Min(i / (Rate * 0.02f), 1) * (1 - (float)i / step);
                data[n * step + i] = (Mathf.Sin(2 * Mathf.PI * notes[n] * i / Rate) + 0.3f * Mathf.Sin(Mathf.PI * notes[n] * i / Rate)) * env * volume;
            }
        Play(data, a, loop);
    }

    public static void Fanfare() => Notes(new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f }, 0.16f, 0.25f, Source(), false);

    public static void Music()
    {
        var a = new GameObject("Music").AddComponent<AudioSource>();
        Notes(new[] { 262f, 330, 392, 494, 220, 262, 330, 392, 175, 220, 262, 330, 196, 247, 294, 392 }, 0.55f, 0.05f, a, true);
    }
}
