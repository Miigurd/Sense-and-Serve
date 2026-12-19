using UnityEngine;
using UnityEditor;
using System.IO;

public static class BGMGenerator
{
    private const int SampleRate = 44100;
    private const float BPM = 104f;
    private const string OutputPath = "Assets/Audio/Music/MainMenu_CozyKitchen_BGM.wav";

    private struct MelodyNote
    {
        public float beat;
        public float freq;
        public float len;
        public float vol;
        public float pan;

        public MelodyNote(float b, float f, float l, float v, float p)
        {
            beat = b; freq = f; len = l; vol = v; pan = p;
        }
    }

    [MenuItem("SenseAndServe/Generate Main Menu BGM")]
    public static void GenerateBGM()
    {
        float beatDuration = 60f / BPM;
        float barDuration = beatDuration * 4f;
        int totalBars = 8;
        float totalDuration = barDuration * totalBars;
        int totalSamples = Mathf.RoundToInt(totalDuration * SampleRate);

        float[] leftChannel = new float[totalSamples];
        float[] rightChannel = new float[totalSamples];

        // Musical scale frequencies (Hz)
        float C2 = 65.41f, E2 = 82.41f, F2 = 87.31f, G2 = 98.00f, A2 = 110.00f, B2 = 123.47f;
        float C3 = 130.81f, D3 = 146.83f, E3 = 164.81f, F3 = 174.61f, G3 = 196.00f, A3 = 220.00f, B3 = 246.94f;
        float C4 = 261.63f, D4 = 293.66f, E4 = 329.63f, F4 = 349.23f, G4 = 392.00f, A4 = 440.00f, B4 = 493.88f;
        float C5 = 523.25f, D5 = 587.33f, E5 = 659.25f, F5 = 698.46f, G5 = 783.99f, A5 = 880.00f;

        // 1. Upright Acoustic Bass (Root and fifths on downbeats)
        float[] bassNotes = new float[] {
            C2, G2,   // Bar 1 (C)
            A2, E2,   // Bar 2 (Am)
            F2, C3,   // Bar 3 (F)
            G2, D3,   // Bar 4 (G)
            C2, G2,   // Bar 5 (C)
            E2, B2,   // Bar 6 (Em)
            F2, C3,   // Bar 7 (F)
            G2, G2    // Bar 8 (G -> turnaround)
        };

        for (int i = 0; i < bassNotes.Length; i++)
        {
            float noteTime = i * (beatDuration * 2f);
            AddBassNote(leftChannel, rightChannel, totalSamples, noteTime, bassNotes[i], beatDuration * 1.8f, 0.42f);
        }

        // 2. Warm Strummed Chords (Acoustic Ukulele / Guitar on beats 2 and 4)
        float[][] chordTones = new float[][] {
            new float[] { C4, E4, G4 }, // Bar 1: C
            new float[] { A3, C4, E4 }, // Bar 2: Am
            new float[] { F3, A3, C4 }, // Bar 3: F
            new float[] { G3, B3, D4 }, // Bar 4: G
            new float[] { C4, E4, G4 }, // Bar 5: C
            new float[] { E3, G3, B3 }, // Bar 6: Em
            new float[] { F3, A3, C4 }, // Bar 7: F
            new float[] { G3, B3, F4 }  // Bar 8: G7
        };

        for (int bar = 0; bar < totalBars; bar++)
        {
            float barStart = bar * barDuration;
            float[] chord = chordTones[bar];

            // Strum on beat 2 and beat 4
            AddStrumChord(leftChannel, rightChannel, totalSamples, barStart + beatDuration * 1f, chord, beatDuration * 0.9f, 0.22f, 0.2f);
            AddStrumChord(leftChannel, rightChannel, totalSamples, barStart + beatDuration * 3f, chord, beatDuration * 0.9f, 0.20f, 0.2f);
            // Light syncopated offbeat strum on 3.5 for swing
            if (bar % 2 == 1)
            {
                AddStrumChord(leftChannel, rightChannel, totalSamples, barStart + beatDuration * 2.5f, chord, beatDuration * 0.5f, 0.14f, 0.2f);
            }
        }

        // 3. Cozy Plucked Marimba / Kalimba Melody (Warm, upbeat culinary hook)
        MelodyNote[] melody = new MelodyNote[]
        {
            // Bar 1 (C Major)
            new MelodyNote(0.0f, E5, 0.75f, 0.35f, -0.2f),
            new MelodyNote(0.75f, G5, 0.75f, 0.32f, -0.1f),
            new MelodyNote(1.5f, C5, 1.0f, 0.38f, 0.0f),
            new MelodyNote(2.5f, D5, 0.5f, 0.28f, 0.1f),
            new MelodyNote(3.0f, E5, 0.75f, 0.34f, 0.2f),

            // Bar 2 (A Minor)
            new MelodyNote(4.0f, C5, 1.0f, 0.32f, -0.2f),
            new MelodyNote(5.0f, A4, 0.75f, 0.30f, -0.3f),
            new MelodyNote(6.0f, E5, 0.5f, 0.28f, 0.1f),
            new MelodyNote(6.5f, D5, 0.5f, 0.26f, 0.2f),
            new MelodyNote(7.0f, C5, 0.75f, 0.32f, 0.0f),

            // Bar 3 (F Major)
            new MelodyNote(8.0f, A4, 0.75f, 0.30f, -0.2f),
            new MelodyNote(8.75f, C5, 0.75f, 0.32f, -0.1f),
            new MelodyNote(9.5f, F5, 1.0f, 0.36f, 0.2f),
            new MelodyNote(10.5f, E5, 0.5f, 0.28f, 0.1f),
            new MelodyNote(11.0f, D5, 0.75f, 0.30f, 0.0f),

            // Bar 4 (G Major)
            new MelodyNote(12.0f, G4, 0.5f, 0.28f, -0.2f),
            new MelodyNote(12.5f, B4, 0.5f, 0.28f, -0.1f),
            new MelodyNote(13.0f, D5, 0.75f, 0.32f, 0.1f),
            new MelodyNote(14.0f, E5, 0.5f, 0.26f, 0.2f),
            new MelodyNote(14.5f, D5, 0.5f, 0.28f, 0.1f),
            new MelodyNote(15.0f, B4, 0.75f, 0.28f, -0.1f),

            // Bar 5 (C Major - Variation)
            new MelodyNote(16.0f, E5, 0.75f, 0.35f, -0.2f),
            new MelodyNote(16.75f, G5, 0.75f, 0.34f, 0.0f),
            new MelodyNote(17.5f, A5, 1.0f, 0.38f, 0.3f),
            new MelodyNote(18.5f, G5, 0.5f, 0.30f, 0.2f),
            new MelodyNote(19.0f, E5, 0.75f, 0.32f, -0.1f),

            // Bar 6 (E Minor)
            new MelodyNote(20.0f, G5, 0.75f, 0.34f, 0.1f),
            new MelodyNote(21.0f, E5, 0.75f, 0.30f, -0.2f),
            new MelodyNote(22.0f, B4, 0.5f, 0.26f, -0.3f),
            new MelodyNote(22.5f, D5, 0.5f, 0.28f, 0.0f),
            new MelodyNote(23.0f, E5, 0.75f, 0.30f, 0.2f),

            // Bar 7 (F Major)
            new MelodyNote(24.0f, F5, 0.75f, 0.36f, 0.3f),
            new MelodyNote(24.75f, E5, 0.5f, 0.28f, 0.1f),
            new MelodyNote(25.25f, D5, 0.5f, 0.28f, -0.1f),
            new MelodyNote(26.0f, C5, 1.0f, 0.35f, -0.2f),
            new MelodyNote(27.0f, D5, 0.75f, 0.30f, 0.0f),

            // Bar 8 (G7 Turnaround resolving to loop)
            new MelodyNote(28.0f, B4, 0.5f, 0.28f, -0.2f),
            new MelodyNote(28.5f, C5, 0.5f, 0.30f, -0.1f),
            new MelodyNote(29.0f, D5, 0.75f, 0.32f, 0.1f),
            new MelodyNote(30.0f, F5, 0.75f, 0.32f, 0.2f),
            new MelodyNote(31.0f, D5, 0.75f, 0.28f, 0.0f)
        };

        foreach (var m in melody)
        {
            float startTime = m.beat * beatDuration;
            float duration = m.len * beatDuration;
            AddMarimbaNote(leftChannel, rightChannel, totalSamples, startTime, m.freq, duration, m.vol, m.pan);
        }

        // 4. Subtle Cozy Shaker / Wood Tap (Eighth notes rhythm)
        int totalEighths = totalBars * 8;
        float eighthDuration = beatDuration * 0.5f;
        for (int e = 0; e < totalEighths; e++)
        {
            float t = e * eighthDuration;
            bool isDownbeat = (e % 2 == 0);
            float vol = isDownbeat ? 0.08f : 0.05f;
            float pan = (e % 2 == 0) ? -0.25f : 0.25f;
            AddShaker(leftChannel, rightChannel, totalSamples, t, 0.045f, vol, pan);

            // Wood tap on beat 4 of each bar
            if (e % 8 == 6)
            {
                AddWoodTap(leftChannel, rightChannel, totalSamples, t, 0.06f, 0.14f, 0.1f);
            }
        }

        // 5. Normalize and Soft Limit (prevent any clipping, target -1.0 dBFS)
        NormalizeStereo(leftChannel, rightChannel, 0.88f);

        // 6. Write WAV file
        byte[] wavBytes = EncodeToWav(leftChannel, rightChannel, SampleRate);
        string fullPath = Path.Combine(Application.dataPath, OutputPath.Substring("Assets/".Length));
        string dir = Path.GetDirectoryName(fullPath);
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        File.WriteAllBytes(fullPath, wavBytes);

        AssetDatabase.Refresh();

        // Configure audio importer
        var importer = AssetImporter.GetAtPath(OutputPath) as AudioImporter;
        if (importer != null)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 1.0f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.SaveAndReimport();
        }

