using System;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public sealed class ScenarioTests
    {
        private static string Text(string name)
        {
            return File.ReadAllText("Scenarios/" + name + ".scenario");
        }

        private static Scenario Load(string name, long seed)
        {
            ScenarioResult r = Scenario.Read(Text(name));
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario;
        }

        private static void Run(Simulation sim, int ticks)
        {
            for (int i = 0; i < ticks && !sim.Finished; i++) sim.Step();
        }

        [Fact]
        public void FileGivesTheSameBattleAsTheBuiltInPreset()
        {
            Simulation a = Load("conquest_10", 7).Start();
            MatchConfig c = MatchConfig.Skirmish10(7);
            Simulation b = new Simulation(TestField.Create(), c, c.Conquest());
            Run(a, 3000);
            Run(b, 3000);
            Assert.Equal(b.Checksum(), a.Checksum());
        }

        [Fact]
        public void EveryShippedScenarioIsValidAndFair()
        {
            string[] names = new string[] { "conquest_10", "conquest_32", "village_32", "front_32", "belchite_plaza" };
            foreach (string name in names)
            {
                World w = Load(name, 1).CreateWorld();
                for (double x = 1.0; x < w.Width; x += 2.0)
                {
                    for (double y = 1.0; y < w.Height; y += 2.0) Assert.True(w.Collides(x, y) == w.Collides(w.Width - x, w.Height - y), name);
                }
            }
        }

        [Fact]
        public void BelchitePatioConnectsToThePlazaThroughTheHouse()
        {
            Simulation sim = Load("belchite_plaza", 1).Start();
            World world = sim.World;
            House house = world.Houses[0];
            int patio = world.CellAt(57, 57);
            int calle = world.CellAt(89, 57);
            int[] path = new Pathfinder(world).Find(patio, calle, 1);

            Assert.False(world.Collides(64.2, 57));
            Assert.False(world.Collides(81.8, 57));
            Assert.Contains(path, cell => house.Inside(world.CellX(cell), world.CellY(cell)));

            Run(sim, 4 * 60 * Simulation.TicksPerSecond);
            Assert.True(sim.Metrics.IndoorDecisions > 0, "ningún bot entró en las casas");
        }

        [Fact]
        public void VillageStreetsAreMapGeometryAndSymmetric()
        {
            // La calle se deduce solo del mapa: igual para los dos bandos.
            World w = Load("village_32", 1).CreateWorld();
            int streets = 0;
            for (int cell = 0; cell < w.Columns * w.Rows; cell++)
            {
                if (!w.IsStreet(cell)) continue;
                streets++;
                Assert.True(w.IsFree(cell) && !w.IsCoverCell(cell));
                Assert.True(w.IsStreet(w.CellAt(w.Width - w.CellX(cell), w.Height - w.CellY(cell))));
            }
            Assert.True(streets > 100, "calles: " + streets);
        }

        [Fact]
        public void VillageBotsSpendLittleTimeExposedInStreets()
        {
            // F02-013: menos decisiones en plena calle, amenazados y sin cobertura.
            long decisions = 0;
            long exposed = 0;
            // Ocho semillas: con dos, el resultado variaba más entre semillas que lo que se quiere vigilar.
            System.Threading.Tasks.Parallel.For(1, 9, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, seed =>
            {
                Simulation sim = Load("village_32", seed).Start();
                Run(sim, 20 * 60 * 4);
                System.Threading.Interlocked.Add(ref decisions, sim.Metrics.Decisions);
                System.Threading.Interlocked.Add(ref exposed, sim.Metrics.ExposedStreetDecisions);
            });
            Assert.True(decisions > 10000);
            Assert.True(exposed * 1000 <= decisions * MaximumExposedPerMille, "expuestos en calle: " + exposed + " de " + decisions);
        }

        /// <summary>Antes de F02-013: 89,6 por mil; con F02-013: 71,3. Ver docs/AI_BASELINE.md.</summary>
        private const long MaximumExposedPerMille = 80;

        [Fact]
        public void ScenarioSurvivesWritingAndReading()
        {
            string once = Scenario.Write(Load("offensive_32", 3));
            ScenarioResult again = Scenario.Read(once);
            Assert.Equal("", again.Error);
            Assert.Equal(once, Scenario.Write(again.Scenario));
        }

        [Fact]
        public void CamerasAreReadWrittenAndValidated()
        {
            string ok = "version 1\nname X\nsize 100 80\nsector A 50 40 10\nforce 0 5 5\nforce 1 5 5\n";
            Scenario s = Scenario.Read(ok + "camera Alta 10 20 1.7 90 -5.5\ncamera Baja 30 40 12 180 20\n").Scenario;
            Assert.Equal(2, s.Cameras.Count);
            Assert.Equal("Baja", s.Cameras[1].Name);
            Assert.Equal(-5.5, s.Cameras[0].Pitch);
            string once = Scenario.Write(s);
            Assert.True(once.Contains("camera Alta 10 20 1.700 90 -5.500\n"), once);
            Assert.Equal(once, Scenario.Write(Scenario.Read(once).Scenario));
            Rejects(ok + "camera Fuera 150 20 2 0 0\n", "fuera del mapa");
            Rejects(ok + "camera A 10 20 2 0 0\ncamera A 11 20 2 0 0\n", "repetida");
            Rejects(ok + "camera A 10 20 2 0\n", "se esperaba: camera");
            Rejects(ok + "camera A 10 20 2 0 120\n", "inclinación");
            string many = ok;
            for (int i = 0; i < 9; i++) many += "camera C" + i + " 10 20 2 0 0\n";
            Rejects(many, "como mucho 8");
        }

        [Fact]
        public void VillageCamerasDoNotChangeTheBattle()
        {
            Scenario with = Load("village_32", 5);
            Assert.True(with.Cameras.Count >= 2);
            Scenario without = Scenario.Read(Text("village_32")).Scenario;
            without.Config.Seed = 5;
            without.Cameras.Clear();
            Simulation a = with.Start();
            Simulation b = without.Start();
            Run(a, 600);
            Run(b, 600);
            Assert.Equal(b.Checksum(), a.Checksum());
            // La cámara a ras de suelo no queda dentro de un obstáculo.
            World w = with.CreateWorld();
            foreach (ScenarioCamera c in with.Cameras)
            {
                if (c.Height < 3) Assert.True(w.IsFree(w.CellAt(c.X, c.Y)), c.Name);
            }
        }

        [Fact]
        public void TrainingTargetsStayStillHoldFireAndComeBack()
        {
            Scenario drill = Load("training", 5);
            Assert.True(drill.Config.Training);
            ScenarioResult again = Scenario.Read(Scenario.Write(drill));
            Assert.True(again.Scenario.Config.Training);
            Simulation sim = drill.Start();
            int firstTarget = drill.Config.Size0;
            double[] x = new double[sim.Soldiers.Length];
            for (int i = firstTarget; i < sim.Soldiers.Length; i++) x[i] = sim.Soldiers[i].X;
            Run(sim, 20 * 60 * 3);
            Assert.False(sim.Finished);
            int targetShots = 0;
            int deaths = 0;
            foreach (GameEvent e in sim.Events)
            {
                if (e.Type == GameEvent.Shot && e.A >= firstTarget) targetShots++;
                if (e.Type == GameEvent.Death && e.A >= firstTarget) deaths++;
            }
            Assert.Equal(0, targetShots);
            Assert.True(deaths > 0, "la escuadra de reclutas debería abatir algún blanco");
            for (int i = firstTarget; i < sim.Soldiers.Length; i++)
            {
                Soldier s = sim.Soldiers[i];
                // Vivo o en espera de reaparecer, nunca ha avanzado: sigue en su línea de distancia.
                if (s.Alive) Assert.True(Math.Abs(s.X - x[i]) < 1.5, "un blanco se ha movido");
            }
            Assert.True(sim.AliveCount(1) > 0);
        }

        [Fact]
        public void BandagingInTrainingSurvivesSavingMidway()
        {
            Scenario drill = Load("training", 5);
            Simulation original = drill.Start();
            Assert.True(original.AssignController(0, 1));
            Assert.Equal(55.0, original.Soldiers[0].Health);
            Assert.Equal(100.0, original.Soldiers[drill.Config.Size0].Health);
            Assert.True(original.Submit(1, 0, new Intent { Bandage = true }));
            Run(original, Soldier.BandageDuration / 2);
            Assert.Equal(Soldier.BandageDuration / 2, original.Soldiers[0].BandageProgress);

            LoadResult loaded = SaveGame.Load(SaveGame.Save(drill, original));
            Assert.Equal("", loaded.Error);
            Assert.True(loaded.Sim.Soldiers[0].Intent.Bandage);
            Assert.Equal(original.Soldiers[0].BandageProgress, loaded.Sim.Soldiers[0].BandageProgress);
            Run(original, Soldier.BandageDuration / 2);
            Run(loaded.Sim, Soldier.BandageDuration / 2);
            Assert.Equal(70.0, loaded.Sim.Soldiers[0].Health);
            Assert.Equal(original.Checksum(), loaded.Sim.Checksum());
        }

        [Fact]
        public void MedicBandagingSurvivesSavingMidway()
        {
            Scenario battle = Load("conquest_10", 7);
            Simulation original = battle.Start();
            Soldier medic = null;
            foreach (Soldier s in original.Soldiers)
            {
                if (medic == null && s.Side == 0 && s.IsMedic) medic = s;
            }
            Assert.NotNull(medic);
            Soldier patient = original.Squads[medic.SquadIndex].Members[0];
            Assert.True(original.AssignController(medic.Id, 1));
            patient.X = medic.X;
            patient.Y = medic.Y + 1.0;
            Assert.False(original.World.Collides(patient.X, patient.Y));
            patient.Health = 30.0;
            Assert.True(original.Submit(1, medic.Id, new Intent { Bandage = true }));
            // El herido es un bot: se le quita la prisa para que no se aleje durante la prueba.
            patient.ControllerId = 2;
            Run(original, Soldier.MedicDuration / 2);
            Assert.Equal(patient.Id, medic.BandageTarget);

            LoadResult loaded = SaveGame.Load(SaveGame.Save(battle, original));
            Assert.Equal("", loaded.Error);
            Assert.Equal(patient.Id, loaded.Sim.Soldiers[medic.Id].BandageTarget);
            Run(original, Soldier.MedicDuration / 2);
            Run(loaded.Sim, Soldier.MedicDuration / 2);
            Assert.Equal(Soldier.MedicRecovery, loaded.Sim.Soldiers[patient.Id].Health);
            Assert.Equal(original.Checksum(), loaded.Sim.Checksum());
        }

        [Fact]
        public void GrenadeInTheAirSurvivesSaving()
        {
            Scenario battle = Load("conquest_10", 11);
            Simulation original = battle.Start();
            Soldier thrower = null;
            foreach (Soldier s in original.Soldiers)
            {
                if (thrower == null && s.Side == 0 && s.Kind == Arsenal.Assault) thrower = s;
            }
            Assert.NotNull(thrower);
            Assert.True(original.AssignController(thrower.Id, 1));
            Assert.True(original.Submit(1, thrower.Id, new Intent { Throw = true, ThrowDistance = 15.0, LookX = 1.0 }));
            Run(original, 10);
            Assert.Single(original.Grenades);
            Assert.Equal(Grenade.PerLife - 1, thrower.Grenades);

            LoadResult loaded = SaveGame.Load(SaveGame.Save(battle, original));
            Assert.Equal("", loaded.Error);
            Grenade copy = Assert.Single(loaded.Sim.Grenades);
            Assert.Equal(original.Grenades[0].ExplodeTick, copy.ExplodeTick);
            Assert.Equal(original.Grenades[0].X, copy.X);
            Assert.Equal(Grenade.PerLife - 1, loaded.Sim.Soldiers[thrower.Id].Grenades);
            Run(original, Grenade.FuseTicks);
            Run(loaded.Sim, Grenade.FuseTicks);
            Assert.Empty(loaded.Sim.Grenades);
            Assert.Equal(original.Checksum(), loaded.Sim.Checksum());
        }

        [Fact]
        public void HousesAreReadWrittenAndValidated()
        {
            string head = "version 1\nname Casas\nsize 80 60\nsector A 20 30 6\nsector B 60 30 6\nmode conquest\n";
            ScenarioResult ok = Scenario.Read(head + "house 30 20 14 18 x0@9 x1@13 y1@7\n");
            Assert.Equal("", ok.Error);
            House h = Assert.Single(ok.Scenario.Houses);
            Assert.Equal(3, h.Doors.Length);
            ScenarioResult again = Scenario.Read(Scenario.Write(ok.Scenario));
            Assert.Equal("", again.Error);
            Assert.Equal(Scenario.Write(ok.Scenario), Scenario.Write(again.Scenario));

            Assert.NotEqual("", Scenario.Read(head + "house 30 20 14 18 x0@1\n").Error);
            Assert.NotEqual("", Scenario.Read(head + "house 30 20 14 18 z0@9\n").Error);
            Assert.NotEqual("", Scenario.Read(head + "house 30 20 14 18 x0@8 x0@10\n").Error);
            Assert.NotEqual("", Scenario.Read(head + "house 30 20 4 18 x0@9\n").Error);
            Assert.NotEqual("", Scenario.Read(head + "house 70 20 14 18 x0@9\n").Error);
        }

        [Fact]
        public void VillageHouseHasTwoDoorsAndIsAUsefulCoveredRoute()
        {
            Scenario village = Load("village_32", 1);
            World w = village.CreateWorld();
            Assert.Equal(6, w.Houses.Length);
            House h = System.Array.Find(w.Houses, house => house.X0 == 97 && house.Y0 == 40);
            Assert.NotNull(h);
            // Por dentro se camina; los muros bloquean el paso y la vista; las puertas, no.
            Assert.False(w.Collides(104.0, 49.0));
            Assert.True(w.Collides(97.2, 45.0));
            Assert.False(w.Collides(97.2, 49.0));
            Assert.False(w.Collides(110.8, 53.0));
            Assert.True(w.Collides(110.8, 49.0));
            Assert.False(w.LineOfSight(93.0, 45.0, 104.0, 45.0));
            Assert.True(w.LineOfSight(93.0, 49.0, 104.0, 49.0));
            // Las casillas de navegación de ambas puertas y del interior están libres.
            foreach (double[] p in new double[][] { new double[] { 97, 49 }, new double[] { 111, 53 }, new double[] { 103, 47 } })
            {
                Assert.True(w.IsFree(w.CellAt(p[0], p[1])), p[0] + "," + p[1]);
            }
            // La reflejada está en su sitio y también se puede cruzar.
            House m = System.Array.Find(w.Houses, house => house.X0 == 240.0 - h.X1 && house.Y0 == 160.0 - h.Y1);
            Assert.NotNull(m);
            Assert.Equal(240.0 - h.X1, m.X0);
            Assert.False(w.Collides(240.0 - 97.2, 160.0 - 49.0));
            Assert.False(w.Collides(240.0 - 110.8, 160.0 - 53.0));

            // De la calle lateral a la calle principal, el camino más corto atraviesa la casa.
            Pathfinder finder = new Pathfinder(w);
            int[] path = finder.Find(w.CellAt(93.0, 49.0), w.CellAt(115.0, 53.0), 1);
            Assert.NotEmpty(path);
            bool through = false;
            foreach (int cell in path) through |= h.Inside(w.CellX(cell), w.CellY(cell));
            Assert.True(through, "la ruta no atraviesa la casa");
            Assert.True(path.Length < 16, "la ruta da un rodeo: " + path.Length);
            int[] mirrored = finder.Find(w.CellAt(240.0 - 93.0, 160.0 - 49.0), w.CellAt(240.0 - 115.0, 160.0 - 53.0), -1);
            Assert.Equal(path.Length, mirrored.Length);
        }

        [Fact]
        public void BotsWalkThroughTheHouseInARealBattle()
        {
            Scenario village = Load("village_32", 61);
            Simulation sim = village.Start();
            Run(sim, 4 * 60 * Simulation.TicksPerSecond);
            Assert.True(sim.Metrics.IndoorDecisions > 0, "nadie ha entrado en la casa");
            foreach (Soldier s in sim.Soldiers) Assert.True(!s.Alive || !sim.World.Collides(s.X, s.Y));
        }

        [Fact]
        public void BarricadesAreReadWrittenAndValidated()
        {
            string head = "version 1\nname Barricadas\nsize 80 60\nsector A 20 30 6\nsector B 60 30 6\nmode conquest\n";
            ScenarioResult ok = Scenario.Read(head + "barricade 38 10 2 8\n");
            Assert.Equal("", ok.Error);
            Assert.Single(ok.Scenario.Barricades);
            Assert.Equal(Scenario.Write(ok.Scenario), Scenario.Write(Scenario.Read(Scenario.Write(ok.Scenario)).Scenario));
            Assert.NotEqual("", Scenario.Read(head + "barricade 38 10 2\n").Error);
            Assert.NotEqual("", Scenario.Read(head + "barricade 38 10 0.1 8\n").Error);
            Assert.NotEqual("", Scenario.Read(head + "barricade 38 10 2 20\n").Error);
            Assert.NotEqual("", Scenario.Read(head + "barricade 79 10 2 8\n").Error);
        }

        private static bool[][] Grid(World w)
        {
            int n = w.Columns * w.Rows;
            bool[][] g = { new bool[n], new bool[n], new bool[n] };
            for (int c = 0; c < n; c++)
            {
                g[0][c] = w.IsFree(c);
                g[1][c] = w.IsCoverCell(c);
                g[2][c] = w.IsStreet(c);
            }
            return g;
        }

        [Fact]
        public void BarricadeBlocksWholeAndOpensOnlyItsZoneWhenBroken()
        {
            Scenario village = Load("village_32", 1);
            World w = village.CreateWorld();
            Assert.Equal(2, w.Barricades.Length);
            Barricade b = w.Barricades[0];
            bool[][] whole = Grid(w);
            // Entera: es un muro más en el callejón oeste a la Plaza.
            Assert.True(w.Collides(81.0, 66.0));
            Assert.False(w.IsFree(w.CellAt(81.0, 66.0)));
            Assert.False(w.LineOfSight(70.0, 66.0, 92.0, 66.0));
            Assert.False(w.WalkableLine(70.0, 66.0, 92.0, 66.0));
            Pathfinder finder = new Pathfinder(w);
            int around = finder.Find(w.CellAt(70.0, 66.0), w.CellAt(100.0, 66.0), 1).Length;

            // Rota: paso, vista y navegación como si no estuviera, y solo cambia su zona.
            w.SetOpen(b, true);
            Assert.False(w.Collides(81.0, 66.0));
            Assert.True(w.IsFree(w.CellAt(81.0, 66.0)));
            Assert.True(w.LineOfSight(70.0, 66.0, 92.0, 66.0));
            Assert.True(w.WalkableLine(70.0, 66.0, 92.0, 66.0));
            int through = finder.Find(w.CellAt(70.0, 66.0), w.CellAt(100.0, 66.0), 1).Length;
            Assert.True(through < around, "rota no acorta: " + through + " frente a " + around);
            int[] r = w.LastRecomputed;
            int area = (r[2] - r[0] + 1) * (r[3] - r[1] + 1);
            Assert.True(area * 10 < w.Columns * w.Rows, "rehace demasiadas celdas: " + area);

            // Lo rehecho en su zona coincide con calcular el mapa entero sin esa barricada.
            w.SetOpen(w.Barricades[1], true);
            string text = Text("village_32").Replace("barricade 80 62 2 8", "");
            World clear = Scenario.Read(text).Scenario.CreateWorld();
            Assert.Empty(clear.Barricades);
            bool[][] open = Grid(w);
            bool[][] expected = Grid(clear);
            for (int k = 0; k < 3; k++) Assert.Equal(expected[k], open[k]);

            // Rehecha, vuelve a ser exactamente el mapa de partida.
            w.SetOpen(b, false);
            w.SetOpen(w.Barricades[1], false);
            bool[][] back = Grid(w);
            for (int k = 0; k < 3; k++) Assert.Equal(whole[k], back[k]);
            Assert.True(w.Collides(81.0, 66.0));
        }

        /// <summary>Un Asalto del bando 0, en manos de un jugador, junto a la barricada mirando hacia ella.</summary>
        private static Soldier BesideTheBarricade(Simulation sim)
        {
            Soldier me = null;
            foreach (Soldier s in sim.Soldiers)
            {
                if (me == null && s.Side == 0 && s.Kind == Arsenal.Assault) me = s;
            }
            Assert.NotNull(me);
            Assert.True(sim.AssignController(me.Id, 1));
            me.X = 76.0;
            me.Y = 66.0;
            return me;
        }

        [Fact]
        public void GrenadeBreaksTheBarricadeAndTheBreachSurvivesSaving()
        {
            Scenario village = Load("village_32", 5);
            Simulation sim = village.Start();
            Soldier me = BesideTheBarricade(sim);
            Barricade b = sim.World.Barricades[0];
            Assert.True(sim.Submit(1, me.Id, new Intent { Throw = true, ThrowDistance = 15.0, LookX = 1.0 }));
            Run(sim, 2 + Simulation.WindupTicks);
            Grenade g = Assert.Single(sim.Grenades);
            // El muro la detiene y cae delante, al lado de la barricada.
            Assert.True(g.X < 80.0 && g.X > 77.0, "cae en " + g.X);
            Run(sim, Grenade.FuseTicks + 20);
            Assert.True(b.Broken);
            Assert.Equal(0.0, b.Health);
            Assert.False(sim.World.Barricades[1].Broken);
            Assert.Equal(1, sim.Metrics.BarricadesBroken);
            Assert.Single(sim.Events, e => e.Type == GameEvent.BarricadeBroken && e.A == me.Id && e.B == 0);
            Assert.False(sim.World.Collides(81.0, 66.0));

            LoadResult loaded = SaveGame.Load(SaveGame.Save(village, sim));
            Assert.Equal("", loaded.Error);
            World w = loaded.Sim.World;
            Assert.True(w.Barricades[0].Broken);
            Assert.False(w.Barricades[1].Broken);
            Assert.False(w.Collides(81.0, 66.0));
            Assert.True(w.IsFree(w.CellAt(81.0, 66.0)));
            Assert.True(w.Collides(240.0 - 81.0, 160.0 - 66.0));
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
            Run(sim, 600);
            Run(loaded.Sim, 600);
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
        }

        [Fact]
        public void DistantGrenadeOnlyDamagesTheBarricade()
        {
            Scenario village = Load("village_32", 5);
            Simulation sim = village.Start();
            Soldier me = BesideTheBarricade(sim);
            me.X = 72.0;
            // Hacia arriba del callejón: estalla a unos 5 m de la barricada, que aguanta tocada.
            Assert.True(sim.Submit(1, me.Id, new Intent { Throw = true, ThrowDistance = 5.0, LookY = -1.0 }));
            Run(sim, Grenade.FuseTicks + 20 + Simulation.WindupTicks);
            Barricade b = sim.World.Barricades[0];
            Assert.False(b.Broken);
            Assert.True(b.Health < Barricade.MaxHealth, "no la ha tocado");
            Assert.Contains(sim.Events, e => e.Type == GameEvent.BarricadeHit && e.B == 0);
            Assert.True(sim.World.Collides(81.0, 66.0));
        }

        /// <summary>Partida real con las dos barricadas rotas o enteras; cuenta cuántos pisan su caja.</summary>
        private static int Crossings(bool broken, out Simulation sim)
        {
            Scenario village = Load("village_32", 61);
            sim = village.Start();
            if (broken)
            {
                foreach (Barricade b in sim.World.Barricades) sim.World.SetOpen(b, true);
            }
            int inside = 0;
            for (int t = 0; t < 4 * 60 * Simulation.TicksPerSecond && !sim.Finished; t++)
            {
                sim.Step();
                foreach (Soldier s in sim.Soldiers)
                {
                    if (!s.Alive) continue;
                    foreach (Barricade b in sim.World.Barricades)
                    {
                        // Solo cuenta si estaba entera: los Asaltos bot pueden romperla durante la partida (F03-019).
                        if (b.DistanceTo(s.X, s.Y) == 0.0 && (broken || !b.Broken)) inside++;
                    }
                }
            }
            return inside;
        }

        [Fact]
        public void BotsUseTheOpenBreachAndNeverWalkThroughAWholeBarricade()
        {
            Simulation sim;
            Assert.Equal(0, Crossings(false, out sim));
            foreach (Soldier s in sim.Soldiers) Assert.True(!s.Alive || !sim.World.Collides(s.X, s.Y));
            Assert.True(Crossings(true, out sim) > 0, "nadie cruza el paso abierto");
            Assert.True(sim.Metrics.GapDecisions > 0);
        }

        [Fact]
        public void AssaultBotsBreachTheBarricadeWithoutHurtingTheirOwn()
        {
            Scenario village = Load("village_32", 61);
            Simulation sim = village.Start();
            // Una orden de seguimiento obliga a cruzar este callejón. El resto de la
            // batalla puede usar los nuevos recorridos y ya no garantiza este encuentro.
            Squad squad = sim.Squads[0];
            Soldier leader = System.Array.Find(squad.Members, s => s.Role == Role.Leader);
            Soldier assault = System.Array.Find(squad.Members, s => s.Kind == Arsenal.Assault);
            foreach (Soldier s in sim.Soldiers)
            {
                if (s == leader || s == assault) continue;
                s.Alive = false;
                s.RespawnTick = int.MaxValue;
            }
            leader.X = 98;
            leader.Y = 66;
            assault.X = 68;
            assault.Y = 66;
            assault.LookX = 1;
            assault.LookY = 0;
            Assert.True(sim.AssignController(leader.Id, 1));
            Assert.Equal("", sim.OrderSquad(1, leader.Id, Simulation.OrderFollow, -1));
            int before = 0;
            while (sim.Tick < 30 * Simulation.TicksPerSecond && !sim.Finished && sim.Metrics.BarricadesBroken == 0)
            {
                before = sim.Metrics.GrenadeFriendlyHits;
                sim.Step();
            }
            Assert.True(sim.Metrics.BarricadesBroken > 0, "ningún bot ha roto una barricada");
            GameEvent broken = sim.Events.Find(e => e.Type == GameEvent.BarricadeBroken);
            Assert.NotNull(broken);
            Assert.Equal(Arsenal.Assault, sim.Soldiers[broken.A].Kind);
            // La explosión que abre la barricada no hiere a nadie de su bando. Otras granadas de la partida pueden
            // hacerlo de vez en cuando (≈0,3 por partida, AI_BASELINE): no es lo que se comprueba aquí.
            Assert.Equal(before, sim.Metrics.GrenadeFriendlyHits);
        }

        /// <summary>Pueblo recién empezado con la barricada oeste rota y un soldado de esa clase y bando junto a ella, en manos de un jugador.</summary>
        private static Soldier Builder(Simulation sim, int side, int kind, int controller)
        {
            Soldier me = null;
            foreach (Soldier s in sim.Soldiers)
            {
                if (me == null && s.Side == side && s.Kind == kind) me = s;
            }
            Assert.NotNull(me);
            Assert.True(sim.AssignController(me.Id, controller));
            me.X = 83.3;
            me.Y = 66.0;
            sim.World.SetOpen(sim.World.Barricades[0], true);
            sim.World.Barricades[0].Health = 0.0;
            return me;
        }

        private static void HoldRebuild(Simulation sim, Soldier me, int controller, int ticks)
        {
            for (int t = 0; t < ticks; t++)
            {
                Assert.True(sim.Submit(controller, me.Id, new Intent { Rebuild = true, LookX = -1.0 }), "tic " + sim.Tick + " vivo " + me.Alive + " mando " + me.ControllerId + " vida " + me.Health);
                sim.Step();
            }
        }

        [Fact]
        public void SupportRebuildsTheBarricadeOncePerSide()
        {
            Scenario village = Load("village_32", 5);
            Simulation sim = village.Start();
            Soldier me = Builder(sim, 0, Barricade.BuilderKind, 1);
            Barricade b = sim.World.Barricades[0];
            Assert.Equal(0, sim.RebuildSite(me));
            HoldRebuild(sim, me, 1, Barricade.RebuildTicks - 1);
            Assert.True(b.Broken);
            Assert.Equal(Barricade.RebuildTicks - 1, me.RebuildProgress);
            HoldRebuild(sim, me, 1, 2);
            Assert.False(b.Broken);
            Assert.Equal(Barricade.MaxHealth, b.Health);
            Assert.True(b.RebuiltBy(0));
            Assert.False(b.RebuiltBy(1));
            Assert.True(sim.World.Collides(81.0, 66.0));
            Assert.False(sim.World.IsFree(sim.World.CellAt(81.0, 66.0)));
            Assert.Single(sim.Events, e => e.Type == GameEvent.BarricadeRebuilt && e.A == me.Id && e.B == 0);

            // Rota otra vez, su bando ya no puede; el otro bando, una vez.
            sim.World.SetOpen(b, true);
            Assert.Equal(-1, sim.RebuildSite(me));
            HoldRebuild(sim, me, 1, Barricade.RebuildTicks + 2);
            Assert.True(b.Broken);
            Assert.Equal(1, sim.Metrics.BarricadesRebuilt);

            // El otro bando aún puede, una vez (partida nueva: allí lo matarían mientras espera).
            Simulation other = village.Start();
            Soldier foe = Builder(other, 1, Barricade.BuilderKind, 2);
            foe.X = 78.7;
            Barricade ob = other.World.Barricades[0];
            ob.Rebuilt = 1;
            // Sin bando 0 en el campo: que nadie le dispare mientras rehace (solo se prueba la regla).
            foreach (Soldier s in other.Soldiers)
            {
                if (s.Side != 0) continue;
                s.Alive = false;
                s.RespawnTick = int.MaxValue;
            }
            Assert.Equal(0, other.RebuildSite(foe));
            HoldRebuild(other, foe, 2, Barricade.RebuildTicks + 1);
            Assert.False(ob.Broken);
            Assert.Equal(3, ob.Rebuilt);
        }

        [Fact]
        public void OnlySupportRebuildsAndNeverWithSomeoneInTheGap()
        {
            Scenario village = Load("village_32", 5);
            Simulation sim = village.Start();
            Soldier rifle = Builder(sim, 0, 0, 1);
            Assert.Equal(-1, sim.RebuildSite(rifle));
            HoldRebuild(sim, rifle, 1, Barricade.RebuildTicks + 2);
            Assert.True(sim.World.Barricades[0].Broken);

            Simulation other = village.Start();
            Soldier me = Builder(other, 0, Barricade.BuilderKind, 1);
            Soldier inside = null;
            foreach (Soldier s in other.Soldiers)
            {
                if (inside == null && s.Side == 0 && s != me) inside = s;
            }
            Assert.True(other.AssignController(inside.Id, 2));
            inside.X = 81.0;
            inside.Y = 66.0;
            Assert.True(other.GapOccupied(other.World.Barricades[0]));
            Assert.Equal(-1, other.RebuildSite(me));
            for (int t = 0; t < Barricade.RebuildTicks + 2; t++)
            {
                Assert.True(other.Submit(2, inside.Id, new Intent()));
                HoldRebuild(other, me, 1, 1);
            }
            Assert.True(other.World.Barricades[0].Broken);
            Assert.Equal(0, me.RebuildProgress);
            // A otra distancia tampoco: hay que estar a su lado.
            me.X = 90.0;
            Assert.Equal(-1, other.RebuildSite(me));
        }

        [Fact]
        public void RebuildingSurvivesSavingMidway()
        {
            Scenario village = Load("village_32", 5);
            Simulation sim = village.Start();
            Soldier me = Builder(sim, 0, Barricade.BuilderKind, 1);
            HoldRebuild(sim, me, 1, Barricade.RebuildTicks / 2);
            LoadResult loaded = SaveGame.Load(SaveGame.Save(village, sim));
            Assert.Equal("", loaded.Error);
            Soldier copy = loaded.Sim.Soldiers[me.Id];
            Assert.Equal(me.RebuildProgress, copy.RebuildProgress);
            Assert.Equal(0, copy.RebuildTarget);
            Assert.True(loaded.Sim.World.Barricades[0].Broken);
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
            Assert.Equal(1, copy.ControllerId);
            HoldRebuild(sim, me, 1, Barricade.RebuildTicks);
            HoldRebuild(loaded.Sim, copy, 1, Barricade.RebuildTicks);
            Assert.False(loaded.Sim.World.Barricades[0].Broken);
            Assert.True(loaded.Sim.World.Barricades[0].RebuiltBy(0));
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
            // Y lo rehecho también se guarda.
            LoadResult again = SaveGame.Load(SaveGame.Save(village, loaded.Sim));
            Assert.True(again.Sim.World.Barricades[0].RebuiltBy(0));
            Assert.True(again.Sim.World.Collides(81.0, 66.0));
        }

        [Fact]
        public void SupportBotsRebuildTheBarricadeTheyDefend()
        {
            // Pasa en unas 4 de cada 80 partidas (medido con las semillas 61 a 140); la 62 lo tiene. Se prueban unas cuantas más por si cambia.
            for (long seed = 62; seed < 102; seed++)
            {
                Simulation sim = Load("village_32", seed).Start();
                while (!sim.Finished && sim.Metrics.BarricadesRebuilt == 0) sim.Step();
                if (sim.Metrics.BarricadesRebuilt == 0) continue;
                GameEvent e = sim.Events.Find(x => x.Type == GameEvent.BarricadeRebuilt);
                Soldier builder = sim.Soldiers[e.A];
                Assert.Equal(Barricade.BuilderKind, builder.Kind);
                Assert.Equal(Soldier.AiController, builder.ControllerId);
                Assert.False(sim.World.Barricades[e.B].Broken && !sim.World.Barricades[e.B].RebuiltBy(builder.Side));
                foreach (Soldier s in sim.Soldiers) Assert.True(!s.Alive || !sim.World.Collides(s.X, s.Y));
                return;
            }
            Assert.Fail("ningún Apoyo bot ha rehecho una barricada en 40 partidas");
        }

        [Fact]
        public void SavedScenarioKeepsTheMedicClass()
        {
            Scenario battle = Load("conquest_10", 3);
            Simulation sim = battle.Start();
            string saved = SaveGame.Save(battle, sim);
            Assert.Equal("", SaveGame.Load(saved).Error);
            Assert.Contains("medic", Scenario.Write(battle));
        }

        private static void Rejects(string text, string expected)
        {
            ScenarioResult r = Scenario.Read(text);
            Assert.True(r.Scenario == null);
            Assert.True(r.Error.Contains(expected), r.Error);
        }

        [Fact]
        public void ImpossibleScenariosAreRejectedWithTheReason()
        {
            string ok = "version 1\nname X\nsize 100 80\nsector A 50 40 10\nforce 0 5 5\nforce 1 5 5\n";
            Assert.Equal("", Scenario.Read(ok).Error);
            Rejects("", "vacío");
            Rejects("version 99\n", "version 1");
            Rejects(ok + "fly 3\n", "línea 7: orden desconocida");
            Rejects(ok + "cover 1 2 x 4\n", "línea 7");
            Rejects(ok + "minutes 0\n", "duración");
            Rejects(ok + "force 0 0 5\n", "soldados");
            Rejects(ok + "mode offensive attacker 0\n", "fase");
            Rejects(ok + "mode offensive attacker 0\nphase 10 90 Z\n", "no existe");
            Rejects(ok + "sector A 20 20 8\n", "repetido");
            Rejects(ok + "sector B 98 40 10\n", "se sale");
            Rejects(ok + "wall 30 0 4 80\n", "no hay camino desde la base 0");
        }

        private static void ResumesIdentically(string name, int ticks)
        {
            Scenario scenario = Load(name, 11);
            Simulation a = scenario.Start();
            Run(a, ticks);
            string saved = SaveGame.Save(scenario, a);
            LoadResult loaded = SaveGame.Load(saved);
            Assert.Equal("", loaded.Error);
            Assert.Equal(a.Checksum(), loaded.Sim.Checksum());
            Assert.Equal(saved, SaveGame.Save(scenario, loaded.Sim));
            Run(a, 3000);
            Run(loaded.Sim, 3000);
            Assert.Equal(a.Tick, loaded.Sim.Tick);
            Assert.Equal(a.Checksum(), loaded.Sim.Checksum());
        }

        [Fact]
        public void LoadedBattleContinuesExactlyLikeTheOriginal()
        {
            ResumesIdentically("conquest_10", 1);
            ResumesIdentically("conquest_10", 2345);
            ResumesIdentically("conquest_32", 3001);
            ResumesIdentically("offensive_32", 4000);
        }

        [Fact]
        public void WeaponsAndSidesComeFromDataAndDoNotChangeTheLogic()
        {
            Scenario renamed = Scenario.Read(Text("conquest_10") + "side 0 Primer bando\nside 1 Segundo bando\nweapon both rifle 5 3 1.5 0.012 40 90 150 Otro nombre\n").Scenario;
            renamed.Config.Seed = 7;
            Simulation a = renamed.Start();
            Simulation b = Load("conquest_10", 7).Start();
            Run(a, 3000);
            Run(b, 3000);
            Assert.Equal(b.Checksum(), a.Checksum());
            Assert.Equal("Otro nombre", a.Soldiers[0].Weapon.Name);
            ScenarioResult changed = Scenario.Read(Text("conquest_10") + "weapon 1 rifle 9 3 1.5 0.012 40 90 150 Cargador largo\nsquad rifle\n");
            Simulation c = changed.Scenario.Start();
            Assert.Equal(5, c.Soldiers[0].MagazineSize());
            Assert.Equal(9, c.Soldiers[10].MagazineSize());
            Assert.Equal(0, c.Soldiers[1].Kind);
            Rejects(Text("conquest_10") + "weapon both cannon 1 1 1 1 1 1 10 X\n", "clase desconocida");
            Rejects(Text("conquest_10") + "weapon both rifle 0 3 1.5 0.012 40 90 150 X\n", "imposibles");
        }

        [Fact]
        public void ResizingKeepsTheProportionsAndTheBattleEnds()
        {
            Scenario s = Load("front_32", 2);
            s.Resize(50);
            Assert.Equal(312, s.Config.Reinforcements0);
            Simulation sim = s.Start();
            Assert.Equal(100, sim.Soldiers.Length);
            while (!sim.Finished && sim.Tick < 60000) sim.Step();
            Assert.True(sim.Finished);
        }

        [Fact]
        public void HeldSectorIsSecuredAndTheDefenderCannotRetakeIt()
        {
            int secured = 0;
            for (int seed = 1; seed <= 5; seed++)
            {
                Simulation sim = Load("offensive_32", seed).Start();
                bool[] locked = new bool[sim.World.Sectors.Length];
                while (!sim.Finished) sim.Step();
                foreach (GameEvent e in sim.Events)
                {
                    Assert.True(e.Type != GameEvent.SectorChange || !locked[e.A]);
                    if (e.Type != GameEvent.Secured) continue;
                    locked[e.A] = true;
                    secured++;
                }
            }
            Assert.True(secured > 0);
        }

        [Fact]
        public void DamagedOrForeignSavesAreRejected()
        {
            Scenario scenario = Load("conquest_10", 1);
            Simulation sim = scenario.Start();
            Run(sim, 200);
            string saved = SaveGame.Save(scenario, sim);
            Assert.True(SaveGame.Load("").Sim == null);
            Assert.True(SaveGame.Load(saved.Substring(0, 900)).Sim == null);
            Assert.Equal("el archivo está dañado", SaveGame.Load(saved.Replace(" 100 ", " 101 ").Replace(" 10 ", " 11 ")).Error);
            Assert.Equal("la batalla se guardó con una versión más nueva del juego", SaveGame.Load(saved.Replace("BATALLA " + StateCodec.Version, "BATALLA " + (StateCodec.Version + 1))).Error);
        }

        private static void ThirtyBattles(string name, int phases)
        {
            int attackers = 0;
            int advanced = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                Simulation sim = Load(name, seed).Start();
                while (!sim.Finished && sim.Tick < 60000)
                {
                    sim.Step();
                    Assert.True(sim.Reinforcements[0] >= 0 && sim.Reinforcements[1] >= 0);
                }
                Assert.True(sim.Finished, "sin final: semilla " + seed);
                Assert.True(sim.Winner == 0 || sim.Winner == 1);
                if (sim.Winner == 0) attackers++;
                foreach (GameEvent e in sim.Events)
                {
                    if (e.Type == GameEvent.PhaseChange) advanced++;
                }
            }
            // Asimétrico, pero ningún bando debe tener la partida ganada de antemano.
            Assert.True(attackers >= 5 && attackers <= 25, name + ": gana el ataque " + attackers + " de 30");
            if (phases > 1) Assert.True(advanced > 0);
        }

        [Fact]
        public void ThirtyOffensivesFinishWithAReason()
        {
            ThirtyBattles("offensive_32", 3);
        }

        [Fact]
        public void ThirtyAssaultsFinishWithAReason()
        {
            ThirtyBattles("assault_10", 1);
        }
    }
}
