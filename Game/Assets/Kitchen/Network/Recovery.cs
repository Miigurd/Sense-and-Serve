using System;
using Fusion;
using Fusion.Sockets;

namespace Kitchen.Network
{
    public sealed partial class OnlineRoom
    {
        // A seat is reserved for the process that originally joined it.
        readonly Guid[] reservations=new Guid[3];
        Guid ticket=Guid.NewGuid();
        bool returning;
        int synchronized;
        public bool RoomGone { get; private set; }
        public bool Restoring { get; private set; }
        public bool ViewsConfirmed => Ready && seen[1]>0 && seen[2]>0;

        public OnlineRoom Retry()
        {
            if(Seat==LobbySeat.Cook || Phase!=RoomPhase.Closed) throw new InvalidOperationException();
            return new OnlineRoom(Seat,Code){ticket=ticket,returning=true};
        }

        byte[] Credential()
        {
            var token=new byte[19];
            token[0]=Protocol;
            token[1]=(byte)Seat;
            token[2]=(byte)(returning?1:0);
            ticket.ToByteArray().CopyTo(token,3);
            return token;
        }

        int Admit(byte[] token,bool commit)
        {
            if(token==null || token.Length!=19 || token[0]!=Protocol ||
                token[2]!=(InService?1:0) || !Free(token[1])) return -1;
            int index=token[1];
            var id=new Guid(new ReadOnlySpan<byte>(token,3,16));
            if(id==Guid.Empty || InService && reservations[index]!=id) return -1;
            if(commit) reservations[index]=id;
            return index;
        }

        // Revision also fences off in-flight packets when Fusion reuses a player id.
        void ResetStreams()
        {
            Restoring=true;
            synchronized=outgoing=latest=soundNumber=0;
            sounds=new OrderedInput();
            snapshot=null;
            for(int i=1;i<=2;i++)
            {
                actions[i]=new OrderedInput();
                sent[i]=seen[i]=0;
            }
        }

        public void ResumeKitchen()
        {
            if(Seat==LobbySeat.Cook && ViewsConfirmed) Restoring=false;
        }

        public static bool Stress => Array.IndexOf(Environment.GetCommandLineArgs(),"-checkShift")>=0 &&
            Array.IndexOf(Environment.GetCommandLineArgs(),"-resilience")>=0;

        void ConfigureTrial(ref StartGameArgs args)
        {
            if(!Stress) return;
            args.DisableNATPunchthrough=true;
            args.Config=NetworkProjectConfig.Deserialize(NetworkProjectConfig.Serialize(NetworkProjectConfig.Global));
            var sim=args.Config.NetworkConditions;
            sim.Enabled=true;
            sim.DelayMin=sim.DelayMax=.025;
            sim.AdditionalJitter=.015;
            sim.LossChanceMin=sim.LossChanceMax=.02;
            sim.AdditionalLoss=0;
            args.Config.NetworkConditions=sim;
        }

        public bool Relayed => runner && runner.CurrentConnectionType==ConnectionType.Relayed;
    }
}
