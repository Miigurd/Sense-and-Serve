using System;
using Fusion.Photon.Realtime;
using Photon.Voice.Fusion;
using Photon.Voice.Unity;
using UnityEngine;

namespace Kitchen.Network
{
    public sealed partial class OnlineRoom
    {
        Guid channel;
        KitchenVoice voice;
        public static bool VoiceConfigured => Guid.TryParse(PhotonAppSettings.Global.AppSettings.AppIdVoice,out var id) && id!=Guid.Empty;
        public string TrialStatus => voice ? voice.Status : "no client, configured="+VoiceConfigured;
        public bool TrialReady => voice && voice.TrialReady;
        public bool TrialPassed => voice && voice.TrialPassed;
        public bool TrialMuted => voice && voice.TrialMuted;
        public void MuteVoice()
        {
            if(voice) voice.Silence();
        }
        public string Speak(bool live,bool talk,float[] positions,bool cue)
        {
            if(!live || !Ready || !InService || Restoring || !runner || !runner.IsRunning)
            {
                MuteVoice();
                return "";
            }
            if(!voice)
            {
                if(!VoiceConfigured) return "Voice offline   /   Use signals";
                voice=runner.gameObject.AddComponent<KitchenVoice>();
                voice.Open(Seat,channel,Regions[RegionOf(Code)]);
            }
            return voice.Mix(talk,positions,cue);
        }
    }

    // No network avatar is needed. The authoritative floor supplies the same
    // positions to the listener as it does to kitchen interaction checks.
    public sealed class KitchenVoice : FusionVoiceClient
    {
        LobbySeat seat;
        string channelName,region;
        global::Fusion.NetworkRunner leader;
        // Cook closes admission at shift start, which can temporarily invalidate
        // SessionInfo. The active runner and the room code still identify the session.
        protected override bool LeaderInRoom => leader && leader.IsRunning;
        protected override bool ConnectVoice() => ConnectUsingSettings(new Photon.Realtime.AppSettings {
            AppIdVoice=PhotonAppSettings.Global.AppSettings.AppIdVoice,
            FixedRegion=region, AppVersion="kitchen-voice-5"
        });
        Recorder mic;
        AudioSource speaker;
        object joined;
        AudioClip sample;
        double lowLatencyAt;
        readonly bool trial=Array.IndexOf(Environment.GetCommandLineArgs(),"-checkShift")>=0 &&
            Array.IndexOf(Environment.GetCommandLineArgs(),"-voiceTrial")>=0;
        internal string Status => $"{ClientState} {Client.DisconnectedCause} peers={Client.CurrentRoom?.PlayerCount} active={isActiveAndEnabled} tx={VoiceClient.FramesSent} rx={VoiceClient.FramesReceived} speaker={speaker!=null}";
        internal bool TrialReady => trial && Client.InRoom && Client.CurrentRoom.PlayerCount==3 && joined==Client.CurrentRoom;
        internal bool TrialMuted => (!mic || !mic.RecordingEnabled && !mic.TransmitEnabled) && (!speaker || speaker.mute);
        internal bool TrialPassed => TrialReady &&
            (seat==LobbySeat.Finish ? !mic && VoiceClient.FramesSent==0 : mic && VoiceClient.FramesSent>10) &&
            (seat==LobbySeat.Prep ? !speaker && VoiceClient.FramesReceived==0 :
                speaker && speaker.GetComponent<Speaker>().IsPlaying && VoiceClient.FramesReceived>10);

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if(sample) Destroy(sample);
        }
        public static byte SendGroup(LobbySeat role) => (byte)(role==LobbySeat.Prep?1:role==LobbySeat.Cook?2:0);
        public static byte ListenGroup(LobbySeat role) => (byte)(role==LobbySeat.Cook?1:role==LobbySeat.Finish?2:0);
        public static float Gain(float distance) => 1f-.85f*Mathf.InverseLerp(1.4f,6f,distance);

