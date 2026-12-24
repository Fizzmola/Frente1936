using System;
using System.Collections.Generic;

namespace Frente.Core
{
    public sealed class GameEvent
    {
        public const int Death = 1;
        public const int SectorChange = 2;
        public const int Shot = 3;
        public const int PhaseChange = 4;
        /// <summary>A: alcanzado. B: quien dispara.</summary>
        public const int Hit = 5;
        public const int Reload = 6;
        public const int Secured = 7;
        /// <summary>A: soldado vendado; B: sanitario que lo vendó, o -1 si se vendó él.</summary>
        public const int Bandaged = 8;
        /// <summary>A: quien lanza; posición: donde caerá la granada.</summary>
        public const int GrenadeThrown = 9;
        /// <summary>A: quien la lanzó; posición: donde estalla.</summary>
        public const int Explosion = 10;
        /// <summary>A: quien la dañó (B = índice de la barricada); posición: centro de la barricada. Sigue en pie.</summary>
        public const int BarricadeHit = 11;
        /// <summary>A: quien la rompió (B = índice); posición: centro. Ya no bloquea.</summary>
        public const int BarricadeBroken = 12;
        /// <summary>A: quien la rehízo (B = índice); posición: centro. Vuelve a bloquear.</summary>
        public const int BarricadeRebuilt = 13;
        /// <summary>A: soldado; B: camión. Posición: la del soldado.</summary>
        public const int Mounted = 14;
        public const int Dismounted = 15;
        /// <summary>A: escuadra; B: 1 si se cortó antes de llegar, 0 si llegó al desembarco. Posición: centro de la escuadra.</summary>
        public const int TransportEnded = 16;
        /// <summary>F03-032. A: soldado; B: arma que queda en la mano (0 larga, 1 pistola).</summary>
        public const int WeaponSwitch = 17;
        /// <summary>F03-034. A: Ingeniero; B: anclaje de sacos. Posición: centro de los sacos.</summary>
        public const int SandbagsBuilt = 18;
        public const int Revived = 19;
        /// <summary>Revisión 5: un Apoyo deja una caja de munición (A el Apoyo) o reparte un cargador (A quien lo recibe, B el Apoyo).</summary>
        public const int AmmoBoxPlaced = 20;
        public const int Resupplied = 21;
        /// <summary>Revisión 5: A el enemigo marcado, B quien lo marca.</summary>
        public const int Spotted = 22;
        /// <summary>Revisión 5: un muro o valla cambia de estado (A quien lo causó, B índice) o un Ingeniero lo rehace (A él, B índice).</summary>
        public const int StructureChanged = 23;
        public const int StructureRepaired = 24;
        /// <summary>A: caído de un tiro en la cabeza (no se puede reanimar); B: quien disparó.</summary>
        public const int Headshot = 25;
        /// <summary>A monta (B 1) o desmonta (B 0) su arma pesada.</summary>
        public const int GunDeploy = 26;
        /// <summary>A dispara el mortero; B, tick en que cae; X, Y, dónde.</summary>
        public const int MortarFired = 27;
        /// <summary>A suelta un chorro de lanzallamas que llega hasta X, Y.</summary>
        public const int FlameShot = 28;
        /// <summary>A se ha entregado y queda fuera de combate.</summary>
        public const int Surrendered = 29;
        /// <summary>A: quien da la voz de alarma al sorprender a un adversario.</summary>
        public const int Alarm = 30;
        /// <summary>A da un culatazo; B, a quién alcanza, o -1 al aire.</summary>
        public const int Melee = 31;
        /// <summary>Una alambrada queda abierta (B, índice) por obra de A.</summary>
        public const int WireCut = 32;
        /// <summary>A, el jefe que toca el silbato: su bando (B) sale a la carga.</summary>
        public const int Whistle = 33;
        /// <summary>Un tiro de A rebota en la chapa del vehículo B; o B queda destruido por obra de A.</summary>
        public const int ArmorHit = 34;
        public const int ArmorDestroyed = 35;
        /// <summary>Un puesto de reaparición del bando B, montado o deshecho por A.</summary>
        public const int RallyBuilt = 36;
        public const int RallyLost = 37;
        /// <summary>El oficial A pide el apoyo B sobre ese punto.</summary>
        public const int SupportCalled = 38;

        public readonly int Tick;
        public readonly int Type;
        public readonly int A;
        public readonly int B;
        public readonly double X;
        public readonly double Y;

        public GameEvent(int tick, int type, int a, int b, double x, double y)
        {
            Tick = tick;
            Type = type;
            A = a;
            B = b;
            X = x;
            Y = y;
        }
    }

    /// <summary>Medidas de comportamiento, acumuladas durante la partida.</summary>
    public sealed class Metrics
    {
        public int Shots;
        public int Hits;
        public int Strikes;
        public int WiresCut;
        public int Charges;
        public int ArmorLost;
        public int RalliesBuilt;
        public int RalliesLost;
        public int RallySpawns;
        public int Calls;
        /// <summary>Aciertos a través de la madera de una barricada.</summary>
        public int WoodHits;
        public int Deaths;
        public int Decisions;
        public int ActionChanges;
        /// <summary>Cambios de acción de la IA, de [antes, después]. Solo para medir: no se guarda.</summary>
        public readonly int[,] Transitions = new int[7, 7];
        /// <summary>Vuelta a la acción de hace dos decisiones: A, B, A. Es la duda que se quiere quitar.</summary>
        public int Reversals;
        /// <summary>F03-043: vueltas A, B, A con menos de 2 s en B: indecisión, no salto a saltos.</summary>
        public int QuickReversals;
        /// <summary>Vueltas rápidas por pareja: [A, B] cuenta A → B → A con menos de 2 s en B.</summary>
        public readonly int[,] QuickPairs = new int[7, 7];
        /// <summary>Saltos bajo amenaza en el turno propio, y cuántos con la otra mitad cubriendo.</summary>
        public int Bounds;
        public int CoveredBounds;
        /// <summary>Decisiones tomadas en una calle, y cuántas amenazado y sin cobertura (F02-013).</summary>
        public int StreetDecisions;
        public int ExposedStreetDecisions;
        public int TravelDecisions;
        public int StuckDecisions;
        public int ThreatenedDecisions;
        public int CoveredDecisions;
        public int SectorChanges;
        public int SectorLosses;
        public int SectorResponses;
        public int ResponseTicks;
        /// <summary>F03-017: decisiones tomadas dentro de una casa hueca.</summary>
        public int IndoorDecisions;
        /// <summary>F03-015: granadas lanzadas y heridos por su explosión.</summary>
        public int GrenadesThrown;
        public int MortarShots;
        public int FlameHits;
        public int GrenadeHits;
        /// <summary>De esos heridos, los del bando de quien la lanzó.</summary>
        public int GrenadeFriendlyHits;
        /// <summary>F03-013: vendajes completados a otro compañero por un sanitario, y a uno mismo.</summary>
        public int MedicTreatments;
        public int SelfBandages;
        /// <summary>Caídos reanimados por un bot, voces de alarma y metros de arrastre.</summary>
        public int BotRevivals;
        public int Shouts;
        public double DragMetres;
        public int Surrenders;
        /// <summary>F03-019: barricadas rotas y decisiones de bots tomadas en el hueco de una rota.</summary>
        public int BarricadesBroken;
        public int BarricadesRebuilt;
        /// <summary>F03-022: subidas y bajadas de camión, y metros recorridos por todos los camiones.</summary>
        public int Mounts;
        public int Dismounts;
        public double VehicleMeters;
        /// <summary>F03-026: transportes de escuadra decididos, salidos, llegados al desembarco, cortados antes de llegar
        /// y anulados antes de salir; soldados que salieron en camión y marchas atrás del conductor.</summary>
        public int TransportsPlanned;
        public int TransportsStarted;
        public int TransportsCompleted;
        public int TransportsAborted;
        public int BoardingsCancelled;
        public int TransportedSoldiers;
        public int TruckReversals;
        public int TruckReturns;
        public int GapDecisions;
        /// <summary>F03-032: cambios de arma y disparos hechos con la pistola.</summary>
        public int WeaponSwitches;
        public int SidearmShots;
        /// <summary>F03-034: sacos levantados y decisiones de bots tomadas a menos de 1,5 m de unos sacos levantados.</summary>
        public int SandbagsBuilt;
        public int SandbagDecisions;
        /// <summary>Revisión 5: cajas de munición dejadas, cargadores repartidos y recargas imposibles por falta de reserva.</summary>
        public int AmmoBoxes;
        public int Resupplies;
        public int DryReloads;
        public int Loots;
        public int Spots;
        /// <summary>Revisión 5: cambios de estado de muros y vallas y piezas rehechas por el Ingeniero.</summary>
        public int StructureChanges;
        public int StructureRepairs;
    }

    /// <summary>
    /// Autoridad única de la partida. Avanza a paso fijo y no sabe nada de gráficos.
    /// </summary>
    public sealed partial class Simulation
    {
        public const int TicksPerSecond = 20;
        private const int DecisionTicks = 4;
        private const int PerceptionTicks = 5;

        /// <summary>
        /// P2-07 · De tumbado a correr. Antes, al levantarse (Mayús con movimiento, Espacio, C o Z) el soldado
        /// corría a 5,2 m/s en el mismo paso: 2,6 m en el primer medio segundo, mientras la vista aún lo
        /// estaba levantando (BattlefieldView tarda 1/2,2 s). Cada regla se puede elegir para compararlas.
        /// </summary>
        public enum ProneRiseRule
        {
            /// <summary>Como antes de P2-07: se levanta y anda o corre en el mismo paso.</summary>
            Original,
            /// <summary>Variante B1: durante RiseTicks se mueve a la velocidad de tumbado y no corre.</summary>
            Crawl,
            /// <summary>Variante B2: durante RiseTicks la velocidad sube en rampa desde la de tumbado hasta la pedida.</summary>
            Ramp,
        }

        /// <summary>0,45 s: lo que tarda la vista en poner de pie a un soldado tumbado.</summary>
        public const int RiseTicks = 9;
        /// <summary>Regla de toda partida nueva. Para comparar en Unity, cambia este valor.</summary>
        public const ProneRiseRule DefaultProneRise = ProneRiseRule.Crawl;
        /// <summary>Regla de esta partida. No se guarda: es una opción de prueba.</summary>
        public ProneRiseRule ProneRise = DefaultProneRise;

        public readonly World World;
        public readonly Soldier[] Soldiers;
        public readonly Squad[] Squads;
        public readonly int[] Reinforcements;
        public readonly List<GameEvent> Events = new List<GameEvent>();
        /// <summary>Diagnóstico opcional, fuera del estado guardado: no alimenta ninguna regla.</summary>
        public event Action<Soldier> StuckSample;
        public readonly Metrics Metrics = new Metrics();
        /// <summary>Granadas en vuelo o en el suelo, por orden de lanzamiento.</summary>
        public readonly List<Grenade> Grenades = new List<Grenade>();

