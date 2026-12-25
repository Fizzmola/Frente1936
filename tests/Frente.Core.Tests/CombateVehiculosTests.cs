using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Tanque, avión, armas antitanque, zonas de salida y lo que las explosiones hacen a casas, árboles y suelo.</summary>
    public class CombateVehiculosTests
    {
        private const string Field = "version 1\nname Prueba\nclase jugable\nmap Prueba\nabout prueba\nsize 600 300\nside 0 A\nside 1 B\nbase 14 586 20 280\n"
            + "sector Uno 300 150 20\nforce 0 6 50\nforce 1 6 50\nminutes 20\nseed 7\nsquad rifle support assault medic engineer sniper\n";

        private static Simulation Start(string extra)
        {
            ScenarioResult r = Scenario.Read(Field + extra);
            Assert.Equal("", r.Error);
            return r.Scenario.Start();
        }

        /// <summary>Un jugador de cada bando en su sitio y los demás apartados, para que solo pase lo que se prueba.</summary>
        private static Soldier Player(Simulation sim, int kind, int side, double x, double y)
        {
            Soldier me = sim.Soldiers.First(s => s.Side == side && s.Kind == kind);
            Assert.True(sim.AssignController(me.Id, side + 1));
            me.X = x;
            me.Y = y;
            return me;
        }

        private static void Park(Simulation sim)
        {
            foreach (Soldier s in sim.Soldiers)
                if (s.ControllerId == Soldier.AiController)
                {
                    s.X = s.Side == 0 ? 6 + s.Id : 594 - s.Id;
                    s.Y = 292;
                }
        }

        private static void Aim(Simulation sim, Soldier s, double x, double y, double z, double speed, double gravity)
        {
            double dx = x - s.X, dy = y - s.Y, d = Math.Sqrt(dx * dx + dy * dy);
            s.Intent.LookX = dx / d;
            s.Intent.LookY = dy / d;
            s.Intent.HasAimSlope = true;
            s.Intent.AimSlope = Simulation.Ballistic(d, z - sim.Eyes(s), speed, gravity);
        }

        [Fact]
        public void RocketsKillATankAndTheRiflesDoNot()
        {
            Simulation sim = Start("vehicle tanque 200 150 90 1\n");
            Vehicle tank = sim.World.Vehicles[0];
            Soldier me = Player(sim, Arsenal.Engineer, 0, 160, 150);
            Assert.True(me.Secondary.Rocket);
            Assert.Equal(4, me.Rockets);
            int fired = 0;
            for (int t = 0; t < 1200 && !tank.Wrecked; t++)
            {
                Park(sim);
                Aim(sim, me, 200, 150, 1.0, Simulation.RocketSpeed, 4.0);
                me.Intent.Aim = true;
                me.Intent.Fire = t > 5;
                me.Intent.SwitchWeapon = t == 60;
                sim.Step();
                if (t == 59) Assert.Equal(1000.0, tank.Health);
                fired += sim.Events.Count(e => e.Type == GameEvent.RocketFired && e.Tick == sim.Tick - 1);
            }
            Assert.True(tank.Wrecked, "le quedan " + tank.Health);
            // Por detrás bastan dos; de lado harían falta tres.
            Assert.Equal(2, fired);
            Assert.Contains(sim.Events, e => e.Type == GameEvent.VehicleDestroyed && e.A == tank.Id && e.B == me.Id);
            for (int t = 0; t < 121 * 20; t++) { Park(sim); me.Intent.Fire = false; sim.Step(); }
            Assert.False(tank.Wrecked);
            Assert.Equal(1000.0, tank.Health);
        }

        [Fact]
        public void TankCrewIsSafeInsideUntilTheTankDies()
        {
            Simulation sim = Start("vehicle tanque 200 150 90 1\nvehicle tanque 260 150 270 0\n");
            Soldier a = Player(sim, 0, 0, 260, 153), b = Player(sim, 0, 1, 200, 153);
            Assert.Equal("", sim.TakeVehicle(1, a.Id, 1));
            Assert.Equal("", sim.TakeVehicle(2, b.Id, 0));
            Assert.Equal("es del otro bando", sim.TakeVehicle(1, a.Id, 0));
            Vehicle mine = sim.World.Vehicles[1], his = sim.World.Vehicles[0];
            for (int t = 0; t < 900 && !his.Wrecked; t++)
            {
                Park(sim);
                double dx = his.X - mine.X, dy = his.Y - mine.Y, d = Math.Sqrt(dx * dx + dy * dy);
                a.Intent.LookX = dx / d;
                a.Intent.LookY = dy / d;
                a.Intent.HasAimSlope = true;
                a.Intent.AimSlope = Simulation.Ballistic(d, 1.0 - 1.75, Simulation.ShellSpeed, 9.81);
                a.Intent.Fire = Math.Abs(mine.GunSlope - a.Intent.AimSlope) < 0.01;
                sim.Step();
                if (!his.Wrecked) Assert.Equal(100.0, b.Health);
            }
            Assert.True(his.Wrecked, "le quedan " + his.Health);
            sim.Step();
            Assert.False(b.Alive);
            Assert.True(a.Kills >= 1);
        }

        [Fact]
        public void AMineStopsAnEnemyTankButNotItsOwn()
        {
            Simulation sim = Start("vehicle tanque 200 150 90 1\nvehicle tanque 200 200 90 0\n");
            Soldier me = Player(sim, Arsenal.Engineer, 0, 215, 150);
            me.Intent.Supply = true;
            Park(sim);
            sim.Step();
            Assert.Single(sim.Mines);
            Assert.Equal(Simulation.MinesPerLife - 1, me.Mines);
            sim.Mines[0].X = 215;
            sim.Mines[0].Y = 150;
            sim.Mines.Add(new Mine { X = 215, Y = 200, Side = 0, Owner = me.Id });
            me.X = 40;
            me.Y = 40;
            Soldier foe = Player(sim, 0, 1, 200, 153), friend = Player(sim, 1, 0, 200, 203);
            // El controlador 1 ya lleva al ingeniero: el conductor amigo es otro jugador.
            Assert.True(sim.AssignController(friend.Id, 1));
            Assert.Equal("", sim.TakeVehicle(2, foe.Id, 0));
            Assert.Equal("", sim.TakeVehicle(1, friend.Id, 1));
            for (int t = 0; t < 160; t++)
            {
                Park(sim);
                foe.Intent.Drive = 1;
                friend.Intent.Drive = 1;
                sim.Step();
            }
            Assert.True(sim.World.Vehicles[0].Health <= 300.0);
            Assert.Equal(1000.0, sim.World.Vehicles[1].Health);
            Assert.True(sim.World.Vehicles[1].X > 220);
            Assert.Single(sim.Mines);
        }

        [Fact]
        public void TheOtherSideCannotEnterTheSpawnZoneNorHurtWhoIsInside()
        {
            Simulation sim = Start("zona 100 150 40 0\n");
            Soldier mine = Player(sim, 0, 0, 100, 150), foe = Player(sim, 0, 1, 150, 150);
            for (int t = 0; t < 400; t++)
            {
                Park(sim);
                foe.Intent.MoveX = -1;
                foe.Intent.LookX = -1;
                foe.Intent.LookY = 0;
                foe.Intent.Fire = true;
                sim.Step();
                Assert.True((foe.X - 100) * (foe.X - 100) + (foe.Y - 150) * (foe.Y - 150) >= 39.9 * 39.9, "ha entrado hasta " + foe.X);
            }
            Assert.Equal(100.0, mine.Health);
            // Si dispara desde dentro, deja de estar a salvo.
            foe.Intent.MoveX = 0;
            for (int t = 0; t < 400 && mine.Alive; t++)
            {
                Park(sim);
                mine.X = 100;
                mine.Y = 150;
                foe.X = 141;
                foe.Y = 150;
                foe.Reserve = foe.MaxReserve;
                mine.Reserve = mine.MaxReserve;
                mine.Intent.LookX = 0;
                mine.Intent.LookY = -1;
                mine.Intent.Fire = true;
                foe.Intent.Aim = true;
                foe.Intent.Fire = true;
                sim.Step();
            }
            Assert.False(mine.Alive);
        }

        [Fact]
        public void HeavyExplosionsBringAHouseDownFellTreesAndDigTheGround()
        {
            Simulation sim = Start("solar revoco 6 200 140 212 140 212 150 200 150\narbol 207 151.8 3\narbol 260 150 3\n");
            World w = sim.World;
            Soldier me = Player(sim, Arsenal.Engineer, 0, 206, 185);
            Assert.False(w.LineOfSight(206, 135, 206, 160));
            Assert.True(w.InsideHouse(206, 145));
            int shots = 0;
            for (int t = 0; t < 4000 && !w.PlantaRuined[0]; t++)
            {
                Park(sim);
                me.Rockets = 4;
                Aim(sim, me, 206, 149, 1.2, Simulation.RocketSpeed, 4.0);
                me.Intent.Aim = true;
                me.Intent.SwitchWeapon = t == 0;
                me.Intent.Fire = t > 30;
                sim.Step();
            }
            shots = sim.Events.Count(e => e.Type == GameEvent.RocketFired);
            Assert.True(w.PlantaRuined[0], "aguanta " + shots + " cohetes con " + w.PlantaDamage[0] + " de " + w.PlantaHealth(0));
            Assert.InRange(shots, 2, 6);
            Assert.True(w.LineOfSight(206, 135, 206, 160));
            Assert.False(w.InsideHouse(206, 145));
            Assert.True(w.Fallen.ContainsKey(0));
            Assert.False(w.Fallen.ContainsKey(1));
            Assert.Contains(sim.Events, e => e.Type == GameEvent.HouseCollapsed && e.A == 0);
        }

        [Fact]
        public void ATankFellsTreesAndACarStops()
        {
            Simulation sim = Start("arbol 230 150 3\narbol 230 200 3\nvehicle tanque 200 150 90 0\nvehicle coche 200 200 90 0\n");
            Soldier a = Player(sim, 0, 0, 200, 153);
            Assert.Equal("", sim.TakeVehicle(1, a.Id, 0));
            for (int t = 0; t < 200; t++) { Park(sim); a.Intent.Drive = 1; sim.Step(); }
            Assert.True(sim.World.Fallen.ContainsKey(0));
            Assert.True(sim.World.Vehicles[0].X > 235);
            sim.World.Vehicles[0].Speed = 0;
            Soldier b = Player(sim, 1, 0, 200, 203);
            Assert.Equal("", sim.TakeVehicle(1, b.Id, 1));
            for (int t = 0; t < 300; t++) { Park(sim); b.Intent.Drive = 1; sim.Step(); }
            Assert.False(sim.World.Fallen.ContainsKey(1));
            Assert.InRange(sim.World.Vehicles[1].X, 222, 230);
        }

        /// <summary>El camión tumba un árbol, revienta y su explosión tumba otros mientras se recorre la lista.</summary>
        [Fact]
        public void ATruckThatBlowsUpAgainstATreeDoesNotBreakTheBattle()
        {
            Simulation sim = Start("arbol 230 149 3\narbol 230 150 3\narbol 230 151 3\narbol 232 150 3\nvehicle camion 180 150 90 0\n");
            Soldier a = Player(sim, 0, 0, 180, 153);
            Vehicle truck = sim.World.Vehicles[0];
            Assert.Equal("", sim.TakeVehicle(1, a.Id, 0));
            for (int t = 0; t < 400 && !truck.Wrecked; t++)
            {
                Park(sim);
                a.Intent.Drive = 1;
                truck.Health = Math.Min(truck.Health, 5.0);
                sim.Step();
            }
            Assert.True(truck.Wrecked);
            Assert.True(sim.World.Fallen.Count >= 2);
        }

        /// <summary>Al caer una casa solo se repasa su alrededor: debe dar lo mismo que contar el mapa entero.</summary>
        [Fact]
        public void RuinsLeaveTheSameWaysAsCountingTheWholeMap()
        {
            string folder = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(folder, "game", "Assets"))) folder = Path.GetDirectoryName(folder);
            folder = Path.Combine(folder, "game", "Assets", "StreamingAssets", "Scenarios");
            World w = Scenario.Read(File.ReadAllText(Path.Combine(folder, "aren_real.scenario")), n => File.ReadAllText(Path.Combine(folder, n))).Scenario.CreateWorld();
            Assert.True(w.Fine);
            System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            bool[] shut = (bool[])typeof(World).GetField("sealedOff", hidden).GetValue(w);
            System.Reflection.MethodInfo whole = typeof(World).GetMethod("SealPockets", hidden), splits = typeof(World).GetMethod("Splits", hidden);
            System.Collections.Generic.List<int> broken = new System.Collections.Generic.List<int>();
            int smashed = 0;
            for (int i = 0; i < w.Plantas.Length; i += 12)
            {
                Planta p = w.Plantas[i];
                w.RuinPlanta(i);
                w.HurtLoose(p.X0, p.Y0, 9.0, 2000.0, broken);
                smashed += broken.Count;
                bool[] near = (bool[])shut.Clone();
                if (i % 96 == 0) for (int c = 0; c < shut.Length; c++) Assert.Equal((bool)splits.Invoke(w, new object[] { c }), w.IsNarrow(c));
                whole.Invoke(w, null);
                Assert.True(near.SequenceEqual(shut), "casa " + i);
            }
            Assert.True(smashed > 0);
        }

        [Fact]
        public void ThePlaneFliesBombsAndItsPilotBailsOut()
        {
            Simulation sim = Start("vehicle avion 60 150 90 0\nvehicle tanque 300 150 90 1\n");
            Vehicle plane = sim.World.Vehicles[0], tank = sim.World.Vehicles[1];
            Soldier me = Player(sim, 0, 0, 60, 153);
            Assert.Equal("", sim.TakeVehicle(1, me.Id, 0));
            bool dropped = false;
            for (int t = 0; t < 1200 && !(dropped && sim.Projectiles.Count == 0); t++)
            {
                Park(sim);
                me.Intent.Drive = 1;
                double dy = 150 - plane.Y;
                me.Intent.LookX = 1;
                me.Intent.LookY = Math.Max(-0.3, Math.Min(0.3, dy * 0.05));
                me.Intent.HasAimSlope = true;
                me.Intent.AimSlope = plane.Lift < 25 && plane.X < 200 ? 0.25 : 0.0;
                // Suelta cuando el punto de caída coincide con el tanque.
                double fall = Math.Sqrt(2 * Math.Max(0, plane.Lift) / 9.81);
                me.Intent.Aim = !dropped && plane.Lift > 9 && plane.X + plane.Speed * fall > 299;
                dropped |= me.Intent.Aim;
                sim.Step();
                Assert.False(plane.Wrecked);
            }
            Assert.True(dropped);
            Assert.Equal(VehicleModel.Plane.MaxShells - 1, plane.Shells);
            Assert.True(tank.Health < 1000.0, "la bomba no llega: " + string.Join(" ", sim.Events.Where(e => e.Type == GameEvent.Explosion).Select(e => e.X)));
            Assert.NotEmpty(sim.World.Craters);
            // Salta: el avión se estrella y él llega vivo al suelo.
            Assert.True(plane.Lift > Simulation.ChuteFloor);
            me.Intent.Use = true;
            sim.Step();
            Assert.Equal(-1, me.Riding);
            Assert.True(me.ChuteZ > 10);
            for (int t = 0; t < 900 && (me.ChuteZ > 0 || !plane.Wrecked); t++) { Park(sim); me.Intent.Stop(); sim.Step(); }
            Assert.True(plane.Wrecked);
            Assert.True(me.Alive);
            Assert.Equal(0.0, me.ChuteZ);
        }

        [Fact]
        public void TheAiCrewsItsTankAndTheOtherSideFightsBack()
        {
            string field = Field.Replace("force 0 6 50\nforce 1 6 50", "force 0 24 200\nforce 1 24 200");
            Scenario scenario = Scenario.Read(field + "street -6 150 606 150 9 road\nvehicle tanque 40 150 90 0\nvehicle tanque 560 150 270 1\n").Scenario;
            Assert.NotNull(scenario);
            Simulation sim = scenario.Start();
            bool crewed = false;
            for (int t = 0; t < 7200 && !sim.Finished; t++)
            {
                sim.Step();
                crewed |= sim.World.Vehicles.Any(v => v.Trip == Simulation.TripDriving);
            }
            Assert.True(crewed, "ningún tanque sale");
            Assert.Contains(sim.Events, e => e.Type == GameEvent.CannonFired);
            Assert.True(sim.Metrics.VehiclesDestroyed > 0 || sim.Events.Any(e => e.Type == GameEvent.RocketFired), "nadie combate los tanques");
        }

        [Fact]
        public void ReinforcementsDeployInsideTheirIdleTank()
        {
            Simulation sim = Start("vehicle tanque 200 150 90 0\n");
            Vehicle tank = sim.World.Vehicles[0];
            Soldier[] own = sim.Soldiers.Where(s => s.Side == 0 && s.Role != Role.Leader && s.Kind != Arsenal.Engineer && s.Kind != Arsenal.Medic).ToArray();
            Assert.False(sim.DeployInTank(sim.Soldiers.First(s => s.Side == 1 && s.Kind == own[0].Kind)));
            Assert.False(sim.DeployInTank(sim.Soldiers.First(s => s.Side == 0 && s.Kind == Arsenal.Engineer)));
            Assert.True(sim.DeployInTank(own[0]));
            Assert.True(sim.DeployInTank(own[1]));
            Assert.False(sim.DeployInTank(own[2]));
            Assert.Equal(own[0].Id, tank.Driver);
            Assert.Equal(own[1].Id, tank.Seats[1]);
            double from = tank.X;
            for (int t = 0; t < 400; t++) sim.Step();
            Assert.True(Math.Abs(tank.X - from) > 10.0, "sigue en " + tank.X);
        }

        [Fact]
        public void EverythingNewSurvivesSaving()
        {
            string field = Field.Replace("force 0 6 50\nforce 1 6 50", "force 0 24 200\nforce 1 24 200");
            Scenario scenario = Scenario.Read(field + "zona 20 150 30 0\narbol 230 150 3\nstreet -6 150 606 150 9 road\nvehicle tanque 40 150 90 0\nvehicle tanque 560 150 270 1\nvehicle avion 60 60 90 0\n").Scenario;
            Simulation sim = scenario.Start();
            for (int t = 0; t < 2400; t++) sim.Step();
            sim.Mines.Add(new Mine { X = 300, Y = 150, Side = 1, Owner = sim.Soldiers.First(s => s.Side == 1).Id });
            double flat = sim.World.Ground(250, 100);
            sim.World.Craters.Add(new Crater { X = 250, Y = 100, Radius = 2 });
            sim.World.SinkCraters();
            // El hoyo baja el suelo en el centro y no fuera de él, también en la partida cargada.
            Assert.True(sim.World.Ground(250, 100) < flat - 0.3);
            Assert.Equal(flat, sim.World.Ground(253, 100), 6);
            LoadResult loaded = SaveGame.Load(SaveGame.Save(scenario, sim));
            Assert.Equal("", loaded.Error);
            Assert.Equal(sim.World.Ground(250.4, 100), loaded.Sim.World.Ground(250.4, 100), 9);
            for (int t = 0; t < 900; t++)
            {
                sim.Step();
                loaded.Sim.Step();
                if (t % 50 == 0) Assert.True(sim.Checksum() == loaded.Sim.Checksum(), "diverge en " + t);
            }
            Assert.Equal(SaveGame.Save(scenario, sim), SaveGame.Save(loaded.Scenario, loaded.Sim));
        }
    }
}
