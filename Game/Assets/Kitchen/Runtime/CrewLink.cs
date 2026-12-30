using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Kitchen.Cooking
{
    // Private LAN only. No discovery, public listener or Internet relay.
    internal sealed class CrewLink : IDisposable
    {
        internal const int Port=38473;
        readonly TcpClient client;
        readonly byte[] input=new byte[8192];
        readonly byte[] output=new byte[65536];
        int used, pending;
        IAsyncResult connecting;
        public Station Role;
        public bool Joined;
        public double LastRead;
        public bool Connected => connecting==null;

        internal static bool Local(IPAddress ip)
        {
            if (ip.AddressFamily!=AddressFamily.InterNetwork) return false;
            var b=ip.GetAddressBytes();
            return IPAddress.IsLoopback(ip) || b[0]==10 || b[0]==192 && b[1]==168 ||
                b[0]==172 && b[1]>=16 && b[1]<=31;
        }

        internal CrewLink(TcpClient socket,double now)
        {
            client=socket;
            LastRead=now;
            client.NoDelay=true;
        }

        internal CrewLink(IPAddress address,double now) : this(new TcpClient(AddressFamily.InterNetwork),now)
        {
            connecting=client.BeginConnect(address,Port,null,null);
        }

        public void Send(string line)
        {
            int bytes=Encoding.UTF8.GetByteCount(line);
            if (bytes>=8192 || pending+bytes+1>output.Length) { Dispose(); return; }
            pending+=Encoding.UTF8.GetBytes(line,0,line.Length,output,pending);
            output[pending++]=10;
        }

        public bool Pump(double now,Action<string> receive)
        {
            if (now-LastRead>5) return false;
            try
            {
                if (connecting!=null)
                {
                    if (!connecting.IsCompleted) return true;
                    client.EndConnect(connecting);
                    connecting=null;
                }
                Socket socket=client.Client;
                if (socket==null) return false;
                socket.Blocking=false;
                if (pending>0)
                {
                    SocketError error;
                    int sent=socket.Send(output,0,pending,SocketFlags.None,out error);
                    if (error==SocketError.Success)
                    {
                        pending-=sent;
                        Buffer.BlockCopy(output,sent,output,0,pending);
                    }
                    else if (error!=SocketError.WouldBlock) return false;
                }
                if (!socket.Poll(0,SelectMode.SelectRead)) return true;
                int count=socket.Receive(input,used,input.Length-used,SocketFlags.None);
                if (count<=0) return false;
                used+=count;
                int start=0, lines=0;
                for (int i=0;i<used;i++)
                {
                    if (input[i]!=10) continue;
                    if (++lines>64) return false;
                    LastRead=now;
                    receive(Encoding.UTF8.GetString(input,start,i-start));
                    start=i+1;
                }
                used-=start;
                Buffer.BlockCopy(input,start,input,0,used);
                return used<input.Length;
            }
            catch (SocketException) { return false; }
            catch (ObjectDisposedException) { return false; }
            catch (ArgumentException) { return false; }
            catch (FormatException) { return false; }
        }

        public void Dispose() { client.Close(); }
    }
}