        public int Tick;
        public bool Finished;
        public int Winner = -1;
        public string EndReason = "";

        /// <summary>Los ajustes con los que empezó la partida.</summary>
        public readonly MatchConfig Config;
        private readonly Rng rng;
        private readonly Rule[] rules;
        private readonly Perception perception;
        private readonly BotBrain brain;
        private readonly Commander[] commanders;
        private readonly BotView[] views;
        private readonly int[] lossTick;
        private readonly int[] lossSide;
        private bool replan;
        private int difficulty;
        private int humanSide;
        /// <summary>Bando de blancos del campo de entrenamiento, o -1. Sale del escenario: no se guarda.</summary>
        private readonly int dummySide = -1;

        /// <summary>F03-040: para devolver a cada soldado su arma larga al elegirla o al cargar una partida.</summary>
        private readonly Arsenal arsenal;

        /// <summary>Armas de la partida por bando y clase, incluidas las alternativas elegibles.</summary>
        public Arsenal Arsenal { get { return arsenal; } }

        public Simulation(World world, MatchConfig config, Rule[] rules)
        {
            World = world;
            Config = config;
            this.rules = rules;
            difficulty = config.Difficulty;
            humanSide = config.HumanSide;
            FieldKits = config.FieldKits;
            ForwardSpawn = config.ForwardSpawn;
            if (config.Training) dummySide = 1;
            rng = new Rng(config.Seed);
            arsenal = config.Arsenal;
            perception = new Perception(world, rng);
            perception.Gradual = config.GradualSight;
            perception.Alerts = config.AlertLevels;
            perception.Conditions = this;
            perception.Sight = WeatherSight[Math.Max(0, Math.Min(WeatherSight.Length - 1, config.Weather))];
            footsteps = config.Footsteps;
            BotRevival = config.BotRevival;
            brain = new BotBrain(world);
            brain.Sweeps = config.Sweep;
            Reinforcements = new int[] { config.Reinforcements0, config.Reinforcements1 };
            int population = config.Size0 + config.Size1;
            Soldiers = new Soldier[population];
            int squads0 = (config.Size0 + config.SquadSize - 1) / config.SquadSize;
            int squads1 = (config.Size1 + config.SquadSize - 1) / config.SquadSize;
            Squads = new Squad[squads0 + squads1];
            views = new BotView[Squads.Length];
            commanders = new Commander[] {
                CreateSide(config, 0, 0, config.Size0, 0, squads0, population),
                CreateSide(config, 1, config.Size0, config.Size1, squads0, squads1, population)
            };
            foreach (Commander c in commanders) c.Counterattacks = config.Counterattack;
            lossTick = new int[world.Sectors.Length];
            lossSide = new int[world.Sectors.Length];
            for (int i = 0; i < lossTick.Length; i++) lossTick[i] = -1;
            // P1 · Era: el despliegue inicial ya usa el punto de aparición de la primera fase.
            foreach (Rule rule in rules)
            {
                if (rule is OffensiveRule) Offensive = (OffensiveRule)rule;
            }
            foreach (Soldier s in Soldiers) Spawn(s);
            foreach (Squad q in Squads) q.Update(World, 0);
            // Cada partida abre con flancos distintos.
            foreach (Squad q in Squads) q.Flanking = rng.NextDouble() < 0.5;
            foreach (Rule rule in rules) rule.Begin(this);
            if (Offensive != null && config.Garrison > 0) Garrison(config.Garrison);
            Park(false);
            replan = true;
        }

        private Commander CreateSide(MatchConfig config, int side, int firstSoldier, int size, int firstSquad, int squadCount, int population)
        {
            Soldier[] friends = new Soldier[size];
            Squad[] own = new Squad[squadCount];
            int next = 0;
            for (int q = 0; q < squadCount; q++)
            {
                int members = size / squadCount + (q < size % squadCount ? 1 : 0);
                int[] composition = config.SquadComposition(q);
                Soldier[] list = new Soldier[members];
                for (int m = 0; m < members; m++)
                {
                    Soldier s = new Soldier(firstSoldier + next, side, q, m, next, population);
                    s.Role = m == 0 ? Role.Leader : m == 1 ? Role.Support : Role.Rifleman;
                    s.Kind = composition[m % composition.Length];
                    // F03-040: algunos bots llevan la alternativa de su clase, para que se vea y se oiga en batalla.
                    s.Variant = AiVariant(config.Arsenal, side, s.Kind, s.Id);
                    s.Primary = config.Arsenal.Long(side, s.Kind, s.Variant);
                    s.Secondary = config.Arsenal.GetSidearm(side, s.Kind);
                    s.Experience = 0.25 + 0.5 * rng.NextDouble() + (m == 0 ? 0.2 : 0.0);
                    list[m] = s;
                    friends[next] = s;
                    Soldiers[s.Id] = s;
                    next++;
                }
                own[q] = new Squad(q, side, list);
                Squads[firstSquad + q] = own[q];
            }
            for (int q = 0; q < squadCount; q++)
            {
                views[firstSquad + q] = new BotView(World, own[q], friends);
                views[firstSquad + q].Grenades = Grenades;
                views[firstSquad + q].Fires = Fires;
                views[firstSquad + q].Charge = config.Charge;
                views[firstSquad + q].Revival = FieldKits && BotRevival;
            }
            return new Commander(World, side, own, population);
        }

        private int ViewIndex(Soldier s)
        {
            return s.Side == 0 ? s.SquadIndex : commanders[0].Squads.Length + s.SquadIndex;
        }

        /// <summary>Contraataques ordenados por un mando desde el principio o desde que se cargó la partida.</summary>
        public int Counters(int side)
        {
            return commanders[side].Counters;
        }

        // ---- control -------------------------------------------------------

        /// <summary>Asigna quién controla a un soldado vivo. El soldado conserva todo su estado.</summary>
        public bool AssignController(int soldierId, int controllerId)
        {
            Soldier target = Soldiers[soldierId];
            if (!target.Alive) return false;
            if (target.ControllerId != Soldier.AiController && controllerId != Soldier.AiController && target.ControllerId != controllerId) return false;
            if (controllerId != Soldier.AiController)
            {
                foreach (Soldier s in Soldiers)
                {
                    if (s.ControllerId != controllerId) continue;
                    if (s.Side != target.Side) return false;
                    s.ControllerId = Soldier.AiController;
                    s.Mind.Reset(Tick);
                    DropSupportWeapon(s);
                    s.Intent.Bandage = false;
                    s.BandageProgress = 0;
                    s.BandageTarget = -1;
                }
            }
            else
            {
                target.Mind.Reset(Tick);
                DropSupportWeapon(target);
            }
            target.ControllerId = controllerId;
            target.Intent.Stop();
            target.BandageProgress = 0;
            target.BandageTarget = -1;
            target.RebuildProgress = 0;
            target.RebuildTarget = -1;
            return true;
        }

        public const int OrderCancel = 0;
        public const int OrderSector = 1;
        public const int OrderFollow = 2;
        /// <summary>F03-040: la escuadra se cubre donde está el jefe, mirando hacia donde él mira.</summary>
        public const int OrderHold = 3;
        private const int OrderTicks = 90 * TicksPerSecond;

        /// <summary>
        /// Orden del jugador a su escuadra. Devuelve "" si se acepta o el motivo si no.
        /// Dura 90 segundos; después la escuadra vuelve al plan del bando.
        /// </summary>
        public string OrderSquad(int controllerId, int soldierId, int order, int sector)
        {
            Soldier s = Soldiers[soldierId];
            if (controllerId == Soldier.AiController || s.ControllerId != controllerId || !s.Alive) return "no controlas a ese soldado";
            if (s.Role != Role.Leader) return "solo el jefe puede dar órdenes";
            Squad q = Squads[ViewIndex(s)];
            if (q.AliveCount < 2) return "no queda nadie más en la escuadra";
            if (order == OrderFollow)
            {
                q.Follow(World, Tick + OrderTicks);
                return "";
            }
            if (order == OrderHold)
            {
                q.Hold(World, s.X, s.Y, s.X + s.LookX * 40.0, s.Y + s.LookY * 40.0, Tick + OrderTicks);
                return "";
            }
            if (order == OrderSector)
            {
                if (sector < 0 || sector >= World.Sectors.Length) return "no hay ningún objetivo ahí";
                if (!World.Sectors[sector].Active) return "ese sector no se disputa ahora";
                q.GoTo(World, sector, Tick, Tick + OrderTicks);
                return "";
            }
            q.PlayerUntil = 0;
            q.Following = false;
            q.Holding = false;
            q.SectorIndex = -1;
            replan = true;
            return "";
        }

        /// <summary>Entrada de un controlador externo. Se ignora si no controla a ese soldado.</summary>
        public bool Submit(int controllerId, int soldierId, Intent wanted)
        {
            Soldier s = Soldiers[soldierId];
            if (controllerId == Soldier.AiController || s.ControllerId != controllerId || !s.Alive) return false;
            s.Intent.MoveX = wanted.MoveX;
            s.Intent.MoveY = wanted.MoveY;
            s.Intent.LookX = wanted.LookX;
            s.Intent.LookY = wanted.LookY;
            s.Intent.Run = wanted.Run;
            s.Intent.Crouch = wanted.Crouch;
            s.Intent.Prone = wanted.Prone;
            s.Intent.Fire = wanted.Fire;
            s.Intent.Aim = wanted.Aim;
            s.Intent.Reload = wanted.Reload;
            s.Intent.Bandage = wanted.Bandage;
            s.Intent.Revive = wanted.Revive;
            s.Intent.Drag = wanted.Drag;
            s.Intent.Rebuild = wanted.Rebuild;
            s.Intent.Use = s.Intent.Use || wanted.Use;
            s.Intent.SwitchWeapon = s.Intent.SwitchWeapon || wanted.SwitchWeapon;
            s.Intent.Jump = s.Intent.Jump || wanted.Jump;
            s.Intent.Supply = s.Intent.Supply || wanted.Supply;
            s.Intent.Deploy = s.Intent.Deploy || wanted.Deploy;
            s.Intent.HasTarget = wanted.HasTarget;
            s.Intent.TargetX = wanted.TargetX;
            s.Intent.TargetY = wanted.TargetY;
            s.Intent.Lean = wanted.Lean;
            s.Intent.HoldBreath = wanted.HoldBreath;
            s.Intent.Melee = s.Intent.Melee || wanted.Melee;
            s.Intent.Rally = s.Intent.Rally || wanted.Rally;
            if (wanted.Call != 0)
            {
                s.Intent.Call = wanted.Call;
                s.Intent.CallX = wanted.CallX;
                s.Intent.CallY = wanted.CallY;
            }
            s.Intent.SwitchSeat = s.Intent.SwitchSeat || wanted.SwitchSeat;
            s.Intent.Drive = wanted.Drive;
            s.Intent.Turn = wanted.Turn;
            s.Intent.HasAimSlope = wanted.HasAimSlope;
            s.Intent.AimSlope = wanted.AimSlope;
            // El lanzamiento es una pulsación: se guarda hasta el siguiente paso aunque lleguen más intenciones.
            s.Intent.Throw = s.Intent.Throw || wanted.Throw;
            if (wanted.Throw) s.Intent.ThrowDistance = wanted.ThrowDistance;
            return true;
        }

