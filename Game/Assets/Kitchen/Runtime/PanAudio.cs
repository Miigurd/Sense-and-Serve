using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kitchen.Cooking
{
    internal sealed class PanAudio
    {
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Queue<string> words = new Queue<string>();
        readonly Queue<string> signals = new Queue<string>();
        readonly AudioSource speech, stove, bed;
        bool ducked;
        string order;
        public int VoiceLevel { get; private set; } = 8;
        public int StoveLevel { get; private set; } = 7;

        public PanAudio(GameObject host)
        {
            speech = Source(host);
            stove = Source(host);
            bed = Source(host);
            foreach (var raw in Resources.LoadAll<AudioClip>("Voice"))
            {
                // Strip the synthesizer's trailing pause so separate words stay intelligible.
                var samples = new float[raw.samples];
                if (raw.channels != 1 || !raw.GetData(samples, 0)) throw new InvalidOperationException(raw.name);
                int last = Array.FindLastIndex(samples, s => Math.Abs(s) > .003f);
                if (last < 1) throw new InvalidOperationException("Silent voice: " + raw.name);
                Array.Resize(ref samples, Math.Min(last + raw.frequency / 12, samples.Length));
                Add(raw.name, samples, raw.frequency);
            }
            foreach (string id in new[]{"FlipDue","Soft","Firm","Crackle","Burnt","Flipped","Released","Sizzle"})
                Add("fx" + id, StoveSounds.Make(id), StoveSounds.Rate);
            bed.loop = true;
            bed.clip = clips["fxSizzle"];
        }

        static AudioSource Source(GameObject host)
        {
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        void Add(string id, float[] samples, int hz)
        {
            var clip = AudioClip.Create(id, samples.Length, 1, hz, false);
            clip.SetData(samples, 0);
            clips.Add(id, clip);
        }

        public void Say(params string[] ids)
        {
            order = null;
            speech.Stop();
            ducked = false;
            words.Clear();
            foreach (var id in ids) words.Enqueue(id);
        }

        public void Order(string call, params string[] followUp)
        {
            Say(call);
            order = call;
            foreach (string word in followUp) words.Enqueue(word);
        }

        // Fast heat changes should replace stale confirmations, never cut off the dish name.
        public void ConfirmHeat(string level)
        {
            if (order == null) { Say(level); return; }
            bool pending = words.Count > 0 && words.Peek() == order;
            words.Clear();
            if (pending) words.Enqueue(order);
            words.Enqueue(level);
        }

        public void Signal(string id) => signals.Enqueue("fx" + id);

        public void Clear()
        {
            Say();
            stove.Stop();
            bed.Stop();
            signals.Clear();
        }

        public void Adjust(bool voice, int delta)
        {
            if (voice) VoiceLevel = Mathf.Clamp(VoiceLevel + delta, 1, 10);
            else StoveLevel = Mathf.Clamp(StoveLevel + delta, 1, 10);
            Say(voice ? "volume" : "effects", "n" + (voice ? VoiceLevel : StoveLevel));
        }

        public void Pump(CookingPan pan)
        {
            speech.volume = VoiceLevel / 10f;
            stove.volume = StoveLevel / 10f;
            if (!stove.isPlaying && signals.Count > 0)
            {
                if (speech.isPlaying) { speech.Pause(); ducked = true; }
                stove.clip = clips[signals.Dequeue()];
                stove.Play();
            }
            if (!stove.isPlaying)
            {
                if (ducked) { speech.UnPause(); ducked = false; }
                if (!speech.isPlaying && words.Count > 0)
                {
                    string next = words.Dequeue();
                    if (next != order) order = null;
                    speech.clip = clips[next];
                    speech.Play();
                }
                else if (!speech.isPlaying) order = null;
            }
            if (pan == null || pan.Power == Heat.Off) { bed.Stop(); return; }
            if (!bed.isPlaying) bed.Play();
            float progress = Mathf.Clamp01((float)pan.Units / (2 * pan.FlipTarget + 6));
            bed.pitch = .68f + .14f * (int)pan.Power + progress * .42f;
            bed.volume = stove.volume * (.21f + .4f * progress) *
                (speech.isPlaying || stove.isPlaying ? .28f : 1);
        }

        public void Dispose()
        {
            Clear();
            foreach (var clip in clips.Values) UnityEngine.Object.Destroy(clip);
        }
    }
}
