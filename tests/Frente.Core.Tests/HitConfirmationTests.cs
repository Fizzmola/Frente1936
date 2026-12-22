using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P2-06 · impacto confirmado. El marcador del HUD (Hud.OnEvent) sale con un GameEvent.Hit cuyo autor es
    /// el soldado del jugador, contra un blanco del otro bando, y solo si la vida del blanco bajó o cayó.
    /// Estas pruebas fijan lo que el núcleo garantiza a ese marcador: no hay Hit contra superficies, aliados
    /// ni cuerpos caídos, y todo Hit quita vida en el mismo paso. El filtro del HUD no se prueba aquí: es Unity.
    /// </summary>
    public sealed class HitConfirmationTests
    {
        private const int Controller = 7;
        private static readonly long[] Seeds = { 1936, 1937, 1938 };

        private static Scenario Load(string file)
        {
            ScenarioResult result = Scenario.Read(File.ReadAllText("Scenarios/" + file), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.Equal("", result.Error);
            return result.Scenario;
        }

        private sealed class Range
        {
            public Simulation Sim;
            public Soldier Me;
            public Soldier Target;
            public Soldier Ally;
        }

        /// <summary>Campo de entrenamiento: tirador humano, un blanco, un aliado y el resto aparcados lejos.</summary>
        private static Range Open(long seed)
        {
            Scenario scenario = Load("training.scenario");
            scenario.Config.Seed = seed;
            scenario.Config.HumanSide = 0;
            Range r = new Range { Sim = scenario.Start() };
            r.Me = r.Sim.Soldiers.First(s => s.Side == 0);
            r.Target = r.Sim.Soldiers.First(s => s.Side == 1);
            r.Ally = r.Sim.Soldiers.First(s => s.Side == 0 && s != r.Me);
            Assert.True(new PlayerSeat(Controller, 0).Take(r.Sim, r.Me.Id));
            int[] parked = new int[2];
            foreach (Soldier s in r.Sim.Soldiers.Where(s => s != r.Me && s != r.Target && s != r.Ally))
            {
                int n = parked[s.Side]++;
                s.X = s.Side == 0 ? 2.0 + (n % 8) * 0.9 : 255.0 - (n % 8) * 0.9;
                s.Y = s.Side == 0 ? 116.0 - (n / 8) * 0.9 : 3.0 + (n / 8) * 0.9;
            }
            r.Ally.X = 2.0;
            r.Ally.Y = 2.0;
            return r;
        }

        /// <summary>
        /// Apunta quieto 30 pasos y dispara una vez. place recoloca a los soldados en cada paso. Devuelve los
        /// eventos del paso del disparo y la vida del blanco justo antes y después de ese paso.
        /// </summary>
        private static List<GameEvent> FireOnce(Range r, Action place, out double before, out double after)
        {
            Intent wanted = new Intent { LookX = 1.0, LookY = 0.0, Aim = true };
            before = after = double.NaN;
            for (int t = 0; t < 70; t++)
            {
                place();
                wanted.Fire = t >= 30;
                r.Sim.Events.Clear();
                Assert.True(r.Sim.Submit(Controller, r.Me.Id, wanted));
                int last = r.Me.LastShotTick;
                double health = r.Target.Health;
                r.Sim.Step();
                if (r.Me.LastShotTick == last) continue;
                before = health;
                after = r.Target.Health;
                return r.Sim.Events.ToList();
            }
            Assert.Fail("el tirador no llegó a disparar");
            return null;
        }

        private static bool HitBy(GameEvent e, Soldier shooter) { return e.Type == GameEvent.Hit && e.B == shooter.Id; }

        [Fact]
        public void AHitOnTheTargetAlwaysTakesHealthInTheSameStep()
        {
            int hits = 0;
            foreach (long seed in Seeds)
            {
                Range r = Open(seed);
                List<GameEvent> events = FireOnce(r, () =>
                {
                    r.Me.X = 60.0; r.Me.Y = 60.0;
                    r.Target.X = 90.0; r.Target.Y = 60.0;
                }, out double before, out double after);
                if (!events.Any(e => HitBy(e, r.Me) && e.A == r.Target.Id)) continue;
                hits++;
                Assert.True(!r.Target.Alive || after < before - 0.01, "semilla " + seed + ": Hit sin daño (" + before + " -> " + after + ")");
            }
            Assert.True(hits > 0, "a 30 m ningún disparo acertó: la prueba no comprueba nada");
        }

        [Fact]
        public void AShotIntoAWallGivesNoHit()
        {
            foreach (long seed in Seeds)
            {
                Range r = Open(seed);
                // Muro del campo: x 168-172, y 50-56. El blanco queda justo detrás.
                Assert.False(r.Sim.World.LineOfSight(150.0, 53.0, 185.0, 53.0), "el muro ya no está donde la prueba lo espera");
                List<GameEvent> events = FireOnce(r, () =>
                {
                    r.Me.X = 150.0; r.Me.Y = 53.0;
                    r.Target.X = 185.0; r.Target.Y = 53.0;
                }, out double before, out double after);
                Assert.DoesNotContain(events, e => HitBy(e, r.Me));
                Assert.Equal(before, after);
                GameEvent shot = events.Single(e => e.Type == GameEvent.Shot && e.A == r.Me.Id);
                Assert.True(shot.X <= 172.0, "semilla " + seed + ": la bala cruzó el muro hasta x=" + shot.X);
            }
        }

        [Fact]
        public void AnAllyInTheLineOfFireIsNeverHit()
        {
            // No hay opción de fuego amigo en el núcleo: la bala ignora a los del propio bando.
            foreach (long seed in Seeds)
            {
                Range r = Open(seed);
                double allyHealth = r.Ally.Health;
                List<GameEvent> events = FireOnce(r, () =>
                {
                    r.Me.X = 60.0; r.Me.Y = 60.0;
                    r.Ally.X = 70.0; r.Ally.Y = 60.0;
                    r.Target.X = 100.0; r.Target.Y = 60.0;
                }, out _, out _);
                Assert.DoesNotContain(events, e => e.Type == GameEvent.Hit && e.A == r.Ally.Id);
                Assert.Equal(allyHealth, r.Ally.Health);
            }
        }

        [Fact]
        public void AFallenBodyIsNeverHit()
        {
            foreach (long seed in Seeds)
            {
                Range r = Open(seed);
                List<GameEvent> events = FireOnce(r, () =>
                {
                    r.Me.X = 60.0; r.Me.Y = 60.0;
                    r.Target.X = 90.0; r.Target.Y = 60.0;
                    r.Target.Alive = false;
                    r.Target.Health = 0.0;
                    r.Target.RespawnTick = int.MaxValue;
                }, out _, out _);
                Assert.DoesNotContain(events, e => e.Type == GameEvent.Hit && e.A == r.Target.Id);
            }
        }

        /// <summary>
        /// Batalla de bots sin trucos: en cada paso, todo Hit cae sobre alguien vivo al empezar el paso y le quita
        /// vida o lo derriba. Entre los del mismo bando solo hay Hit si en ese paso estalló una granada del autor.
        /// </summary>
        [Theory]
        [InlineData("conquest_10.scenario")]
        [InlineData("village_32.scenario")]
        public void EveryHitInABattleTakesHealth(string file)
        {
            int checkedHits = 0;
            foreach (long seed in Seeds)
            {
                Scenario scenario = Load(file);
                scenario.Config.Seed = seed;
                Simulation sim = scenario.Start();
                double[] health = new double[sim.Soldiers.Length];
                bool[] alive = new bool[sim.Soldiers.Length];
                for (int step = 0; step < 1500 && !sim.Finished; step++)
                {
                    foreach (Soldier s in sim.Soldiers)
                    {
                        health[s.Id] = s.Health;
                        alive[s.Id] = s.Alive;
                    }
                    int from = sim.Events.Count;
                    sim.Step();
                    var grenades = new HashSet<int>();
                    for (int i = from; i < sim.Events.Count; i++)
                    {
                        if (sim.Events[i].Type == GameEvent.Explosion) grenades.Add(sim.Events[i].A);
                    }
                    var victims = new HashSet<int>();
                    for (int i = from; i < sim.Events.Count; i++)
                    {
                        GameEvent e = sim.Events[i];
                        if (e.Type != GameEvent.Hit) continue;
                        checkedHits++;
                        Soldier victim = sim.Soldiers[e.A];
                        string where = file + " semilla " + seed + " paso " + step + ": ";
                        Assert.True(alive[e.A], where + "Hit sobre un cuerpo ya caído");
                        if (e.B >= 0 && sim.Soldiers[e.B].Side == victim.Side) Assert.True(grenades.Contains(e.B), where + "Hit de bala contra un aliado");
                        victims.Add(e.A);
                    }
                    foreach (int id in victims)
                    {
                        Soldier v = sim.Soldiers[id];
                        Assert.True(!v.Alive || v.Health < health[id] - 0.01,
                            file + " semilla " + seed + " paso " + step + ": Hit sin daño en " + id + " (" + health[id] + " -> " + v.Health + ")");
                    }
                    if (sim.Events.Count > 4000) sim.Events.Clear();
                }
            }
            Assert.True(checkedHits > 0, file + ": ningún Hit en la batería: la prueba no comprueba nada");
        }
    }
}
