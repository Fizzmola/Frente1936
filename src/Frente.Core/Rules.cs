using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Pieza de reglas. Un modo de juego es una lista de piezas.</summary>
    public abstract class Rule
    {
        public abstract void Tick(Simulation sim);

        /// <summary>Se llama una vez, antes del primer paso.</summary>
        public virtual void Begin(Simulation sim)
        {
        }

        /// <summary>Solo lo necesitan las reglas con memoria propia.</summary>
        public virtual void Sync(StateCodec c)
        {
        }
    }

    /// <summary>Dominio de sectores simultáneos según quién tiene más gente dentro.</summary>
    public sealed class SectorControlRule : Rule
    {
        private const double FullAdvantage = 4.0;
        private const double Rate = 0.005;

        public override void Tick(Simulation sim)
        {
            for (int i = 0; i < sim.World.Sectors.Length; i++)
            {
                Sector sector = sim.World.Sectors[i];
                if (!sector.Active) continue;
                int difference = 0;
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.Alive && !s.Surrendered && sector.Contains(s.X, s.Y)) difference += s.Side == 0 ? -1 : 1;
                }
                if (difference == 0) continue;
                double push = Math.Max(-FullAdvantage, Math.Min(FullAdvantage, difference)) / FullAdvantage;
                sector.Control = Math.Max(-1.0, Math.Min(1.0, sector.Control + push * Rate));
                int before = sector.Owner;
                if (sector.Control <= -1.0) sector.Owner = 0;
                else if (sector.Control >= 1.0) sector.Owner = 1;
                else if (before == 0 && sector.Control >= 0.0) sector.Owner = -1;
                else if (before == 1 && sector.Control <= 0.0) sector.Owner = -1;
                if (sector.Owner != before) sim.SectorChanged(i, before, sector.Owner);
            }
        }
    }

    /// <summary>Reapariciones en oleadas mientras queden refuerzos.</summary>
    public sealed class ReinforcementRule : Rule
    {
        private const int WaveTicks = 240;

        public override void Tick(Simulation sim)
        {
            if (sim.Tick % WaveTicks != 0) return;
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Alive || sim.Tick < s.RespawnTick || sim.Reinforcements[s.Side] <= 0) continue;
                sim.Reinforcements[s.Side]--;
                sim.Spawn(s);
                if (!sim.DeployInTank(s) && !sim.JoinRally(s) && sim.ForwardSpawn) sim.Advance(s);
            }
        }
    }

    /// <summary>
    /// El bando con menos sectores pierde refuerzos, tanto más deprisa cuanto mayor es la desventaja y el tamaño de la
    /// batalla: con 32 por bando, de 6 por minuto con un tercio de ventaja a 18 con todo el mapa en manos enemigas.
    /// Recuperar terreno lo frena enseguida: perder el mapa se paga, pero tiene remedio.
    /// </summary>
    public sealed class BleedRule : Rule
    {
        private const int BleedTicks = 10 * Simulation.TicksPerSecond;

        public override void Tick(Simulation sim)
        {
            if (sim.Tick % BleedTicks != 0) return;
            int difference = sim.SectorsOwned(0) - sim.SectorsOwned(1);
            if (difference == 0) return;
            int behind = difference > 0 ? 1 : 0;
            double lead = Math.Abs(difference) / (double)sim.World.Sectors.Length;
            int loss = Math.Max(1, (int)Math.Round(lead * sim.SideSize(behind) / 12.0));
            sim.Reinforcements[behind] = Math.Max(0, sim.Reinforcements[behind] - loss);
        }
    }

    /// <summary>Termina por agotamiento de un bando o por tiempo.</summary>
    public sealed class VictoryRule : Rule
    {
        private readonly int limit;

        public VictoryRule(int limitTicks)
        {
            limit = limitTicks;
        }

        public override void Tick(Simulation sim)
        {
            bool out0 = sim.Reinforcements[0] <= 0 && sim.AliveCount(0) == 0;
            bool out1 = sim.Reinforcements[1] <= 0 && sim.AliveCount(1) == 0;
            if (out0 || out1)
            {
                sim.Finish(out0 && out1 ? -1 : out0 ? 1 : 0, "sin combatientes ni refuerzos");
                return;
            }
            if (sim.Tick < limit) return;
            int a = Score(sim, 0);
            int b = Score(sim, 1);
            sim.Finish(a == b ? -1 : a > b ? 0 : 1, "fin del tiempo");
        }

        /// <summary>Al acabar el tiempo cuentan las fuerzas que quedan y el terreno: el mapa entero vale una dotación completa.</summary>
        private static int Score(Simulation sim, int side)
        {
            return sim.Reinforcements[side] + sim.AliveCount(side) + sim.SectorsOwned(side) * sim.SideSize(side) / Math.Max(1, sim.World.Sectors.Length);
        }
    }

    /// <summary>
    /// Ofensiva por fases. El atacante toma los sectores de cada fase; lo tomado queda asegurado
    /// y el frente avanza. El defensor gana si agota el tiempo o las fuerzas del atacante.
    /// Con una sola fase es el modo Asalto.
    /// </summary>
    public sealed class OffensiveRule : Rule
    {
        public readonly int Attacker;
        public readonly Phase[] Phases;
        public int Current;
        public int Deadline;
        private readonly int phaseTicks;
        /// <summary>Tiempo que el atacante debe mantener un sector para asegurarlo.</summary>
        private const int SecureTicks = 45 * Simulation.TicksPerSecond;
        private int[] held = new int[0];

        /// <summary>Tiempo que el atacante debe mantener cada objetivo de la fase antes de avanzar; 0, en cuanto lo toma.</summary>
        private readonly int holdTicks;

        public OffensiveRule(int attacker, Phase[] phases, int ticksPerPhase) : this(attacker, phases, ticksPerPhase, 0)
        {
        }

        public OffensiveRule(int attacker, Phase[] phases, int ticksPerPhase, int holdTicks)
        {
            Attacker = attacker;
            Phases = phases;
            phaseTicks = ticksPerPhase;
            this.holdTicks = holdTicks;
        }

        public override void Begin(Simulation sim)
        {
            held = new int[sim.World.Sectors.Length];
            sim.Offensive = this;
            sim.SetAttacker(Attacker);
            foreach (Sector s in sim.World.Sectors)
            {
                s.Owner = 1 - Attacker;
                s.Control = Attacker == 0 ? 1.0 : -1.0;
            }
            Enter(sim, 0);
        }

        private void Enter(Simulation sim, int phase)
        {
            Current = phase;
            Deadline = sim.Tick + phaseTicks;
            for (int i = 0; i < sim.World.Sectors.Length; i++)
            {
                bool active = false;
                foreach (int index in Phases[phase].Sectors)
                {
                    if (index == i) active = true;
                }
                sim.World.Sectors[i].Active = active;
            }
            sim.World.BaseX[0] = Phases[phase].Base0;
            sim.World.BaseX[1] = Phases[phase].Base1;
            sim.Replan();
        }

        public override void Tick(Simulation sim)
        {
            bool taken = true;
            foreach (int index in Phases[Current].Sectors)
            {
                Sector s = sim.World.Sectors[index];
                if (s.Owner != Attacker) taken = false;
                if (!s.Active) continue;
                held[index] = s.Owner == Attacker && Math.Abs(s.Control) > 0.98 ? held[index] + 1 : 0;
                // Con 'hold', la fase solo avanza si el objetivo se ha sostenido ese tiempo (o ya está asegurado).
                if (held[index] < holdTicks) taken = false;
                if (held[index] < SecureTicks) continue;
                // Asegurado: el defensor ya no puede recuperarlo.
                s.Active = false;
                sim.SectorSecured(index);
            }
            // Orden fijo: primero la captura y después el agotamiento o el reloj.
            if (taken)
            {
                if (Current + 1 >= Phases.Length)
                {
                    sim.Finish(Attacker, "objetivos tomados");
                    return;
                }
                // Cada avance devuelve parte de las fuerzas al atacante.
                sim.Reinforcements[Attacker] += sim.SideSize(Attacker);
                Enter(sim, Current + 1);
                sim.PhaseChanged(Current);
                return;
            }
            if (sim.Reinforcements[Attacker] <= 0 && sim.AliveCount(Attacker) == 0)
            {
                sim.Finish(1 - Attacker, "ataque agotado");
                return;
            }
            if (sim.Tick < Deadline) return;
            bool disputed = false;
            foreach (int index in Phases[Current].Sectors)
            {
                Sector s = sim.World.Sectors[index];
                if (!s.Active) continue;
                // Prórroga mientras el objetivo siga en disputa, con tope de un minuto.
                if (s.Owner != 1 - Attacker || Math.Abs(s.Control) < 0.98) disputed = true;
            }
            if (disputed && sim.Tick < Deadline + 60 * Simulation.TicksPerSecond) return;
            sim.Finish(1 - Attacker, "la defensa resiste hasta el final");
        }

        public override void Sync(StateCodec c)
        {
            Current = c.Whole(Current);
            Deadline = c.Whole(Deadline);
            c.Wholes(held);
        }
    }

    /// <summary>Ajustes de una partida. Los presets son valores de partida, no límites.</summary>
    public sealed class MatchConfig
    {
        public string Name = "Personalizada";
        public long Seed = 1;
        public int Size0 = 10;
        public int Size1 = 10;
        public int Reinforcements0 = 60;
        public int Reinforcements1 = 60;
        /// <summary>En una ofensiva, minutos por fase.</summary>
        public int MaxMinutes = 20;
        /// <summary>En una ofensiva, segundos que hay que sostener cada objetivo para pasar de fase (0: al tomarlo).</summary>
        public int PhaseHoldSeconds;
        /// <summary>P1 · Era. En una ofensiva, escuadras del defensor que empiezan dentro del primer objetivo.</summary>
        public int Garrison;
        public bool Offensive;
        /// <summary>Campo de entrenamiento: el bando 1 son blancos que no se mueven ni disparan y reaparecen.</summary>
        public bool Training;
        public int Attacker;
        public Arsenal Arsenal = new Arsenal();
        /// <summary>Clase de cada puesto de la escuadra; el primero la manda.</summary>
        public int[] SquadKinds = new int[] { 0, 1, 0, 2, Arsenal.Medic, 0 };
        public int SquadSize = 6;
        public bool FieldKits;
        /// <summary>Los refuerzos entran por el sector propio más cercano al frente que esté tranquilo, no por la base.</summary>
        public bool ForwardSpawn;
        /// <summary>Mapa v2 (orden 'v2'): las mecánicas de Simulation.Moderno. Climate, uno de Weather (orden 'clima').</summary>
        public bool Modern;
        public int Climate;
        public readonly List<int[]> SquadVariants = new List<int[]>();

        /// <summary>Cada bando cuenta con una escuadra de armas pesadas (orden 'pesadas'), desde 32 soldados.</summary>
        public bool HeavySquad;
        public const int HeavySquadSize = 3;
        public const int HeavyFrom = 32;
        /// <summary>El especialista y los dos fusileros que le cubren.</summary>
        public static readonly int[] HeavyKinds = { Arsenal.Heavy, 0, 0 };

        public bool HasHeavy(int size)
        {
            return HeavySquad && size >= HeavyFrom;
        }

        /// <summary>Escuadras de un bando con esos soldados, incluida la de armas pesadas.</summary>
        public int SquadCount(int size)
        {
            if (HasHeavy(size)) return (size - HeavySquadSize + SquadSize - 1) / SquadSize + 1;
            return (size + SquadSize - 1) / SquadSize;
        }

        public int[] SquadComposition(int squad)
        {
            int pattern = squad % (SquadVariants.Count + 1);
            return pattern == 0 ? SquadKinds : SquadVariants[pattern - 1];
        }
        /// <summary>Solo para mostrar. La lógica usa 0 y 1.</summary>
        public readonly string[] SideNames = new string[] { "Azul", "Rojo" };
        /// <summary>Puntería de los bots enemigos del jugador: 0 recluta, 1 veterano, 2 élite.
        /// Solo cambia el error de su mano; nunca les da información que no tengan.</summary>
        public int Difficulty = 1;
        /// <summary>Bando del jugador, o -1 si solo hay bots: entonces la dificultad no se aplica.</summary>
        public int HumanSide = -1;

        public static MatchConfig Skirmish10(long seed)
        {
            MatchConfig c = new MatchConfig();
            c.Name = "Prototipo 10 contra 10";
            c.Seed = seed;
            return c;
        }

        public static MatchConfig Battle32(long seed)
        {
            MatchConfig c = new MatchConfig();
            c.Name = "Batalla 32 contra 32";
            c.Seed = seed;
            c.Size0 = 32;
            c.Size1 = 32;
            c.Reinforcements0 = 200;
            c.Reinforcements1 = 200;
            return c;
        }

        /// <summary>Entrenamiento: sin sectores que ganar; solo reaparecen los blancos y acaba el tiempo.</summary>
        public Rule[] Drill()
        {
            return new Rule[] { new ReinforcementRule(), new VictoryRule(MaxMinutes * 60 * Simulation.TicksPerSecond) };
        }

        public Rule[] Conquest()
        {
            return new Rule[] {
                new SectorControlRule(), new ReinforcementRule(), new BleedRule(),
                new VictoryRule(MaxMinutes * 60 * Simulation.TicksPerSecond)
            };
        }
    }
}
