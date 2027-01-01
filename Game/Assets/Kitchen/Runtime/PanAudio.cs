using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kitchen.Cooking
{
    internal sealed class PanAudio
    {
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Queue<string> words = new Queue<string>();
        readonly Queue<string> milestones = new Queue<string>();
        readonly Queue<string> signals = new Queue<string>();
        readonly AudioSource speech, stove, bed, secondBed, guide;
        readonly Queue<string> calls = new Queue<string>();
        readonly Queue<string> instructions = new Queue<string>();
        bool suspended, resumeSpeech, resumeStove;
        bool ducked;
        string order;
        public int VoiceLevel { get; private set; } = 8;
        public int StoveLevel { get; private set; } = 7;

        public PanAudio(GameObject host)
        {
            speech = Source(host);
            stove = Source(host);
            bed = Source(host);
            secondBed = Source(host);
            guide = Source(host);
            detent=Source(host);
            for(int i=0;i<3;i++) Add("detent"+i,StoveSounds.Detent(i),StoveSounds.Rate);
            detent.clip=clips["detent0"];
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
            foreach (string id in new[]{"FlipDue","Soft","Firm","Crackle","Burnt","Flipped","Released","Blocked","Bell","Urgent","Knock","Sizzle"})
            {
                Add("fx" + id, StoveSounds.Make(id), StoveSounds.Rate);
                if (id != "Sizzle") Add("right" + id, StoveSounds.Make(id,true), StoveSounds.Rate);
            }
            secondBed.loop = true;
            secondBed.clip = clips["fxSizzle"];
            bed.loop = true;
            bed.clip = clips["fxSizzle"];
        }

        readonly AudioSource detent;

        public void Detent(int step)
        {
            if(!suspended) detent.PlayOneShot(clips["detent"+step],StoveLevel*.045f);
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
            calls.Clear();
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

        public bool CuePlaying => stove.isPlaying || milestones.Count>0 || signals.Count>0;

        public void Signal(string id, int side = 0)
        {
            string key = (side == 0 ? "fx" : "right") + id;
            if (id == "FlipDue" || id == "Soft" || id == "Firm") milestones.Enqueue(key);
            else if (!signals.Contains(key)) signals.Enqueue(key);
        }

        // Keep each ticket label and order together, even if the Cook changes heat.
        public void Ticket(int side, string call)
        {
            if (calls.Contains(TwoPanSession.Name(side))) return;
            calls.Enqueue(TwoPanSession.Name(side));
            calls.Enqueue(call);
        }

        public void FromPrep(int number,string word)
        {
            if (calls.Count>24) return;
            calls.Enqueue("prepSays");
            foreach (var id in Label(number)) calls.Enqueue(id);
            calls.Enqueue(word);
        }

        public void ServiceCall(PlateSession ticket)
        {
            if (ticket==null || calls.Count>=8) return;
            foreach (var id in Label(ticket.Number)) calls.Enqueue(id);
            calls.Enqueue(ticket.Call(Station.Cook));
        }

        public static IEnumerable<string> Label(int number)
        {
            yield return "ticket";
            if (number>=20 && number%10!=0)
            {
                yield return "n"+(number/10*10);
                number%=10;
            }
            yield return "n"+number;
        }

        public void Feedback(params string[] ids)
        {
            words.Clear();
            foreach (var id in ids) words.Enqueue(id);
        }

        public void Suspend(bool pause, bool help = false)
        {
            guide.Stop();
            detent.Stop();
            instructions.Clear();
            if (pause && !suspended)
            {
                resumeSpeech = speech.isPlaying;
                resumeStove = stove.isPlaying;
                speech.Pause();
                stove.Pause();
                bed.Stop();
                secondBed.Stop();
            }
            suspended = pause;
            if (pause)
            {
                instructions.Enqueue(help ? "pairHelp" : "paused");
                if (help) instructions.Enqueue("help");
            }
            else
            {
                if (resumeSpeech) speech.UnPause();
                if (resumeStove) stove.UnPause();
            }
        }

        public void Clear()
        {
            Say();
            suspended = false;
            instructions.Clear();
            detent.Stop();
            guide.Stop();
            secondBed.Stop();
            stove.Stop();
            bed.Stop();
            signals.Clear();
            milestones.Clear();
        }

        public void Adjust(bool voice, int delta)
        {
            if (voice) VoiceLevel = Mathf.Clamp(VoiceLevel + delta, 1, 10);
            else StoveLevel = Mathf.Clamp(StoveLevel + delta, 1, 10);
            if (suspended) return;
            if (calls.Count > 0 || speech.isPlaying || ducked)
            {
                Feedback(voice ? "volume" : "effects", "n" + (voice ? VoiceLevel : StoveLevel));
                return;
            }
            Say(voice ? "volume" : "effects", "n" + (voice ? VoiceLevel : StoveLevel));
        }

        public void Pump(CookingPan pan, CookingPan right = null, SeatPlate[] remote = null)
        {
            if (suspended)
            {
                guide.volume = VoiceLevel / 10f;
                if (!guide.isPlaying && instructions.Count > 0)
                {
                    guide.clip = clips[instructions.Dequeue()];
                    guide.Play();
                }
                return;
            }
            speech.volume = VoiceLevel / 10f;
            stove.volume = StoveLevel / 10f;
            if (!stove.isPlaying && (milestones.Count > 0 || signals.Count > 0))
            {
                if (speech.isPlaying) { speech.Pause(); ducked = true; }
                stove.clip = clips[milestones.Count > 0 ? milestones.Dequeue() : signals.Dequeue()];
                stove.Play();
            }
            if (!stove.isPlaying)
            {
                if (ducked) { speech.UnPause(); ducked = false; }
                if (!speech.isPlaying && (calls.Count > 0 || words.Count > 0))
                {
                    string next = calls.Count > 0 ? calls.Dequeue() : words.Dequeue();
                    if (next != order) order = null;
                    speech.clip = clips[next];
                    speech.Play();
                }
                else if (!speech.isPlaying) order = null;
            }
            if (remote!=null)
            {
                for (int side=0;side<2;side++)
                {
                    var item=Array.Find(remote,p=>p!=null && p.Side==side && p.Location==Tray.Heating);
                    Sizzle(side==0?bed:secondBed,item?.Power??Heat.Off,item?.Browning??0,side*.09f);
                }
                return;
            }
            Sizzle(bed, pan, 0);
            Sizzle(secondBed, right, .09f);
        }

        void Sizzle(AudioSource bed, CookingPan pan, float offset)
        {
            if (pan == null || pan.Power == Heat.Off) { bed.Stop(); return; }
            Sizzle(bed,pan.Power,Mathf.Clamp01((float)pan.Units / (2 * pan.FlipTarget + 6)),offset);
        }

        void Sizzle(AudioSource bed,Heat power,float progress,float offset)
        {
            if (power==Heat.Off) { bed.Stop(); return; }
            if (!bed.isPlaying) bed.Play();
            bed.pitch = offset + .68f + .14f * (int)power + progress * .42f;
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