        internal void Open(LobbySeat role,Guid channel,string fixedRegion)
        {
            seat=role;
            channelName="kitchen-"+channel.ToString("N");
            region=fixedRegion;
            leader=GetComponent<global::Fusion.NetworkRunner>();
        }
        protected override string GetVoiceRoomName() => channelName;

        protected override Speaker InstantiateSpeakerForRemoteVoice(int playerId,byte voiceId,object userData)
        {
            byte receive=ListenGroup(seat);
            if(receive==0 || !(userData is byte group) || group!=receive) return null;
            if(speaker) { speaker.mute=true; Destroy(speaker.gameObject); }
            var source=new GameObject("Teammate");
            source.transform.SetParent(transform,false);
            speaker=source.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            speaker.mute=true;
            var output=source.AddComponent<Speaker>();
            output.OnRemoteVoiceRemoveAction+=s=>{if(s) Destroy(s.gameObject);};
            return output;
        }

        internal void Silence()
        {
            if(mic) { mic.TransmitEnabled=false; mic.RecordingEnabled=false; }
            if(speaker) speaker.mute=true;
        }

        internal string Mix(bool talk,float[] positions,bool cue)
        {
            byte send=SendGroup(seat), listen=ListenGroup(seat);
            if(!Client.InRoom)
            {
                Silence();
                joined=null;
                return "Voice connecting   /   Use signals";
            }
            if(joined!=Client.CurrentRoom)
            {
                if(listen!=0 && !Client.OpChangeGroups(null,new[]{listen})) return "Use signals";
                joined=Client.CurrentRoom;
            }
            if(speaker && listen!=0)
            {
                // Floor indexes are Prep, Cook, Finish. Forward is stored as yaw minus 180.
                int me=listen*4,them=me-4;
                var delta=new Vector2(positions[them]-positions[me],positions[them+1]-positions[me+1]);
                float yaw=(positions[me+2]+180)*Mathf.Deg2Rad;
                speaker.panStereo=.65f*Vector2.Dot(delta.normalized,new Vector2(Mathf.Cos(yaw),-Mathf.Sin(yaw)));
                speaker.volume=Gain(delta.magnitude)*(cue?.24f:1);
                speaker.mute=false;
            }
            if(send==0) return "Voice   /   Listen only";
            if(talk && !mic)
            {
                if(!trial && Microphone.devices.Length==0) return "No mic   /   Use signals";
                mic=gameObject.AddComponent<Recorder>();
                mic.RecordingEnabled=false;
                mic.TransmitEnabled=false;
                if(trial)
                {
                    // Use an isolated audio source. Tests never start a microphone.
                    var data=new float[24000];
                    for(int i=0;i<data.Length;i++) data[i]=.075f*Mathf.Sin(2*Mathf.PI*(send==1?360:540)*i/24000f);
                    sample=AudioClip.Create("Voice check",data.Length,1,24000,false);
                    sample.SetData(data,0);
                    mic.SourceType=Recorder.InputSourceType.AudioClip;
                    mic.AudioClip=sample;
                    mic.LoopAudioClip=true;
                }
                mic.UserData=send;
                mic.InterestGroup=send;
                mic.VoiceDetection=false;
                mic.Encrypt=true;
                if(!AddRecorder(mic))
                {
                    Destroy(mic);
                    return "No mic   /   Use signals";
                }
            }
            if(mic)
            {
                // Start with transmission enabled. Starting muted makes the encoder emit
                // a premature end marker. Order the first frames with the stream
                // description, then let later speech use low-latency delivery.
                if(talk && !mic.RecordingEnabled)
                {
                    mic.ReliableMode=true;
                    lowLatencyAt=Time.unscaledTimeAsDouble+.16;
                }
                if(talk && Time.unscaledTimeAsDouble>=lowLatencyAt && mic.ReliableMode) mic.ReliableMode=false;
                mic.TransmitEnabled=talk;
                mic.RecordingEnabled=talk;
            }
            return talk ? (mic.IsCurrentlyTransmitting?"Talking":"Starting mic") : "Hold T   /   Talk";
        }
    }
}
