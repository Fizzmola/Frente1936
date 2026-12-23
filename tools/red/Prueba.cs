using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading;
using Frente.Core;
using LiteNetLib;
using LiteNetLib.Utils;

/// <summary>
/// Servidor y cliente en el mismo equipo (solo 127.0.0.1): el servidor lleva la única simulación, el cliente pide un
/// puesto y manda intenciones, y recibe lo que ve su bando. Sirve para medir tráfico y comprobar el contrato de control.
/// No hay predicción, interpolación, contraseñas ni conexión por Internet.
/// </summary>
public static class Prueba
{
    private const string Key = "frente1936-prueba";
    private const int IntentLimit = 2000;

    /// <summary>Uso: Red archivo.scenario [segundos simulados]. Termina con 0 si todo cuadra.</summary>
    public static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("Uso: Red archivo.scenario [segundos]");
            return 2;
        }
        string path = Path.GetFullPath(args[0]);
        ScenarioResult read = Scenario.Read(File.ReadAllText(path), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), name)));
        if (read.Scenario == null)
        {
            Console.WriteLine("Escenario no válido. " + read.Error);
            return 2;
        }
        int ticks = (args.Length > 1 ? int.Parse(args[1]) : 60) * Simulation.TicksPerSecond;
        Server server = new Server(read.Scenario.Start());
        Client client = new Client(server.Port);
        for (int i = 0; i < 400 && client.Soldier < 0; i++) { server.Poll(); client.Poll(); Thread.Sleep(5); }
        if (client.Soldier < 0)
        {
            Console.WriteLine("El cliente no ha conseguido puesto.");
            return 1;
        }
        Soldier mine = server.Sim.Soldiers[client.Soldier];
        double x = mine.X, y = mine.Y, walked = 0.0;
        for (int t = 0; t < ticks && !server.Sim.Finished; t++)
        {
            client.Send(t);
            // Una espera corta deja llegar los paquetes; la batalla va más deprisa que en tiempo real.
            Thread.Sleep(1);
            server.Poll();
            server.Step();
            client.Poll();
            double step = Math.Sqrt((mine.X - x) * (mine.X - x) + (mine.Y - y) * (mine.Y - y));
            if (step < 1.0) walked += step;
            x = mine.X;
            y = mine.Y;
        }
        int accepted = server.Accepted;
        bool junk = client.SendJunk(server);
        client.Close();
        for (int i = 0; i < 200 && mine.ControllerId != Soldier.AiController; i++) { server.Poll(); Thread.Sleep(5); }
        bool returned = mine.ControllerId == Soldier.AiController;
        double seconds = Math.Max(1, server.Sent) / (double)Simulation.TicksPerSecond;
        Console.WriteLine("combatientes " + server.Sim.Soldiers.Length + "; instantáneas enviadas " + server.Sent + ", recibidas " + client.Received
            + "; tamaño medio " + server.Bytes / Math.Max(1, server.Sent) + " octetos (" + (server.Bytes * 8 / seconds / 1000.0).ToString("0") + " kbit/s por cliente a 20 Hz)");
        Console.WriteLine("intenciones aceptadas " + accepted + "; metros andados por el soldado remoto " + walked.ToString("0.0") + "; adversarios recibidos de media " + (client.Enemies / (double)Math.Max(1, client.Received)).ToString("0.0") + " de " + server.Sim.Soldiers.Length / 2 + " (solo los que ve su bando)");
        Console.WriteLine("datos falsos rechazados: " + (junk ? "sí" : "NO") + "; el puesto vuelve a la IA al desconectar: " + (returned ? "sí" : "NO"));
        server.Close();
        return junk && returned && accepted > 0 && walked > 1.0 && client.Received > ticks / 4 ? 0 : 1;
    }

    private sealed class Server
    {
        public readonly Simulation Sim;
        public int Port { get { return net.LocalPort; } }
        public int Accepted, Rejected, Sent;
        public long Bytes;
        private readonly NetManager net;
        private readonly Dictionary<NetPeer, PlayerSeat> seats = new Dictionary<NetPeer, PlayerSeat>();
        private int nextController = 100;

        public Server(Simulation sim)
        {
            Sim = sim;
            EventBasedNetListener on = new EventBasedNetListener();
            on.ConnectionRequestEvent += r => { if (seats.Count < 8) r.AcceptIfKey(Key); else r.Reject(); };
            on.PeerConnectedEvent += Seat;
            on.PeerDisconnectedEvent += (peer, why) =>
            {
                PlayerSeat seat;
                if (seats.TryGetValue(peer, out seat) && seat.SoldierId >= 0) Sim.AssignController(seat.SoldierId, Soldier.AiController);
                seats.Remove(peer);
            };
            on.NetworkReceiveEvent += (peer, data, channel, method) => { Receive(peer, data); data.Recycle(); };
            net = new NetManager(on);
            // Solo este equipo: ni la red local ni Internet llegan a este puerto.
            net.Start(IPAddress.Loopback, IPAddress.IPv6Loopback, 0);
        }

        private void Seat(NetPeer peer)
        {
            PlayerSeat seat = new PlayerSeat(nextController++, 0);
            foreach (Soldier s in Sim.Soldiers)
                if (s.Alive && s.Side == 0 && s.ControllerId == Soldier.AiController && seat.Take(Sim, s.Id)) break;
            seats[peer] = seat;
            NetDataWriter w = new NetDataWriter();
            w.Put((byte)1);
            w.Put(seat.SoldierId);
            peer.Send(w, DeliveryMethod.ReliableOrdered);
        }

        /// <summary>Lo que llega por la red no es de fiar: tamaño acotado, formato completo y números finitos.</summary>
        private void Receive(NetPeer peer, NetDataReader data)
        {
            PlayerSeat seat;
            string text;
            if (!seats.TryGetValue(peer, out seat) || seat.SoldierId < 0 || data.AvailableBytes > IntentLimit || !data.TryGetString(out text)) { Rejected++; return; }
            Intent wanted = new Intent();
            StateCodec codec = new StateCodec(text);
            wanted.Sync(codec);
            bool sane = !codec.Failed() && codec.AtEnd() && Finite(wanted.MoveX) && Finite(wanted.MoveY) && Finite(wanted.LookX) && Finite(wanted.LookY)
                && Finite(wanted.ThrowDistance) && Finite(wanted.Drive) && Finite(wanted.Turn) && Finite(wanted.AimSlope) && Finite(wanted.TargetX) && Finite(wanted.TargetY);
            if (sane && Sim.Submit(seat.ControllerId, seat.SoldierId, wanted)) Accepted++;
            else Rejected++;
        }

        private static bool Finite(double v) { return !double.IsNaN(v) && Math.Abs(v) < 1e6; }

        public void Step()
        {
            Sim.Step();
            foreach (KeyValuePair<NetPeer, PlayerSeat> p in seats)
            {
                NetDataWriter w = new NetDataWriter();
                w.Put((byte)2);
                w.Put(Sim.Tick);
                foreach (Soldier s in Sim.Soldiers)
                {
                    if (!s.Alive || (s.Side != p.Value.Side && !SeenBy(p.Value.Side, s))) continue;
                    w.Put((ushort)s.Id);
                    w.Put((byte)(s.Side | (s.Crouched ? 2 : 0) | (s.Prone ? 4 : 0)));
                    w.Put((ushort)(s.X * 32.0));
                    w.Put((ushort)(s.Y * 32.0));
                    w.Put((byte)(int)Math.Round((Math.Atan2(s.LookY, s.LookX) / Math.PI + 1.0) * 127.5));
                    w.Put((byte)Math.Max(0.0, Math.Min(100.0, s.Health)));
                }
                p.Key.Send(w, w.Length < 1000 ? DeliveryMethod.Sequenced : DeliveryMethod.ReliableOrdered);
                Sent++;
                Bytes += w.Length;
            }
        }

        private bool SeenBy(int side, Soldier enemy)
        {
            foreach (Soldier s in Sim.Soldiers) if (s.Alive && s.Side == side && s.Knowledge.Visible[enemy.Id]) return true;
            return false;
        }

        public void Poll() { net.PollEvents(); }
        public void Close() { net.Stop(); }
    }

    private sealed class Client
    {
        public int Soldier = -1;
        public int Received, Enemies;
        private readonly NetManager net;
        private readonly NetPeer server;

        public Client(int port)
        {
            EventBasedNetListener on = new EventBasedNetListener();
            on.NetworkReceiveEvent += (peer, data, channel, method) =>
            {
                if (data.GetByte() == 1) Soldier = data.GetInt();
                else
                {
                    Received++;
                    data.GetInt();
                    while (data.AvailableBytes >= 9)
                    {
                        data.GetUShort();
                        if ((data.GetByte() & 1) == 1) Enemies++;
                        data.GetUShort();
                        data.GetUShort();
                        data.GetByte();
                        data.GetByte();
                    }
                }
                data.Recycle();
            };
            net = new NetManager(on);
            net.Start(IPAddress.Loopback, IPAddress.IPv6Loopback, 0);
            server = net.Connect("127.0.0.1", port, Key);
        }

        public void Send(int tick)
        {
            // Anda haciendo un rombo grande y mira hacia donde va.
            double a = tick / 100 * Math.PI / 2.0;
            Put(new Intent { MoveX = Math.Cos(a), MoveY = Math.Sin(a), LookX = Math.Cos(a), LookY = Math.Sin(a) });
        }

        private void Put(Intent wanted)
        {
            StateCodec codec = new StateCodec();
            wanted.Sync(codec);
            Raw(codec.Text());
        }

        private void Raw(string text)
        {
            NetDataWriter w = new NetDataWriter();
            w.Put(text);
            server.Send(w, DeliveryMethod.ReliableOrdered);
        }

        /// <summary>Texto suelto, un número imposible y un mensaje enorme: el servidor debe rechazar los tres.</summary>
        public bool SendJunk(Server to)
        {
            for (int i = 0; i < 20; i++) { to.Poll(); Thread.Sleep(2); }
            int before = to.Rejected, accepted = to.Accepted;
            Raw("1 2 hola");
            Put(new Intent { MoveX = double.NaN });
            Raw(new string('1', 5000));
            for (int i = 0; i < 100 && to.Rejected < before + 3; i++) { to.Poll(); Thread.Sleep(5); }
            return to.Rejected == before + 3 && to.Accepted == accepted;
        }

        public void Poll() { net.PollEvents(); }
        public void Close() { net.Stop(); }
    }
}
