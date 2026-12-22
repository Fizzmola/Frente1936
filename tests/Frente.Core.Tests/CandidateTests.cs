using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>F03-040: recorridos de la Vega en Ofensiva y disparo, daño y órdenes de la candidata.</summary>
    public sealed class CandidateTests
    {
        private static Scenario Load(string file)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/" + file), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        // ---- recorridos ----------------------------------------------------

        [Fact]
        public void VegaOffensiveRunsEraPlazaHuertaWithReachableObjectives()
        {
            Scenario off = Load("pueblo_de_la_vega_ofensiva.scenario");
            Assert.True(off.Config.Offensive);
            Assert.Equal("Pueblo de la Vega", off.MapName);
            World world = off.CreateWorld();
            string[] order = { "Era", "Plaza", "Huerta" };
            Assert.Equal(order.Length, off.Phases.Count);
            Pathfinder finder = new Pathfinder(world);
            for (int p = 0; p < order.Length; p++)
            {
                Phase phase = off.Phases[p];
                Sector target = world.Sectors[Assert.Single(phase.Sectors)];
                Assert.Equal(order[p], target.Name);
                int goal = world.NearestFree(target.X, target.Y, 1, true);
                foreach (double baseX in new[] { phase.Base0, phase.Base1 })
                {
                    int start = world.NearestFree(baseX, world.Height / 2.0, 1, true);
                    Assert.False(world.InsideHouse(world.CellX(start), world.CellY(start)), "base dentro de una casa en la fase " + order[p]);
                    Assert.NotEmpty(finder.Find(start, goal, 1));
                }
            }
            // El mismo trazado que la Conquista: la Ronda sigue llevando el camión hasta la Huerta.
            Assert.NotEmpty(new Pathfinder(world, true).Find(world.CellAt(8, 75), world.CellAt(94, 128), 1));
        }

        [Fact]
        public void ClosedHousesAreFacadesAndNobodyAppearsInsideAHouse()
        {
            Scenario off = Load("pueblo_de_la_vega_ofensiva.scenario");
            Simulation sim = off.Start();
            World world = sim.World;
            House[] closed = world.Houses.Where(h => h.Doors.Length == 0).ToArray();
            Assert.NotEmpty(closed);
            foreach (StreetSegment s in world.Streets.Where(s => s.Area != "exterior"))
                Assert.DoesNotContain(closed, h => h.Inside((s.Ax + s.Bx) / 2.0, (s.Ay + s.By) / 2.0));
            // Las casas con función siguen abiertas: iglesia, ayuntamiento y casa de labor.
            foreach (double[] at in new[] { new[] { 97.0, 49.0 }, new[] { 118.0, 88.0 }, new[] { 86.0, 108.0 } })
                Assert.Equal(2, Array.Find(world.Houses, h => h.X0 == at[0] && h.Y0 == at[1]).Doors.Length);
            // Todas las plazas de cada fase quedan en terreno libre y conectado al objetivo.
            Pathfinder finder = new Pathfinder(world);
            foreach (Phase phase in off.Phases)
            {
                world.BaseX[0] = phase.Base0;
                world.BaseX[1] = phase.Base1;
                Sector target = world.Sectors[Assert.Single(phase.Sectors)];
                int goal = world.NearestFree(target.X, target.Y, 1, true);
                foreach (Soldier s in sim.Soldiers)
                {
                    sim.Spawn(s);
                    Assert.False(world.InsideHouse(s.X, s.Y), "aparece dentro de una casa en " + s.X + "," + s.Y);
                    Assert.False(world.Collides(s.X, s.Y));
                    Assert.False(target.Contains(s.X, s.Y));
                    Assert.NotEmpty(finder.Find(world.NearestFree(s.X, s.Y, 1), goal, 1));
                }
                Assert.Equal(sim.Soldiers.Length, sim.Soldiers.Select(s => (s.X, s.Y)).Distinct().Count());
            }
        }

        [Fact]
        public void VegaEraTeamsCannotShootAcrossTheirInitialSpawnLines()
        {
            Simulation sim = Load("pueblo_de_la_vega_ofensiva.scenario").Start();
            foreach (Soldier attacker in sim.Soldiers.Where(s => s.Side == 0))
            foreach (Soldier defender in sim.Soldiers.Where(s => s.Side == 1))
            {
                double dx = attacker.X - defender.X, dy = attacker.Y - defender.Y;
                Assert.True(dx * dx + dy * dy > 185.0 * 185.0
                    || !sim.World.LineOfSight(attacker.X, attacker.Y, defender.X, defender.Y),
                    $"Aparecen a tiro directo: ({attacker.X},{attacker.Y}) y ({defender.X},{defender.Y})");
            }
        }

        // ---- disparo y daño --------------------------------------------------

        /// <summary>Daño que hace el primer disparo del jugador a un blanco a 'distance' metros, delante.</summary>
        private static double FirstShotDamage(int kind, int variant, double distance, out int hits)
        {
            Simulation sim = Load("training.scenario").Start();
            PlayerSeat seat = new PlayerSeat(7, 0) { WantedKind = kind, ClassFirst = true };
            Assert.True(seat.Enter(sim));
            Soldier me = sim.Soldiers[seat.SoldierId];
            Assert.Equal("", sim.ChooseWeapon(7, me.Id, variant));
            Soldier target = sim.Soldiers.First(s => s.Side == 1);
            foreach (Soldier other in sim.Soldiers.Where(s => s != me && s != target))
            {
                other.X = other.Side == 0 ? 20.0 : 250.0;
                other.Y = 5.0;
            }
            me.X = 100.0;
            me.Y = 60.0;
            target.X = 100.0;
            target.Y = 60.0 - distance;
            target.Health = 1000.0;
            int shots = sim.Metrics.Shots;
            int hitsBefore = sim.Metrics.Hits;
            for (int tick = 0; tick < 200 && sim.Metrics.Shots == shots; tick++)
            {
                Intent wanted = new Intent { LookX = 0.0, LookY = -1.0, Aim = true, Fire = tick > 30 };
                sim.Submit(7, me.Id, wanted);
                me.X = 100.0;
                me.Y = 60.0;
                target.X = 100.0;
                target.Y = 60.0 - distance;
                sim.Step();
            }
            Assert.True(sim.Metrics.Shots > shots, "no llegó a disparar");
            hits = sim.Metrics.Hits - hitsBefore;
            return 1000.0 - target.Health;
        }

        [Fact]
        public void ShotgunIsDeadlyCloseAndWeakFar()
        {
            double close = FirstShotDamage(Arsenal.Assault, 1, 6.0, out int closeHits);
            double far = FirstShotDamage(Arsenal.Assault, 1, 40.0, out int farHits);
            string report = "6 m: " + close + " (" + closeHits + " perdigones) · 40 m: " + far + " (" + farHits + ")";
            // De cerca entran varios perdigones a daño pleno; de lejos, pocos y con el 30 % del daño.
            Assert.True(closeHits >= 4, report);
            Assert.True(close >= 60.0, report);
            Assert.True(close > 3.0 * Math.Max(1.0, far), report);
        }

        [Fact]
        public void LeverCarbineFiresTwiceAsOftenAsTheBoltRifleForLessDamage()
        {
            Arsenal arsenal = new Arsenal();
            for (int side = 0; side < 2; side++)
            {
                Weapon bolt = arsenal.Get(side, 0);
                Weapon lever = arsenal.GetAlternative(side, 0);
                Weapon shotgun = arsenal.GetAlternative(side, Arsenal.Assault);
                Assert.NotNull(lever);
                Assert.NotNull(shotgun);
                Assert.True(lever.IntervalTicks * 2 <= bolt.IntervalTicks);
                Assert.True(lever.DamageMax < bolt.DamageMax);
                Assert.True(lever.Rounds > bolt.Rounds);
                Assert.False(lever.Automatic(), "la palanca es tiro a tiro");
                Assert.Equal(8, shotgun.Pellets);
                // Cada clase puede elegir entre varias armas largas; cada una con su malla de la galería.
                for (int kind = 0; kind < Arsenal.Classes.Length; kind++)
                {
                    Assert.True(arsenal.LongCount(side, kind) >= 3, "clase " + kind + " sin elección de arma");
                    for (int v = 1; v < arsenal.LongCount(side, kind); v++) Assert.NotEqual("", arsenal.Long(side, kind, v).Model);
                }
            }
            // Disparo real de la carabina: un impacto a 30 m hace el daño de su tabla.
            double damage = FirstShotDamage(0, 1, 30.0, out int hits);
            Assert.Equal(1, hits);
            Assert.InRange(damage, 35.0, 62.0);
        }

        [Fact]
        public void ChosenWeaponSurvivesSavingAndCannotRefillMidLife()
        {
            Scenario scenario = Load("pueblo_de_la_vega_ofensiva.scenario");
            Simulation sim = scenario.Start();
            PlayerSeat seat = new PlayerSeat(7, 0) { WantedKind = Arsenal.Assault, ClassFirst = true };
            Assert.True(seat.Enter(sim));
            Soldier me = sim.Soldiers[seat.SoldierId];
            Assert.Equal("", sim.ChooseWeapon(7, me.Id, 1));
            Assert.Equal("Escopeta de corredera", me.Primary.Name);
            Assert.Equal(me.Primary.Rounds, me.Rounds);
            Assert.NotEqual("", sim.ChooseWeapon(7, me.Id, sim.Arsenal.LongCount(me.Side, me.Kind)));
            Assert.NotEqual("", sim.ChooseWeapon(7, me.Id, -1));
            Assert.NotEqual("", sim.ChooseWeapon(Soldier.AiController, me.Id, 0));
            // Un bot fusilero de cada cuatro lleva la carabina; ningún bot lleva la escopeta.
            Assert.Contains(sim.Soldiers, s => s.ControllerId == Soldier.AiController && s.Variant == 1 && s.Kind == 0);
            Assert.DoesNotContain(sim.Soldiers, s => s.ControllerId == Soldier.AiController && s.Kind == Arsenal.Assault && s.Variant == 1);
            for (int tick = 0; tick < 100; tick++) sim.Step();
            string saved = SaveGame.Save(scenario, sim);
            Simulation loaded = SaveGame.Load(saved).Sim;
            Assert.NotNull(loaded);
            Assert.Equal("Escopeta de corredera", loaded.Soldiers[me.Id].Primary.Name);
            Assert.Equal(me.Variant, loaded.Soldiers[me.Id].Variant);
            for (int tick = 0; tick < 200; tick++)
            {
                sim.Step();
                loaded.Step();
            }
            Assert.Equal(sim.Checksum(), loaded.Checksum());
        }

        // ---- escuadra --------------------------------------------------------

        [Fact]
        public void HoldOrderKeepsTheSquadAroundTheLeaderUntilItExpires()
        {
            Scenario scenario = Load("pueblo_de_la_vega.scenario");
            Simulation sim = scenario.Start();
            PlayerSeat seat = new PlayerSeat(7, 0) { WantedLeader = true, WantedSquad = 1 };
            Assert.True(seat.Enter(sim));
            Soldier leader = sim.Soldiers[seat.SoldierId];
            Assert.Equal(Role.Leader, leader.Role);
            for (int tick = 0; tick < 40; tick++) sim.Step();
            double holdX = leader.X, holdY = leader.Y;
            Assert.Equal("", sim.OrderSquad(7, leader.Id, Simulation.OrderHold, -1));
            Squad squad = sim.Squads.First(q => q.Side == 0 && q.Index == leader.SquadIndex);
            Assert.True(squad.Holding);
            Assert.False(squad.Following);
            for (int tick = 0; tick < 30 * Simulation.TicksPerSecond; tick++)
            {
                sim.Submit(7, leader.Id, new Intent { LookX = leader.LookX, LookY = leader.LookY });
                sim.Step();
            }
            // Tras 30 s, la escuadra sigue cubriéndose en torno al punto, no en su sector del plan.
            Assert.True(squad.Holding);
            int near = squad.Members.Count(m => m.Alive && m != leader && Math.Sqrt((m.X - holdX) * (m.X - holdX) + (m.Y - holdY) * (m.Y - holdY)) < 20.0);
            int alive = squad.Members.Count(m => m.Alive && m != leader);
            Assert.True(near * 2 >= alive, "cerca del punto: " + near + " de " + alive);
            // Seguir el plan general la libera.
            Assert.Equal("", sim.OrderSquad(7, leader.Id, Simulation.OrderCancel, -1));
            Assert.False(squad.Holding);
        }
    }
}