        // ---- consultas -----------------------------------------------------

        public int AliveCount(int side)
        {
            int n = 0;
            foreach (Soldier s in Soldiers)
            {
                if (s.Side == side && s.Alive) n++;
            }
            return n;
        }

        public int SectorsOwned(int side)
        {
            int n = 0;
            foreach (Sector s in World.Sectors)
            {
                if (s.Owner == side) n++;
            }
            return n;
        }

        /// <summary>Huella del estado, para comprobar que dos ejecuciones coinciden.</summary>
        public long Checksum()
        {
            long h = 17L + Tick;
            foreach (Soldier s in Soldiers)
            {
                h = h * 31L + (long)(s.X * 1000.0);
                h = h * 31L + (long)(s.Y * 1000.0);
                h = h * 31L + (long)(s.Health * 10.0) + s.Kills * 7L + s.Deaths;
            }
            foreach (Barricade b in World.Barricades) h = h * 31L + (long)(b.Health * 10.0) + (b.Broken ? 1 : 0);
            foreach (Sandbags b in World.Sandbags) h = h * 31L + b.BuiltBy + 2;
            foreach (Breakable b in World.Breakables) h = h * 31L + (long)(b.Health * 10.0) + b.Rebuilt;
            foreach (Vehicle v in World.Vehicles) h = h * 31L + (long)(v.X * 1000.0) + (long)(v.Y * 1000.0) * 7L + (long)(v.Heading * 1000.0);
            return h * 31L + rng.State();
        }

        /// <summary>
        /// Guarda o carga todo lo que influye en lo que pasará después. Los sucesos
        /// anteriores no se guardan: son historial, no estado.
        /// </summary>
        public void Sync(StateCodec c)
        {
            Tick = c.Whole(Tick);
            Finished = c.Flag(Finished);
            Winner = c.Whole(Winner);
            replan = c.Flag(replan);
            difficulty = c.Whole(difficulty);
            humanSide = c.Whole(humanSide);
            rng.Sync(c);
            c.Wholes(Reinforcements);
            c.Reals(World.BaseX);
            c.Wholes(lossTick);
            c.Wholes(lossSide);
            foreach (Sector s in World.Sectors)
            {
                s.Owner = c.Whole(s.Owner);
                s.Control = c.Real(s.Control);
                s.Active = c.Flag(s.Active);
            }
            foreach (Soldier s in Soldiers)
            {
                s.Sync(c);
                // F03-040: el arma larga sale de la variante guardada, no del estado anterior a cargar.
                s.Primary = arsenal.Long(s.Side, s.Kind, s.Variant);
            }
            foreach (Squad q in Squads) q.Sync(c);
            foreach (Commander m in commanders) m.Sync(c);
            foreach (Rule r in rules) r.Sync(c);
            if (c.FormatVersion >= 6)
            {
                int count = c.Whole(Grenades.Count);
                if (!c.Writing())
                {
                    Grenades.Clear();
                    for (int i = 0; i < count && i < 4096; i++) Grenades.Add(new Grenade());
                }
                foreach (Grenade g in Grenades) g.Sync(c);
            }
            if (c.FormatVersion >= 9)
            {
                // Los camiones salen del escenario: el guardado solo trae su estado, en el mismo orden.
                int count = c.Whole(World.Vehicles.Length);
                // Las casillas que tapaba se liberan donde estaba antes de leer su nueva posición.
                if (!c.Writing()) foreach (Vehicle v in World.Vehicles) World.SetParked(v, false);
                for (int i = 0; i < count; i++)
                {
                    Vehicle v = i < World.Vehicles.Length ? World.Vehicles[i] : new Vehicle(i, 0, 0, 0, 0);
                    v.Sync(c);
                }
                if (!c.Writing()) Park(false);
            }
            if (c.FormatVersion >= 7)
            {
                int count = c.Whole(World.Barricades.Length);
                for (int i = 0; i < count; i++)
                {
                    // Un guardado con otro número de barricadas no las mezcla: se leen y se descartan.
                    Barricade b = i < World.Barricades.Length ? World.Barricades[i] : new Barricade(new Obstacle(0, 0, 0, 0, true));
                    b.Health = c.Real(b.Health);
                    b.Rebuilt = c.Whole(b.Rebuilt);
                    bool open = c.Flag(b.Broken);
                    if (!c.Writing() && i < World.Barricades.Length) World.SetOpen(b, open);
                }
            }
            if (c.FormatVersion >= 12)
            {
                int count = c.Whole(World.Sandbags.Length);
                for (int i = 0; i < count; i++)
                {
                    Sandbags b = i < World.Sandbags.Length ? World.Sandbags[i] : new Sandbags(new Obstacle(0, 0, 0, 0, false));
                    b.BuiltBy = c.Whole(b.BuiltBy);
                    if (!c.Writing() && i < World.Sandbags.Length) World.SetOpen(b.Body, b.BuiltBy < 0);
                }
            }
            if (c.FormatVersion >= 15) SyncBreakables(c);
            if (c.FormatVersion >= 20) SyncFires(c);
            if (c.FormatVersion >= 23) SyncClose(c);
            else if (!c.Writing()) foreach (Wire w in World.Wires) World.CutWire(w, false);
            if (c.FormatVersion >= 24) SyncModern(c);
        }

        // ---- avance --------------------------------------------------------

        public void Step()
        {
            if (Finished) return;
            foreach (Soldier s in Soldiers)
            {
                if (s.Alive && (Tick + s.Phase) % PerceptionTicks == 0) perception.Observe(s, Soldiers, Tick);
            }
            for (int i = 0; i < Squads.Length; i++)
            {
                int phase = Tick + Squads[i].Index;
                if (phase % 20 == 0) perception.Share(Squads[i], Tick);
                if (phase % 10 != 0) continue;
                Squads[i].Update(World, Tick);
                Cohesion(Squads[i]);
            }
            if (footsteps && Tick % 10 == 0) perception.Footsteps(Soldiers, Tick);
            foreach (Soldier s in perception.Shouts)
            {
                Metrics.Shouts++;
                Events.Add(new GameEvent(Tick, GameEvent.Alarm, s.Id, -1, s.X, s.Y));
            }
            perception.Shouts.Clear();
            SniperCallouts();
            if (replan || Tick % 100 == 0)
            {
                replan = false;
                foreach (Squad q in Squads) q.ReinforcementsLeft = Reinforcements[q.Side] > 0;
                foreach (Commander c in commanders)
                {
                    c.Plan(Tick);
                    Whistle(c);
                }
            }
            foreach (Soldier s in Soldiers)
            {
                if (s.Alive && s.ControllerId == Soldier.AiController && (Tick + s.Phase) % DecisionTicks == 0 && !InTransport(s) && !Crewing(s)) Think(s);
            }
            if (World.Vehicles.Length > 0)
            {
                if (Tick % 20 == 0) PlanTransports();
                UpdateTransports();
                UpdateArmor();
            }
            UpdateRallies();
            UpdateCalls();
            // El orden se alterna para que nadie actúe siempre primero.
            for (int i = 0; i < Soldiers.Length; i++)
            {
                Soldier s = Soldiers[Tick % 2 == 0 ? i : Soldiers.Length - 1 - i];
                if (s.Alive) Apply(s);
            }
            foreach (Vehicle v in World.Vehicles) Drive(v);
            UpdateSurrenders();
            Detonate();
            UpdateFire();
            foreach (Soldier s in Soldiers)
            {
                if (s.PendingDamage > 0.0) Wound(s);
                // Un impacto en el último paso también interrumpe el vendaje.
                Soldier patient = s.BandageTarget >= 0 ? Soldiers[s.BandageTarget] : s;
                bool other = patient != s;
                if (other && !patient.Alive && s.BandageTarget >= 0)
                {
                    if (s.BandageProgress >= ReviveDuration) FinishRevival(s, patient);
                    continue;
                }
                if (s.BandageProgress < (s.IsMedic ? Soldier.MedicDuration : Soldier.BandageDuration)) continue;
                s.BandageProgress = 0;
                s.BandageTarget = -1;
                if (!s.Alive || !patient.Alive) continue;
                // Un sanitario deja casi intacto al compañero; para sí mismo, el vendaje normal. Gasta una venda.
                s.Bandages = Math.Max(0, s.Bandages - 1);
                patient.Health = other ? Math.Max(patient.Health, Soldier.MedicRecovery) : Soldier.BandageRecovery;
                if (other) Metrics.MedicTreatments++;
                else Metrics.SelfBandages++;
                Events.Add(new GameEvent(Tick, GameEvent.Bandaged, patient.Id, other ? s.Id : -1, patient.X, patient.Y));
            }
            foreach (Soldier s in Soldiers) FinishRebuild(s);
            if (FieldKits && Tick % TicksPerSecond == 0) SupplyFirstAid();
            if (Tick % TicksPerSecond == 0)
            {
                SupplyAmmo();
                LootBodies();
            }
            Park(true);
            TrackResponses();
            foreach (Rule rule in rules)
            {
                if (!Finished) rule.Tick(this);
            }
            Tick++;
        }

        /// <summary>Última acción que dejó cada bot. Solo para medir dudas: no influye ni se guarda.</summary>
        private int[] abandoned;
        private int[] changedAt;