        Debug.Log($"[BGMGenerator] Successfully composed and generated looping BGM at {OutputPath} (Length: {totalDuration:F2}s, BPM: {BPM})");
    }

    private static void AddBassNote(float[] left, float[] right, int totalSamples, float startTime, float freq, float duration, float volume)
    {
        int startSample = Mathf.RoundToInt(startTime * SampleRate);
        int sampleCount = Mathf.RoundToInt(duration * SampleRate);

        for (int i = 0; i < sampleCount; i++)
        {
            int idx = (startSample + i) % totalSamples;
            float t = (float)i / SampleRate;

            // Warm envelope: soft attack, rounded decay
            float env = Mathf.Min(1f, t * 80f) * Mathf.Exp(-t * 2.8f);

            // Fundamental + 2nd harmonic
            float s = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.8f +
                      Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.2f;

            float sampleVal = s * env * volume;
            left[idx] += sampleVal * 0.95f;
            right[idx] += sampleVal * 0.95f;
        }
    }

    private static void AddStrumChord(float[] left, float[] right, int totalSamples, float startTime, float[] notes, float duration, float volume, float panSpread)
    {
        for (int n = 0; n < notes.Length; n++)
        {
            float noteDelay = n * 0.014f; // 14ms strum stagger
            float freq = notes[n];
            int startSample = Mathf.RoundToInt((startTime + noteDelay) * SampleRate);
            int sampleCount = Mathf.RoundToInt(duration * SampleRate);
            float pan = Mathf.Lerp(-panSpread, panSpread, (float)n / (notes.Length - 1));

            float panL = Mathf.Cos((pan + 1f) * 0.25f * Mathf.PI);
            float panR = Mathf.Sin((pan + 1f) * 0.25f * Mathf.PI);

            for (int i = 0; i < sampleCount; i++)
            {
                int idx = (startSample + i) % totalSamples;
                float t = (float)i / SampleRate;

                // Acoustic plucked string envelope
                float env = Mathf.Min(1f, t * 120f) * Mathf.Exp(-t * 5.5f);

                // Additive plucked string tone
                float s = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f +
                          Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f +
                          Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.10f;

                float sampleVal = s * env * volume;
                left[idx] += sampleVal * panL;
                right[idx] += sampleVal * panR;
            }
        }
    }

    private static void AddMarimbaNote(float[] left, float[] right, int totalSamples, float startTime, float freq, float duration, float volume, float pan)
    {
        int startSample = Mathf.RoundToInt(startTime * SampleRate);
        int sampleCount = Mathf.RoundToInt(duration * SampleRate);

        float panL = Mathf.Cos((pan + 1f) * 0.25f * Mathf.PI);
        float panR = Mathf.Sin((pan + 1f) * 0.25f * Mathf.PI);

        for (int i = 0; i < sampleCount; i++)
        {
            int idx = (startSample + i) % totalSamples;
            float t = (float)i / SampleRate;

            // Wooden mallet strike: sharp transient attack, warm woody body
            float env = Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 4.8f);

            // Inharmonic mallet overtone (3.9x fundamental) decays quickly
            float malletTransient = Mathf.Sin(2f * Mathf.PI * freq * 3.9f * t) * Mathf.Exp(-t * 35f) * 0.22f;

            // Pure fundamental sine with light warm 2nd octave
            float body = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.85f +
                         Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.15f;

            float sampleVal = (body + malletTransient) * env * volume;
            left[idx] += sampleVal * panL;
            right[idx] += sampleVal * panR;
        }
    }

    private static void AddShaker(float[] left, float[] right, int totalSamples, float startTime, float duration, float volume, float pan)
    {
        int startSample = Mathf.RoundToInt(startTime * SampleRate);
        int sampleCount = Mathf.RoundToInt(duration * SampleRate);

        float panL = Mathf.Cos((pan + 1f) * 0.25f * Mathf.PI);
        float panR = Mathf.Sin((pan + 1f) * 0.25f * Mathf.PI);

        // High frequency filtered noise burst
        float lastNoise = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            int idx = (startSample + i) % totalSamples;
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 50f);

            float white = ((float)new System.Random(idx * 7919).NextDouble() * 2f - 1f);
            // High-pass filter
            float hp = white - lastNoise;
            lastNoise = white;

            float sampleVal = hp * env * volume;
            left[idx] += sampleVal * panL;
            right[idx] += sampleVal * panR;
        }
    }

    private static void AddWoodTap(float[] left, float[] right, int totalSamples, float startTime, float duration, float volume, float pan)
    {
        int startSample = Mathf.RoundToInt(startTime * SampleRate);
        int sampleCount = Mathf.RoundToInt(duration * SampleRate);
        float freq = 820f;

        float panL = Mathf.Cos((pan + 1f) * 0.25f * Mathf.PI);
        float panR = Mathf.Sin((pan + 1f) * 0.25f * Mathf.PI);

        for (int i = 0; i < sampleCount; i++)
        {
            int idx = (startSample + i) % totalSamples;
            float t = (float)i / SampleRate;
            float env = Mathf.Exp(-t * 65f);
            float s = Mathf.Sin(2f * Mathf.PI * freq * t);

            float sampleVal = s * env * volume;
            left[idx] += sampleVal * panL;
            right[idx] += sampleVal * panR;
        }
    }

    private static void NormalizeStereo(float[] left, float[] right, float targetPeak)
    {
        float maxVal = 0f;
        for (int i = 0; i < left.Length; i++)
        {
            float al = Mathf.Abs(left[i]);
            float ar = Mathf.Abs(right[i]);
            if (al > maxVal) maxVal = al;
            if (ar > maxVal) maxVal = ar;
        }

        if (maxVal > 0.001f)
        {
            float scale = targetPeak / maxVal;
            for (int i = 0; i < left.Length; i++)
            {
                left[i] = Mathf.Clamp(left[i] * scale, -1f, 1f);
                right[i] = Mathf.Clamp(right[i] * scale, -1f, 1f);
            }
        }
    }

    private static byte[] EncodeToWav(float[] left, float[] right, int sampleRate)
    {
        using (MemoryStream stream = new MemoryStream())
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            int sampleCount = left.Length;
            short channels = 2;
            short bitsPerSample = 16;
            int byteRate = sampleRate * channels * (bitsPerSample / 8);
            short blockAlign = (short)(channels * (bitsPerSample / 8));
            int dataSize = sampleCount * channels * (bitsPerSample / 8);

            // RIFF chunk descriptor
            writer.Write(new char[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + dataSize);
            writer.Write(new char[] { 'W', 'A', 'V', 'E' });

            // "fmt " sub-chunk
            writer.Write(new char[] { 'f', 'm', 't', ' ' });
            writer.Write(16); // Subchunk1Size for PCM
            writer.Write((short)1); // AudioFormat: 1 = PCM
            writer.Write(channels);
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write(blockAlign);
            writer.Write(bitsPerSample);

            // "data" sub-chunk
            writer.Write(new char[] { 'd', 'a', 't', 'a' });
            writer.Write(dataSize);

            // Write interleaved 16-bit PCM samples
            for (int i = 0; i < sampleCount; i++)
            {
                short sl = (short)Mathf.Clamp(left[i] * 32767f, -32768f, 32767f);
                short sr = (short)Mathf.Clamp(right[i] * 32767f, -32768f, 32767f);
                writer.Write(sl);
                writer.Write(sr);
            }

            return stream.ToArray();
        }
    }
}
