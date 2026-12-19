using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SenseAndServe.Editor
{
    public static class BistroSoundGenerator
    {
        public const string WavPathResources = "Assets/Resources/Audio/Bistro_ServiceBell_Ping.wav";
        public const string WavPathSFX = "Assets/Audio/SFX/Bistro_ServiceBell_Ping.wav";

        public const string WavPathMarimba = "Assets/Audio/SFX/Ping_WarmMarimba.wav";
        public const string WavPathPorcelain = "Assets/Audio/SFX/Ping_PorcelainClink.wav";
        public const string WavPathKalimba = "Assets/Audio/SFX/Ping_CozyKalimba.wav";
        public const string WavPathWoodBlock = "Assets/Audio/SFX/Ping_WoodBlock.wav";

        // Plate handling sound effect paths
        public const string WavPathPlatePlaceResources = "Assets/Resources/Audio/Bistro_Plate_Place.wav";
        public const string WavPathPlatePlaceSFX = "Assets/Audio/SFX/Bistro_Plate_Place.wav";

        public const string WavPathPlatePickupResources = "Assets/Resources/Audio/Bistro_Plate_Pickup.wav";
        public const string WavPathPlatePickupSFX = "Assets/Audio/SFX/Bistro_Plate_Pickup.wav";

        public const string WavPathPlateServeResources = "Assets/Resources/Audio/Bistro_Plate_ServeSuccess.wav";
        public const string WavPathPlateServeSFX = "Assets/Audio/SFX/Bistro_Plate_ServeSuccess.wav";

        public const float PingDuration = 3.0f;

        [MenuItem("Sense & Serve/Audio/Generate Bistro Ping Sounds (All Styles)")]
        public static void GenerateAndImportSound()
        {
            EnsureDirectory("Assets/Resources/Audio");
            EnsureDirectory("Assets/Audio/SFX");

            // Synthesize all 4 distinct cozy culinary styles calibrated to 3.0s ping visual duration
            byte[] marimbaBytes = SynthesizeWarmMarimbaChime();
            byte[] porcelainBytes = SynthesizePorcelainClink();
            byte[] kalimbaBytes = SynthesizeCozyKalimba();
            byte[] woodBlockBytes = SynthesizeWoodBlock();

            // Save individual styles
            File.WriteAllBytes(WavPathMarimba, marimbaBytes);
            File.WriteAllBytes(WavPathPorcelain, porcelainBytes);
            File.WriteAllBytes(WavPathKalimba, kalimbaBytes);
            File.WriteAllBytes(WavPathWoodBlock, woodBlockBytes);

            // Active default in-game sound: Warm Wooden Marimba Sonar Ping (3.0s duration)
            File.WriteAllBytes(WavPathResources, marimbaBytes);
            File.WriteAllBytes(WavPathSFX, marimbaBytes);

            // Synthesize plate handling sound effects (Place, Pickup, Serve Success)
            byte[] platePlaceBytes = SynthesizePlatePlace();
            byte[] platePickupBytes = SynthesizePlatePickup();
            byte[] plateServeBytes = SynthesizePlateServeSuccess();

            File.WriteAllBytes(WavPathPlatePlaceResources, platePlaceBytes);
            File.WriteAllBytes(WavPathPlatePlaceSFX, platePlaceBytes);

            File.WriteAllBytes(WavPathPlatePickupResources, platePickupBytes);
            File.WriteAllBytes(WavPathPlatePickupSFX, platePickupBytes);

            File.WriteAllBytes(WavPathPlateServeResources, plateServeBytes);
            File.WriteAllBytes(WavPathPlateServeSFX, plateServeBytes);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureAudioImporter(WavPathResources);
            ConfigureAudioImporter(WavPathSFX);
            ConfigureAudioImporter(WavPathMarimba);
            ConfigureAudioImporter(WavPathPorcelain);
            ConfigureAudioImporter(WavPathKalimba);
            ConfigureAudioImporter(WavPathWoodBlock);

            ConfigureAudioImporter(WavPathPlatePlaceResources);
            ConfigureAudioImporter(WavPathPlatePlaceSFX);
            ConfigureAudioImporter(WavPathPlatePickupResources);
            ConfigureAudioImporter(WavPathPlatePickupSFX);
            ConfigureAudioImporter(WavPathPlateServeResources);
            ConfigureAudioImporter(WavPathPlateServeSFX);

            Debug.Log($"[BistroSoundGenerator] Successfully generated ping sounds and plate handling sound effects!");
        }

        public static void SetActiveStyle(string styleName)
        {
            byte[] selectedBytes;
            switch (styleName.ToLower())
            {
                case "porcelain":
                case "glass":
                    selectedBytes = SynthesizePorcelainClink();
                    break;
                case "kalimba":
                    selectedBytes = SynthesizeCozyKalimba();
                    break;
                case "woodblock":
                case "wood":
                    selectedBytes = SynthesizeWoodBlock();
                    break;
                case "marimba":
                default:
                    selectedBytes = SynthesizeWarmMarimbaChime();
                    break;
            }

            File.WriteAllBytes(WavPathResources, selectedBytes);
            File.WriteAllBytes(WavPathSFX, selectedBytes);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureAudioImporter(WavPathResources);
            ConfigureAudioImporter(WavPathSFX);
            Debug.Log($"[BistroSoundGenerator] Active ping sound switched to: {styleName} (3.0s)");
        }

        private static void EnsureDirectory(string relativePath)
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), relativePath);
            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
            }
        }

        private static void ConfigureAudioImporter(string path)
        {
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                importer.forceToMono = true;
                importer.loadInBackground = false;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.quality = 1.0f;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        /// <summary>
        /// STYLE 1 (Default): Warm Wooden Marimba Sonar Ping
        /// Rhythmic 3-pulse warm rosewood marimba motif (G5 -> C6) synchronized with the expanding visual ripples.
        /// Duration: exactly 3.0 seconds (matches VisualPing lifetime).
        /// Pulse 1 at t = 0.0s (100% vol), Pulse 2 at t = 1.1s (65% vol), Pulse 3 at t = 2.1s (35% vol).
        /// </summary>
        public static byte[] SynthesizeWarmMarimbaChime()
        {
            const int sampleRate = 44100;
            const float duration = PingDuration; // 3.0 seconds
            int totalSamples = (int)(sampleRate * duration);
            float[] floatSamples = new float[totalSamples];

            float[] pulseStarts = new float[] { 0.00f, 1.10f, 2.10f };
            float[] pulseVols   = new float[] { 0.45f, 0.28f, 0.16f };

            const float freqG5 = 783.99f;
            const float freqC6 = 1046.50f;

            for (int p = 0; p < pulseStarts.Length; p++)
            {
                float pStart = pulseStarts[p];
                float pVol = pulseVols[p];

                float note1Start = pStart;
                float note2Start = pStart + 0.09f;

                int startSample = Mathf.RoundToInt(note1Start * sampleRate);
                int endSample = Mathf.Min(totalSamples, startSample + Mathf.RoundToInt(0.98f * sampleRate));

                for (int i = startSample; i < endSample; i++)
                {
                    float t = (float)i / sampleRate;

                    // Note 1: G5
                    float dt1 = t - note1Start;
                    if (dt1 >= 0f)
                    {
                        float env1 = Mathf.Min(1f, dt1 * 250f) * Mathf.Exp(-dt1 * 8.5f);
                        float mallet1 = Mathf.Sin(2f * Mathf.PI * freqG5 * 3.85f * dt1) * Mathf.Exp(-dt1 * 40f) * 0.16f;
                        float body1 = Mathf.Sin(2f * Mathf.PI * freqG5 * dt1) * 0.85f +
                                      Mathf.Sin(2f * Mathf.PI * freqG5 * 2f * dt1) * 0.15f;
                        floatSamples[i] += (body1 + mallet1) * env1 * pVol * 0.85f;
                    }

                    // Note 2: C6 (ascending fifth resolution)
                    float dt2 = t - note2Start;
                    if (dt2 >= 0f)
                    {
                        float env2 = Mathf.Min(1f, dt2 * 250f) * Mathf.Exp(-dt2 * 7.5f);
                        float mallet2 = Mathf.Sin(2f * Mathf.PI * freqC6 * 3.85f * dt2) * Mathf.Exp(-dt2 * 40f) * 0.16f;
                        float body2 = Mathf.Sin(2f * Mathf.PI * freqC6 * dt2) * 0.88f +
                                      Mathf.Sin(2f * Mathf.PI * freqC6 * 2f * dt2) * 0.12f;
                        floatSamples[i] += (body2 + mallet2) * env2 * pVol * 1.0f;
                    }
                }
            }

            // Smooth end fade (last 80 ms)
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float rem = duration - t;
                if (rem < 0.08f) floatSamples[i] *= (rem / 0.08f);
            }

            return EncodeFloatSamplesToWav(floatSamples, sampleRate, 0.45f);
        }

        /// <summary>
        /// STYLE 2: Delicate Porcelain / Teacup Clink (3.0s Multi-Pulse)
        /// 3 delicate culinary porcelain taps spaced across 3.0 seconds.
        /// </summary>
        public static byte[] SynthesizePorcelainClink()
        {
            const int sampleRate = 44100;
            const float duration = PingDuration; // 3.0 seconds
            int totalSamples = (int)(sampleRate * duration);
            float[] floatSamples = new float[totalSamples];

            float[] pulseStarts = new float[] { 0.00f, 1.10f, 2.10f };
            float[] pulseVols   = new float[] { 0.40f, 0.25f, 0.14f };

            const float f_ceramic = 1760f;
            const float f_overtone = 4770f;

            for (int p = 0; p < pulseStarts.Length; p++)
            {
                float pStart = pulseStarts[p];
                float pVol = pulseVols[p];

                int startSample = Mathf.RoundToInt(pStart * sampleRate);
                int endSample = Mathf.Min(totalSamples, startSample + Mathf.RoundToInt(0.85f * sampleRate));

                for (int i = startSample; i < endSample; i++)
                {
                    float t = (float)i / sampleRate;
                    float dt = t - pStart;
                    if (dt >= 0f)
                    {
                        float strike = (dt < 0.015f) ? (Mathf.Exp(-dt / 0.003f) * Mathf.Sin(2f * Mathf.PI * 5200f * dt) * 0.20f) : 0f;
                        float env = Mathf.Exp(-dt * 12f);
                        float tone = Mathf.Sin(2f * Mathf.PI * f_ceramic * dt) * 0.75f +
                                     Mathf.Sin(2f * Mathf.PI * f_overtone * dt) * 0.25f * Mathf.Exp(-dt * 25f);
                        floatSamples[i] += (strike + tone * env) * pVol;
                    }
                }
            }

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float rem = duration - t;
                if (rem < 0.08f) floatSamples[i] *= (rem / 0.08f);
            }

            return EncodeFloatSamplesToWav(floatSamples, sampleRate, 0.38f);
        }

        /// <summary>
        /// STYLE 3: Cozy Kalimba / Music Box Pluck (3.0s Multi-Pulse)
        /// 3 warm thumb-piano plucks spaced across 3.0 seconds.
        /// </summary>
        public static byte[] SynthesizeCozyKalimba()
        {
            const int sampleRate = 44100;
            const float duration = PingDuration; // 3.0 seconds
            int totalSamples = (int)(sampleRate * duration);
            float[] floatSamples = new float[totalSamples];

            float[] pulseStarts = new float[] { 0.00f, 1.10f, 2.10f };
            float[] pulseVols   = new float[] { 0.42f, 0.26f, 0.15f };

            const float f0 = 880f;
            const float f_sub = 440f;

            for (int p = 0; p < pulseStarts.Length; p++)
            {
                float pStart = pulseStarts[p];
                float pVol = pulseVols[p];

                int startSample = Mathf.RoundToInt(pStart * sampleRate);
                int endSample = Mathf.Min(totalSamples, startSample + Mathf.RoundToInt(0.95f * sampleRate));

                for (int i = startSample; i < endSample; i++)
                {
                    float t = (float)i / sampleRate;
                    float dt = t - pStart;
                    if (dt >= 0f)
                    {
                        float env = Mathf.Min(1f, dt * 200f) * Mathf.Exp(-dt * 7.5f);
                        float tine = Mathf.Sin(2f * Mathf.PI * f0 * dt) * 0.70f +
                                     Mathf.Sin(2f * Mathf.PI * f_sub * dt) * 0.30f * Mathf.Exp(-dt * 5f);
                        floatSamples[i] += tine * env * pVol;
                    }
                }
            }

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float rem = duration - t;
                if (rem < 0.08f) floatSamples[i] *= (rem / 0.08f);
            }

            return EncodeFloatSamplesToWav(floatSamples, sampleRate, 0.40f);
        }

        /// <summary>
        /// STYLE 4: Hollow Woodblock / Coconut Tap (3.0s Multi-Pulse)
        /// 3 crisp organic wood taps spaced across 3.0 seconds.
        /// </summary>
        public static byte[] SynthesizeWoodBlock()
        {
            const int sampleRate = 44100;
            const float duration = PingDuration; // 3.0 seconds
            int totalSamples = (int)(sampleRate * duration);
            float[] floatSamples = new float[totalSamples];

            float[] pulseStarts = new float[] { 0.00f, 1.10f, 2.10f };
            float[] pulseVols   = new float[] { 0.45f, 0.28f, 0.16f };

            const float f1 = 620f;
            const float f2 = 880f;

            for (int p = 0; p < pulseStarts.Length; p++)
            {
                float pStart = pulseStarts[p];
                float pVol = pulseVols[p];

                int startSample = Mathf.RoundToInt(pStart * sampleRate);
                int endSample = Mathf.Min(totalSamples, startSample + Mathf.RoundToInt(0.85f * sampleRate));

                for (int i = startSample; i < endSample; i++)
                {
                    float t = (float)i / sampleRate;
                    float dt = t - pStart;
                    if (dt >= 0f)
                    {
                        float env = Mathf.Exp(-dt * 18f);
                        float tap = (Mathf.Sin(2f * Mathf.PI * f1 * dt) * 0.60f +
                                     Mathf.Sin(2f * Mathf.PI * f2 * dt) * 0.40f) * env;
                        floatSamples[i] += tap * pVol;
                    }
                }
            }

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float rem = duration - t;
                if (rem < 0.08f) floatSamples[i] *= (rem / 0.08f);
            }

            return EncodeFloatSamplesToWav(floatSamples, sampleRate, 0.42f);
        }

        /// <summary>
        /// Tactile wooden plate placement sound (the exact round, satisfying pop the user loved!).
        /// Duration: 0.09s.
        /// </summary>
        public static byte[] SynthesizePlatePlace()
        {
            const int sampleRate = 44100;
            const float duration = 0.09f;
            int totalSamples = (int)(sampleRate * duration);
            float[] floatSamples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;

                // 1. Soft rounded contact compression (first 4 ms)
                float unstick = 0f;
                if (t < 0.004f)
                {
                    unstick = Mathf.Sin(Mathf.PI * (t / 0.004f)) * 0.50f;
                }

                // 2. Warm round wooden pop (140 Hz & 220 Hz)
                float pop = (Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.55f +
                             Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.40f) * Mathf.Exp(-t * 50f);

                // 3. Soft wooden body (320 Hz, fast decay)
                float releaseBody = Mathf.Sin(2f * Mathf.PI * 320f * t) * 0.25f * Mathf.Exp(-t * 65f);

                // 4. Subtle low-end mass (85 Hz)
                float mass = Mathf.Sin(2f * Mathf.PI * 85f * t) * 0.35f * Mathf.Exp(-t * 45f);

                float rawSample = unstick + pop + releaseBody + mass;

                // Warm saturation for tactile fullness and presence
                float saturated = (float)Math.Tanh(rawSample * 1.35f) * 0.80f;

                // Smooth fade in final 15 ms
                float rem = duration - t;
                if (rem < 0.015f) saturated *= (rem / 0.015f);

                floatSamples[i] = saturated;
            }

            return EncodeFloatSamplesToWav(floatSamples, sampleRate, 0.52f);
        }

        /// <summary>
        /// Light, soft, upward wooden lift separation tap.
        /// Quick, nimble, effortless lift feel that pairs perfectly with the placement thud.
        /// Duration: 0.065s.
        /// </summary>
        public static byte[] SynthesizePlatePickup()
        {
            const int sampleRate = 44100;
            const float duration = 0.065f;
            int totalSamples = (int)(sampleRate * duration);
            float[] floatSamples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;

                // 1. Gentle rounded unstick impulse (first 2.5 ms)
                float impulse = 0f;
                if (t < 0.0025f)
                {
                    impulse = Mathf.Sin(Mathf.PI * (t / 0.0025f)) * 0.35f;
                }

                // 2. Light upward wood separation tone (210 Hz & 340 Hz, quick decay)
                float lift = (Mathf.Sin(2f * Mathf.PI * 210f * t) * 0.45f +
                              Mathf.Sin(2f * Mathf.PI * 340f * t) * 0.30f) * Mathf.Exp(-t * 65f);

                // 3. Subtle low wood presence (120 Hz)
                float lowPresence = Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.20f * Mathf.Exp(-t * 55f);

                float rawSample = impulse + lift + lowPresence;

                // Warm saturation for a cozy, non-clicky rounded finish
                float saturated = (float)Math.Tanh(rawSample * 1.25f) * 0.70f;

                // Smooth fade in final 12 ms
                float rem = duration - t;
                if (rem < 0.012f) saturated *= (rem / 0.012f);

                floatSamples[i] = saturated;
            }

            return EncodeFloatSamplesToWav(floatSamples, sampleRate, 0.42f);
        }

        /// <summary>
        /// Radiant, joyful, celebratory "TING! ✨" that screams "SUCCESS!".
        /// Components:
        /// 1. Instant ascending golden sparkle flourish (micro grace notes C6 -> E6 -> G6 in first 40ms)
        /// 2. Brilliant celebratory golden bell strike (C7 = 2093 Hz)
        /// 3. Shimmering starry crystalline halo (sparkle dust overtones)
        /// 4. Warm triumphant major chord resonance underneath (C5 + G5 + C6)
        /// Duration: 0.90s.
        /// </summary>
        public static byte[] SynthesizePlateServeSuccess()
        {
            const int sampleRate = 44100;
            const float duration = 0.90f;
            int totalSamples = (int)(sampleRate * duration);
            float[] floatSamples = new float[totalSamples];

            // Triumphant chord frequencies
            const float freqC5 = 523.25f;   // Warm foundation
            const float freqG5 = 783.99f;   // Golden fifth
            const float freqC6 = 1046.50f;  // Bright bell body
            const float freqE6 = 1318.51f;  // Joyful major third
            const float freqG6 = 1567.98f;  // Radiant fifth
            const float freqC7 = 2093.00f;  // Brilliant triumphant high "TING!"

            // Sparkle seed
            int seed = 77777;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float sample = 0f;

                // 1. Radiant Sparkle Intro Flourish (t = 0.000s to 0.050s)
                // Micro grace notes that sweep upward into the main bell strike, giving that magical "Order Complete!" burst
                if (t < 0.060f)
                {
                    // Grace note 1: C6 (t = 0.000s)
                    float dt0 = t;
                    float env0 = Mathf.Exp(-dt0 * 65f);
                    sample += Mathf.Sin(2f * Mathf.PI * freqC6 * dt0) * 0.25f * env0;

                    // Grace note 2: E6 (t = 0.016s)
                    if (t >= 0.016f)
                    {
                        float dt1 = t - 0.016f;
                        float env1 = Mathf.Exp(-dt1 * 60f);
                        sample += Mathf.Sin(2f * Mathf.PI * freqE6 * dt1) * 0.35f * env1;
                    }

                    // Grace note 3: G6 (t = 0.032s)
                    if (t >= 0.032f)
                    {
                        float dt2 = t - 0.032f;
                        float env2 = Mathf.Exp(-dt2 * 55f);
                        sample += Mathf.Sin(2f * Mathf.PI * freqG6 * dt2) * 0.45f * env2;
                    }
                }

                // 2. Main Celebratory Bell Strike: Hits at t = 0.045s on high C7 ("TING! ✨")
                if (t >= 0.045f)
                {
                    float dt = t - 0.045f;

                    // Crisp silver striker attack
                    float strike = 0f;
                    if (dt < 0.008f)
                    {
                        strike = Mathf.Sin(2f * Mathf.PI * 5500f * dt) * 0.28f * Mathf.Exp(-dt * 300f);
                    }

                    // Brilliant singing bell fundamental (C7 = 2093 Hz)
                    float bellEnv = Mathf.Exp(-dt * 4.2f);
                    float bell = Mathf.Sin(2f * Mathf.PI * freqC7 * dt) * 0.65f * bellEnv;

                    // Radiant sparkle overtones (crystalline circular bell modes)
                    float chime1 = Mathf.Sin(2f * Mathf.PI * 3720f * dt) * 0.20f * Mathf.Exp(-dt * 9.0f);
                    float chime2 = Mathf.Sin(2f * Mathf.PI * 5800f * dt) * 0.15f * Mathf.Exp(-dt * 15.0f);

                    // Starry glitter sparkle particles (pseudo-random twinkling micro-tines in the tail)
                    float glitter = 0f;
                    if (dt < 0.25f)
                    {
                        seed = (seed * 1103515245 + 12345) & 0x7fffffff;
                        float sparkleFreq = 3500f + (seed % 3000);
                        glitter = Mathf.Sin(2f * Mathf.PI * sparkleFreq * dt) * 0.08f * Mathf.Exp(-dt * 12.0f);
                    }

                    // 3. Warm Triumphant Major Triad Halo underneath (C5 + G5 + C6)
                    // Fills the listener with genuine warmth, victory, and fulfillment!
                    float warmEnv = Mathf.Exp(-dt * 3.5f);
                    float triad = (Mathf.Sin(2f * Mathf.PI * freqC5 * dt) * 0.35f +
                                   Mathf.Sin(2f * Mathf.PI * freqG5 * dt) * 0.30f +
                                   Mathf.Sin(2f * Mathf.PI * freqC6 * dt) * 0.28f) * warmEnv;

                    sample += strike + bell + chime1 + chime2 + glitter + triad;
                }

                // Smooth final fade
                float rem = duration - t;
                if (rem < 0.060f) sample *= (rem / 0.060f);

                floatSamples[i] = sample;
            }

            return EncodeFloatSamplesToWav(floatSamples, sampleRate, 0.55f);
        }

        private static byte[] EncodeFloatSamplesToWav(float[] samples, int sampleRate, float targetPeak)
        {
            int totalSamples = samples.Length;

            float peak = 0f;
            for (int i = 0; i < totalSamples; i++)
            {
                float absVal = Mathf.Abs(samples[i]);
                if (absVal > peak) peak = absVal;
            }

            float normFactor = (peak > 0.0001f) ? (targetPeak / peak) : 1f;

            byte[] pcmData = new byte[totalSamples * 2];
            for (int i = 0; i < totalSamples; i++)
            {
                float normalized = samples[i] * normFactor;
                if (normalized > 1f) normalized = 1f;
                else if (normalized < -1f) normalized = -1f;

                short shortVal = (short)(normalized * 32767f);
                pcmData[i * 2] = (byte)(shortVal & 0xFF);
                pcmData[i * 2 + 1] = (byte)((shortVal >> 8) & 0xFF);
            }

            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                int subChunk2Size = pcmData.Length;
                int chunkSize = 36 + subChunk2Size;

                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(chunkSize);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);

                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(subChunk2Size);
                bw.Write(pcmData);

                bw.Flush();
                return ms.ToArray();
            }
        }
    }
}