        /// <summary>Decisión de un bot. Pública para poder auditar que no usa información oculta.</summary>
        public void Think(Soldier s)
        {
            if (s.Side == dummySide)
            {
                // Blanco de práctica: quieto, mirando al campo de tiro, de pie, rodilla en tierra o tumbado.
                Intent dummy = s.Intent;
                dummy.MoveX = 0.0;
                dummy.MoveY = 0.0;
                dummy.LookX = -1.0;
                dummy.LookY = 0.0;
                dummy.Run = false;
                dummy.Fire = false;
                dummy.Aim = false;
                dummy.Reload = false;
                dummy.Bandage = false;
                dummy.Crouch = s.Id % 3 == 1;
                dummy.Prone = s.Id % 3 == 2;
                return;
            }
            BotView view = views[ViewIndex(s)];
            view.Tick = Tick;
            view.Skill = SkillOf(s);
            if (!s.Surrendered && GivesUp(s)) s.SurrenderUntil = Tick + SurrenderTicks;
            if (s.Surrendered)
            {
                s.Intent.Stop();
                s.Intent.Crouch = true;
                s.Mind.Action = BotAction.Hold;
                s.Mind.Reason = "se entrega";
                return;
            }
            BotAction before = s.Mind.Action;
            double oldX = s.Mind.ProgressX;
            double oldY = s.Mind.ProgressY;
            int oldTick = s.Mind.ProgressTick;
            s.Mind.Settled = false;
            brain.Decide(s, view);
            Metrics.Decisions++;
            if (World.InsideHouse(s.X, s.Y)) Metrics.IndoorDecisions++;
            foreach (Barricade b in World.Barricades)
            {
                if (b.Broken && b.DistanceTo(s.X, s.Y) < 0.5) Metrics.GapDecisions++;
            }
            foreach (Sandbags b in World.Sandbags)
            {
                if (b.Built && b.DistanceTo(s.X, s.Y) < 1.5) Metrics.SandbagDecisions++;
            }
            if (s.Mind.Bounding)
            {
                Metrics.Bounds++;
                if (s.Mind.BoundCovered) Metrics.CoveredBounds++;
            }
            if (s.Mind.InStreet) Metrics.StreetDecisions++;
            if (s.Mind.StreetExposed) Metrics.ExposedStreetDecisions++;
            if (s.Mind.Action != before)
            {
                Metrics.ActionChanges++;
                Metrics.Transitions[(int)before, (int)s.Mind.Action]++;
                if (abandoned == null)
                {
                    abandoned = new int[Soldiers.Length];
                    changedAt = new int[Soldiers.Length];
                    for (int i = 0; i < abandoned.Length; i++) abandoned[i] = -1;
                }
                if (abandoned[s.Id] == (int)s.Mind.Action)
                {
                    Metrics.Reversals++;
                    if (Tick - changedAt[s.Id] < 2 * TicksPerSecond)
                    {
                        Metrics.QuickReversals++;
                        Metrics.QuickPairs[(int)s.Mind.Action, (int)before]++;
                    }
                }
                abandoned[s.Id] = (int)before;
                changedAt[s.Id] = Tick;
            }
            bool traveling = s.Mind.Action == BotAction.Advance || s.Mind.Action == BotAction.Investigate || s.Mind.Action == BotAction.TakeCover || s.Mind.Action == BotAction.Withdraw;
            if (traveling)
            {
                Metrics.TravelDecisions++;
                double dx = s.X - oldX;
                double dy = s.Y - oldY;
                // P1 · Plaza: quien ya está en su destino espera, no está atascado.
                if (s.Mind.ProgressTick != oldTick && Tick - oldTick < 60 && dx * dx + dy * dy < 0.64 && !s.Mind.Settled)
                {
                    Metrics.StuckDecisions += 40 / DecisionTicks;
                    if (StuckSample != null) StuckSample(s);
                }
            }
            int t = s.Mind.Target;
            if (t >= 0 && Tick - s.Knowledge.Tick[t] < 60)
            {
                Metrics.ThreatenedDecisions++;
                if (World.CoverAgainst(s.X, s.Y, s.Knowledge.X[t], s.Knowledge.Y[t]) > 0) Metrics.CoveredDecisions++;
            }
        }

        private void Apply(Soldier s)
        {
            Intent intent = s.Intent;
            s.Suppression = Math.Max(0.0, s.Suppression - 0.01);
            Cool(s);
            double look = Math.Sqrt(intent.LookX * intent.LookX + intent.LookY * intent.LookY);
            if (s.DeployUntil > 0) UpdateDeploy(s);
            if (look > 0.001)
            {
                if (Planted(s) && s.Primary.Emplaced) TurnGun(s, intent.LookX / look, intent.LookY / look);
                else if (s.ControllerId == Soldier.AiController) Turn(s, intent.LookX / look, intent.LookY / look);
                else
                {
                    s.LookX = intent.LookX / look;
                    s.LookY = intent.LookY / look;
                }
            }
            if (intent.Use)
            {
                intent.Use = false;
                if (s.Riding >= 0) Dismount(s);
                else Mount(s);
            }
            if (intent.SwitchWeapon)
            {
                intent.SwitchWeapon = false;
                SwitchWeapon(s);
            }
            if (intent.Deploy)
            {
                intent.Deploy = false;
                ToggleDeploy(s);
            }
            if (intent.Supply)
            {
                intent.Supply = false;
                if (s.Riding < 0) PlaceAmmo(s);
            }
            if (intent.Jump)
            {
                intent.Jump = false;
                if (s.ControllerId != Soldier.AiController && !CarriesHeavy(s)) TryJump(s, intent.MoveX, intent.MoveY, intent.Crouch || s.Crouched);
            }
            if (s.Riding >= 0)
            {
                // Montado: viaja. Ni anda, ni dispara, ni venda; el camión le lleva en Drive.
                s.BandageProgress = 0;
                s.BandageTarget = -1;
                s.RebuildProgress = 0;
                s.RebuildTarget = -1;
                s.Crouched = false;
                s.Prone = false;
                s.Lean = 0.0;
                intent.Melee = false;
                if (intent.SwitchSeat) ChangeSeat(s);
                intent.SwitchSeat = false;
                intent.Rally = false;
                if (Gunning(s)) FireTurret(s, World.Vehicles[s.Riding]);
                return;
            }
            if (intent.Rally) BuildRally(s);
            intent.Rally = false;
            intent.SwitchSeat = false;
            if (intent.Melee)
            {
                intent.Melee = false;
                Strike(s);
            }

            bool planted = Planted(s);
            double length = planted ? 0.0 : Math.Sqrt(intent.MoveX * intent.MoveX + intent.MoveY * intent.MoveY);
            // Solo un jugador se tumba por ahora; la IA aún no sabe decidir cuándo conviene.
            bool weighty = HasMomentum(s) && !planted;
            if (weighty) TrySlide(s);
            bool wasProne = s.Prone;
            s.Prone = intent.Prone && !planted && s.ControllerId != Soldier.AiController;
            if (wasProne && !s.Prone) s.RiseTick = Tick;
            s.Crouched = (intent.Crouch || s.Prone || planted || weighty && Sliding(s)) && !Airborne(s);
            bool crouchedForSpeed = CrouchedForSpeed(s);
            bool heavy = CarriesHeavy(s);
            bool running = intent.Run && !crouchedForSpeed && !s.Winded && !heavy;
            double limit = s.Prone ? 0.7 : crouchedForSpeed ? 1.5 : running ? (s.Primary.Flame ? FlameRun : 5.2) : heavy ? HeavyWalk : 3.0;
            int rising = Tick - s.RiseTick;
            if (!s.Prone && rising < RiseTicks && ProneRise != ProneRiseRule.Original)
            {
                if (ProneRise == ProneRiseRule.Ramp) limit = 0.7 + (limit - 0.7) * (rising + 1.0) / RiseTicks;
                else
                {
                    running = false;
                    limit = 0.7;
                }
            }
            bool dragging = UpdateDrag(s);
            if (dragging)
            {
                running = false;
                limit = Math.Min(limit, DragSpeed);
            }
            bool aiming = intent.Aim && !running && !dragging && s.ReloadUntil == 0;
            if (aiming) limit = Math.Min(limit, 1.4);
            UpdateLean(s, !running && !s.Prone && !planted && !dragging && !Airborne(s));
            if (s.Lean != 0.0) limit = Math.Min(limit, LeanWalk);
            if (Shocked(s)) limit *= 0.8;
            if (World.InWire(s.X, s.Y))
            {
                running = false;
                limit = Math.Min(limit, Wire.Speed);
            }
            double startX = s.X;
            double startY = s.Y;
            if (CarryVault(s))
            {
                // Franqueando: el arco lleva el cuerpo de un lado al otro del obstáculo bajo.
            }
            else if (weighty || length > 0.001)
            {
                double stepX, stepY;
                if (weighty) Steer(s, limit, length, out stepX, out stepY);
                else
                {
                    double step = limit * Math.Min(1.0, length) / TicksPerSecond;
                    stepX = intent.MoveX / length * step;
                    stepY = intent.MoveY / length * step;
                }
                double nx = s.X + stepX;
                double ny = s.Y + stepY;
                if (!Collides(nx, s.Y)) s.X = nx;
                if (!Collides(s.X, ny)) s.Y = ny;
                if (s.X == startX && s.Y == startY) SlideAlongTruck(s, stepX, stepY);
                if (s.X == startX && s.Y == startY)
                {
                    double[] slide = World.Slide(s.X, s.Y, stepX, stepY);
                    if (slide != null && !Collides(s.X + slide[0], s.Y + slide[1]))
                    {
                        s.X += slide[0];
                        s.Y += slide[1];
                    }
                }
            }
            double mx = s.X - startX;
            double my = s.Y - startY;
            if (weighty) Settle(s, mx, my);
            else s.VelX = s.VelY = 0.0;
            if (dragging) Pull(s);
            s.Speed = Math.Sqrt(mx * mx + my * my) * TicksPerSecond;
            UpdateBreath(s, aiming);
            bool ran = running && s.Speed > 3.5;
            s.Fatigue = Math.Max(0.0, Math.Min(1.0, s.Fatigue + (ran ? 0.0022 : s.Speed > 0.5 ? -0.0016 : -0.005)));
            if (s.Fatigue >= 1.0) s.Winded = true;
            if (s.Fatigue < 0.5) s.Winded = false;
            double calm = s.Suppression > 0.5 ? -0.002 : 0.0007 + 0.0007 * s.Experience;
            s.Morale = Math.Max(0.0, Math.Min(1.0, s.Morale + calm));
            bool still = length <= 0.001 && !intent.Fire && !intent.Reload && s.ReloadUntil == 0;
            if (intent.Throw && FieldKits && s.IsMedic && s.ControllerId != Soldier.AiController)
            {
                intent.Throw = false;
                if (still && CanPlaceAid(s))
                {
                    s.AidX = s.X;
                    s.AidY = s.Y;
                    s.AidCharges = 3;
                    s.AidUntil = Tick + 24 * TicksPerSecond;
                }
            }
            Soldier patient = !still ? null : intent.Revive ? RevivalPatient(s) : intent.Bandage ? Patient(s) : null;
            Vehicle broken = patient == null && intent.Rebuild && still ? ArmorToRepair(s) : null;
            if (broken != null) broken.Health = Math.Min(Vehicle.FullHealth, broken.Health + ArmorRepair);
            int site = patient == null && broken == null && intent.Rebuild && still ? RebuildSite(s) : -1;
            if (site != s.RebuildTarget) s.RebuildProgress = 0;
            s.RebuildTarget = site;
            if (site >= 0)
            {
                s.RebuildProgress++;
                s.Steady = 0.0;
                s.BandageProgress = 0;
                s.BandageTarget = -1;
            }
            else if (patient != null)
            {
                // Cambiar de herido empieza de cero.
                if (s.BandageTarget != patient.Id) s.BandageProgress = 0;
                s.BandageTarget = patient.Id;
                s.BandageProgress++;
                s.Steady = 0.0;
            }
            else
            {
                s.BandageProgress = 0;
                s.BandageTarget = -1;
                if (!dragging) HandleWeapon(s, aiming);
            }
        }

