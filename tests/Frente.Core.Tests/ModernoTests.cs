using System;
using System.IO;
using Frente.Core;
using Xunit;
using Xunit.Abstractions;

namespace Frente.Core.Tests
{
    /// <summary>Mapas v2: lo que enciende la orden 'v2' y que sin ella nada de eso exista.</summary>
    public class ModernoTests
    {
        private readonly ITestOutputHelper output;
        public ModernoTests(ITestOutputHelper output) { this.output = output; }

        private const string Map = "version 1\nname Prueba\nsize 200 80\nbase 10 190 20 60 20 60\nsector A 100 40 8\nforce 0 8 20\nforce 1 8 20\nsquadsize 8\nsquad officer support rifle rifle rifle engineer medic assault\nfieldkits\n";

        private static Scenario Read(string file)
        {
            string folder = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(folder, "game", "Assets"))) folder = Path.GetDirectoryName(folder);
            folder = Path.Combine(folder, "game", "Assets", "StreamingAssets", "Scenarios");
            ScenarioResult read = Scenario.Read(File.ReadAllText(Path.Combine(folder, file + ".scenario")), n => File.ReadAllText(Path.Combine(folder, n)));
            Assert.Equal("", read.Error);
            return read.Scenario;
        }

        private static Simulation Small(string extra = "v2\n")
        {
            ScenarioResult read = Scenario.Read(Map + extra);
            Assert.Equal("", read.Error);
            Simulation sim = read.Scenario.Start();
            // Solo queda lo que cada prueba necesita: los rivales, lejos.
            foreach (Soldier s in sim.Soldiers) if (s.Side == 1) { s.X = 195; s.Y = 3 + s.Member; s.Alive = false; s.RespawnTick = 1000000; }
            return sim;
        }

        private static void Place(Soldier s, double x, double y) { s.X = x; s.Y = y; s.LookX = 1; s.LookY = 0; }

        private static Soldier Take(Simulation sim, int id)
        {
            Assert.True(sim.AssignController(id, 1));
            return sim.Soldiers[id];
        }

        [Theory]
        [InlineData("aren_grande_v2")]
        [InlineData("aren_pequeno_v2")]
        public void ElPuebloEmpiezaCastigadoYSigueAsiAlCargar(string file)
        {
            Scenario s = Read(file);
            Simulation sim = s.Start();
            World w = sim.World;
            int down = 0, holes = 0;
            foreach (double[] k in s.War)
            {
                if (k[0] == 2.0) { holes++; continue; }
                int i = Array.FindIndex(w.Plantas, p => p.Contains(k[1], k[2]));
                Assert.True(i >= 0, "no hay casa en " + k[1] + " " + k[2]);
                Assert.True(w.PlantaHurt[i]);
                Assert.Equal(k[0] == 0.0, w.PlantaRuined[i]);
                if (k[0] == 0.0) down++;
            }
            Assert.True(down >= 20, "casas caídas: " + down);
            Assert.Equal(holes, w.Craters.Count);
            foreach (Soldier q in sim.Soldiers) Assert.False(w.Collides(q.X, q.Y));
            Assert.Equal(s.War.Count, Scenario.Read(Scenario.Write(s)).Scenario.War.Count);
            LoadResult back = SaveGame.Load(SaveGame.Save(s, sim));
            Assert.Equal("", back.Error);
            Assert.Equal(sim.Checksum(), back.Sim.Checksum());
            Assert.Equal(w.PlantaRuined, back.Sim.World.PlantaRuined);
            Assert.Equal(holes, back.Sim.World.Craters.Count);
        }

        [Theory]
        [InlineData("aren_grande", "aren_grande_v2")]
        [InlineData("aren_grande_ofensiva", "aren_grande_v2_ofensiva")]
        [InlineData("aren_real", "aren_pequeno_v2")]
        [InlineData("aren_real_ofensiva", "aren_pequeno_v2_ofensiva")]
        public void ElMapaV2EsElMismoTerrenoConLoNuevoEncendido(string old, string modern)
        {
            Scenario a = Read(old), b = Read(modern);
            Assert.False(a.Config.Modern);
            Assert.True(b.Config.Modern);
            Assert.NotEqual(a.MapName, b.MapName);
            Assert.Equal(a.Plantas.Count, b.Plantas.Count);
            Assert.Equal(a.Sectors.Count, b.Sectors.Count);
            Assert.Equal(a.Fleet.Count + 2, b.Fleet.Count);
            Assert.Equal(3, b.Guns.FindAll(g => g.Light).Count);
            Scenario again = Scenario.Read(Scenario.Write(b)).Scenario;
            Assert.True(again.Config.Modern);
            Assert.Equal(b.Config.Climate, again.Config.Climate);
            Assert.Equal(b.Guns, again.Guns);
            Simulation sim = b.Start();
            foreach (Vehicle v in sim.World.Vehicles)
            {
                if (v.Model != VehicleModel.ArmouredCar) continue;
                RoadField roads = sim.RoadsFor(v.Model);
                foreach (Sector s in sim.World.Sectors) Assert.True(roads.Near(sim.World.CellAt(v.X, v.Y), roads.To(s.X, s.Y)) >= 0, "el blindado no llega a " + s.Name);
            }
        }

        [Fact]
        public void SinLaOrdenNoHayNadaDeEsto()
        {
            Simulation sim = Small("");
            Soldier s = Take(sim, 0);
            Assert.NotEqual("", sim.OrderRally(1, 0));
            s.Running = true;
            s.Intent.MoveX = 1;
            s.Intent.Slide = true;
            sim.Step();
            Assert.False(sim.Sliding(s));
            Assert.Null(sim.DragTarget(s));
            Assert.False(sim.Rested(s));
            Assert.Empty(sim.Rallies);
        }

        [Fact]
        public void DeslizarseAvanzaMasQueAndarYAcabaAgachado()
        {
            Simulation sim = Small();
            Soldier s = Take(sim, 0);
            Place(s, 40, 40);
            Intent i = new Intent { MoveX = 1, LookX = 1, Run = true };
            for (int t = 0; t < 10; t++) { sim.Submit(1, 0, i); sim.Step(); }
            Assert.True(s.Running);
            double from = s.X;
            i.Slide = true;
            i.Crouch = true;
            sim.Submit(1, 0, i);
            i.Slide = false;
            for (int t = 0; t < Simulation.SlideTicks; t++) { sim.Submit(1, 0, i); sim.Step(); Assert.True(s.Crouched); }
            Assert.InRange(s.X - from, 3.0, 5.0);
            // Seguido no se puede: antes hay que volver a correr.
            i.Slide = true;
            sim.Submit(1, 0, i);
            sim.Step();
            Assert.False(sim.Sliding(s));
        }

        [Fact]
        public void ApoyadoSeDispersaMenos()
        {
            Simulation sim = Small("v2\ncover 41 38 0.6 4\n");
            Soldier s = Take(sim, 0);
            Place(s, 40.4, 40);
            Intent i = new Intent { LookX = 1, Aim = true };
            sim.Submit(1, 0, i);
            sim.Step();
            Assert.True(sim.Rested(s));
            Place(s, 60, 40);
            Assert.False(sim.Rested(s));
            s.Prone = true;
            Assert.True(sim.Rested(s));
        }

        [Fact]
        public void SeArrastraAlCaidoYLoLevantaAlguienDeSuEscuadra()
        {
            Simulation sim = Small();
            Soldier me = Take(sim, 2), friend = sim.Soldiers[3];
            foreach (Soldier o in sim.Soldiers) if (o.Side == 0 && o != me && o != friend) Place(o, 10, 5 + o.Member);
            Place(me, 60, 40);
            Place(friend, 61, 40);
            friend.PendingDamage = 500;
            friend.PendingFrom = sim.Soldiers[8].Id;
            sim.Step();
            Assert.False(friend.Alive);
            int fell = sim.Tick;
            Intent drag = new Intent { MoveX = -1, LookX = 1, Drag = true };
            for (int t = 0; t < 10 * Simulation.TicksPerSecond; t++) { sim.Submit(1, 2, drag); sim.Step(); }
            Assert.Equal(3, me.Dragging);
            Assert.InRange(friend.X, 45.0, 53.0);
            // Llevaba ya más de los ocho segundos de siempre y sigue pudiéndose salvar.
            Assert.True(sim.Tick - fell > 8 * Simulation.TicksPerSecond && !friend.Alive);
            Assert.False(me.IsMedic);
            Intent heal = new Intent { LookX = 1, Revive = true };
            for (int t = 0; t < Simulation.MateReviveDuration + 5 && !friend.Alive; t++) { sim.Submit(1, 2, heal); sim.Step(); }
            Assert.True(friend.Alive);
            Assert.InRange(friend.Health, 20.0, 30.0);
        }

        [Fact]
        public void LaEscuadraLevantaElPuntoYLosRefuerzosEntranPorEl()
        {
            Simulation sim = Small();
            Soldier me = Take(sim, 0);
            Place(me, 70, 40);
            foreach (Soldier o in sim.Soldiers) if (o.Side == 0 && o != me) Place(o, 66, 34 + o.Member);
            Assert.Equal("", sim.OrderRally(1, 0));
            for (int t = 0; t < 20 * Simulation.TicksPerSecond && sim.Metrics.RalliesBuilt == 0; t++) sim.Step();
            Assert.Equal(1, sim.Metrics.RalliesBuilt);
            Rally r = sim.RallyOf(0, 0);
            Soldier late = sim.Soldiers[4];
            sim.Spawn(late);
            Assert.True(sim.JoinRally(late));
            Assert.InRange(Math.Sqrt((late.X - r.X) * (late.X - r.X) + (late.Y - r.Y) * (late.Y - r.Y)), 0.0, 12.0);
            // Con un enemigo cerca no entra nadie, y si llega hasta él lo deshace.
            Soldier enemy = sim.Soldiers[8];
            enemy.Alive = true;
            Place(enemy, r.X + 15, r.Y);
            Assert.False(sim.JoinRally(late));
            Place(enemy, r.X, r.Y);
            sim.Step();
            Assert.Null(sim.RallyOf(0, 0));
        }

        [Fact]
        public void LaNieblaAcortaLaVistaDeLosDosBandos()
        {
            foreach (string weather in new[] { "despejado", "niebla" })
            {
                Simulation sim = Small("v2\nclima " + weather + "\n");
                Soldier a = sim.Soldiers[0], b = sim.Soldiers[8];
                foreach (Soldier o in sim.Soldiers) if (o != a && o != b) { o.Alive = false; o.RespawnTick = 1000000; }
                Take(sim, 0);
                b.Alive = true;
                Assert.True(sim.AssignController(8, 2));
                Place(a, 60, 40);
                Place(b, 110, 40);
                for (int t = 0; t < 100; t++)
                {
                    sim.Submit(1, 0, new Intent { LookX = 1 });
                    sim.Submit(2, 8, new Intent { LookX = -1 });
                    sim.Step();
                }
                Assert.Equal(weather == "despejado", a.Knowledge.Visible[8]);
                Assert.Equal(weather == "despejado", b.Knowledge.Visible[0]);
            }
        }

        [Fact]
        public void UnaBatallaEnteraDelPequenoUsaLoNuevoYSeGuardaIgual()
        {
            Scenario s = Read("aren_pequeno_v2");
            s.Config.Seed = 5;
            Simulation sim = s.Start(), twin = null;
            // Los caminos de los vehículos se calculan una vez, con el pueblo entero, como al empezar una partida en el juego.
            sim.WarmRoads();
            for (int t = 0; t < 8 * 60 * Simulation.TicksPerSecond && !sim.Finished; t++)
            {
                sim.Step();
                if (sim.Tick == 6000)
                {
                    StateCodec w = new StateCodec();
                    sim.Sync(w);
                    twin = s.Start();
                    twin.WarmRoads();
                    StateCodec r = new StateCodec(w.Text());
                    twin.Sync(r);
                    Assert.Equal("", r.Error);
                }
                if (twin == null || sim.Tick <= 6000 || sim.Tick > 6400) continue;
                twin.Step();
                Assert.Equal(sim.Checksum(), twin.Checksum());
            }
            output.WriteLine("puntos " + sim.Metrics.RalliesBuilt + ", entradas " + sim.Metrics.RallySpawns + ", bajas " + sim.Metrics.Deaths + ", casas ardiendo " + sim.Metrics.HousesBurned + ", refuerzos " + sim.Reinforcements[0] + "/" + sim.Reinforcements[1]);
            Assert.True(sim.Metrics.RalliesBuilt > 0);
            Assert.True(sim.Metrics.RallySpawns > 0);
            Assert.True(sim.Metrics.Deaths > 10);
        }

        [Fact]
        public void ElBlindadoRuedaGiraLaTorreYDispara()
        {
            Simulation sim = Small("v2\nvehicle blindado 60 40 90 0\n");
            Vehicle v = sim.World.Vehicles[0];
            Soldier me = Take(sim, 0);
            Place(me, 60, 42);
            sim.Submit(1, 0, new Intent { LookX = 1, Use = true });
            sim.Step();
            Assert.Equal(0, v.Driver);
            double from = v.X;
            for (int t = 0; t < 60; t++) { sim.Submit(1, 0, new Intent { LookX = 0, LookY = 1, Drive = 1 }); sim.Step(); }
            Assert.True(v.X - from > 8.0, "avanza " + (v.X - from));
            Assert.InRange(v.Turret, 1.4, 1.7);
            int shells = v.Shells;
            sim.Submit(1, 0, new Intent { LookX = 0, LookY = 1, Fire = true, HasAimSlope = true });
            sim.Step();
            Assert.Equal(shells - 1, v.Shells);
        }

        [Fact]
        public void UnaCasaArdeSeHaceDanoYAlFinalSeApaga()
        {
            Simulation sim = Read("aren_pequeno_v2").Start();
            int house = -1;
            for (int i = 0; i < sim.World.Plantas.Length && house < 0; i++) if (sim.World.Plantas[i].Hollow) house = i;
            Planta p = sim.World.Plantas[house];
            Soldier s = Take(sim, 0);
            // Un bidón de combustible junto al muro: la explosión de un vehículo prende seis de cada diez veces.
            for (int n = 0; n < 40 && !sim.HouseBurning(house) && !sim.World.PlantaRuined[house]; n++)
            {
                double z = sim.World.Ground(p.X0, p.Y0);
                sim.Projectiles.Add(new Projectile { Kind = BlastKind.Rocket, Owner = 0, Side = 0, Born = sim.Tick, X = (p.X0 + p.X1) / 2, Y = (p.Y0 + p.Y1) / 2, Z = z + p.Eaves + 3.0, VZ = -40 });
                for (int t = 0; t < 12; t++) sim.Step();
            }
            Assert.True(sim.World.PlantaHurt[house]);
            Assert.True(sim.Metrics.HousesBurned > 0 || sim.World.PlantaRuined[house]);
            double damage = sim.World.PlantaDamage[house];
            for (int t = 0; t < HouseFire.BurnTicks + 40; t++) sim.Step();
            Assert.False(sim.HouseBurning(house));
            Assert.True(sim.World.PlantaDamage[house] >= damage);
        }

        [Fact]
        public void AlCaerSeSigueConOtroDeLaEscuadraSinDespliegue()
        {
            Simulation sim = Small();
            PlayerSeat seat = new PlayerSeat(1, 0) { RespawnDelay = 100 };
            Assert.True(seat.Take(sim, 1));
            sim.Soldiers[1].Alive = false;
            sim.Soldiers[1].RespawnTick = 1000000;
            seat.Update(sim);
            Assert.Equal(-1, seat.SoldierId);
            Assert.Equal(sim.Tick, seat.HandOverTick);
            for (int i = 0; i < PlayerSeat.HandOverTicks + 1; i++) { sim.Step(); seat.Update(sim); }
            Assert.True(seat.SoldierId >= 0 && seat.SoldierId != 1);
            Assert.Equal(sim.Soldiers[1].SquadIndex, sim.Soldiers[seat.SoldierId].SquadIndex);
            Assert.Equal(-1, seat.HandOverTick);
        }

        [Fact]
        public void SinV2AlCaerSeEsperaComoSiempre()
        {
            Simulation sim = Small("");
            PlayerSeat seat = new PlayerSeat(1, 0) { RespawnDelay = 100 };
            Assert.True(seat.Take(sim, 1));
            sim.Soldiers[1].Alive = false;
            sim.Soldiers[1].RespawnTick = 1000000;
            for (int i = 0; i < 60; i++) { seat.Update(sim); sim.Step(); }
            Assert.Equal(-1, seat.HandOverTick);
            Assert.Equal(-1, seat.SoldierId);
        }

        [Fact]
        public void SeEligeCompaneroPorSuPuestoYCualquieraManda()
        {
            Simulation sim = Small();
            PlayerSeat seat = new PlayerSeat(1, 0);
            Assert.True(seat.Take(sim, 2));
            Assert.True(seat.TakeMember(sim, 4));
            Assert.Equal(4, sim.Soldiers[seat.SoldierId].Member);
            Assert.False(seat.TakeMember(sim, 20));
            Assert.Equal("", sim.OrderSquad(1, seat.SoldierId, Simulation.OrderFollow, -1));
            foreach (Squad q in sim.Squads) if (q.Side == 0) Assert.Equal(seat.SoldierId, q.LeaderId);
        }

        /// <summary>Duelos sueltos a 'd' metros contra un blanco quieto: porcentaje de aciertos y de primeras balas que dan.</summary>
        private static void Duels(double d, string extra, out double hits, out double first)
        {
            int shots = 0, hit = 0, opened = 0, firstHit = 0;
            for (int k = 0; k < 40; k++)
            {
                ScenarioResult read = Scenario.Read(Map.Replace("size 200 80", "size 300 80") + extra);
                read.Scenario.Config.Seed = k + 1;
                Simulation sim = read.Scenario.Start();
                int member = 2 + k % 3;
                Soldier bot = Array.Find(sim.Soldiers, s => s.Side == 0 && s.Member == member), target = Array.Find(sim.Soldiers, s => s.Side == 1 && s.Member == member);
                foreach (Soldier s in sim.Soldiers) if (s != bot && s != target) { s.Alive = false; s.RespawnTick = 1000000; }
                Assert.True(sim.AssignController(target.Id, 1));
                Place(target, 100 + d, 40);
                bool open = false;
                for (int i = 0; i < 400 && target.Alive; i++)
                {
                    Place(bot, 100, 40);
                    bot.Rounds = Math.Max(bot.Rounds, 3);
                    sim.Submit(1, target.Id, new Intent { LookX = -1 });
                    int before = sim.Metrics.Shots, hurt = sim.Metrics.Hits;
                    sim.Step();
                    if (open || sim.Metrics.Shots == before) continue;
                    open = true;
                    opened++;
                    if (sim.Metrics.Hits > hurt) firstHit++;
                }
                shots += sim.Metrics.Shots;
                hit += sim.Metrics.Hits;
            }
            Assert.True(opened > 30, "solo dispararon " + opened);
            hits = 100.0 * hit / shots;
            first = 100.0 * firstHit / opened;
        }

        [Fact]
        public void LosBotsFallanComoPersonasYAfinanSobreElMismoBlanco()
        {
            double near, nearFirst, far, farFirst, old, oldFirst;
            Duels(15, "v2\n", out near, out nearFirst);
            Duels(60, "v2\n", out far, out farFirst);
            Duels(15, "", out old, out oldFirst);
            output.WriteLine("15 m: " + near.ToString("0") + " % (primera " + nearFirst.ToString("0") + "), 60 m: " + far.ToString("0") + " %, sin v2 a 15 m: " + old.ToString("0") + " % (primera " + oldFirst.ToString("0") + ")");
            Assert.True(near < old - 8.0, "no fallan más que antes");
            Assert.InRange(near, 15.0, 50.0);
            Assert.True(far < near);
            Assert.True(far > 2.0, "de lejos no dan nunca");
            Assert.True(nearFirst < oldFirst);
        }

        [Fact]
        public void LosBotsArrancanPocoAPoco()
        {
            Simulation sim = Small();
            Soldier s = sim.Soldiers[2];
            foreach (Soldier o in sim.Soldiers) if (o != s) { o.Alive = false; o.RespawnTick = 1000000; }
            double x = s.X, y = s.Y, top = 0.0, jump = 0.0, last = 0.0;
            for (int t = 0; t < 200; t++)
            {
                sim.Step();
                double v = Math.Sqrt((s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y)) * Simulation.TicksPerSecond;
                jump = Math.Max(jump, v - last);
                top = Math.Max(top, v);
                last = v;
                x = s.X;
                y = s.Y;
            }
            Assert.True(top > 2.5, "no llega a correr: " + top);
            Assert.True(jump < 1.0, "sale disparado: " + jump);
        }

        [Fact]
        public void DondeCayoUnaBombaNoQuedaArbolEnPie()
        {
            Simulation sim = Read("aren_pequeno_v2").Start();
            Assert.True(sim.World.Craters.Count > 0);
            for (int i = 0; i < sim.World.Trees.Length; i++)
                foreach (Crater k in sim.World.Craters)
                    if (Math.Sqrt(Math.Pow(sim.World.Trees[i][0] - k.X, 2) + Math.Pow(sim.World.Trees[i][1] - k.Y, 2)) < k.Radius)
                        Assert.True(sim.World.Fallen.ContainsKey(i), "árbol en pie dentro de un hoyo en " + k.X + " " + k.Y);
        }
    }
}
