using System;
using System.Collections.Generic;
using System.Text;
using Fusion;
using Fusion.Sockets;

namespace Kitchen.Network
{
    public sealed partial class OnlineRoom
    {
        // Each client has its own reliable command sequence. Snapshots supersede
        // earlier ones, while a cut, handoff or confirmation must run in order.
        const int CommandTag=73103, ViewTag=73104, SoundTag=73105, AckTag=73106, SyncTag=73107;
        readonly OrderedInput[] actions={null,new OrderedInput(),new OrderedInput()};
        readonly int[] sent=new int[3], seen=new int[3];
        OrderedInput sounds=new OrderedInput();
        int outgoing, latest, soundNumber;
        string snapshot;
        public int LastCommand => outgoing;
        public bool InService { get; private set; }
        public bool LockKitchen()
        {
            if (!Ready || Seat!=LobbySeat.Cook || InService) return false;
            runner.SessionInfo.IsOpen=false;
            InService=true;
            return true;
        }

        public sealed class OrderedInput
        {
            readonly Dictionary<int,string> pending=new Dictionary<int,string>();
            public int Consumed { get; private set; }
            public void Push(int sequence,string command)
            {
                if(sequence>Consumed && sequence-Consumed<=128 && !pending.ContainsKey(sequence))
                    pending.Add(sequence,command);
            }
            public bool Peek(out string command) => pending.TryGetValue(Consumed+1,out command);
            public bool Pop(out string command)
            {
                if(!pending.TryGetValue(Consumed+1,out command)) return false;
                pending.Remove(++Consumed);
                return true;
            }
        }

        public int Submit(string command)
        {
            if (Seat==LobbySeat.Cook || !InService || !Ready || command.Length>=80) return 0;
            runner.SendReliableDataToServer(ReliableKey.FromInts(CommandTag,++outgoing,0,revision),Encoding.UTF8.GetBytes(command));
            return outgoing;
        }
        public OrderedInput Actions(LobbySeat seat) => actions[(int)seat];
        public bool CanSend(LobbySeat seat) => Ready && InService && Seat==LobbySeat.Cook &&
            (!Restoring || synchronized==6) && seat!=LobbySeat.Cook && sent[(int)seat]-seen[(int)seat]<4;
        public void SendView(LobbySeat seat,string message)
        {
            if(!CanSend(seat)) return;
            var player=seat==LobbySeat.Prep?seats.Prep:seats.Finish;
            runner.SendReliableDataToPlayer(player,ReliableKey.FromInts(ViewTag,++sent[(int)seat],0,revision),
                Encoding.UTF8.GetBytes(message));
        }
        public string TakeView()
        {
            var s=snapshot;
            snapshot=null;
            return s;
        }
        public void TellFinish(int round,string sound)
        {
            if(Seat==LobbySeat.Cook && Ready && InService)
                runner.SendReliableDataToPlayer(seats.Finish,ReliableKey.FromInts(SoundTag,++soundNumber,round,revision),
                    Encoding.UTF8.GetBytes(sound));
        }
        public string TakeSound(int round)
        {
            while(sounds.Peek(out var line))
            {
                int space=line.IndexOf(' ');
                int cycle=int.Parse(line.Substring(0,space));
                if(cycle>round) break;
                sounds.Pop(out _);
                if(cycle==round) return line.Substring(space+1);
            }
            return null;
        }

        void KitchenPacket(NetworkRunner r,PlayerRef player,int tag,int seq,int cycle,ReadOnlySpan<byte> data)
        {
            if(seq<1 || Phase!=RoomPhase.Waiting && Phase!=RoomPhase.Connecting) return;
            if(r.IsServer)
            {
                if(!InService || !Ready) return;
                int seat=player==seats.Prep?1:player==seats.Finish?2:0;
                if(seat==0) return;
                if(tag==SyncTag) synchronized|=1<<seat;
                if(tag==AckTag && seq>seen[seat] && seq<=sent[seat]) seen[seat]=seq;
                if(!Restoring && tag==CommandTag && data.Length>0 && data.Length<80)
                    actions[seat].Push(seq,Encoding.UTF8.GetString(data));
                return;
            }
            if(tag==ViewTag && seq>latest && data.Length>0 && data.Length<=16384)
            {
                var line=Encoding.UTF8.GetString(data);
                if(!line.StartsWith("view ",StringComparison.Ordinal)) return;
                Restoring=false;
                snapshot=line;
                latest=seq;
                InService=true;
                r.SendReliableDataToServer(ReliableKey.FromInts(AckTag,seq,0,revision),new byte[]{1});
            }
            if(tag==SoundTag && Seat==LobbySeat.Finish && data.Length<=40)
                sounds.Push(seq,cycle+" "+Encoding.UTF8.GetString(data));
        }
    }
}