        /// <summary>
        /// A quién venda quien pide vendar: a sí mismo si lo necesita; si es sanitario, al compañero herido
        /// más cercano a su alcance. Las mismas reglas para el jugador y para la IA.
        /// </summary>
        public Soldier Patient(Soldier s)
        {
            if (s.CanBandage) return s;
            if (!s.IsMedic || s.Bandages <= 0) return null;
            Soldier best = null;
            double nearest = Soldier.MedicReach * Soldier.MedicReach;
            foreach (Soldier o in Soldiers)
            {
                if (o == s || !o.Alive || o.Side != s.Side || o.Health >= Soldier.MedicThreshold) continue;
                double dx = o.X - s.X;
                double dy = o.Y - s.Y;
                double d = dx * dx + dy * dy;
                if (d > nearest) continue;
                nearest = d;
                best = o;
            }
            return best;
        }

        /// <summary>Mismo manejo del arma para el jugador y para la IA.</summary>
        private void HandleWeapon(Soldier s, bool aiming)
        {
            // El trípode sujeta el arma: montada está firme aunque no se apunte.
            double ready = GunReady(s) ? 1.0 : !aiming ? 0.0 : s.Speed > 0.5 ? 0.5 : 1.0;
            if (s.Steady < ready) s.Steady = Math.Min(ready, s.Steady + s.Weapon.SteadyGain * (Shocked(s) ? 0.5 : 1.0));
            else s.Steady = Math.Max(ready, s.Steady - 0.2);
            if (s.ReloadUntil > 0)
            {
                if (Tick < s.ReloadUntil) return;
                s.ReloadUntil = 0;
                FinishReload(s);
            }
            if (s.Weapon.NeedsDeploy && !GunReady(s)) return;
            if (s.Intent.Throw && CanThrow(s))
            {
                ThrowGrenade(s);
                return;
            }
            if (Tick < s.NextShotTick) return;
            if ((s.Rounds <= 0 || (s.Intent.Reload && s.Rounds < s.MagazineSize())) && !CanReload(s))
            {
                // Sin reserva para el arma larga: no hay recarga. Con el cargador vacío tampoco se dispara.
                if (s.Rounds <= 0)
                {
                    if (s.Intent.Fire || s.Intent.Reload) Metrics.DryReloads++;
                    return;
                }
            }
            else if (s.Rounds <= 0 || (s.Intent.Reload && s.Rounds < s.MagazineSize()))
            {
                s.ReloadUntil = Tick + s.Weapon.ReloadTicks;
                Events.Add(new GameEvent(Tick, GameEvent.Reload, s.Id, -1, s.X, s.Y));
                return;
            }
            if (!s.Intent.Fire || (s.Overheated && s.Slot == 0)) return;
            if (s.Weapon.Mortar) FireMortar(s);
            else if (s.Weapon.Flame) FireFlame(s);
            else Shoot(s);
        }

        /// <summary>F03-032: tiempo de sacar o guardar la pistola, sin disparar.</summary>
        public const int DrawTicks = 12;

        /// <summary>Se puede cambiar de arma: lleva pistola, está vivo y va a pie.</summary>
        public bool CanSwitch(Soldier s)
        {
            return s.Alive && s.HasSidearm && s.Riding < 0 && !Planted(s);
        }

        /// <summary>
        /// Cambia entre arma larga y pistola. Cada una guarda sus cartuchos; la recarga a medias se pierde y
        /// no se dispara hasta acabar de sacar la otra. Las mismas reglas para el jugador y para la IA.
        /// </summary>
        private void SwitchWeapon(Soldier s)
        {
            if (!CanSwitch(s)) return;
            int rounds = s.Rounds;
            s.Rounds = s.OtherRounds;
            s.OtherRounds = rounds;
            s.Slot = 1 - s.Slot;
            s.ReloadUntil = 0;
            s.NextShotTick = Math.Max(s.NextShotTick, Tick + DrawTicks);
            s.SwitchTick = Tick;
            s.Steady = 0.0;
            Metrics.WeaponSwitches++;
            Events.Add(new GameEvent(Tick, GameEvent.WeaponSwitch, s.Id, s.Slot, s.X, s.Y));
        }

        public bool CanThrow(Soldier s)
        {
            return s.Alive && s.Grenades > 0 && s.ReloadUntil == 0 && Tick - s.LastThrowTick >= Grenade.CooldownTicks;
        }

        /// <summary>
        /// Lanza hacia donde mira. Vuela por encima de lo bajo; un muro alto la detiene y cae delante de él.
        /// Sin azar: la misma mano y la misma distancia dan el mismo sitio, para el jugador y para la IA.
        /// </summary>
        private void ThrowGrenade(Soldier s)
        {
            double wanted = Math.Max(Grenade.MinThrow, Math.Min(Grenade.MaxThrow, s.Intent.ThrowDistance));
            double ux = s.LookX;
            double uy = s.LookY;
            double wall = World.Reach(s.X, s.Y, ux, uy, wanted);
            double distance = wall < wanted ? Math.Max(0.5, wall - 1.0) : wanted;
            double x = Math.Max(0.5, Math.Min(World.Width - 0.5, s.X + ux * distance));
            double y = Math.Max(0.5, Math.Min(World.Height - 0.5, s.Y + uy * distance));
            Grenade g = new Grenade();
            g.Owner = s.Id;
            g.Side = s.Side;
            g.FromX = s.X;
            g.FromY = s.Y;
            g.X = x;
            g.Y = y;
            g.ThrowTick = Tick;
            g.LandTick = Tick + Math.Max(1, (int)Math.Ceiling(distance / Grenade.FlightSpeed * TicksPerSecond));
            Grenades.Add(g);
            s.Grenades--;
            s.LastThrowTick = Tick;
            s.Steady = 0.0;
            s.Intent.Throw = false;
            Metrics.GrenadesThrown++;
            Events.Add(new GameEvent(Tick, GameEvent.GrenadeThrown, s.Id, -1, x, y));
        }

        /// <summary>Las granadas cuya mecha termina estallan: daño, supresión y nada más.</summary>
        private void Detonate()
        {
            for (int i = 0; i < Grenades.Count; i++)
            {
                Grenade g = Grenades[i];
                if (Tick < g.ExplodeTick) continue;
                Grenades.RemoveAt(i);
                i--;
                Events.Add(new GameEvent(Tick, GameEvent.Explosion, g.Owner, g.Shell ? 1 : -1, g.X, g.Y));
                // Un proyectil que cae sobre una casa estalla en el tejado: dentro llega mucho menos.
                bool roof = g.Shell && World.Covered(g.X, g.Y);
                foreach (Soldier t in Soldiers)
                {
                    if (!t.Alive) continue;
                    double dx = t.X - g.X;
                    double dy = t.Y - g.Y;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > g.ScareRadius || ArmorOf(t) != null || !World.LineOfSight(g.X, g.Y, t.X, t.Y)) continue;
                    t.Suppression = Math.Min(1.0, t.Suppression + 0.6);
                    Shock(t, g, d);
                    double damage = g.Damage(d);
                    if (roof) damage *= 0.3;
                    if (damage <= 0.0) continue;
                    // Pegado al suelo tras un parapeto, la metralla pasa por encima.
                    if ((t.Crouched || t.Prone) && d > g.FullRadius && World.CoverAgainst(t.X, t.Y, g.X, g.Y) > 0) damage *= 0.35;
                    t.PendingDamage += damage;
                    t.PendingFrom = g.Owner;
                    Metrics.GrenadeHits++;
                    if (t.Side == g.Side) Metrics.GrenadeFriendlyHits++;
                    Events.Add(new GameEvent(Tick, GameEvent.Hit, t.Id, g.Owner, t.X, t.Y));
                }
                Blast(g);
            }
        }

        /// <summary>La metralla y la onda dañan las barricadas a su alcance; la que llega a cero se abre.</summary>
        private void Blast(Grenade g)
        {
            for (int i = 0; i < World.Barricades.Length; i++)
            {
                Barricade b = World.Barricades[i];
                if (b.Broken) continue;
                double damage = g.Damage(b.DistanceTo(g.X, g.Y));
                if (damage <= 0.0) continue;
                b.Health = Math.Max(0.0, b.Health - damage);
                double cx = (b.Body.X0 + b.Body.X1) / 2.0;
                double cy = (b.Body.Y0 + b.Body.Y1) / 2.0;
                if (b.Health > 0.0)
                {
                    Events.Add(new GameEvent(Tick, GameEvent.BarricadeHit, g.Owner, i, cx, cy));
                    continue;
                }
                World.SetOpen(b, true);
                Metrics.BarricadesBroken++;
                Events.Add(new GameEvent(Tick, GameEvent.BarricadeBroken, g.Owner, i, cx, cy));
                MapChanged();
            }
            DamageBreakables(g);
            BlastWires(g);
            BlastArmor(g);
            BlastRallies(g);
        }

        /// <summary>
        /// Barricada que este soldado puede rehacer ahora, o -1: Apoyo vivo, a su alcance, rota, su bando aún no
        /// la ha rehecho y nadie dentro del hueco. Las mismas reglas para el jugador y para la IA.
        /// </summary>
        public int RebuildSite(Soldier s)
        {
            if (s.Alive && s.Kind == Arsenal.Engineer)
            {
                int bags = SandbagSite(s);
                if (bags >= 0) return SandbagTarget + bags;
                int repair = RepairSite(s);
                if (repair >= 0) return BreakTarget + repair;
                int wire = WireSite(s);
                return wire < 0 ? -1 : WireTarget + wire;
            }
            if (!s.Alive || s.Kind != Barricade.BuilderKind) return -1;
            for (int i = 0; i < World.Barricades.Length; i++)
            {
                Barricade b = World.Barricades[i];
                if (!b.Broken || b.RebuiltBy(s.Side) || b.DistanceTo(s.X, s.Y) > Barricade.RebuildReach) continue;
                if (GapOccupied(b)) continue;
                return i;
            }
            return -1;
        }

        /// <summary>
        /// F03-034: obra en curso o posible que no es una barricada sino unos sacos: RebuildTarget = SandbagTarget + índice.
        /// Así el Ingeniero usa la misma intención, el mismo progreso y el mismo guardado que el Apoyo.
        /// </summary>
        public const int SandbagTarget = 1000;

        /// <summary>
        /// Sacos que este Ingeniero puede levantar ahora, o -1: vivo, a pie, a su alcance, sin levantar y sin nadie
        /// ni ningún camión dentro de la caja. Las mismas reglas para el jugador y para la IA.
        /// </summary>
        public int SandbagSite(Soldier s)
        {
            if (!s.Alive || s.Kind != Arsenal.Engineer || s.Riding >= 0) return -1;
            for (int i = 0; i < World.Sandbags.Length; i++)
            {
                Sandbags b = World.Sandbags[i];
                if (b.Built || b.DistanceTo(s.X, s.Y) > Sandbags.Reach || SandbagsOccupied(b)) continue;
                return i;
            }
            return -1;
        }

