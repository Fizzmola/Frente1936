using System;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public sealed class BattleTests
    {
        private static Simulation Create(MatchConfig config)
        {
            return new Simulation(TestField.Create(), config, config.Conquest());
        }

        private static void Run(Simulation sim, int ticks)
        {
            for (int i = 0; i < ticks && !sim.Finished; i++) sim.Step();
        }

        private static Soldier[] Duel(Simulation sim, double ax, double ay, double bx, double by)
        {
            // Aparta a todos salvo a uno por bando, para montar una situación controlada.
            foreach (Soldier s in sim.Soldiers) s.Alive = false;
            Soldier a = sim.Soldiers[0];
            Soldier b = sim.Soldiers[10];
            a.Alive = true;
            b.Alive = true;
            a.X = ax;
            a.Y = ay;
            b.X = bx;
            b.Y = by;
            return new Soldier[] { a, b };
        }

        private static void Observe(Simulation sim, Soldier s, int times)
        {
            Perception p = new Perception(sim.World, new Rng(3));
            for (int i = 0; i < times; i++) p.Observe(s, sim.Soldiers, 100 + i * 5);
        }

        [Fact]
        public void SquadsBoundUnderFireMostlyWhileTheOtherHalfCovers()
        {
            // F02-012: bajo amenaza, la mitad que avanza espera a que la otra dispare o suprima.
            long bounds = 0;
            long covered = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Create(MatchConfig.Battle32(seed));
                Run(sim, 20 * 60 * 5);
                bounds += sim.Metrics.Bounds;
                covered += sim.Metrics.CoveredBounds;
            }
            Assert.True(bounds > 50, "pocos saltos bajo amenaza para medir: " + bounds);
            Assert.True(covered * 100 >= bounds * MinimumCoveredPercent, "saltos cubiertos: " + covered + " de " + bounds);
        }

        /// <summary>Antes de F02-012: 61 %; con F02-012: 67 % en estas semillas. Ver docs/AI_BASELINE.md.</summary>
        private const long MinimumCoveredPercent = 64;

        [Fact]
        public void TenAgainstTenAlwaysFinishesWithoutPlayer()
        {
            int wins0 = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                Simulation sim = Create(MatchConfig.Skirmish10(seed));
                Run(sim, 30000);
                Assert.True(sim.Finished);
                Assert.True(sim.Metrics.Deaths > 0);
                if (sim.Winner == 0) wins0++;
            }
            Assert.True(wins0 >= 3 && wins0 <= 17);
        }

        [Fact]
        public void LyingDownIsSlowerAndHarderToHit()
        {
            Simulation sim = Create(MatchConfig.Skirmish10(5));
            Soldier[] pair = Duel(sim, 60, 80, 180, 80);
            Soldier me = pair[0];
            Assert.True(sim.AssignController(me.Id, 1));
            Intent move = new Intent { MoveX = 1.0, LookX = 1.0, Prone = true };
            double start = me.X;
            for (int i = 0; i < 20; i++)
            {
                sim.Submit(1, me.Id, move);
                sim.Step();
            }
            Assert.True(me.Prone && me.Crouched);
            Assert.InRange(me.X - start, 0.3, 1.0);
            // La IA no se queda tumbada al recuperar al soldado.
            sim.AssignController(me.Id, Soldier.AiController);
            sim.Step();
            Assert.False(me.Prone);
        }

        [Fact]
        public void DifficultyChangesHowWellTheEnemyBotsFight()
        {
            Assert.True(EnemyKills(0) < EnemyKills(2));
        }

        private static int EnemyKills(int difficulty)
        {
            int total = 0;
            // 40 semillas: con 12, el ruido de una partida corta podía invertir la comparación (con 120, 1191 frente a 1521).
            System.Threading.Tasks.Parallel.For(1, 41, seed =>
            {
                MatchConfig config = MatchConfig.Skirmish10(seed);
                config.Difficulty = difficulty;
                config.HumanSide = 0;
                Simulation sim = Create(config);
                Run(sim, 2400);
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.Side == 1) System.Threading.Interlocked.Add(ref total, s.Kills);
                }
            });
            return total;
        }

        [Fact]
        public void ThirtyTwoAgainstThirtyTwoFinishes()
        {
            Simulation sim = Create(MatchConfig.Battle32(1));
            Run(sim, 30000);
            Assert.True(sim.Finished);
        }

        [Fact]
        public void SameSeedGivesSameBattleAndOtherSeedDoesNot()
        {
            Simulation a = Create(MatchConfig.Skirmish10(7));
            Simulation b = Create(MatchConfig.Skirmish10(7));
            Simulation c = Create(MatchConfig.Skirmish10(8));
            Run(a, 2500);
            Run(b, 2500);
            Run(c, 2500);
            Assert.Equal(a.Checksum(), b.Checksum());
            Assert.True(a.Checksum() != c.Checksum());
        }

        /// <summary>
        /// Auditoría de omnisciencia: mover a los adversarios que un bot no conoce
        /// no puede cambiar lo que decide.
        /// </summary>
        [Fact]
        public void UnknownEnemiesNeverInfluenceDecisions()
        {
            int audited = 0;
            for (int ticks = 100; ticks <= 2500; ticks += 120)
            {
                for (int bot = 0; bot < 20; bot += 3)
                {
                    Simulation a = Create(MatchConfig.Skirmish10(21));
                    Simulation b = Create(MatchConfig.Skirmish10(21));
                    Run(a, ticks);
                    Run(b, ticks);
                    Soldier x = a.Soldiers[bot];
                    Soldier y = b.Soldiers[bot];
                    if (!x.Alive) continue;
                    foreach (Soldier enemy in b.Soldiers)
                    {
                        if (enemy.Side == y.Side || y.Knowledge.Tick[enemy.Id] >= 0) continue;
                        enemy.X = y.X + 1.0;
                        enemy.Y = y.Y + 1.0;
                        enemy.Alive = true;
                        audited++;
                    }
                    a.Think(x);
                    b.Think(y);
                    Assert.True(x.Mind.Action == y.Mind.Action);
                    Assert.Equal(x.Intent.MoveX, y.Intent.MoveX);
                    Assert.Equal(x.Intent.MoveY, y.Intent.MoveY);
                    Assert.Equal(x.Intent.LookX, y.Intent.LookX);
                    Assert.True(x.Intent.Fire == y.Intent.Fire);
                }
            }
            Assert.True(audited > 300);
        }

        [Fact]
        public void WallAndBackHideTheEnemy()
        {
            Simulation sim = Create(MatchConfig.Skirmish10(1));
            // Muro alto entre x=72 y 82, y=54 y 62.
            Soldier[] d = Duel(sim, 66, 58, 88, 58);
            Observe(sim, d[0], 60);
            Assert.True(d[0].Knowledge.Tick[d[1].Id] < 0);
            d = Duel(sim, 20, 5, 40, 5);
            d[0].LookX = -1.0;
            Observe(sim, d[0], 60);
            Assert.True(d[0].Knowledge.Tick[d[1].Id] < 0);
            d[0].LookX = 1.0;
            Observe(sim, d[0], 60);
            Assert.True(d[0].Knowledge.Visible[d[1].Id]);
        }

        [Fact]
        public void LastKnownPositionIsKeptAndThenForgotten()
        {
            Simulation sim = Create(MatchConfig.Skirmish10(1));
            Soldier[] d = Duel(sim, 20, 5, 40, 5);
            Observe(sim, d[0], 60);
            // Se marcha fuera del alcance de la vista.
            d[1].X = 230;
            d[1].Y = 150;
            Perception p = new Perception(sim.World, new Rng(3));
            p.Observe(d[0], sim.Soldiers, 405);
            Assert.True(!d[0].Knowledge.Visible[d[1].Id]);
            Assert.True(Math.Abs(d[0].Knowledge.X[d[1].Id] - 40.0) < 0.01);
            for (int i = 0; i < 120; i++) p.Observe(d[0], sim.Soldiers, 410 + i * 5);
            Assert.True(d[0].Knowledge.Tick[d[1].Id] < 0);
        }

        /// <summary>Batería mínima por modo: 30 partidas sin humanos con sus invariantes.</summary>
        [Fact]
        public void ThirtyConquestsKeepTheirInvariants()
        {
            double changes = 0.0;
            double sectorChanges = 0.0;
            for (int seed = 101; seed <= 130; seed++)
            {
                Simulation sim = Create(MatchConfig.Skirmish10(seed));
                while (!sim.Finished && sim.Tick < 30000)
                {
                    sim.Step();
                    Assert.True(sim.Reinforcements[0] >= 0 && sim.Reinforcements[1] >= 0);
                }
                Assert.True(sim.Finished);
                Assert.True(!sim.EndReason.Equals(""));
                Assert.True(sim.Metrics.SectorChanges > 0);
                foreach (Soldier s in sim.Soldiers) Assert.Equal(Soldier.AiController, s.ControllerId);
                changes += sim.Metrics.ActionChanges / (sim.Metrics.Decisions * 4.0 / Simulation.TicksPerSecond / 60.0);
                sectorChanges += sim.Metrics.SectorChanges;
            }
            // Topes frente a la línea base (30 cambios por minuto y 5 de sector): no se puede volver atrás.
            Assert.True(changes / 30.0 < 27.0);
            Assert.True(sectorChanges / 30.0 > 7.0);
        }

        [Fact]
        public void FatigueLimitsHumanAndBotAlike()
        {
            Simulation sim = Create(MatchConfig.Skirmish10(5));
            foreach (Soldier s in sim.Soldiers) s.Alive = false;
            Soldier runner = sim.Soldiers[0];
            runner.Alive = true;
            Assert.True(sim.AssignController(0, 99));
            Intent run = new Intent();
            run.Run = true;
            bool winded = false;
            for (int i = 0; i < 900; i++)
            {
                run.MoveY = i / 100 % 2 == 0 ? 1.0 : -1.0;
                run.LookX = 0.0;
                run.LookY = run.MoveY;
                sim.Submit(99, 0, run);
                bool tired = runner.Winded;
                sim.Step();
                if (tired) winded = true;
                if (tired) Assert.True(runner.Speed < 3.2);
            }
            Assert.True(winded);
        }

        [Fact]
        public void LosingAFriendNearbyLowersMoraleAndItRecovers()
        {
            Simulation sim = Create(MatchConfig.Skirmish10(5));
            Soldier victim = sim.Soldiers[0];
            Soldier friend = sim.Soldiers[1];
            double before = friend.Morale;
            victim.PendingDamage = 500.0;
            victim.PendingFrom = 10;
            sim.Step();
            Assert.True(!victim.Alive);
            Assert.True(friend.Morale < before - 0.15);
            double low = friend.Morale;
            Run(sim, 100);
            Assert.True(friend.Morale > low);
        }

        [Fact]
        public void SideWithFewerSectorsMassesItsSquads()
        {
            Simulation sim = Create(MatchConfig.Battle32(3));
            foreach (Sector s in sim.World.Sectors)
            {
                s.Owner = 1;
                s.Control = 1.0;
            }
            sim.Step();
            int[] count = new int[3];
            foreach (Squad q in sim.Squads)
            {
                if (q.Side == 0) count[q.SectorIndex]++;
            }
            Assert.True(Math.Max(count[0], Math.Max(count[1], count[2])) >= 4);
        }

        [Fact]
        public void NobodyEntersAnObstacle()
        {
            Simulation sim = Create(MatchConfig.Battle32(4));
            for (int i = 0; i < 3000 && !sim.Finished; i++)
            {
                sim.Step();
                if (i % 10 != 0) continue;
                foreach (Soldier s in sim.Soldiers) Assert.True(!s.Alive || !sim.World.Collides(s.X, s.Y));
            }
        }

        [Fact]
        public void EverySectorIsReachableAndMapIsSymmetric()
        {
            World w = TestField.Create();
            Pathfinder p = new Pathfinder(w);
            foreach (Sector s in w.Sectors)
            {
                int goal = w.NearestFree(s.X, s.Y, 1);
                Assert.True(p.Find(w.CellAt(9, 80), goal, 1).Length > 0);
                Assert.True(p.Find(w.CellAt(231, 80), goal, -1).Length > 0);
            }
            int cells = w.Columns * w.Rows;
            for (int c = 0; c < cells; c++) Assert.True(w.IsFree(c) == w.IsFree(cells - 1 - c));
        }

        [Fact]
        public void LeadershipPassesToSurvivor()
        {
            Simulation sim = Create(MatchConfig.Skirmish10(5));
            Run(sim, 20);
            Squad q = sim.Squads[0];
            int before = q.LeaderId;
            sim.Soldiers[before].Alive = false;
            Run(sim, 20);
            Assert.True(q.LeaderId != before);
            Assert.True(sim.Soldiers[q.LeaderId].Alive);
            Assert.True(sim.Soldiers[q.LeaderId].Role == Role.Leader);
        }

        [Fact]
        public void PlayerCanSwitchBetweenLivingSoldiersOfTheSameSide()
        {
            Simulation sim = Create(MatchConfig.Skirmish10(5));
            Run(sim, 40);
            double x = sim.Soldiers[1].X;
            Assert.True(sim.AssignController(1, 99));
            Assert.Equal(x, sim.Soldiers[1].X);
            Intent wanted = new Intent();
            wanted.MoveX = -1.0;
            Assert.True(sim.Submit(99, 1, wanted));
            Assert.True(!sim.Submit(99, 2, wanted));
            Assert.True(!sim.Submit(Soldier.AiController, 2, wanted));
            Run(sim, 20);
            Assert.True(sim.Soldiers[1].X < x);
            Assert.True(sim.AssignController(3, 99));
            Assert.Equal(Soldier.AiController, sim.Soldiers[1].ControllerId);
            Assert.True(!sim.AssignController(12, 99));
            sim.Soldiers[4].Alive = false;
            Assert.True(!sim.AssignController(4, 99));
        }

        [Fact]
        public void PlayerSeatFollowsTheLivingAndNeverDuplicatesControl()
        {
            Simulation sim = Create(MatchConfig.Skirmish10(5));
            PlayerSeat seat = new PlayerSeat(1, 0);
            Assert.True(seat.Enter(sim));
            int first = seat.SoldierId;
            Assert.True(seat.Next(sim));
            Assert.True(seat.SoldierId != first);
            Assert.Equal(Soldier.AiController, sim.Soldiers[first].ControllerId);
            for (int i = 0; i < 4000 && !sim.Finished; i++)
            {
                sim.Step();
                seat.Update(sim);
                int controlled = 0;
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.ControllerId == 1) controlled++;
                }
                Assert.True(controlled <= 1);
                Assert.True(seat.SoldierId < 0 || sim.Soldiers[seat.SoldierId].Alive);
            }
            seat.Leave(sim);
            foreach (Soldier s in sim.Soldiers) Assert.Equal(Soldier.AiController, s.ControllerId);
        }

        [Fact]
        public void SectorNeedsPresenceAndReinforcementsAreConfigurable()
        {
            MatchConfig config = MatchConfig.Skirmish10(1);
            config.Size1 = 6;
            config.Reinforcements0 = 3;
            Simulation sim = Create(config);
            Assert.Equal(16, sim.Soldiers.Length);
            Assert.Equal(3, sim.Reinforcements[0]);
            foreach (Soldier s in sim.Soldiers) s.Alive = false;
            sim.Soldiers[0].Alive = true;
            sim.Soldiers[0].X = 120;
            sim.Soldiers[0].Y = 80;
            SectorControlRule rule = new SectorControlRule();
            for (int i = 0; i < 400; i++) rule.Tick(sim);
            Assert.Equal(-1, sim.World.Sectors[1].Owner);
            for (int i = 0; i < 500; i++) rule.Tick(sim);
            Assert.Equal(0, sim.World.Sectors[1].Owner);
            Assert.Equal(-1, sim.World.Sectors[0].Owner);
        }

        private static Simulation Duel(int controller)
        {
            MatchConfig c = new MatchConfig();
            c.Size0 = 1;
            c.Size1 = 1;
            Simulation sim = new Simulation(TestField.Create(), c, new Rule[0]);
            sim.AssignController(0, controller);
            sim.AssignController(1, 9);
            return sim;
        }

        [Fact]
        public void BandagingTakesFourSecondsAndStopsAtSeventy()
        {
            Simulation sim = Duel(1);
            Soldier me = sim.Soldiers[0];
            Intent bandage = new Intent { Bandage = true };
            double x = me.X;
            me.Health = 60.0;
            Assert.True(sim.Submit(1, me.Id, bandage));
            sim.Step();
            Assert.Equal(0, me.BandageProgress);

            me.Health = 35.0;
            for (int i = 0; i < Soldier.BandageDuration - 1; i++) sim.Step();
            Assert.Equal(35.0, me.Health);
            Assert.Equal(Soldier.BandageDuration - 1, me.BandageProgress);

            sim.Step();
            Assert.Equal(70.0, me.Health);
            Assert.Equal(x, me.X);
            Assert.Equal(0, me.BandageProgress);
            Assert.Single(sim.Events, e => e.Type == GameEvent.Bandaged && e.A == me.Id);
            sim.Step();
            Assert.Equal(70.0, me.Health);
            Assert.Equal(0, me.BandageProgress);
        }

        [Fact]
        public void MovingOrTakingAHitInterruptsBandaging()
        {
            Simulation sim = Duel(1);
            Soldier me = sim.Soldiers[0];
            me.Health = 40.0;
            Intent bandage = new Intent { Bandage = true };
            sim.Submit(1, me.Id, bandage);
            sim.Step();
            Assert.Equal(1, me.BandageProgress);

            bandage.MoveX = 1.0;
            sim.Submit(1, me.Id, bandage);
            sim.Step();
            Assert.Equal(0, me.BandageProgress);

            bandage.MoveX = 0.0;
            sim.Submit(1, me.Id, bandage);
            for (int i = 0; i < Soldier.BandageDuration - 1; i++) sim.Step();
            me.PendingDamage = 10.0;
            me.PendingFrom = 1;
            sim.Step();
            Assert.Equal(30.0, me.Health);
            Assert.Equal(0, me.BandageProgress);
            Assert.DoesNotContain(sim.Events, e => e.Type == GameEvent.Bandaged);
        }

        [Fact]
        public void BotBandagesDuringASafePauseOnly()
        {
            Simulation sim = Duel(Soldier.AiController);
            Soldier me = sim.Soldiers[0];
            me.Health = 40.0;
            Squad squad = sim.Squads[0];
            squad.RallySlotX[me.Member] = me.X;
            squad.RallySlotY[me.Member] = me.Y;
            sim.Think(me);
            Assert.True(me.Intent.Bandage);

            me.Suppression = 0.8;
            sim.Think(me);
            Assert.False(me.Intent.Bandage);
        }

        /// <summary>Bando 0: un fusilero herido (0) y un sanitario (1) a 1,5 m, en campo abierto. Bando 1: uno inmóvil.</summary>
        private static Simulation Ward(int medicController)
        {
            MatchConfig c = new MatchConfig();
            c.Size0 = 2;
            c.Size1 = 1;
            c.SquadKinds = new int[] { 0, Arsenal.Medic };
            Simulation sim = new Simulation(TestField.Create(), c, new Rule[0]);
            sim.AssignController(0, 2);
            sim.AssignController(1, medicController);
            sim.AssignController(2, 9);
            Soldier patient = sim.Soldiers[0];
            Soldier medic = sim.Soldiers[1];
            patient.X = 20.0;
            patient.Y = 80.0;
            medic.X = 21.5;
            medic.Y = 80.0;
            Assert.False(sim.World.Collides(patient.X, patient.Y));
            Assert.False(sim.World.Collides(medic.X, medic.Y));
            Assert.True(medic.IsMedic);
            patient.Health = 40.0;
            return sim;
        }

        [Fact]
        public void MedicBandagesANearbyMateFasterAndToFullHealth()
        {
            Simulation sim = Ward(1);
            Soldier patient = sim.Soldiers[0];
            Soldier medic = sim.Soldiers[1];
            Assert.True(sim.Submit(1, medic.Id, new Intent { Bandage = true }));
            for (int i = 0; i < Soldier.MedicDuration - 1; i++) sim.Step();
            Assert.Equal(40.0, patient.Health);
            Assert.Equal(patient.Id, medic.BandageTarget);
            Assert.True(Soldier.MedicDuration < Soldier.BandageDuration);
            sim.Step();
            Assert.Equal(Soldier.MedicRecovery, patient.Health);
            Assert.Equal(-1, medic.BandageTarget);
            Assert.Single(sim.Events, e => e.Type == GameEvent.Bandaged && e.A == patient.Id && e.B == medic.Id);
        }

        [Fact]
        public void OnlyMedicsBandageOthersAndNeverEnemiesOrDistantMates()
        {
            // Un fusilero no puede vendar a otro.
            Simulation sim = Ward(1);
            sim.Soldiers[1].Kind = 0;
            sim.Submit(1, 1, new Intent { Bandage = true });
            sim.Step();
            Assert.Equal(0, sim.Soldiers[1].BandageProgress);

            // Compañero lejos y enemigo herido al lado: nada.
            sim = Ward(1);
            Soldier medic = sim.Soldiers[1];
            sim.Soldiers[0].X = medic.X + 6.0;
            Soldier enemy = sim.Soldiers[2];
            enemy.X = medic.X;
            enemy.Y = medic.Y + 1.0;
            enemy.Health = 30.0;
            Assert.False(sim.World.Collides(enemy.X, enemy.Y));
            Assert.Null(sim.Patient(medic));
            sim.Submit(1, medic.Id, new Intent { Bandage = true });
            sim.Step();
            Assert.Equal(0, medic.BandageProgress);

            // El propio sanitario herido se atiende primero a sí mismo, con el vendaje normal.
            sim = Ward(1);
            medic = sim.Soldiers[1];
            medic.Health = 50.0;
            Assert.Same(medic, sim.Patient(medic));
        }

        [Fact]
        public void MovingAwayOrDyingInterruptsTheMedic()
        {
            Simulation sim = Ward(1);
            Soldier patient = sim.Soldiers[0];
            Soldier medic = sim.Soldiers[1];
            sim.Submit(1, medic.Id, new Intent { Bandage = true });
            for (int i = 0; i < 10; i++) sim.Step();
            Assert.Equal(10, medic.BandageProgress);
            patient.X -= 3.0;
            sim.Step();
            Assert.Equal(0, medic.BandageProgress);
            patient.X += 3.0;
            for (int i = 0; i < Soldier.MedicDuration - 1; i++) sim.Step();
            patient.PendingDamage = 100.0;
            patient.PendingFrom = 2;
            sim.Step();
            Assert.False(patient.Alive);
            Assert.DoesNotContain(sim.Events, e => e.Type == GameEvent.Bandaged);
        }

        [Fact]
        public void BotMedicGoesToAWoundedSquadMateAndTreatsHim()
        {
            Simulation sim = Ward(Soldier.AiController);
            Soldier patient = sim.Soldiers[0];
            Soldier medic = sim.Soldiers[1];
            medic.X = patient.X + 10.0;
            Assert.False(sim.World.Collides(medic.X, medic.Y));
            sim.Think(medic);
            Assert.False(medic.Intent.Bandage);
            Assert.Equal("acude a un herido", medic.Mind.Reason);
            Assert.True(medic.Intent.MoveX < 0.0);

            medic.X = patient.X + 1.2;
            sim.Think(medic);
            Assert.True(medic.Intent.Bandage);
            Assert.Equal("atiende a un herido", medic.Mind.Reason);

            // Con fuego encima no acude: primero se protege.
            medic.Suppression = 0.8;
            sim.Think(medic);
            Assert.False(medic.Intent.Bandage);

            // Un herido leve no le hace dejar su puesto.
            medic.Suppression = 0.0;
            patient.Health = 75.0;
            sim.Think(medic);
            Assert.False(medic.Intent.Bandage);
            Assert.NotEqual("acude a un herido", medic.Mind.Reason);
        }

        /// <summary>Uno de asalto (bando 0, controlado) contra uno quieto (bando 1). Ambos lejos de todo.</summary>
        private static Simulation Bomber()
        {
            MatchConfig c = new MatchConfig();
            c.Size0 = 1;
            c.Size1 = 1;
            c.SquadKinds = new int[] { Arsenal.Assault };
            Simulation sim = new Simulation(TestField.Create(), c, new Rule[0]);
            sim.AssignController(0, 1);
            sim.AssignController(1, 9);
            Soldier me = sim.Soldiers[0];
            Soldier foe = sim.Soldiers[1];
            me.X = 20.0;
            me.Y = 80.0;
            me.LookX = 1.0;
            me.LookY = 0.0;
            foe.X = 32.0;
            foe.Y = 80.0;
            Assert.False(sim.World.Collides(me.X, me.Y));
            Assert.False(sim.World.Collides(foe.X, foe.Y));
            Assert.True(sim.World.LineOfSight(me.X, me.Y, foe.X, foe.Y));
            return sim;
        }

        /// <summary>Pide el lanzamiento y espera a que la granada salga de la mano.</summary>
        private static void Wind(Simulation sim)
        {
            for (int i = 0; i <= Simulation.WindupTicks; i++) sim.Step();
        }

        private static Intent Throw(double distance)
        {
            return new Intent { Throw = true, ThrowDistance = distance, LookX = 1.0, LookY = 0.0 };
        }

        [Fact]
        public void GrenadeFliesLandsAndExplodesAfterTheFuse()
        {
            Simulation sim = Bomber();
            Soldier me = sim.Soldiers[0];
            Soldier foe = sim.Soldiers[1];
            Assert.Equal(Grenade.PerLife, me.Grenades);
            Assert.True(sim.Submit(1, me.Id, Throw(12.0)));
            // Primero el gesto: la granada sale unas décimas después.
            sim.Step();
            Assert.Empty(sim.Grenades);
            for (int i = 0; i < Simulation.WindupTicks; i++) sim.Step();
            Grenade g = Assert.Single(sim.Grenades);
            Assert.Equal(32.0, g.X, 6);
            Assert.Equal(80.0, g.Y, 6);
            Assert.Equal(Grenade.PerLife - 1, me.Grenades);
            Assert.Single(sim.Events, e => e.Type == GameEvent.GrenadeThrown && e.A == me.Id);
            Assert.True(g.LandTick < g.ExplodeTick);

            sim.Submit(1, me.Id, new Intent { LookX = 1.0 });
            while (sim.Grenades.Count > 0) sim.Step();
            Assert.Equal(g.ExplodeTick + 1, sim.Tick);
            Assert.Single(sim.Events, e => e.Type == GameEvent.Explosion && e.A == me.Id);
            Assert.False(foe.Alive);
            Assert.Equal(1, me.Kills);
            // El que la lanzó está a 12 m: fuera del radio.
            Assert.Equal(100.0, me.Health);
        }

        [Fact]
        public void GrenadeDamageFallsWithDistanceAndTheMedicCarriesNone()
        {
            Assert.Equal(Grenade.MaxDamage, Grenade.DamageAt(1.0));
            Assert.True(Grenade.DamageAt(4.0) < Grenade.MaxDamage);
            Assert.True(Grenade.DamageAt(4.0) > Grenade.DamageAt(6.0));
            Assert.Equal(0.0, Grenade.DamageAt(Grenade.Radius));

            Simulation sim = Bomber();
            Soldier me = sim.Soldiers[0];
            Soldier foe = sim.Soldiers[1];
            foe.X = 36.5;
            Assert.False(sim.World.Collides(foe.X, foe.Y));
            sim.Submit(1, me.Id, Throw(12.0));
            Wind(sim);
            sim.Submit(1, me.Id, new Intent { LookX = 1.0 });
            while (sim.Grenades.Count > 0) sim.Step();
            Assert.True(foe.Alive);
            Assert.Equal(100.0 - Grenade.DamageAt(4.5), foe.Health, 6);

            // El fusilero lleva una granada; el sanitario, ninguna.
            MatchConfig c = new MatchConfig();
            c.Size0 = 2;
            c.Size1 = 1;
            c.SquadKinds = new int[] { 0, Arsenal.Medic };
            Simulation other = new Simulation(TestField.Create(), c, new Rule[0]);
            Assert.Equal(1, other.Soldiers[0].Grenades);
            Assert.Equal(0, other.Soldiers[1].Grenades);
            other.AssignController(1, 1);
            other.Submit(1, 1, Throw(10.0));
            other.Step();
            Assert.Empty(other.Grenades);
        }

        [Fact]
        public void TwoGrenadesPerLifeWithAPauseBetweenThrows()
        {
            Simulation sim = Bomber();
            Soldier me = sim.Soldiers[0];
            sim.Submit(1, me.Id, Throw(20.0));
            Wind(sim);
            sim.Submit(1, me.Id, Throw(20.0));
            sim.Step();
            Assert.Single(sim.Grenades);
            for (int i = 0; i < Grenade.CooldownTicks + Simulation.WindupTicks; i++)
            {
                sim.Submit(1, me.Id, Throw(25.0));
                sim.Step();
            }
            Assert.Equal(0, me.Grenades);
            Assert.Equal(2, sim.Metrics.GrenadesThrown);
            sim.Submit(1, me.Id, Throw(25.0));
            for (int i = 0; i < Grenade.CooldownTicks + 1; i++) sim.Step();
            Assert.Equal(2, sim.Metrics.GrenadesThrown);
        }

        [Fact]
        public void TallWallsStopTheThrowAndShieldTheBlast()
        {
            // El muro alto del campo de pruebas en x 36-38, y 60-72.
            Simulation sim = Bomber();
            Soldier me = sim.Soldiers[0];
            Soldier foe = sim.Soldiers[1];
            Assert.True(sim.World.Collides(37.0, 66.0));
            me.X = 30.0;
            me.Y = 66.0;
            foe.X = 40.0;
            foe.Y = 66.0;
            Assert.False(sim.World.Collides(foe.X, foe.Y));
            sim.Submit(1, me.Id, Throw(10.0));
            Wind(sim);
            Grenade g = Assert.Single(sim.Grenades);
            Assert.True(g.X < 36.0, "la granada atraviesa el muro");
            // Me aparto de donde cae; el enemigo está al otro lado del muro.
            me.X = 20.0;
            sim.Submit(1, me.Id, new Intent { LookX = 1.0 });
            while (sim.Grenades.Count > 0) sim.Step();
            Assert.Equal(100.0, foe.Health);
            Assert.True(foe.Suppression == 0.0);
        }

        [Fact]
        public void OwnGrenadeHurtsButNeverCountsAsAKill()
        {
            MatchConfig c = new MatchConfig();
            c.Size0 = 2;
            c.Size1 = 1;
            c.SquadKinds = new int[] { Arsenal.Assault, 0 };
            Simulation sim = new Simulation(TestField.Create(), c, new Rule[0]);
            sim.AssignController(0, 1);
            sim.AssignController(1, 2);
            sim.AssignController(2, 9);
            Soldier me = sim.Soldiers[0];
            Soldier mate = sim.Soldiers[1];
            me.X = 20.0;
            me.Y = 80.0;
            mate.X = 28.0;
            mate.Y = 80.0;
            sim.Submit(1, me.Id, Throw(8.0));
            Wind(sim);
            sim.Submit(1, me.Id, new Intent { LookX = 1.0 });
            while (sim.Grenades.Count > 0) sim.Step();
            Assert.False(mate.Alive);
            Assert.Equal(0, me.Kills);
        }

        [Fact]
        public void BotThrowsOnlyAtAKnownEnemyInCoverAndNeverNearFriends()
        {
            MatchConfig c = new MatchConfig();
            c.Size0 = 2;
            c.Size1 = 1;
            c.SquadKinds = new int[] { Arsenal.Assault, 0 };
            Simulation sim = new Simulation(TestField.Create(), c, new Rule[0]);
            sim.AssignController(1, 2);
            sim.AssignController(2, 9);
            Soldier me = sim.Soldiers[0];
            Soldier mate = sim.Soldiers[1];
            Soldier foe = sim.Soldiers[2];
            // Parapeto bajo del campo de pruebas en x 34-42, y 24-26: el enemigo, detrás.
            foe.X = 38.0;
            foe.Y = 27.0;
            foe.Crouched = true;
            me.X = 38.0;
            me.Y = 10.0;
            mate.X = 20.0;
            mate.Y = 10.0;
            Assert.False(sim.World.Collides(foe.X, foe.Y));
            Assert.False(sim.World.Collides(me.X, me.Y));
            Assert.True(sim.World.CoverAgainst(foe.X, foe.Y, me.X, me.Y) > 0);
            Assert.True(sim.World.LineOfSight(me.X, me.Y, foe.X, foe.Y));
            me.LookX = 0.0;
            me.LookY = 1.0;

            // Sin saber nada del enemigo, no lanza.
            sim.Think(me);
            Assert.False(me.Intent.Throw);

            // Lo vio asomarse hace un momento: sabe dónde está y lanza allí.
            int tick = sim.Tick;
            me.Knowledge.X[0] = foe.X;
            me.Knowledge.Y[0] = foe.Y;
            me.Knowledge.Tick[0] = tick;
            me.Knowledge.Confidence[0] = 1.0;
            me.Knowledge.Visible[0] = true;
            me.Knowledge.SeenSince[0] = tick - 100;
            sim.Think(me);
            Assert.True(me.Intent.Throw, me.Mind.Reason);
            Assert.Equal("lanza una granada", me.Mind.Reason);

            // Con un compañero junto al enemigo, no.
            mate.X = 34.0;
            mate.Y = 22.0;
            sim.Think(me);
            Assert.False(me.Intent.Throw);
        }

        [Fact]
        public void MagazineEmptiesAndReloadTakesTime()
        {
            Simulation sim = Duel(1);
            Soldier me = sim.Soldiers[0];
            Intent i = new Intent();
            i.LookX = -1.0;
            i.Fire = true;
            int size = me.MagazineSize();
            while (me.Rounds > 0)
            {
                sim.Submit(1, 0, i);
                sim.Step();
            }
            Assert.Equal(size, sim.Metrics.Shots);
            int start = sim.Tick;
            while (sim.Metrics.Shots == size)
            {
                sim.Submit(1, 0, i);
                sim.Step();
                Assert.True(sim.Tick < start + 400);
            }
            Assert.True(sim.Tick - start >= 60);
        }

        private static int HitsOfSixty(bool aim)
        {
            Simulation sim = Duel(1);
            Soldier me = sim.Soldiers[0];
            Soldier other = sim.Soldiers[1];
            Intent i = new Intent();
            i.Aim = aim;
            i.Fire = true;
            while (sim.Metrics.Shots < 60)
            {
                me.X = 20.0;
                me.Y = 80.0;
                other.X = 45.0;
                other.Y = 80.0;
                other.Health = 1000000.0;
                me.Rounds = 5;
                sim.Submit(1, 0, i);
                sim.Step();
            }
            return sim.Metrics.Hits;
        }

        [Fact]
        public void AimingMakesShotsMoreAccurate()
        {
            Assert.True(new World(100, 100, new Obstacle[0], new Sector[0]).LineOfSight(20, 80, 45, 80));
            int hip = HitsOfSixty(false);
            int aimed = HitsOfSixty(true);
            Assert.True(aimed >= 50, "apuntando acierta " + aimed);
            Assert.True(hip < aimed * 3 / 4, "sin apuntar acierta " + hip);
        }

        [Fact]
        public void SeatHonoursSquadClassAndWaitAfterFalling()
        {
            MatchConfig c = MatchConfig.Battle32(3);
            Simulation sim = new Simulation(TestField.Create(), c, c.Conquest());
            PlayerSeat seat = new PlayerSeat(1, 0);
            seat.WantedSquad = 2;
            seat.WantedKind = 1;
            seat.RespawnDelay = 40;
            Assert.True(seat.Enter(sim));
            Soldier first = sim.Soldiers[seat.SoldierId];
            Assert.Equal(2, first.SquadIndex);
            Assert.Equal(1, first.Kind);
            first.PendingDamage = 1000.0;
            first.PendingFrom = 40;
            sim.Step();
            seat.Update(sim);
            Assert.Equal(-1, seat.SoldierId);
            int waited = 0;
            while (seat.SoldierId < 0 && waited < 200)
            {
                sim.Step();
                seat.Update(sim);
                waited++;
            }
            Assert.True(waited >= 39 && waited <= 41, "espera " + waited);
            // No queda otro de apoyo en la escuadra: se respeta la escuadra antes que la clase.
            Assert.Equal(2, sim.Soldiers[seat.SoldierId].SquadIndex);
        }

        [Fact]
        public void AutomaticRespawnPrefersAHealthySoldierWithTheSameRoleAndSquad()
        {
            Simulation sim = Create(MatchConfig.Battle32(3));
            PlayerSeat seat = new PlayerSeat(1, 0) { WantedSquad = 0, WantedLeader = false, RespawnDelay = 2 };
            Assert.True(seat.Enter(sim));
            Soldier fallen = sim.Soldiers[seat.SoldierId];
            Soldier injured = sim.Soldiers.First(s => s.Id > fallen.Id && s.Side == 0 && s.SquadIndex == 0 && s.Role != Role.Leader);
            injured.Health = 10.0;
            fallen.PendingDamage = 1000.0;
            fallen.PendingFrom = sim.SideSize(0);
            for (int tick = 0; tick < 3; tick++)
            {
                sim.Step();
                seat.Update(sim);
            }
            Assert.True(seat.SoldierId >= 0);
            Soldier replacement = sim.Soldiers[seat.SoldierId];
            Assert.Equal(0, replacement.SquadIndex);
            Assert.NotEqual(Role.Leader, replacement.Role);
            Assert.Equal(100.0, replacement.Health);
        }

        [Fact]
        public void SeatCanDeployAsLeaderWithoutChoosingASquad()
        {
            MatchConfig config = MatchConfig.Battle32(3);
            Simulation sim = new Simulation(TestField.Create(), config, config.Conquest());
            PlayerSeat seat = new PlayerSeat(1, 0) { WantedLeader = true, WantedKind = 1 };

            Assert.True(seat.Enter(sim));
            Soldier leader = sim.Soldiers[seat.SoldierId];
            Assert.Equal(Role.Leader, leader.Role);
            Assert.Equal(0, leader.Side);
            Assert.Equal("", sim.OrderSquad(1, leader.Id, Simulation.OrderFollow, -1));

            Assert.True(seat.Next(sim));
            Soldier next = sim.Soldiers[seat.SoldierId];
            Assert.Equal(leader.SquadIndex, next.SquadIndex);
            Assert.Equal(1, next.Kind);
            Assert.NotEqual(Role.Leader, next.Role);
        }

        [Fact]
        public void SeatFallsBackWhenAllLeadersAreOccupied()
        {
            MatchConfig config = MatchConfig.Battle32(3);
            Simulation sim = new Simulation(TestField.Create(), config, config.Conquest());
            foreach (Squad squad in sim.Squads)
            {
                if (squad.Side == 0) Assert.True(sim.AssignController(squad.LeaderId, 100 + squad.Index));
            }
            PlayerSeat seat = new PlayerSeat(1, 0) { WantedLeader = true, WantedSquad = 1, WantedKind = 1 };

            Assert.True(seat.Enter(sim));
            Soldier fallback = sim.Soldiers[seat.SoldierId];
            Assert.NotEqual(Role.Leader, fallback.Role);
            Assert.Equal(1, fallback.SquadIndex);
            Assert.Equal(1, fallback.Kind);
        }

        [Fact]
        public void SeatRespectsNewRoleOnRespawnAndExplicitChoiceWhenTaking()
        {
            MatchConfig config = MatchConfig.Battle32(3);
            Simulation sim = new Simulation(TestField.Create(), config, config.Conquest());
            PlayerSeat seat = new PlayerSeat(1, 0) { WantedLeader = false, WantedKind = 0 };
            int leader = sim.Squads[0].LeaderId;
            Assert.True(seat.Enter(sim));
            Assert.NotEqual(Role.Leader, sim.Soldiers[seat.SoldierId].Role);

            // Una selección manual puede ocupar la jefatura aunque la preferencia sea Fila.
            Assert.True(seat.Take(sim, leader));
            Assert.Equal(leader, seat.SoldierId);
            Assert.False(seat.Take(sim, -1));

            // Se cambia la preferencia estando desplegado. Al caer, busca otro jefe disponible.
            seat.WantedLeader = true;
            sim.Soldiers[leader].Alive = false;
            seat.Update(sim);
            Assert.NotEqual(leader, seat.SoldierId);
            Assert.Equal(Role.Leader, sim.Soldiers[seat.SoldierId].Role);
        }

        [Fact]
        public void SquadObeysItsPlayerLeaderAndReturnsToThePlan()
        {
            MatchConfig c = MatchConfig.Battle32(5);
            Simulation sim = new Simulation(TestField.Create(), c, c.Conquest());
            Squad squad = sim.Squads[2];
            int leader = squad.LeaderId;
            int other = squad.Members[3].Id;
            Assert.NotEqual("", sim.OrderSquad(1, leader, Simulation.OrderSector, 0));
            sim.AssignController(other, 1);
            Assert.Equal("solo el jefe puede dar órdenes", sim.OrderSquad(1, other, Simulation.OrderSector, 0));
            sim.AssignController(leader, 1);
            for (int i = 0; i < 20; i++) sim.Step();
            Assert.Equal("", sim.OrderSquad(1, leader, Simulation.OrderSector, 2));
            for (int i = 0; i < 150; i++) sim.Step();
            Assert.Equal(2, squad.SectorIndex);
            Assert.Equal("", sim.OrderSquad(1, leader, Simulation.OrderFollow, -1));
            // El jefe se queda quieto y los suyos vuelven con él.
            for (int i = 0; i < 300 && sim.Soldiers[leader].Alive; i++)
            {
                sim.Soldiers[leader].Health = 100.0;
                sim.Step();
            }
            int near = 0;
            foreach (Soldier s in squad.Members)
            {
                double dx = s.X - sim.Soldiers[leader].X;
                double dy = s.Y - sim.Soldiers[leader].Y;
                if (s.Alive && dx * dx + dy * dy < 20.0 * 20.0) near++;
            }
            Assert.True(near >= 3, "cerca del jefe: " + near);
            Assert.Equal("", sim.OrderSquad(1, leader, Simulation.OrderCancel, -1));
            Assert.False(squad.Following);
            for (int i = 0; i < 5; i++) sim.Step();
            Assert.True(squad.SectorIndex >= 0);
        }
    }
}