        /// <summary>Alguien vivo o un camión ocupa la caja de los sacos: no se pueden levantar encima.</summary>
        public bool SandbagsOccupied(Sandbags b)
        {
            foreach (Soldier t in Soldiers)
            {
                if (t.Alive && b.DistanceTo(t.X, t.Y) < World.BodyRadius + 0.05) return true;
            }
            double cx = (b.Body.X0 + b.Body.X1) / 2.0;
            double cy = (b.Body.Y0 + b.Body.Y1) / 2.0;
            double half = Math.Max(b.Body.X1 - b.Body.X0, b.Body.Y1 - b.Body.Y0) / 2.0;
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Overlaps(cx, cy, half)) return true;
            }
            return false;
        }

        /// <summary>Alguien vivo, de cualquier bando, tiene el cuerpo dentro de la caja.</summary>
        public bool GapOccupied(Barricade b)
        {
            foreach (Soldier t in Soldiers)
            {
                if (t.Alive && b.DistanceTo(t.X, t.Y) < World.BodyRadius + 0.05) return true;
            }
            return false;
        }

        private void FinishRebuild(Soldier s)
        {
            if (s.RebuildTarget >= WireTarget)
            {
                FinishWire(s);
                return;
            }
            if (s.RebuildTarget >= BreakTarget)
            {
                FinishRepair(s);
                return;
            }
            if (s.RebuildTarget >= SandbagTarget)
            {
                FinishSandbags(s);
                return;
            }
            if (s.RebuildTarget < 0 || s.RebuildProgress < Barricade.RebuildTicks) return;
            Barricade b = World.Barricades[s.RebuildTarget];
            int index = s.RebuildTarget;
            s.RebuildProgress = 0;
            s.RebuildTarget = -1;
            s.Intent.Rebuild = false;
            // Comprobado otra vez al cerrar: alguien puede haber entrado en el último paso.
            if (!s.Alive || !b.Broken || b.RebuiltBy(s.Side) || GapOccupied(b)) return;
            World.SetOpen(b, false);
            b.Health = Barricade.MaxHealth;
            b.Rebuilt |= 1 << s.Side;
            Metrics.BarricadesRebuilt++;
            Events.Add(new GameEvent(Tick, GameEvent.BarricadeRebuilt, s.Id, index, (b.Body.X0 + b.Body.X1) / 2.0, (b.Body.Y0 + b.Body.Y1) / 2.0));
            MapChanged();
        }

        private void FinishSandbags(Soldier s)
        {
            if (s.RebuildProgress < Sandbags.BuildTicks) return;
            int index = s.RebuildTarget - SandbagTarget;
            Sandbags b = World.Sandbags[index];
            s.RebuildProgress = 0;
            s.RebuildTarget = -1;
            s.Intent.Rebuild = false;
            // Comprobado otra vez al cerrar: alguien puede haber entrado en el último paso.
            if (!s.Alive || b.Built || SandbagsOccupied(b)) return;
            World.SetOpen(b.Body, false);
            b.BuiltBy = s.Side;
            Metrics.SandbagsBuilt++;
            Events.Add(new GameEvent(Tick, GameEvent.SandbagsBuilt, s.Id, index, (b.Body.X0 + b.Body.X1) / 2.0, (b.Body.Y0 + b.Body.Y1) / 2.0));
            MapChanged();
        }

        // ---- camiones (F03-022) ----------------------------------------------

        /// <summary>Un cuerpo no puede ocupar ese punto: muro, borde o un camión.</summary>
        public bool Collides(double x, double y)
        {
            if (World.Collides(x, y)) return true;
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Overlaps(x, y, World.BodyRadius)) return true;
            }
            return false;
        }

        /// <summary>Camión al que puede subir ahora: de su bando, casi parado, a su alcance y con sitio. El más cercano.</summary>
        public Vehicle MountableBy(Soldier s)
        {
            if (!s.Alive || s.Riding >= 0) return null;
            Vehicle best = null;
            double nearest = Vehicle.EnterReach;
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Side != s.Side || v.Wrecked || Math.Abs(v.Speed) > 1.5 || v.FreeSeats() == 0) continue;
                double d = v.DistanceTo(s.X, s.Y);
                if (d <= nearest)
                {
                    nearest = d;
                    best = v;
                }
            }
            return best;
        }

        private void Mount(Soldier s)
        {
            Vehicle v = MountableBy(s);
            if (v == null) return;
            // Al volante si está libre; si no, a la caja.
            int seat = -1;
            for (int i = 0; i < v.Places && seat < 0; i++)
            {
                if (v.Seats[i] < 0) seat = i;
            }
            v.Seats[seat] = s.Id;
            s.Riding = v.Id;
            s.Seat = seat;
            s.Intent.Drive = 0.0;
            s.Intent.Turn = 0.0;
            v.SeatPosition(seat, out s.X, out s.Y);
            s.Speed = 0.0;
            Metrics.Mounts++;
            Events.Add(new GameEvent(Tick, GameEvent.Mounted, s.Id, v.Id, s.X, s.Y));
        }

        /// <summary>Sitio libre para bajar: a su costado, detrás, al otro costado o delante. Null si no hay.</summary>
        public double[] ExitPoint(Soldier s)
        {
            if (s.Riding < 0) return null;
            Vehicle v = World.Vehicles[s.Riding];
            double fx = v.ForwardX;
            double fy = v.ForwardY;
            double across = Vehicle.SeatAcross[s.Seat] >= 0.0 ? 1.0 : -1.0;
            double side = Vehicle.Width / 2.0 + 0.8;
            double along = Vehicle.SeatAlong[s.Seat];
            double[][] tries = {
                new double[] { along, across * side }, new double[] { -Vehicle.Length / 2.0 - 0.8, 0.0 },
                new double[] { along, -across * side }, new double[] { Vehicle.Length / 2.0 + 0.8, 0.0 },
                new double[] { 0.0, across * side }, new double[] { 0.0, -across * side }
            };
            foreach (double[] t in tries)
            {
                double x = v.X + fx * t[0] - fy * t[1];
                double y = v.Y + fy * t[0] + fx * t[1];
                if (!Collides(x, y)) return new double[] { x, y };
            }
            // Pegado a un muro: cualquier sitio libre en dos anillos alrededor de la caja (F03-026).
            for (int ring = 1; ring <= 2; ring++)
            {
                for (int k = 0; k < 16; k++)
                {
                    double a = 2.0 * Math.PI * k / 16.0;
                    double ra = Math.Cos(a) * (Vehicle.Length / 2.0 + 0.6 * ring);
                    double rs = Math.Sin(a) * (Vehicle.Width / 2.0 + 0.6 * ring);
                    double x = v.X + fx * ra - fy * rs;
                    double y = v.Y + fy * ra + fx * rs;
                    if (!Collides(x, y) && (ring == 2 || World.WalkableLine(s.X, s.Y, x, y))) return new double[] { x, y };
                }
            }
            return null;
        }

        private void Dismount(Soldier s)
        {
            Vehicle v = World.Vehicles[s.Riding];
            if (Math.Abs(v.Speed) > 1.5) return;
            double[] p = ExitPoint(s);
            if (p == null) return;
            int vehicle = s.Riding;
            Vacate(s);
            s.X = p[0];
            s.Y = p[1];
            Metrics.Dismounts++;
            Events.Add(new GameEvent(Tick, GameEvent.Dismounted, s.Id, vehicle, s.X, s.Y));
        }

        private void Vacate(Soldier s)
        {
            if (s.Riding < 0) return;
            Vehicle v = World.Vehicles[s.Riding];
            if (s.Seat >= 0 && v.Seats[s.Seat] == s.Id) v.Seats[s.Seat] = -1;
            s.Riding = -1;
            s.Seat = -1;
        }

        /// <summary>
        /// Avanza un camión con lo que pide su conductor. Si la nueva pose toca un muro o a alguien a pie, se
        /// queda donde estaba y se para: ni atraviesa ni atropella.
        /// </summary>
        private void Drive(Vehicle v)
        {
            double throttle = 0.0;
            double turn = 0.0;
            if (v.Driver >= 0)
            {
                Intent intent = Soldiers[v.Driver].Intent;
                throttle = Math.Max(-1.0, Math.Min(1.0, intent.Drive));
                turn = Math.Max(-1.0, Math.Min(1.0, intent.Turn));
            }
            if (v.Wrecked) throttle = 0.0;
            double dt = 1.0 / TicksPerSecond;
            double steer = turn * Vehicle.MaxSteer;
            double change = Vehicle.SteerRate * dt;
            v.Steer += Math.Max(-change, Math.Min(change, steer - v.Steer));
            double speed = v.Speed;
            if (throttle > 0.0) speed += (speed < 0.0 ? Vehicle.Braking : Vehicle.Acceleration * throttle) * dt;
            else if (throttle < 0.0) speed += (speed > 0.0 ? -Vehicle.Braking : Vehicle.Acceleration * throttle) * dt;
            else speed = speed > 0.0 ? Math.Max(0.0, speed - Vehicle.Drag * dt) : Math.Min(0.0, speed + Vehicle.Drag * dt);
            speed = Math.Max(-Vehicle.MaxReverse, Math.Min(Vehicle.MaxSpeed, speed));
            v.Speed = speed;
            if (Math.Abs(speed) > 1e-6)
            {
                double heading = v.Heading + speed / Vehicle.Wheelbase * Math.Tan(v.Steer) * dt;
                double x = v.X + Math.Cos(heading) * speed * dt;
                double y = v.Y + Math.Sin(heading) * speed * dt;
                if (Vehicle.Blocked(World, x, y, heading) || HitsSomeoneOnFoot(v, x, y, heading))
                {
                    v.Speed = 0.0;
                }
                else
                {
                    Metrics.VehicleMeters += Math.Abs(speed) * dt;
                    v.X = x;
                    v.Y = y;
                    v.Heading = heading;
                }
            }
            for (int i = 0; i < Vehicle.SeatCount; i++)
            {
                if (v.Seats[i] < 0) continue;
                Soldier r = Soldiers[v.Seats[i]];
                v.SeatPosition(i, out r.X, out r.Y);
                r.Speed = Math.Abs(v.Speed);
            }
        }

        private bool HitsSomeoneOnFoot(Vehicle v, double x, double y, double heading)
        {
            Vehicle moved = new Vehicle(v.Id, v.Side, x, y, heading);
            foreach (Soldier s in Soldiers)
            {
                if (!s.Alive || s.Riding >= 0) continue;
                if (moved.Overlaps(s.X, s.Y, World.BodyRadius)) return true;
            }
            foreach (Vehicle o in World.Vehicles)
            {
                if (o == v) continue;
                if (moved.DistanceTo(o.X, o.Y) < Vehicle.Width / 2.0 || o.DistanceTo(x, y) < Vehicle.Width / 2.0) return true;
            }
            return false;
        }

        /// <summary>El paso cambió: todos los bots vuelven a buscar camino y los mandos replanean.</summary>
        private void MapChanged()
        {
            foreach (Soldier s in Soldiers) s.Mind.RepathTick = Tick;
            replan = true;
        }

        private static void Turn(Soldier s, double x, double y)
        {
            // Giro limitado: nadie se encara al instante, pero afinar la puntería es inmediato.
            if (s.LookX * x + s.LookY * y > 0.99)
            {
                s.LookX = x;
                s.LookY = y;
                return;
            }
            double nx = s.LookX + (x - s.LookX) * 0.35;
            double ny = s.LookY + (y - s.LookY) * 0.35;
            double n = Math.Sqrt(nx * nx + ny * ny);
            if (n < 0.05)
            {
                nx = -s.LookY;
                ny = s.LookX;
                n = 1.0;
            }
            s.LookX = nx / n;
            s.LookY = ny / n;
        }

        private void Shoot(Soldier shooter)
        {
            Weapon weapon = shooter.Weapon;
            int interval = weapon.IntervalTicks + (int)(rng.NextDouble() * Math.Min(8, weapon.IntervalTicks));
            if (shooter.ControllerId != Soldier.AiController)
            {
                // El jugador dispara a la cadencia del arma, sin la pausa al azar de la IA: con el gatillo pisado
                // una automática suena seguida. Las cadencias que no caen en ticks enteros alternan sin estado.
                interval = weapon.PlayerIntervalTicks > 0 ? weapon.PlayerIntervalTicks : weapon.IntervalTicks;
                if (weapon.Automatic() && weapon.Rpm > 0.0)
                {
                    double ticks = TicksPerSecond * 60.0 / weapon.Rpm;
                    int whole = (int)Math.Floor(ticks);
                    double phase = (Tick * 0.6180339887498949) % 1.0;
                    interval = Math.Max(1, whole + (ticks - whole > phase ? 1 : 0));
                }
            }
            shooter.NextShotTick = Tick + interval;
            shooter.LastShotTick = Tick;
            Metrics.Shots++;
            if (weapon.Sidearm) Metrics.SidearmShots++;
            shooter.Rounds--;
            Warm(shooter);
            // El arma dispersa igual para todos. El pulso de la IA es un error añadido;
            // el del jugador ya lo pone su propia mano.
            double spread = weapon.Spread + 0.05 * (1.0 - shooter.Steady) + 0.08 * shooter.Suppression + 0.02 * shooter.Fatigue;
            if (shooter.ControllerId == Soldier.AiController) spread += AiError(shooter) * (0.043 + 0.03 * (1.0 - shooter.Experience));
            if (shooter.Speed > 0.5) spread += 0.03;
            if (shooter.Crouched) spread *= 0.8;
            if (shooter.Prone) spread *= 0.8;
            bool scoped = shooter.ControllerId != Soldier.AiController && shooter.Kind == Arsenal.Sniper
                && !weapon.Sidearm && shooter.Intent.Aim && shooter.Speed < 0.5;
            if (scoped) spread *= 0.4;
            if (shooter.HoldingBreath) spread *= BreathSpread;
            if (Rested(shooter)) spread *= shooter.Prone ? 0.9 : 0.65;
            if (Sliding(shooter)) spread += 0.05;
            if (Shocked(shooter)) spread += 0.03;
            if (FieldKits && shooter.Kind == 1 && shooter.Prone && shooter.Intent.Aim && !weapon.Sidearm) spread *= 0.7;
            shooter.Steady *= weapon.KeepAfterShot();
            double aim = rng.NextCentered() * spread;
            double maxRange = scoped ? 185.0 : 150.0;
            double eyeX = shooter.EyeX, eyeY = shooter.EyeY;
            // F03-040: la escopeta lanza varios perdigones alrededor del primero. Con un solo proyectil, el orden
            // de los números aleatorios es el de antes. Solo el primero suprime, se oye y deja la estela del disparo.
            int pellets = Math.Max(1, weapon.Pellets);
            for (int pellet = 0; pellet < pellets; pellet++)
            {
                double e = pellet == 0 ? aim : aim + rng.NextCentered() * weapon.PelletSpread;
                double ux = shooter.LookX - shooter.LookY * e;
                double uy = shooter.LookY + shooter.LookX * e;
                double n = Math.Sqrt(ux * ux + uy * uy);
                ux /= n;
                uy /= n;
                Soldier victim = null;
                bool wood = false;
                double victimX = 0.0, victimY = 0.0;
                double nearest = maxRange;
                Vehicle plate = Shielded(shooter, ux, uy, ref nearest);
                foreach (Soldier t in Soldiers)
                {
                    if (t.Side == shooter.Side || !t.Alive || ArmorOf(t) != null) continue;
                    double dx = t.X - eyeX;
                    double dy = t.Y - eyeY;
                    double along = dx * ux + dy * uy;
                    if (along < 0.0 || along > maxRange) continue;
                    double across = Math.Abs(dx * uy - dy * ux);
                    if (across > 2.0) continue;
                    double tx, ty;
                    bool through = false;
                    if (!Exposes(World, eyeX, eyeY, t, out tx, out ty))
                    {
                        through = weapon.Pierces && World.OnlyWoodBetween(eyeX, eyeY, t.X, t.Y);
                        if (!through) continue;
                        tx = t.X;
                        ty = t.Y;
                    }
                    bool peeking = tx != t.X || ty != t.Y;
                    if (peeking) across = Math.Abs((tx - eyeX) * uy - (ty - eyeY) * ux);
                    if (pellet == 0) t.Suppression = Math.Min(1.0, t.Suppression + 0.22);
                    double width = peeking ? LeanWidth : t.Prone ? 0.2 : t.Crouched ? 0.28 : 0.38;
                    // Acertar a quien corre es más difícil cuanto más lejos está.
                    if (t.Speed > 2.0) width *= Math.Max(0.35, 1.0 - along / 70.0);
                    if (across < width && along < nearest && PassesAtBodyHeight(shooter, t, along))
                    {
                        nearest = along;
                        victim = t;
                        wood = through;
                        victimX = tx;
                        victimY = ty;
                    }
                }
                if (pellet == 0)
                {
                    perception.Hear(shooter, Soldiers, Tick);
                    double reach = victim != null || plate != null ? nearest : GroundReach(shooter, World.Reach(eyeX, eyeY, ux, uy, scoped ? maxRange : 90.0), ux, uy);
                    Events.Add(new GameEvent(Tick, GameEvent.Shot, shooter.Id, -1, eyeX + ux * reach, eyeY + uy * reach));
                }
                if (victim == null)
                {
                    if (plate == null) continue;
                    Events.Add(new GameEvent(Tick, GameEvent.ArmorHit, shooter.Id, plate.Id, eyeX + ux * nearest, eyeY + uy * nearest));
                    if (weapon.Pierces && plate.Side != shooter.Side) Batter(plate, ArmorScratch, shooter.Id);
                    continue;
                }
                if (World.CoverAgainst(victimX, victimY, eyeX, eyeY) > 0)
                {
                    double block = 0.3;
                    if (victim.Crouched) block = Tick - victim.LastShotTick < 30 ? 0.3 : 0.7;
                    if (rng.NextDouble() < block) continue;
                }
                Metrics.Hits++;
                // F03-036: el subfusil, la pistola, la escopeta y el fusil ametrallador pierden fuerza con la distancia.
                double damage = (weapon.DamageMin + rng.NextDouble() * (weapon.DamageMax - weapon.DamageMin)) * weapon.DamageScale(nearest);
                if (wood)
                {
                    damage *= WoodKeep;
                    Metrics.WoodHits++;
                }
                if (HeadHit(shooter, victim, nearest, shooter.Kind == Arsenal.Sniper))
                {
                    victim.PendingHead = true;
                    // Solo el jugador apunta a una altura: su tiro a la cabeza hace más daño. La IA no cambia.
                    if (shooter.ControllerId != Soldier.AiController && shooter.Intent.HasAimSlope) damage *= HeadMultiplier;
                }
                victim.PendingDamage += damage;
                victim.PendingFrom = shooter.Id;
                Events.Add(new GameEvent(Tick, GameEvent.Hit, victim.Id, shooter.Id, victim.X, victim.Y));
            }
        }

        /// <summary>F03-040: un fusilero de cada cuatro lleva la carabina de palanca. La escopeta solo la elige el jugador.</summary>
        private static int AiVariant(Arsenal arsenal, int side, int kind, int id)
        {
            if (arsenal.GetAlternative(side, kind) == null) return 0;
            int n = arsenal.LongCount(side, kind);
            // Algo de variedad visible en los bots con armas de su mismo papel; las escopetas siguen siendo del jugador.
            if (kind == 0) return id % 4 == 3 ? 1 : (id % 8 == 1 && n > 3) ? 3 : 0;
            if (kind == 1) return id % 3 == 2 && n > 2 ? 2 : 0;
            if (kind == Arsenal.Assault) return id % 4 == 1 && n > 2 ? 2 : 0;
            // La escopeta es solo del jugador: un bot con ella cruza calles al descubierto para llegar a 25 m
            // (expuestos en calle 83,7 por mil frente al límite de 80 en el Pueblo de pruebas).
            return 0;
        }

        /// <summary>
        /// F03-040: el jugador elige el arma larga de su soldado al desplegar. Con otra arma empieza con el
        /// cargador y la reserva de esa arma. Devuelve "" si se acepta o el motivo si no.
        /// </summary>
        public string ChooseWeapon(int controllerId, int soldierId, int variant)
        {
            Soldier s = Soldiers[soldierId];
            if (controllerId == Soldier.AiController || s.ControllerId != controllerId) return "no controlas a ese soldado";
            if (variant < 0 || variant >= arsenal.LongCount(s.Side, s.Kind)) return "esa clase no tiene esa arma";
            if (variant == s.Variant) return "";
            Undeploy(s);
            s.Variant = variant;
            s.Primary = arsenal.Long(s.Side, s.Kind, variant);
            s.ReloadUntil = 0;
            if (s.Slot == 0) s.Rounds = s.Primary.Rounds;
            else s.OtherRounds = s.Primary.Rounds;
            FillReserve(s);
            return "";
        }

        /// <summary>Error de mano de un bot según la dificultad. Solo afecta a los enemigos del jugador.</summary>
        private double AiError(Soldier shooter)
        {
            if (humanSide < 0 || shooter.Side == humanSide) return 1.0;
            return difficulty <= 0 ? 1.6 : difficulty >= 2 ? 0.7 : 1.0;
        }

        private void Wound(Soldier s)
        {
            s.RebuildProgress = 0;
            s.RebuildTarget = -1;
            s.BandageProgress = 0;
            s.BandageTarget = -1;
            // Tanto el jugador como la IA necesitan volver a solicitar el vendaje.
            s.Intent.Bandage = false;
            s.Health -= s.PendingDamage;
            s.PendingDamage = 0.0;
            if (s.Health <= 0.0) Kill(s, Soldiers[s.PendingFrom]);
            s.PendingHead = false;
        }

        private void Kill(Soldier victim, Soldier shooter)
        {
            Vacate(victim);
            victim.Alive = false;
            victim.Deaths++;
            // Un tiro en la cabeza no deja reanimar: queda fuera de combate hasta reaparecer.
            bool head = victim.PendingHead;
            victim.DownedAt = FieldKits && !head ? Tick : -1;
            victim.RespawnTick = Tick + (FieldKits ? 8 * TicksPerSecond : 100);
            victim.ControllerId = Soldier.AiController;
            Undeploy(victim);
            victim.BurnUntil = 0;
            victim.Speed = 0.0;
            victim.Dragging = -1;
            // Una baja propia (granada) no cuenta como baja enemiga.
            bool enemy = shooter.Side != victim.Side;
            if (enemy) shooter.Kills++;
            foreach (Soldier friend in Soldiers)
            {
                if (friend.Side != victim.Side || !friend.Alive) continue;
                double dx = friend.X - victim.X;
                double dy = friend.Y - victim.Y;
                if (dx * dx + dy * dy < 18.0 * 18.0) friend.Morale = Math.Max(0.0, friend.Morale - (victim.Role == Role.Leader ? 0.2 : 0.12));
            }
            if (enemy) shooter.Morale = Math.Min(1.0, shooter.Morale + 0.1);
            Metrics.Deaths++;
            Squads[ViewIndex(victim)].LossesSinceOrder++;
            Events.Add(new GameEvent(Tick, GameEvent.Death, victim.Id, shooter.Id, victim.X, victim.Y));
            if (head) Events.Add(new GameEvent(Tick, GameEvent.Headshot, victim.Id, shooter.Id, victim.X, victim.Y));
        }

        // ---- usado por las reglas ------------------------------------------

        /// <summary>Los refuerzos entran por un sector propio (orden 'relevos').</summary>
        public readonly bool ForwardSpawn;
        /// <summary>Con un enemigo a menos de esto, por ese sector no entra nadie.</summary>
        private const double QuietRadius = 60.0;

        /// <summary>
        /// Lleva a quien acaba de reaparecer al sector propio más avanzado: el que tiene más cerca uno que no es suyo.
        /// Sin sector tranquilo se queda en la base. Entra por detrás de la bandera, mirando al frente.
        /// </summary>
        public void Advance(Soldier s)
        {
            Sector best = null, front = null;
            double least = double.MaxValue;
            foreach (Sector own in World.Sectors)
            {
                if (own.Owner != s.Side || !Quiet(own, s.Side)) continue;
                foreach (Sector other in World.Sectors)
                {
                    if (other.Owner == s.Side) continue;
                    double d = (own.X - other.X) * (own.X - other.X) + (own.Y - other.Y) * (own.Y - other.Y);
                    if (d >= least) continue;
                    least = d;
                    best = own;
                    front = other;
                }
            }
            if (best == null) return;
            double fx = front.X - best.X, fy = front.Y - best.Y, length = Math.Sqrt(fx * fx + fy * fy);
            fx /= length;
            fy /= length;
            double back = 10.0 + s.SquadIndex % 4 * 3.0, along = (s.Member - 3.5) * 2.0;
            int cell = World.NearestFree(best.X - fx * back - fy * along, best.Y - fy * back + fx * along, s.Side == 0 ? 1 : -1, true);
            if (Collides(World.CellX(cell), World.CellY(cell))) return;
            s.X = World.CellX(cell);
            s.Y = World.CellY(cell);
            s.LookX = fx;
            s.LookY = fy;
        }

        private bool Quiet(Sector sector, int side)
        {
            foreach (Soldier o in Soldiers)
                if (o.Side != side && o.Alive && (o.X - sector.X) * (o.X - sector.X) + (o.Y - sector.Y) * (o.Y - sector.Y) < QuietRadius * QuietRadius) return false;
            return true;
        }

        public void Spawn(Soldier s)
        {
            int squads = commanders[s.Side].Squads.Length;
            double top = World.Top(s.Side), bottom = World.Bottom(s.Side);
            double y = (bottom - top) * (s.SquadIndex + 1.0) / (squads + 1.0) + (s.Member - 2.5) * 2.0;
            double offset = s.Member % 2 * 2.0 - 1.0;
            // El bando 1 es el reflejo exacto del 0.
            s.X = s.Side == 0 ? World.BaseX[0] + offset : World.BaseX[1] - offset;
            s.Y = s.Side == 0 ? top + y : bottom - y;
            // En el campo de entrenamiento, cada escuadra de blancos ocupa una distancia: 50, 100, 150 y 200 m.
            if (s.Side == dummySide) s.X = World.BaseX[0] + 50.0 * (1 + s.SquadIndex % 4) + offset;
            // P1 · Era: la fase puede tener un punto de aparición propio para el bando; ahí aparece agrupado,
            // una escuadra por fila, de espaldas al resto del mapa.
            if (Offensive != null)
            {
                Phase phase = Offensive.Phases[Offensive.Current];
                if (!double.IsNaN(phase.SpawnX[s.Side]))
                {
                    double back = phase.SpawnX[s.Side] < World.Width / 2.0 ? -1.0 : 1.0;
                    s.X = phase.SpawnX[s.Side] + back * (s.SquadIndex % squads) * 2.5;
                    s.Y = phase.SpawnY[s.Side] + (s.Member - 3.5) * 1.6;
                }
            }
            // F03-040: tampoco dentro de un edificio ni en su corral: si no tiene puertas, no podría salir.
            // Ni en un patio sin salida: solo se conocen en los mapas de rejilla fina.
            if (World.Collides(s.X, s.Y) || !World.OpenGround(s.X, s.Y)
                || World.Fine && !World.IsFree(World.StandCell(s.X, s.Y, s.Side == 0 ? 1 : -1)))
            {
                int free = World.NearestFree(s.X, s.Y, s.Side == 0 ? 1 : -1, true);
                s.X = World.CellX(free);
                s.Y = World.CellY(free);
            }
            // Un camión aparcado en la base no está en la rejilla: se aparta en anillos hasta un sitio libre.
            for (int ring = 1; ring <= 8 && Collides(s.X, s.Y); ring++)
            {
                double best = 1e18;
                double bx = s.X;
                double by = s.Y;
                for (int k = 0; k < 8 * ring; k++)
                {
                    double a = 2.0 * Math.PI * k / (8 * ring);
                    double px = s.X + Math.Cos(a) * ring;
                    double py = s.Y + Math.Sin(a) * ring;
                    double d = Math.Abs(px - (s.Side == 0 ? World.BaseX[0] : World.BaseX[1]));
                    if (!Collides(px, py) && d < best)
                    {
                        best = d;
                        bx = px;
                        by = py;
                    }
                }
                s.X = bx;
                s.Y = by;
            }
            s.LookX = s.Side == 0 ? 1.0 : -1.0;
            s.LookY = 0.0;
            s.Alive = true;
            // Los reclutas empiezan heridos para poder practicar con blancos que no disparan.
            s.Health = dummySide >= 0 && s.Side == 0 && Tick == 0 ? 55.0 : 100.0;
            s.BandageProgress = 0;
            s.BandageTarget = -1;
            s.RebuildProgress = 0;
            s.RebuildTarget = -1;
            Vacate(s);
            s.Suppression = 0.0;
            s.Fatigue = 0.0;
            s.Winded = false;
            s.Morale = 0.65 + 0.35 * s.Experience;
            s.Crouched = false;
            s.Prone = false;
            s.NextShotTick = Tick;
            s.LastShotTick = -1000;
            s.BurnUntil = 0;
            if (s.ControllerId == Soldier.AiController) DropSupportWeapon(s);
            Undeploy(s);
            s.Slot = 0;
            s.Rounds = s.MagazineSize();
            s.OtherRounds = s.HasSidearm ? s.Secondary.Rounds : 0;
            FillReserve(s);
            s.SwitchTick = -1000;
            s.Grenades = s.Kind == Arsenal.Assault ? Grenade.PerLife : s.Kind == 0 || (FieldKits && s.Kind == Arsenal.Engineer) ? 1 : 0;
            s.Bandages = s.MaxBandages;
            s.Syringes = s.IsMedic ? Soldier.SyringesPerLife : 0;
            s.PendingHead = false;
            s.DownedAt = -1;
            s.SurrenderUntil = 0;
            s.HasBeenRevived = false;
            s.UsedRevival = false;
            s.AidUntil = 0;
            s.AidCharges = 0;
            s.LastThrowTick = -1000;
            s.ReloadUntil = 0;
            s.Steady = 0.0;
            s.Dragging = -1;
            s.Rest();
            s.Knowledge.Clear();
            // Quien entra de refuerzo sabe que hay una batalla: solo está en calma quien abre la partida.
            if (Tick > 0) s.Knowledge.AlarmTick = Tick;
            s.Mind.Reset(Tick);
            s.Intent.Stop();
        }

        /// <summary>Ofensiva en curso, para el marcador; null en conquista.</summary>
        public OffensiveRule Offensive;

        public void Replan()
        {
            replan = true;
        }

        /// <summary>El mando sabe por reglamento que debe atacar.</summary>
        public void SetAttacker(int side)
        {
            commanders[side].SetAttacker();
        }

        public int SideSize(int side)
        {
            int n = 0;
            foreach (Soldier s in Soldiers)
            {
                if (s.Side == side) n++;
            }
            return n;
        }

        public void SectorSecured(int index)
        {
            Events.Add(new GameEvent(Tick, GameEvent.Secured, index, -1, World.Sectors[index].X, World.Sectors[index].Y));
            replan = true;
        }

        public void PhaseChanged(int phase)
        {
            Events.Add(new GameEvent(Tick, GameEvent.PhaseChange, phase, -1, 0.0, 0.0));
        }

        public void SectorChanged(int index, int before, int after)
        {
            Events.Add(new GameEvent(Tick, GameEvent.SectorChange, index, after, World.Sectors[index].X, World.Sectors[index].Y));
            replan = true;
            Metrics.SectorChanges++;
            if (before >= 0)
            {
                Metrics.SectorLosses++;
                lossTick[index] = Tick;
                lossSide[index] = before;
            }
        }

        private void TrackResponses()
        {
            for (int i = 0; i < lossTick.Length; i++)
            {
                if (lossTick[i] < 0) continue;
                foreach (Squad q in Squads)
                {
                    if (q.Side != lossSide[i] || q.SectorIndex != i || q.AliveCount == 0) continue;
                    double dx = q.CenterX - World.Sectors[i].X;
                    double dy = q.CenterY - World.Sectors[i].Y;
                    if (dx * dx + dy * dy > 45.0 * 45.0) continue;
                    Metrics.SectorResponses++;
                    Metrics.ResponseTicks += Tick - lossTick[i];
                    lossTick[i] = -1;
                    break;
                }
            }
        }

        public void Finish(int winner, string reason)
        {
            Finished = true;
            Winner = winner;
            EndReason = reason;
        }
    }
}
