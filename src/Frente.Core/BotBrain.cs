using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>
    /// Todo lo que un bot puede consultar. No da acceso a los adversarios:
    /// la percepción limitada está garantizada por el tipo, no por disciplina.
    /// </summary>
    public sealed class BotView
    {
        public readonly World World;
        public readonly Squad Squad;
        public readonly Soldier[] Friends;
        public int Tick;
        /// <summary>-1 torpe, 0 normal, 1 hábil. Cambia cómo decide, nunca lo que sabe.</summary>
        public int Skill;
        /// <summary>Granadas en juego. El bot solo mira las de su bando: los suyos avisan al lanzarlas.</summary>
        public List<Grenade> Grenades = new List<Grenade>();
        public List<FirePatch> Fires = new List<FirePatch>();
        /// <summary>Los sanitarios bot reaniman en esta partida.</summary>
        public bool Revival;
        /// <summary>El asalto general sale a la carga.</summary>
        public bool Charge;

        public BotView(World world, Squad squad, Soldier[] friends)
        {
            World = world;
            Squad = squad;
            Friends = friends;
        }
    }

    /// <summary>Decisión individual por utilidad. Escribe una intención y el motivo.</summary>
    public sealed partial class BotBrain
    {
        private readonly Pathfinder pathfinder;

        /// <summary>Salida escalonada, parejas y vistazos. Se apaga solo para comparar en las pruebas.</summary>
        public bool Natural = true;

        public BotBrain(World world)
        {
            pathfinder = new Pathfinder(world);
        }

        /// <summary>Distancia a la que el sanitario acude a un herido de su escuadra.</summary>
        public const double MedicCallRange = 25.0;
        /// <summary>Con más salud que esto, el sanitario no deja su puesto por él.</summary>
        public const double WorthTheWalk = 60.0;

        public bool Sweeps = true;
        private const int SweepTicks = 15 * Simulation.TicksPerSecond;
        private const int SweepPoints = 3;
        private const double SweepRadius = 9.0;

        /// <summary>
        /// Llegó donde creía que había alguien y no está: mira tres puntos alrededor antes de volver a su puesto.
        /// Los elige por geometría; no sabe dónde se ha metido.
        /// </summary>
        private bool Sweep(Soldier me, World world, int seen, int remembered, bool threatened, int tick)
        {
            BotMind mind = me.Mind;
            if (!Sweeps || seen >= 0 || mind.Shaken || me.Suppression >= 0.3)
            {
                mind.SweepUntil = 0;
                return false;
            }
            if (tick >= mind.SweepUntil || threatened || remembered >= 0) return false;
            while (mind.SweepStep < SweepPoints)
            {
                double a = me.Id * 2.4 + mind.SweepStep * 2.0 * Math.PI / SweepPoints;
                double x, y;
                bool room = Room(me, world, a, out x, out y);
                // Ver el sitio basta: no hace falta pisarlo.
                if (Distance(me.X, me.Y, x, y) > 4.0 || !world.LineOfSight(me.X, me.Y, x, y))
                {
                    Travel(me, world, x, y, false, tick);
                    mind.Target = -1;
                    mind.Reason = room ? "registra la casa" : "registra los alrededores";
                    return true;
                }
                mind.SweepStep++;
            }
            mind.SweepUntil = 0;
            return false;
        }

        /// <summary>
        /// Punto que mirar en esa dirección: si allí hay una habitación, su rincón más apartado; si no, un punto del
        /// círculo. Es geometría del mapa: no sabe si hay alguien dentro.
        /// </summary>
        private static bool Room(Soldier me, World world, double angle, out double x, out double y)
        {
            BotMind mind = me.Mind;
            x = Math.Max(2.0, Math.Min(world.Width - 2.0, mind.SweepX + Math.Cos(angle) * SweepRadius));
            y = Math.Max(2.0, Math.Min(world.Height - 2.0, mind.SweepY + Math.Sin(angle) * SweepRadius));
            double farthest = 2.5;
            bool found = false;
            int reach = (int)(SweepRadius / World.CellSize);
            int home = world.CellAt(mind.SweepX, mind.SweepY);
            for (int dy = -reach; dy <= reach; dy++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int column = home % world.Columns + dx, row = home / world.Columns + dy;
                    if (column < 0 || row < 0 || column >= world.Columns || row >= world.Rows) continue;
                    int cell = row * world.Columns + column;
                    if (!world.IsFree(cell)) continue;
                    double cx = world.CellX(cell) - mind.SweepX, cy = world.CellY(cell) - mind.SweepY;
                    double d = Math.Sqrt(cx * cx + cy * cy);
                    // Un tercio del círculo por punto.
                    if (d <= farthest || d > SweepRadius || cx * Math.Cos(angle) + cy * Math.Sin(angle) < 0.5 * d) continue;
                    if (!world.InsideHouse(world.CellX(cell), world.CellY(cell))) continue;
                    farthest = d;
                    x = world.CellX(cell);
                    y = world.CellY(cell);
                    found = true;
                }
            return found;
        }

        /// <summary>Lo que dura la carga tras el silbato: salen todos a la vez, sin saltos por turnos.</summary>
        public const int ChargeTicks = 8 * Simulation.TicksPerSecond;

        /// <summary>Hasta dónde va el sanitario a por un caído, y con cuánto margen antes de que sea tarde.</summary>
        public const double ReviveCallRange = 20.0;
        private const double MedicPace = 4.4;

        /// <summary>
        /// El caído de su bando más cercano al que llega a tiempo y que no atiende ya otro sanitario. No mira a los
        /// adversarios: de los suyos sabe dónde caen, como el jugador por el mapa.
        /// </summary>
        private static Soldier DownedMate(Soldier me, BotView view, int tick)
        {
            Soldier best = null;
            double nearest = ReviveCallRange;
            foreach (Soldier p in view.Friends)
            {
                if (p.Alive || p.DownedAt < 0 || p.HasBeenRevived) continue;
                double d = Distance(me.X, me.Y, p.X, p.Y);
                bool mine = me.BandageTarget == p.Id || me.Dragging == p.Id;
                if (!mine && tick + Simulation.ReviveDuration + (int)(d / MedicPace * Simulation.TicksPerSecond) >= p.RespawnTick) continue;
                if (mine) d = 0.0;
                if (d > nearest || (d == nearest && best != null) || Attended(me, p, d, view.Friends)) continue;
                nearest = d;
                best = p;
            }
            return best;
        }

        /// <summary>Otro sanitario lo atiende ya, o está más cerca y libre. A igual distancia va el de menor número.</summary>
        private static bool Attended(Soldier me, Soldier patient, double mine, Soldier[] friends)
        {
            foreach (Soldier m in friends)
            {
                if (m == me || !m.Alive || !m.IsMedic || m.Syringes <= 0) continue;
                if (m.BandageTarget == patient.Id || m.Dragging == patient.Id) return true;
                if (m.ControllerId != Soldier.AiController || m.BandageTarget >= 0 || m.Suppression >= 0.3) continue;
                double d = Distance(m.X, m.Y, patient.X, patient.Y);
                if (d < mine || (d == mine && m.Id < me.Id)) return true;
            }
            return false;
        }

        /// <summary>Acude, saca al caído del descubierto si hay dónde, y lo reanima. False si no hay a quién o es una locura.</summary>
        private bool Rescue(Soldier me, BotView view, int seen, int threat, bool threatened, int tick)
        {
            if (!view.Revival || !me.IsMedic || me.Syringes <= 0 || seen >= 0 || me.Suppression >= 0.45 || me.ReloadUntil != 0) return false;
            Soldier patient = DownedMate(me, view, tick);
            if (patient == null) return false;
            World world = view.World;
            Knowledge know = me.Knowledge;
            bool wary = threat >= 0 && tick - know.Tick[threat] < WaryTicks;
            bool exposed = wary && world.CoverAgainst(patient.X, patient.Y, know.X[threat], know.Y[threat]) == 0
                && world.LineOfSight(patient.X, patient.Y, know.X[threat], know.Y[threat]);
            // Con el enemigo reciente mirando al caído no se cruza el descubierto.
            if (threatened && exposed && me.Dragging != patient.Id) return false;
            BotMind mind = me.Mind;
            Intent intent = me.Intent;
            mind.Target = -1;
            double d = Distance(me.X, me.Y, patient.X, patient.Y);
            if (d > 1.5 && me.Dragging != patient.Id)
            {
                Travel(me, world, patient.X, patient.Y, true, tick);
                mind.Reason = "corre a por un caído";
                return true;
            }
            if (exposed && me.BandageTarget != patient.Id && tick - patient.DownedAt < Simulation.DragLimit - Simulation.ReviveDuration - 40
                && FindCover(me, world, know.X[threat], know.Y[threat], tick)
                && Distance(me.X, me.Y, world.CellX(mind.CoverCell), world.CellY(mind.CoverCell)) > 0.9)
            {
                Travel(me, world, world.CellX(mind.CoverCell), world.CellY(mind.CoverCell), false, tick);
                intent.Drag = true;
                mind.Reason = "arrastra a un caído a cubierto";
                return true;
            }
            intent.Crouch = true;
            intent.Revive = true;
            LookAt(me, patient.X, patient.Y);
            mind.Reason = "reanima a un caído";
            return true;
        }

        /// <summary>El compañero de escuadra más grave que necesita vendaje y está a su alcance.</summary>
        private static Soldier WoundedMate(Soldier me, Squad squad)
        {
            Soldier best = null;
            foreach (Soldier m in squad.Members)
            {
                if (m == me || !m.Alive || m.Health >= WorthTheWalk) continue;
                if (Distance(me.X, me.Y, m.X, m.Y) > MedicCallRange) continue;
                if (best == null || m.Health < best.Health) best = m;
            }
            return best;
        }

        /// <summary>Revisión 5: distancia a la que un compañero oye pedir munición, y a la que se va a por una caja.</summary>
        public const double AmmoCallRange = 15.0;
        public const double AmmoWalk = 45.0;

        /// <summary>Peticiones de munición que oye el Apoyo: compañeros de escuadra cercanos con poca reserva. Uno sin nada cuenta doble.</summary>
        private static int AmmoCalls(Soldier me, Squad squad)
        {
            int calls = 0;
            foreach (Soldier m in squad.Members)
            {
                if (m == me || !m.Alive || m.Riding >= 0 || Distance(me.X, me.Y, m.X, m.Y) > AmmoCallRange) continue;
                if (m.PrimaryDry) calls += 2;
                else if (m.Reserve * 2 < m.MaxReserve) calls++;
            }
            return calls >= 2 ? calls : 0;
        }

        private static Soldier AmmoBoxFor(Soldier me, Soldier[] friends, int tick)
        {
            Soldier best = null;
            double bestD = AmmoWalk;
            foreach (Soldier o in friends)
            {
                if (o.AmmoCharges <= 0 || tick >= o.AmmoUntil) continue;
                double d = Distance(me.X, me.Y, o.AmmoX, o.AmmoY);
                if (d >= bestD) continue;
                bestD = d;
                best = o;
            }
            return best;
        }

        /// <summary>La casilla a la que <see cref="Travel"/> lleva para llegar a esa caja.</summary>
        private static int BoxCell(Soldier me, World world, Soldier box)
        {
            int cell = world.CellAt(box.AmmoX, box.AmmoY);
            return world.IsFree(cell) ? cell : world.NearestFree(box.AmmoX, box.AmmoY, me.Side == 0 ? 1 : -1);
        }

        /// <summary>F03-041: compañeros de la decisión en curso, para no elegir la cobertura que ya tiene otro.</summary>
        private Soldier[] friends = new Soldier[0];
        /// <summary>Cambia con cada orden: el mismo soldado no repite siempre las mismas calles.</summary>
        private int routeOrder;

        public void Decide(Soldier me, BotView view)
        {
            friends = view.Friends;
            routeOrder = view.Squad.OrderTick / 100;
            if (me.Riding >= 0)
            {
                Ride(me, view.World);
                return;
            }
            BotMind mind = me.Mind;
            Knowledge know = me.Knowledge;
            Squad squad = view.Squad;
            World world = view.World;
            int tick = view.Tick;

            int seen = -1;
            int remembered = -1;
            double seenScore = -1e18;
            double rememberedScore = -1e18;
            for (int e = 0; e < know.Tick.Length; e++)
            {
                if (know.Tick[e] < 0) continue;
                double d = Distance(me.X, me.Y, know.X[e], know.Y[e]);
                double score = know.Confidence[e] * 60.0 - d + (e == mind.Target ? 8.0 : 0.0);
                if (know.Visible[e])
                {
                    if (score > seenScore)
                    {
                        seenScore = score;
                        seen = e;
                    }
                }
                else if (score > rememberedScore)
                {
                    rememberedScore = score;
                    remembered = e;
                }
            }
            int threat = seen >= 0 ? seen : remembered;
            double threatDistance = threat < 0 ? 1e9 : Distance(me.X, me.Y, know.X[threat], know.Y[threat]);
            bool threatened = threat >= 0 && threatDistance < Perception.ViewRange && tick - know.Tick[threat] < 120;
            int cover = threat < 0 ? 0 : world.CoverAgainst(me.X, me.Y, know.X[threat], know.Y[threat]);

            double mirror = me.Side == 0 ? 1.0 : -1.0;
            // Quien llega tarde a un asalto no va solo detrás: espera al siguiente en la línea de partida.
            bool late = false;
            if (squad.Committed && squad.ReinforcementsLeft && tick - squad.AssaultTick > 200)
            {
                Sector front = world.Sectors[squad.SectorIndex];
                late = Distance(me.X, me.Y, front.X, front.Y) > 78.0;
            }
            bool gathering = !squad.RallyReached || squad.Following || squad.Holding || late;
            double goalX = gathering ? squad.RallySlotX[me.Member] : squad.SlotX[me.Member];
            double goalY = gathering ? squad.RallySlotY[me.Member] : squad.SlotY[me.Member];
            // F03-029: con una amenaza conocida, su puesto en la formación pasa a ser el sitio protegido más cercano a
            // ese puesto. Antes iba al puesto al descubierto, se cubría a unos metros y volvía al puesto: ida y vuelta
            // cada pocos segundos (≈156 veces por partida en el Pueblo).
            // Se mantiene mientras recuerde la amenaza (20 s), no solo los 6 s en que se siente amenazado: si no,
            // al olvidarla volvía al puesto descubierto y se la encontraba otra vez.
            bool wary = threat >= 0 && threatDistance < Perception.ViewRange && tick - know.Tick[threat] < WaryTicks;
            bool coveredGoal = false;
            int dangers = wary ? Dangers(me, threat, tick) : 0;
            // F03-040: también al seguir al jefe o al sostener un punto: su puesto pasa a la cobertura más cercana.
            // El puesto a cubierto que ya tenía vale mientras le proteja: antes bailaba con cada paso del enemigo.
            bool kept = wary && KeepsCover(me, world, goalX, goalY);
            if (kept || (wary && Exposed(world, know, goalX, goalY, dangers) > 0))
            {
                int near = kept ? mind.GoalCell : CoverNear(me, world, goalX, goalY, dangers);
                if (near >= 0)
                {
                    goalX = world.CellX(near);
                    goalY = world.CellY(near);
                    coveredGoal = true;
                }
                else if (KeepsShelter(me, world, goalX, goalY, tick))
                {
                    // Sin nada que proteja su puesto, vuelve a él por turnos y no en cuanto pisa la cobertura.
                    goalX = world.CellX(mind.CoverCell);
                    goalY = world.CellY(mind.CoverCell);
                    coveredGoal = true;
                }
            }
            double goalDistance = Distance(me.X, me.Y, goalX, goalY);
            // A un sitio protegido se llega del todo: a metro y medio puede seguir al descubierto.
            // Ya parado, no arranca por el empujón de un compañero: se pone en marcha a más de 1,2 m.
            double arrival = !coveredGoal ? 1.5 : mind.Action == BotAction.Advance ? 0.7 : 1.2;
            bool charging = view.Charge && seen < 0 && !threatened && squad.Committed && !squad.Garrison && !squad.Regrouping && tick - squad.AssaultTick < ChargeTicks;
            bool myTurn = charging || me.Member % 2 == squad.MovingHalf;
            // Salto cubierto: la otra mitad dispara o suprime ahora mismo. Es lo que el soldado ve hacer a los suyos.
            // Quien ya ha empezado el salto lo termina: pararse a mitad es peor (como en F02-010).
            // El torpe salta sin mirar si le cubren.
            bool covered = charging || view.Skill < 0 || squad.AliveCount <= 2 || Covering(squad, 1 - squad.MovingHalf);
            bool bound = false;
            bool inStreet = world.IsStreet(world.CellAt(me.X, me.Y));

            // Cada uno aguanta según su carácter.
            if (me.Morale < ShakenBelow - 0.05 * me.Temper) mind.Shaken = true;
            if (me.Morale > SteadyAbove - 0.05 * me.Temper || !squad.ReinforcementsLeft) mind.Shaken = false;

            BotAction best = BotAction.Hold;
            double bestValue = 0.2;
            string reason = "mantiene su puesto";

            if ((squad.SectorIndex >= 0 || squad.Following || squad.Holding) && goalDistance > arrival)
            {
                double value = 0.55;
                string why = squad.Holding ? "se cubre donde ordenó el jefe" : squad.Following ? "se reúne con su jefe" : squad.Regrouping ? "se repliega para reorganizarse" : gathering ? "va al punto de reunión" : "avanza hacia el sector";
                double squadDistance = Distance(squad.CenterX, squad.CenterY, goalX, goalY);
                // Espera a los suyos, pero no para siempre: a los 20 s da otro salto.
                int since = tick - mind.ActionSince;
                bool patient = mind.Action == BotAction.Advance ? since > 200 : since < 400;
                if (patient && squad.AliveCount > 1 && goalDistance > 16.0 && goalDistance + 16.0 < squadDistance)
                {
                    value = 0.1;
                    reason = "espera a su escuadra";
                }
                else if (threatened)
                {
                    // A cubierto y sin ser su turno, cubre a los demás en vez de seguir moviéndose.
                    // Sin nadie que le cubra, el salto vale menos que cubrirse o disparar.
                    value = squad.Regrouping ? 0.74 : myTurn ? (covered || mind.Action == BotAction.Advance ? 0.78 : 0.5) : cover > 0 ? 0.15 : 0.4;
                    bound = myTurn && !squad.Regrouping;
                    // En un asalto general los que cubren se quedan atrás solo mientras ven a quién disparar.
                    if (squad.Committed && !myTurn && seen < 0) value = 0.7;
                    why = myTurn ? (covered ? "avanza mientras le cubren" : "avanza sin cobertura de los suyos") : "avanza bajo amenaza";
                    if (charging && !gathering) why = "sale a la carga";
                    else if (!squad.Regrouping && !gathering && myTurn && world.Sectors[squad.SectorIndex].Owner != me.Side)
                    {
                        // Cuanto más se alarga un ataque sin conseguir el sector, más empuja quien tiene el turno.
                        value += Math.Min(0.3, (tick - squad.OrderTick) / 2000.0);
                        why = "asalta el sector por saltos";
                    }
                    value -= me.Suppression * 0.45;
                    // El temerario se lanza antes; sin aliento nadie empieza un salto.
                    value += 0.05 * me.Temper - (me.Winded && mind.Action != BotAction.Advance ? 0.15 : 0.0);
                }
                if (value + Keep(mind, BotAction.Advance, tick) > bestValue)
                {
                    best = BotAction.Advance;
                    bestValue = value + Keep(mind, BotAction.Advance, tick);
                    reason = why;
                }
            }
            // El alcance que cuenta es el del arma larga: con la pistola en la mano, volver a ella es rápido (F03-032).
            bool inRange = threatDistance <= me.Primary.Range;
            // Encima y con el arma descargada: culatazo. Si puede disparar, dispara.
            if (seen >= 0 && threatDistance < Simulation.MeleeReach - 0.3 && (me.Rounds == 0 || me.ReloadUntil > 0)) me.Intent.Melee = true;
            if (seen >= 0 && inRange)
            {
                double value = 0.9 - threatDistance / 200.0 + (cover == 1 ? 0.1 : 0.0) - me.Suppression * 0.3;
                if (value + Keep(mind, BotAction.Engage, tick) > bestValue)
                {
                    best = BotAction.Engage;
                    bestValue = value + Keep(mind, BotAction.Engage, tick);
                    reason = cover == 1 ? "dispara desde cobertura" : "dispara a quien ve";
                }
            }
            // Quien corre hacia una cobertura termina la carrera: dar media vuelta a mitad es lo peor.
            bool enRoute = mind.Action == BotAction.TakeCover && mind.CoverCell >= 0 && threat >= 0 && tick - know.Tick[threat] < 200
                && Distance(me.X, me.Y, world.CellX(mind.CoverCell), world.CellY(mind.CoverCell)) > 1.2;
            if ((threatened && cover == 0) || enRoute)
            {
                double value = 0.58 + me.Suppression * 0.5 + (me.Health < 60.0 ? 0.15 : 0.0) + (enRoute ? 0.2 : 0.0) - 0.04 * me.Temper
                    // Recién cambiado de cobertura y sin que le apunten, no sale corriendo a otra.
                    - (!enRoute && tick < mind.CoverAfter && me.Suppression < 0.35 && me.Health >= 60.0 ? 0.25 : 0.0);
                bool usable = value + Keep(mind, BotAction.TakeCover, tick) > bestValue
                    && (enRoute || FindCover(me, world, know.X[threat], know.Y[threat], tick));
                if (usable)
                {
                    best = BotAction.TakeCover;
                    bestValue = value + Keep(mind, BotAction.TakeCover, tick);
                    reason = me.Suppression > 0.3 ? "busca cobertura bajo fuego" : "busca una posición protegida";
                }
            }
            if (seen < 0 && remembered >= 0)
            {
                int age = tick - know.Tick[remembered];
                bool fresh = age < 70 && know.Confidence[remembered] > 0.6;
                if (fresh && inRange && (me.Kind == 1 || !myTurn))
                {
                    double value = me.Kind == 1 || !myTurn ? 0.6 : 0.45;
                    bool clear = world.LineOfSight(me.X, me.Y, know.X[remembered], know.Y[remembered]);
                    if (clear && value + Keep(mind, BotAction.Suppress, tick) > bestValue)
                    {
                        best = BotAction.Suppress;
                        bestValue = value + Keep(mind, BotAction.Suppress, tick);
                        reason = "cubre la última posición conocida";
                    }
                }
                if (!gathering && goalDistance < 18.0 && threatDistance < 32.0 && age > 40 && know.Confidence[remembered] > 0.3
                    && (mind.Action == BotAction.Investigate || (tick >= mind.CuriousAfter && !me.IsMedic && ItsMine(me, squad, know.X[remembered], know.Y[remembered]))))
                {
                    double value = 0.5 + (me.Role == Role.Leader ? -0.1 : 0.0);
                    if (value + Keep(mind, BotAction.Investigate, tick) > bestValue)
                    {
                        best = BotAction.Investigate;
                        bestValue = value + Keep(mind, BotAction.Investigate, tick);
                        reason = "comprueba la última posición conocida";
                    }
                }
            }

            if (mind.Shaken)
            {
                // A salvo si no hay amenaza cerca o si algo le protege de ella.
                bool clear = threat < 0 || threatDistance > 60.0 || (cover > 0 && threatDistance > 18.0);
                // Asustado no es indefenso: a quien ve a tiro le dispara, y si está al descubierto corre a la
                // cobertura más cercana. Solo da la espalda si no hay dónde meterse y el enemigo no está encima.
                if (seen >= 0 && inRange && (cover > 0 || threatDistance < 25.0))
                {
                    best = BotAction.Engage;
                    reason = "se defiende aunque tiene miedo";
                }
                else if (!clear && cover == 0 && (enRoute || FindCover(me, world, know.X[threat], know.Y[threat], tick)))
                {
                    best = BotAction.TakeCover;
                    reason = "se pega a la cobertura más cercana";
                }
                else
                {
                    best = clear || cover > 0 ? BotAction.Hold : BotAction.Withdraw;
                    reason = best == BotAction.Hold ? "recupera el ánimo" : "se retira a recuperar el ánimo";
                }
            }
            mind.Bounding = bound && best == BotAction.Advance;
            mind.BoundCovered = covered;
            mind.InStreet = inStreet;
            mind.StreetExposed = mind.InStreet && threatened && cover == 0;
            if (best != mind.Action)
            {
                mind.ActionSince = tick;
                if (mind.Action == BotAction.Investigate)
                {
                    mind.CuriousAfter = tick + CuriousTicks;
                    if (seen < 0 && remembered < 0 && !squad.Following && !squad.Holding)
                    {
                        mind.SweepUntil = tick + SweepTicks;
                        mind.SweepX = me.X;
                        mind.SweepY = me.Y;
                        mind.SweepStep = 0;
                    }
                }
                if (mind.Action == BotAction.TakeCover) mind.CoverAfter = tick + CoverRestTicks;
            }
            mind.Action = best;
            mind.Reason = reason;
            mind.Target = threat;
            Intent intent = me.Intent;
            intent.Stop();
            intent.Crouch = false;

            if (Rescue(me, view, seen, threat, threatened, tick)) return;
            if (Sweep(me, world, seen, remembered, threatened, tick)) return;

            if (best == BotAction.Hold && seen < 0 && !threatened && me.Suppression < 0.25
                && me.CanBandage && me.ReloadUntil == 0)
            {
                intent.Crouch = true;
                intent.Bandage = true;
                mind.Reason = "se venda durante una pausa";
                return;
            }

            // Malherido y sin nadie encima, se venda antes de seguir la marcha; en plena calle, no.
            if (best == BotAction.Advance && me.Health < 45.0 && seen < 0 && !threatened && !inStreet && me.Suppression < 0.25
                && me.CanBandage && me.ReloadUntil == 0)
            {
                intent.Crouch = true;
                intent.Bandage = true;
                mind.Reason = "se venda antes de seguir";
                return;
            }

            // El sanitario atiende a los heridos de su escuadra cuando nadie le amenaza. Solo mira a los suyos:
            // de los compañeros sabe dónde están, como un jugador que los ve en el mapa.
            if (me.IsMedic && me.Bandages > 0 && seen < 0 && !threatened && me.Suppression < 0.25 && me.ReloadUntil == 0)
            {
                Soldier patient = WoundedMate(me, squad);
                if (patient != null)
                {
                    mind.Target = -1;
                    if (Distance(me.X, me.Y, patient.X, patient.Y) <= Soldier.MedicReach * 0.8)
                    {
                        intent.Crouch = true;
                        intent.Bandage = true;
                        mind.Reason = "atiende a un herido";
                    }
                    else
                    {
                        Travel(me, world, patient.X, patient.Y, true, tick);
                        mind.Reason = "acude a un herido";
                    }
                    return;
                }
            }

            // Revisión 5: el Apoyo deja su caja de munición cuando sus compañeros cercanos la piden a voces
            // (reserva por debajo de la mitad). Solo sabe de los suyos que tiene a menos de AmmoCallRange.
            if (me.Kind == Barricade.BuilderKind && tick >= me.AmmoReadyTick && me.Suppression < 0.6 && AmmoCalls(me, squad) > 0)
            {
                intent.Supply = true;
                mind.Reason = "deja una caja de munición";
            }

            // Revisión 5: sin munición para el arma larga, va a la caja de su bando más cercana si la hay y nadie le
            // ve. Las cajas de los suyos son visibles en el mapa, como para un jugador.
            if (me.Reserve == 0 && (me.Slot == 1 ? me.OtherRounds : me.Rounds) * 2 <= me.Primary.Rounds && me.Suppression < 0.6)
            {
                Soldier box = AmmoBoxFor(me, view.Friends, tick);
                // Una vez en camino, ver a alguien a lo lejos no le hace dar media vuelta: antes iba y volvía a cada aviso.
                bool going = box != null && mind.GoalCell == BoxCell(me, world, box);
                if (box != null && (going ? seen < 0 || threatDistance > AssaultFireRange : seen < 0 && me.Suppression < 0.5))
                {
                    mind.Target = -1;
                    if (Distance(me.X, me.Y, box.AmmoX, box.AmmoY) <= 1.5)
                    {
                        intent.Crouch = true;
                        mind.Reason = "recoge munición";
                    }
                    else
                    {
                        Travel(me, world, box.AmmoX, box.AmmoY, true, tick);
                        mind.Reason = "va a por munición";
                    }
                    return;
                }
            }

            // F03-021: Apoyo rehace la barricada rota del paso que defiende su escuadra, si nadie le amenaza.
            // F03-029: sale solo sin amenaza reciente, pero una vez en camino una amenaza que solo recuerda no lo corta:
            // antes iba y volvía 30 m cada vez que la olvidaba y la recordaba. Lo detiene ver a alguien o estar bajo
            // fuego. "En camino" es que su destino ya es el sitio de la obra (dato guardado: vale tras cargar).
            if (me.Kind == Barricade.BuilderKind && seen < 0 && me.Suppression < 0.25 && me.ReloadUntil == 0)
            {
                int site = DefendedBreach(me, squad, world);
                double sx = 0.0;
                double sy = 0.0;
                if (site >= 0)
                {
                    BuildSpot(world.Barricades[site], world.Sectors[squad.SectorIndex], out sx, out sy);
                    int spot = world.CellAt(sx, sy);
                    if (!world.IsFree(spot)) spot = world.NearestFree(sx, sy, me.Side == 0 ? 1 : -1);
                    // F03-032: para salir hacia la obra no basta con 6 s sin amenaza: se espera a no recordar ninguna en
                    // 20 s (la misma cautela que su puesto). Con 6 s iba y volvía entre la obra y la cobertura cada vez que
                    // oía otro disparo.
                    if (wary && mind.GoalCell != spot) site = -1;
                }
                if (site >= 0)
                {
                    Barricade b = world.Barricades[site];
                    mind.Target = -1;
                    if (Distance(me.X, me.Y, sx, sy) <= 0.9 && b.DistanceTo(me.X, me.Y) <= Barricade.RebuildReach)
                    {
                        intent.Crouch = true;
                        intent.Rebuild = true;
                        intent.LookX = (b.Body.X0 + b.Body.X1) / 2.0 - me.X;
                        intent.LookY = (b.Body.Y0 + b.Body.Y1) / 2.0 - me.Y;
                        double n = Math.Sqrt(intent.LookX * intent.LookX + intent.LookY * intent.LookY);
                        if (n > 0.01)
                        {
                            intent.LookX /= n;
                            intent.LookY /= n;
                        }
                        mind.Reason = "rehace la barricada";
                    }
                    else
                    {
                        Travel(me, world, sx, sy, true, tick);
                        mind.Reason = "va a rehacer la barricada";
                    }
                    return;
                }
            }

            // Revisión 5: el Ingeniero rehace el muro o la valla derruidos que tiene al alcance, sin amenazas a la vista
            // y con material. No sale a buscarlos: solo aprovecha lo que encuentra donde ya está.
            if (me.Kind == Arsenal.Engineer && seen < 0 && me.Suppression < 0.25 && me.ReloadUntil == 0 && me.Riding < 0 && me.Supplies > 0)
            {
                foreach (Breakable b in world.Breakables)
                {
                    if (b.State < Breakable.Partial || b.RebuiltBy(me.Side) || b.DistanceTo(me.X, me.Y) > Breakable.RepairReach - 0.2) continue;
                    if (b.DistanceTo(me.X, me.Y) < World.BodyRadius + 0.1) continue;
                    intent.MoveX = 0.0;
                    intent.MoveY = 0.0;
                    intent.Crouch = true;
                    intent.Rebuild = true;
                    mind.Target = -1;
                    mind.Reason = b.Wall ? "rehace el muro" : "rehace la valla";
                    return;
                }
            }

            // Alambrada al alcance y nadie a la vista: la corta para que pasen los suyos.
            if (me.Kind == Arsenal.Engineer && seen < 0 && !threatened && me.Suppression < 0.25 && me.ReloadUntil == 0 && best == BotAction.Advance)
            {
                foreach (Wire w in world.Wires)
                {
                    if (w.Cut || w.DistanceTo(me.X, me.Y) > Wire.CutReach - 0.2) continue;
                    intent.Crouch = true;
                    intent.Rebuild = true;
                    mind.Target = -1;
                    mind.Reason = "corta la alambrada";
                    return;
                }
            }

            // F03-034: el Ingeniero levanta sacos en el anclaje libre más cercano al sector de su escuadra, con la misma
            // cautela que el Apoyo: sale solo sin amenazas recordadas en 20 s; ya en camino, lo para ver a alguien o el fuego.
            if (me.Kind == Arsenal.Engineer && seen < 0 && me.Suppression < 0.25 && me.ReloadUntil == 0 && me.Riding < 0)
            {
                int site = SandbagsFor(me, squad, world);
                double sx = 0.0;
                double sy = 0.0;
                if (site >= 0)
                {
                    int spot = SandbagSpot(world, world.Sandbags[site], me);
                    if (spot < 0) site = -1;
                    else
                    {
                        sx = world.CellX(spot);
                        sy = world.CellY(spot);
                        if (wary && mind.GoalCell != spot) site = -1;
                    }
                }
                if (site >= 0)
                {
                    Sandbags b = world.Sandbags[site];
                    mind.Target = -1;
                    if (Distance(me.X, me.Y, sx, sy) <= 0.9 && b.DistanceTo(me.X, me.Y) <= Sandbags.Reach)
                    {
                        intent.Crouch = true;
                        intent.Rebuild = true;
                        intent.LookX = (b.Body.X0 + b.Body.X1) / 2.0 - me.X;
                        intent.LookY = (b.Body.Y0 + b.Body.Y1) / 2.0 - me.Y;
                        double n = Math.Sqrt(intent.LookX * intent.LookX + intent.LookY * intent.LookY);
                        if (n > 0.01)
                        {
                            intent.LookX /= n;
                            intent.LookY /= n;
                        }
                        mind.Reason = "levanta sacos terreros";
                    }
                    else
                    {
                        Travel(me, world, sx, sy, true, tick);
                        mind.Reason = "va a levantar sacos terreros";
                    }
                    return;
                }
            }

            if (best == BotAction.Advance && seen < 0 && Natural && Waits(me, view, goalX, goalY, threatened, inStreet, cover))
            {
                intent.Crouch = true;
                if (threatened)
                {
                    // Mientras su pareja se acerca, la cubre: dispara a donde sabe que está el enemigo.
                    LookAt(me, know.X[threat], know.Y[threat]);
                    intent.Aim = true;
                    intent.Fire = inRange && me.ReloadUntil == 0 && me.Rounds > 1 && Aimed(me, know.X[threat], know.Y[threat]) && !FriendInLine(me, view.Friends, know.X[threat], know.Y[threat]);
                }
                else if (tick >= mind.ScanTick) Scan(me, squad, world, tick);
                mind.Reason = threatened ? "cubre a su pareja" : "sale detrás de los suyos";
            }
            else if (best == BotAction.Advance)
            {
                // En plena calle no se cruza al paso: se corre hasta la otra fachada.
                bool run = !threatened || myTurn || inStreet;
                Travel(me, world, goalX, goalY, run, tick);
                if (seen >= 0)
                {
                    LookAt(me, know.X[seen], know.Y[seen]);
                    // Con el enemigo cerca no sigue corriendo de frente: avanza al paso y dispara.
                    if (!inStreet && threatDistance < AssaultFireRange && inRange && me.ReloadUntil == 0 && me.Rounds > 0)
                    {
                        intent.Run = false;
                        FireOnTheMove(me, view, seen, inRange, tick);
                    }
                }
                // Al paso y con el enemigo cerca de donde lo recuerda, no le quita ojo.
                else if (threatened && !run) LookAt(me, know.X[threat], know.Y[threat]);
                else
                {
                    if (Natural && Distance(me.X, me.Y, goalX, goalY) > 45.0) Glance(me, squad, tick);
                    Breach(me, view, goalX, goalY);
                }
            }
            else if (best == BotAction.TakeCover)
            {
                double coverX = world.CellX(mind.CoverCell);
                double coverY = world.CellY(mind.CoverCell);
                Travel(me, world, coverX, coverY, true, tick);
                if (seen >= 0 && Distance(me.X, me.Y, coverX, coverY) < FacingCoverDistance)
                {
                    LookAt(me, know.X[seen], know.Y[seen]);
                    FireOnTheMove(me, view, seen, inRange, tick);
                }
            }
            else if (best == BotAction.Withdraw)
            {
                // Se aleja de la amenaza hacia los suyos; si ya está lejos, se protege y espera.
                double away = Math.Max(1.0, threatDistance);
                double backX = me.X + (me.X - know.X[threat]) / away * 14.0 - mirror * 10.0;
                double backY = me.Y + (me.Y - know.Y[threat]) / away * 14.0;
                // Con los suyos a mano y más lejos del enemigo que él, se repliega hacia ellos.
                if (squad.AliveCount > 1 && Distance(me.X, me.Y, squad.CenterX, squad.CenterY) > 8.0
                    && Distance(squad.CenterX, squad.CenterY, know.X[threat], know.Y[threat]) > threatDistance + 4.0)
                {
                    backX = squad.CenterX;
                    backY = squad.CenterY;
                }
                Travel(me, world, Math.Max(6.0, Math.Min(world.Width - 6.0, backX)), Math.Max(6.0, Math.Min(world.Height - 6.0, backY)), true, tick);
            }
            else if (best == BotAction.Investigate)
            {
                Travel(me, world, know.X[remembered], know.Y[remembered], false, tick);
            }
            else if (best == BotAction.Engage || best == BotAction.Suppress)
            {
                int target = best == BotAction.Engage ? seen : remembered;
                LookAt(me, know.X[target], know.Y[target]);
                intent.Crouch = cover > 0 || threatDistance > 45.0;
                // La experiencia acorta la reacción; no revela nada.
                int reaction = Reaction(me, view);
                bool ready = best == BotAction.Suppress || tick - know.SeenSince[target] >= reaction;
                intent.Aim = true;
                bool blocked = FriendInLine(me, view.Friends, know.X[target], know.Y[target]);
                intent.Fire = ready && Aimed(me, know.X[target], know.Y[target]) && !blocked;
                // Con un compañero delante del cañón busca ángulo a un lado, en vez de quedarse mirándole la espalda.
                if (blocked && best == BotAction.Engage && cover == 0) SideOut(me, world, know.X[target], know.Y[target], goalX, goalY);
                if (ready && WantsGrenade(me, view, know.X[target], know.Y[target]))
                {
                    intent.Fire = false;
                    intent.Throw = true;
                    intent.ThrowDistance = Distance(me.X, me.Y, know.X[target], know.Y[target]);
                    mind.Reason = "lanza una granada";
                }
            }
            else
            {
                intent.Crouch = true;
                if (threat >= 0)
                {
                    LookAt(me, know.X[threat], know.Y[threat]);
                }
                else if (tick - know.SuspectTick < SuspectLook)
                {
                    // Le ha parecido ver u oír algo: mira hacia allí antes de seguir vigilando.
                    LookAt(me, know.SuspectX, know.SuspectY);
                }
                else if (tick >= mind.ScanTick)
                {
                    Scan(me, squad, world, tick);
                }
            }
            // Aprovecha que no ve a nadie para completar el cargador.
            intent.Reload = seen < 0 && best != BotAction.Suppress && me.Rounds * 2 <= me.MagazineSize();
            intent.SwitchWeapon = WantsSwitch(me, seen, threat, threatDistance, tick);
            if (intent.SwitchWeapon) intent.Reload = false;
            Dodge(me, view);
            Separate(me, world, view.Friends);
        }

        /// <summary>Entre dos salidas a comprobar una posición, y entre dos cambios de cobertura sin necesidad.</summary>
        public const int CuriousTicks = 300;
        private const int SuspectLook = 80;
        public const int CoverRestTicks = 80;

        /// <summary>Pasos que tarda en disparar a quien acaba de ver.</summary>
        private static int Reaction(Soldier me, BotView view)
        {
            return 14 - (int)(me.Experience * 8.0) + (view.Skill < 0 ? 7 : view.Skill > 0 ? -3 : 0);
        }

        /// <summary>De la escuadra sale a comprobar uno: el más cercano que siga en pie, sin contar al jefe ni al sanitario.</summary>
        private static bool ItsMine(Soldier me, Squad squad, double x, double y)
        {
            double mine = Distance(me.X, me.Y, x, y);
            foreach (Soldier m in squad.Members)
            {
                if (m == me || !m.Alive || m.IsMedic || m.Mind.Shaken || m.ControllerId != Soldier.AiController) continue;
                if (m.Mind.Action == BotAction.Investigate) return false;
                if (m.Id != squad.LeaderId && Distance(m.X, m.Y, x, y) < mine) return false;
            }
            return true;
        }

        /// <summary>El sitio al que iba sigue junto a su puesto, le protege de la amenaza y nadie se lo ha quitado.</summary>
        private bool KeepsCover(Soldier me, World world, double slotX, double slotY)
        {
            int cell = me.Mind.GoalCell;
            if (cell < 0 || (me.Mind.Action != BotAction.Advance && me.Mind.Action != BotAction.Hold) || !world.IsCoverCell(cell) || world.IsNarrow(cell)) return false;
            double x = world.CellX(cell), y = world.CellY(cell);
            return Distance(x, y, slotX, slotY) <= SlotCoverReach && !GoalHeld(me, x, y)
                && world.CoverAgainst(x, y, me.Knowledge.X[danger[0]], me.Knowledge.Y[danger[0]]) > 0;
        }

        /// <summary>Lo más que se aparta de su puesto buscando ángulo de tiro.</summary>
        public const double SideReach = 3.0;
        /// <summary>Con el puesto al descubierto, cuánto aguanta en la cobertura cercana y a qué distancia de él vale.</summary>
        public const int ShelterTicks = 240;
        public const double ShelterReach = 14.0;

        /// <summary>
        /// Se cubrió hace poco, cerca de su puesto, y ese sitio aún le protege. En un sector vacío el puesto no tiene
        /// dónde cubrirse: sin esto corría de la cobertura al puesto y vuelta cada dos segundos.
        /// </summary>
        private bool KeepsShelter(Soldier me, World world, double slotX, double slotY, int tick)
        {
            BotMind mind = me.Mind;
            int cell = mind.CoverCell;
            if (cell < 0 || tick >= mind.CoverUntil + ShelterTicks || world.IsNarrow(cell)) return false;
            double x = world.CellX(cell), y = world.CellY(cell);
            return Distance(me.X, me.Y, x, y) < 2.0 && Distance(x, y, slotX, slotY) <= ShelterReach
                && world.CoverAgainst(x, y, me.Knowledge.X[danger[0]], me.Knowledge.Y[danger[0]]) > 0;
        }

        /// <summary>Lo que estorba o ayuda un sitio: en una puerta corta el paso; en alto se ve mejor.</summary>
        private static double Spot(Soldier me, World world, int cell, double x, double y)
        {
            return (world.IsNarrow(cell) ? -5.0 : 0.0) + Math.Max(-2.0, Math.Min(2.0, 0.8 * (world.Ground(x, y) - world.Ground(me.X, me.Y))));
        }

        /// <summary>Ánimo por debajo del cual se asusta y por encima del cual vuelve a la pelea.</summary>
        public const double ShakenBelow = 0.15;
        public const double SteadyAbove = 0.35;
        /// <summary>A menos de esto, quien avanza dispara andando en vez de correr sin responder.</summary>
        public const double AssaultFireRange = 28.0;
        /// <summary>A menos de esto de su destino va por el camino más corto; más lejos, por su propia ruta.</summary>
        public const double OwnRouteDistance = 12.0;
        /// <summary>Lo más que anda para ponerse a cubierto.</summary>
        public const double CoverWalk = 18.0;
        /// <summary>Lo que pesa cada metro que una cobertura le aleja del enemigo.</summary>
        public const double RetreatCost = 0.8;
        /// <summary>Hasta esta distancia se va a la cobertura de cara al enemigo, disparando; más lejos, corre.</summary>
        public const double FacingCoverDistance = 9.0;

        private static void FireOnTheMove(Soldier me, BotView view, int target, bool inRange, int tick)
        {
            Knowledge know = me.Knowledge;
            me.Intent.Fire = inRange && me.ReloadUntil == 0 && me.Rounds > 0
                && tick - know.SeenSince[target] >= Reaction(me, view)
                && Aimed(me, know.X[target], know.Y[target]) && !FriendInLine(me, view.Friends, know.X[target], know.Y[target]);
        }

        /// <summary>Un paso a un lado, hacia el que tenga sitio, sin dejar de mirar al enemigo.</summary>
        /// <remarks>
        /// Empieza por el lado de su puesto y no se aleja de él más de <see cref="SideReach"/>: antes seguía de costado
        /// varios metros y luego volvía corriendo.
        /// </remarks>
        private static void SideOut(Soldier me, World world, double x, double y, double homeX, double homeY)
        {
            double d = Distance(me.X, me.Y, x, y);
            if (d < 0.5) return;
            double home = Distance(me.X, me.Y, homeX, homeY);
            double toHome = -(y - me.Y) * (homeX - me.X) + (x - me.X) * (homeY - me.Y);
            double side = home > 1.0 && Math.Abs(toHome) > 0.3 * d * home ? (toHome > 0.0 ? 1.0 : -1.0) : me.Member % 2 == 0 ? 1.0 : -1.0;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                double ux = -(y - me.Y) / d * side;
                double uy = (x - me.X) / d * side;
                double then = Distance(me.X + ux * 0.8, me.Y + uy * 0.8, homeX, homeY);
                if ((then < home || then < SideReach) && !world.Collides(me.X + ux * 0.8, me.Y + uy * 0.8) && !world.Collides(me.X + ux * 0.4, me.Y + uy * 0.4))
                {
                    me.Intent.MoveX = ux;
                    me.Intent.MoveY = uy;
                    return;
                }
                side = -side;
            }
        }

        /// <summary>Distancia que se intenta guardar entre dos soldados a cubierto.</summary>
        public const double Spacing = 6.0;

        /// <summary>Lo apretado que quedaría en ese punto: 0 sin nadie cerca y más cuanto más encima estén los demás.</summary>
        private double Crowd(Soldier me, double x, double y)
        {
            double crowd = 0.0;
            foreach (Soldier f in friends)
            {
                if (f == me || !f.Alive || f.Riding >= 0) continue;
                double d = Distance(x, y, f.X, f.Y);
                if (d < Spacing) crowd += 1.0 - d / Spacing;
            }
            return crowd;
        }

        /// <summary>F03-034: el Ingeniero solo trabaja en anclajes a esta distancia del sector de su escuadra y de él.</summary>
        public const double SandbagSectorReach = 32.0;
        public const double SandbagWalk = 45.0;

        /// <summary>
        /// Anclaje sin levantar más cercano al Ingeniero, cerca del sector de su escuadra; -1 si ninguno. Solo fortifica
        /// un sector que ya es de su bando: antes corría a los anclajes al empezar, por delante de los suyos y al
        /// descubierto, y lo dejaba al primer aviso (en el Pueblo, 89 decisiones expuestas en calle por mil frente a 67).
        /// </summary>
        private static int SandbagsFor(Soldier me, Squad squad, World world)
        {
            if (squad.SectorIndex < 0 || squad.Following || squad.Holding) return -1;
            Sector sector = world.Sectors[squad.SectorIndex];
            if (sector.Owner != me.Side) return -1;
            int best = -1;
            double bestDistance = SandbagWalk;
            for (int i = 0; i < world.Sandbags.Length; i++)
            {
                Sandbags b = world.Sandbags[i];
                if (b.Built || b.DistanceTo(sector.X, sector.Y) > SandbagSectorReach) continue;
                double d = b.DistanceTo(me.X, me.Y);
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = i;
            }
            return best;
        }

        /// <summary>
        /// Casilla desde la que trabaja: libre, fuera de la caja y a su alcance, preferiblemente del lado de su base
        /// (queda detrás de los sacos que levanta) y cerca de él. -1 si no hay ninguna. Se usa el centro de la casilla
        /// porque es donde se detiene al llegar: con un punto cualquiera se quedaba a 1,2 m y nunca empezaba.
        /// </summary>
        private static int SandbagSpot(World world, Sandbags b, Soldier me)
        {
            double cx = (b.Body.X0 + b.Body.X1) / 2.0;
            double back = me.Side == 0 ? -1.0 : 1.0;
            int c0 = world.CellAt(b.Body.X0 - Sandbags.Reach, b.Body.Y0 - Sandbags.Reach);
            int c1 = world.CellAt(b.Body.X1 + Sandbags.Reach, b.Body.Y1 + Sandbags.Reach);
            int best = -1;
            double bestScore = double.MaxValue;
            for (double y = world.CellY(c0); y <= world.CellY(c1) + 0.01; y += World.CellSize)
            {
                for (double x = world.CellX(c0); x <= world.CellX(c1) + 0.01; x += World.CellSize)
                {
                    int cell = world.CellAt(x, y);
                    double d = b.DistanceTo(x, y);
                    if (!world.IsFree(cell) || d < World.BodyRadius + 0.3 || d > Sandbags.Reach - 0.2) continue;
                    double score = Distance(me.X, me.Y, x, y) * 0.2 - (x - cx) * back * 4.0;
                    if (score >= bestScore) continue;
                    bestScore = score;
                    best = cell;
                }
            }
            return best;
        }

        /// <summary>F03-032: distancia extra al radio de una granada propia a la que un bot ya se aparta.</summary>
        public const double DodgeMargin = 2.5;

        /// <summary>F03-032: distancia a la que compensa sacar la pistola en vez de esperar al arma larga.</summary>
        public const double SidearmRange = 20.0;
        /// <summary>Tiempo mínimo entre dos cambios de arma de un bot: sin ir y venir.</summary>
        public const int SwitchGapTicks = 2 * Simulation.TicksPerSecond;

        /// <summary>
        /// F03-032: con el arma larga vacía o a más de un segundo de acabar de recargar y un enemigo visto a menos
        /// de 20 m, saca la pistola. La guarda cuando lleva 3 s sin saber de nadie cerca (perderlo de vista un
        /// momento no basta: iba y venía cada 2 s), o si la pistola se vacía y el arma larga aún tiene cartuchos.
        /// </summary>
        private static bool WantsSwitch(Soldier me, int seen, int threat, double threatDistance, int tick)
        {
            if (!me.HasSidearm || me.Riding >= 0 || tick - me.SwitchTick < SwitchGapTicks) return false;
            bool close = seen >= 0 && threatDistance <= SidearmRange;
            if (me.Slot == 0)
            {
                bool slow = me.Rounds == 0 || (me.ReloadUntil > 0 && me.ReloadUntil - tick > Simulation.TicksPerSecond);
                // Revisión 5: con el arma larga vacía y sin reserva, la pistola es lo único que queda.
                return (me.PrimaryDry || (close && slow)) && me.OtherRounds > 0;
            }
            // No se vuelve a un arma larga sin cartuchos ni reserva.
            if (me.PrimaryDry) return false;
            bool recent = threat >= 0 && tick - me.Knowledge.Tick[threat] < 3 * Simulation.TicksPerSecond && threatDistance <= SidearmRange * 1.6;
            return !recent || (me.Rounds == 0 && me.OtherRounds > 0);
        }

        /// <summary>
        /// Compromiso con lo que ya se está haciendo: fuerte al principio y menor después.
        /// Solo una situación claramente distinta lo rompe.
        /// </summary>
        private static double Keep(BotMind mind, BotAction action, int tick)
        {
            if (mind.Action != action) return 0.0;
            return tick - mind.ActionSince < 50 ? 0.34 : 0.14;
        }

        private static double Distance(double ax, double ay, double bx, double by)
        {
            double dx = bx - ax;
            double dy = by - ay;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static void LookAt(Soldier me, double x, double y)
        {
            double d = Distance(me.X, me.Y, x, y);
            if (d < 0.01) return;
            me.Intent.LookX = (x - me.X) / d;
            me.Intent.LookY = (y - me.Y) / d;
        }

        private static bool Aimed(Soldier me, double x, double y)
        {
            double d = Distance(me.X, me.Y, x, y);
            if (d < 0.5) return true;
            return ((x - me.X) * me.LookX + (y - me.Y) * me.LookY) / d > 0.999;
        }

        /// <summary>Segundos mínimos entre dos granadas del mismo bot: no las gasta de golpe.</summary>
        public const int GrenadeGapTicks = 12 * Simulation.TicksPerSecond;

        /// <summary>
        /// Un bot de asalto lanza contra un enemigo que conoce, a tiro de granada, parapetado y con el camino libre
        /// de muros altos, si ningún compañero está cerca de donde caerá. Solo usa lo que sabe.
        /// </summary>
        private static bool WantsGrenade(Soldier me, BotView view, double x, double y)
        {
            if ((me.Kind != Arsenal.Assault && me.Kind != 0) || me.Grenades <= 0 || me.ReloadUntil > 0) return false;
            if (view.Tick - me.LastThrowTick < GrenadeGapTicks) return false;
            double d = Distance(me.X, me.Y, x, y);
            if (d < 9.0 || d > 26.0 || !Aimed(me, x, y)) return false;
            World world = view.World;
            if (world.CoverAgainst(x, y, me.X, me.Y) == 0 || !world.LineOfSight(me.X, me.Y, x, y)) return false;
            foreach (Soldier f in view.Friends)
            {
                if (f.Alive && Distance(f.X, f.Y, x, y) < Grenade.Radius + 2.0) return false;
            }
            return true;
        }

        /// <summary>
        /// F03-019: un Asalto que avanza sin enemigo a la vista y tiene una barricada entera entre él y su
        /// destino la rompe con una granada, a distancia segura y sin compañeros junto a ella.
        /// </summary>
        private static void Breach(Soldier me, BotView view, double goalX, double goalY)
        {
            if (me.Kind != Arsenal.Assault) return;
            bool waiting = view.Tick - me.LastThrowTick < Grenade.FuseTicks + 30;
            foreach (Barricade b in view.World.Barricades)
            {
                if (b.Broken) continue;
                double d = b.DistanceTo(me.X, me.Y);
                if (d > BreachMax || b.Body.Enter(me.X, me.Y, goalX, goalY, BreachMargin) > 1.0) continue;
                // Acaba de lanzar: espera a que estalle en vez de meterse en la explosión.
                if (waiting)
                {
                    me.Intent.MoveX = 0.0;
                    me.Intent.MoveY = 0.0;
                    me.Intent.Crouch = true;
                    me.Mind.Reason = "espera a que estalle la granada";
                    return;
                }
                if (d < BreachMin || me.Grenades <= 0 || me.ReloadUntil > 0) continue;
                if (view.Tick - me.LastThrowTick < GrenadeGapTicks) return;
                bool friendNear = false;
                foreach (Soldier f in view.Friends)
                {
                    if (f != me && f.Alive && b.DistanceTo(f.X, f.Y) < BreachClear) friendNear = true;
                }
                if (friendNear) continue;
                double cx = (b.Body.X0 + b.Body.X1) / 2.0;
                double cy = (b.Body.Y0 + b.Body.Y1) / 2.0;
                LookAt(me, cx, cy);
                me.Mind.Reason = "rompe una barricada";
                if (!Aimed(me, cx, cy)) return;
                me.Intent.MoveX = 0.0;
                me.Intent.MoveY = 0.0;
                me.Intent.Throw = true;
                me.Intent.ThrowDistance = Distance(me.X, me.Y, cx, cy);
                return;
            }
        }

        /// <summary>Lo que dura el silbido que se oye antes de caer un proyectil de mortero.</summary>
        public const int WhistleTicks = 24;

        /// <summary>Corre en dirección contraria a un punto; si ahí hay un muro, hacia el lado que tenga libre.</summary>
        private static void Flee(Soldier me, World world, double x, double y, string reason)
        {
            double d = Distance(me.X, me.Y, x, y);
            double ux = d < 0.01 ? (me.Side == 0 ? -1.0 : 1.0) : (me.X - x) / d;
            double uy = d < 0.01 ? 0.0 : (me.Y - y) / d;
            for (int turn = 0; turn < 5; turn++)
            {
                double a = (turn + 1) / 2 * (turn % 2 == 0 ? 0.8 : -0.8);
                double vx = ux * Math.Cos(a) - uy * Math.Sin(a);
                double vy = ux * Math.Sin(a) + uy * Math.Cos(a);
                if (turn < 4 && world.Collides(me.X + vx * 1.2, me.Y + vy * 1.2)) continue;
                me.Intent.MoveX = vx;
                me.Intent.MoveY = vy;
                break;
            }
            me.Intent.Run = true;
            me.Intent.Crouch = false;
            me.Mind.Reason = reason;
        }

        /// <summary>F03-019: se aparta del sitio donde va a estallar una granada de su bando.</summary>
        private static void Dodge(Soldier me, BotView view)
        {
            if (me.BurnUntil > view.Tick && me.BurnFrom >= 0 && me.Knowledge.Tick[me.BurnFrom] >= 0)
            {
                // Ardiendo no piensa en nada más: corre lejos de quien le quema.
                Flee(me, view.World, me.Knowledge.X[me.BurnFrom], me.Knowledge.Y[me.BurnFrom], "corre ardiendo");
                return;
            }
            foreach (FirePatch f in view.Fires)
            {
                if (Distance(me.X, me.Y, f.X, f.Y) >= FirePatch.Radius + 1.2) continue;
                Flee(me, view.World, f.X, f.Y, "se aparta del fuego");
                return;
            }
            foreach (Grenade g in view.Grenades)
            {
                double d = Distance(me.X, me.Y, g.X, g.Y);
                // De una granada enemiga solo se aparta si la ve caída a su lado, tras el tiempo de reaccionar.
                bool theirs = g.Side != me.Side;
                if (theirs && g.Shell)
                {
                    // Un proyectil de mortero enemigo solo se oye silbar al final de la caída.
                    if (view.Tick < g.LandTick - WhistleTicks) continue;
                }
                else if (theirs && (view.Tick < g.LandTick + 10 || !view.World.LineOfSight(me.X, me.Y, g.X, g.Y))) continue;
                // F03-032: margen de 2,5 m. Entre dos decisiones se recorre más de un metro: con 0,5 m de margen, quien
                // avanzaba hacia la granada se metía en el radio antes de verla (seed 61 del Pueblo, brecha oeste).
                if (d >= g.BlastRadius + DodgeMargin) continue;
                double ux = d < 0.01 ? (me.Side == 0 ? -1.0 : 1.0) : (me.X - g.X) / d;
                double uy = d < 0.01 ? 0.0 : (me.Y - g.Y) / d;
                me.Intent.MoveX = ux;
                me.Intent.MoveY = uy;
                me.Intent.Run = true;
                me.Intent.Crouch = false;
                me.Mind.Reason = theirs ? "se aparta de una granada" : "se aparta de una granada de los suyos";
                return;
            }
        }

        /// <summary>
        /// Barricada rota que la escuadra de este Apoyo defiende: su sector es de su bando, la barricada está a
        /// menos de 45 m de él y del lado del enemigo, su bando aún no la ha rehecho y él está a menos de 40 m.
        /// </summary>
        private static int DefendedBreach(Soldier me, Squad squad, World world)
        {
            if (squad.SectorIndex < 0) return -1;
            Sector sector = world.Sectors[squad.SectorIndex];
            if (sector.Owner != me.Side) return -1;
            double enemyBase = world.BaseX[1 - me.Side];
            for (int i = 0; i < world.Barricades.Length; i++)
            {
                Barricade b = world.Barricades[i];
                if (!b.Broken || b.RebuiltBy(me.Side)) continue;
                double cx = (b.Body.X0 + b.Body.X1) / 2.0;
                double cy = (b.Body.Y0 + b.Body.Y1) / 2.0;
                if (Distance(cx, cy, sector.X, sector.Y) > 45.0 || b.DistanceTo(me.X, me.Y) > 40.0) continue;
                if (Math.Abs(cx - enemyBase) >= Math.Abs(sector.X - enemyBase)) continue;
                return i;
            }
            return -1;
        }

        /// <summary>Dónde se pone para rehacerla: pegado a la cara que mira a su sector, en medio del eje largo.</summary>
        private static void BuildSpot(Barricade b, Sector sector, out double x, out double y)
        {
            Obstacle o = b.Body;
            double cx = (o.X0 + o.X1) / 2.0;
            double cy = (o.Y0 + o.Y1) / 2.0;
            const double gap = 1.3;
            if (o.X1 - o.X0 <= o.Y1 - o.Y0)
            {
                x = sector.X >= cx ? o.X1 + gap : o.X0 - gap;
                y = cy;
            }
            else
            {
                x = cx;
                y = sector.Y >= cy ? o.Y1 + gap : o.Y0 - gap;
            }
        }

        /// <summary>
        /// F03-022: un bot montado todavía no sabe usar el camión (F03-026). No conduce y, en cuanto el camión
        /// se para, se baja y vuelve a sus órdenes. Así nadie se queda sentado si el jugador le deja el asiento.
        /// </summary>
        private static void Ride(Soldier me, World world)
        {
            Vehicle v = world.Vehicles[me.Riding];
            me.Intent.Stop();
            me.Intent.Crouch = false;
            me.Mind.Reason = "viaja en el camión";
            if (Math.Abs(v.Speed) < 0.5)
            {
                me.Intent.Use = true;
                me.Mind.Reason = "baja del camión";
            }
        }

        /// <summary>Ningún compañero a menos de 12 m de la barricada: los que vienen detrás no llegan antes de que estalle.</summary>
        private const double BreachClear = 12.0;

        /// <summary>La granada cae 1 m antes de la cara: desde 8,5 m queda fuera de su radio de daño.</summary>
        private const double BreachMin = 8.5;
        private const double BreachMax = 20.0;
        /// <summary>Basta con que la línea a su destino pase a menos de 4 m: el paso abierto le acerca.</summary>
        private const double BreachMargin = 4.0;

        private static bool FriendInLine(Soldier me, Soldier[] friends, double x, double y)
        {
            double d = Distance(me.X, me.Y, x, y);
            if (d < 0.5) return false;
            double ux = (x - me.X) / d;
            double uy = (y - me.Y) / d;
            foreach (Soldier f in friends)
            {
                if (f == me || !f.Alive) continue;
                double along = (f.X - me.X) * ux + (f.Y - me.Y) * uy;
                if (along < 0.5 || along > d) continue;
                double across = Math.Abs((f.X - me.X) * uy - (f.Y - me.Y) * ux);
                if (across < 0.7) return true;
            }
            return false;
        }

        /// <summary>Sin amenaza conocida, vigila alternando direcciones hacia el frente y los flancos.</summary>
        private static void Scan(Soldier me, Squad squad, World world, int tick)
        {
            double front = me.Side == 0 ? 1.0 : -1.0;
            double baseX = front;
            double baseY = 0.0;
            if (squad.SectorIndex >= 0 && squad.RallyReached)
            {
                // En un sector cada uno vigila hacia fuera desde donde está, no todos al mismo lado.
                Sector s = world.Sectors[squad.SectorIndex];
                double out1 = Math.Max(1.0, Distance(s.X, s.Y, me.X, me.Y));
                baseX = front * 0.6 + (me.X - s.X) / out1;
                baseY = (me.Y - s.Y) / out1;
                double n = Math.Sqrt(baseX * baseX + baseY * baseY);
                if (n < 0.2)
                {
                    baseX = front;
                    baseY = 0.0;
                }
                else
                {
                    baseX /= n;
                    baseY /= n;
                }
            }
            int phase = (tick / 60 + me.Member) % 4;
            double lateral = phase == 1 ? 0.8 : phase == 3 ? -0.8 : 0.0;
            double length = Math.Sqrt(1.0 + lateral * lateral);
            me.Intent.LookX = (baseX - baseY * lateral) / length;
            me.Intent.LookY = (baseY + baseX * lateral) / length;
            me.Mind.ScanTick = tick + 30;
        }

        private bool FindCover(Soldier me, World world, double threatX, double threatY, int tick)
        {
            BotMind mind = me.Mind;
            double mirror = me.Side == 0 ? 1.0 : -1.0;
            if (mind.CoverCell >= 0 && tick < mind.CoverUntil)
            {
                // Si ya llegó y sigue expuesto, ese sitio no sirve contra esta amenaza.
                bool arrived = Distance(me.X, me.Y, world.CellX(mind.CoverCell), world.CellY(mind.CoverCell)) < 0.8;
                if (!arrived) return true;
            }
            // Mientras la que tenía siga protegiendo, la termina: cambiar de sitio a mitad es ir y venir al descubierto.
            int kept = mind.Action == BotAction.TakeCover ? mind.CoverCell : -1;
            int best = -1;
            double bestScore = -12.0;
            double threatNow = Distance(me.X, me.Y, threatX, threatY);
            // Lo que cuenta es lo que se anda: una tapia a tres metros no sirve si hay que rodear la manzana.
            pathfinder.Survey(world.StandCell(me.X, me.Y, me.Side == 0 ? 1 : -1), CoverWalk / World.CellSize);
            for (double oy = -12.0; oy <= 12.0; oy += World.CellSize)
            {
                for (double ox = -12.0; ox <= 12.0; ox += World.CellSize)
                {
                    int cell = world.CellAt(me.X + ox * mirror, me.Y + oy * mirror);
                    if (!world.IsCoverCell(cell)) continue;
                    double x = world.CellX(cell);
                    double y = world.CellY(cell);
                    double walk = pathfinder.Walk(cell);
                    if (walk < 0.0) continue;
                    int kind = world.CoverAgainst(x, y, threatX, threatY);
                    if (kind == 0) continue;
                    double score = Spot(me, world, cell, x, y) - walk + (kind == 1 ? 3.0 : 0.0) - 4.0 * Crowd(me, x, y) + (cell == kept ? 6.0 : 0.0)
                        // Cubrirse no es huir: mejor a un lado o hacia delante que retrocediendo.
                        - RetreatCost * Math.Max(0.0, Distance(x, y, threatX, threatY) - threatNow);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = cell;
                    }
                }
            }
            mind.CoverCell = best;
            mind.CoverUntil = tick + 60;
            return best >= 0;
        }

        /// <summary>Hasta dónde se aparta de su puesto para cubrirse junto a él.</summary>
        public const double SlotCoverReach = 8.0;
        /// <summary>Cuánto recuerda que hay una amenaza para seguir buscando su puesto a cubierto.</summary>
        public const int WaryTicks = 400;

        /// <summary>Amenazas que tiene en cuenta para elegir dónde ponerse: la principal y hasta dos más que recuerde.</summary>
        private readonly int[] danger = new int[3];

        private int Dangers(Soldier me, int threat, int tick)
        {
            Knowledge know = me.Knowledge;
            danger[0] = threat;
            int count = 1;
            double s1 = -1e18;
            double s2 = -1e18;
            int e1 = -1;
            int e2 = -1;
            for (int e = 0; e < know.Tick.Length; e++)
            {
                if (e == threat || know.Tick[e] < 0 || tick - know.Tick[e] >= WaryTicks) continue;
                double d = Distance(me.X, me.Y, know.X[e], know.Y[e]);
                if (d >= Perception.ViewRange) continue;
                double score = know.Confidence[e] * 60.0 - d;
                if (score > s1)
                {
                    s2 = s1;
                    e2 = e1;
                    s1 = score;
                    e1 = e;
                }
                else if (score > s2)
                {
                    s2 = score;
                    e2 = e;
                }
            }
            if (e1 >= 0) danger[count++] = e1;
            if (e2 >= 0) danger[count++] = e2;
            return count;
        }

        /// <summary>A cuántas de esas amenazas queda expuesto un punto.</summary>
        private int Exposed(World world, Knowledge know, double x, double y, int dangers)
        {
            int open = 0;
            for (int i = 0; i < dangers; i++)
            {
                if (world.CoverAgainst(x, y, know.X[danger[i]], know.Y[danger[i]]) == 0) open++;
            }
            return open;
        }

        /// <summary>
        /// Casilla a no más de 8 m del puesto protegida de la amenaza principal, la más cercana al puesto y expuesta al
        /// menor número de las otras. Pesa también lo cerca que está del soldado, para que no cambie de casilla
        /// cuando la amenaza se mueve un poco. Sin estado: se calcula igual tras cargar una partida.
        /// </summary>
        private int CoverNear(Soldier me, World world, double slotX, double slotY, int dangers)
        {
            Knowledge know = me.Knowledge;
            double mirror = me.Side == 0 ? 1.0 : -1.0;
            int best = -1;
            double bestScore = -1e18;
            pathfinder.Survey(world.StandCell(slotX, slotY, me.Side == 0 ? 1 : -1), 1.6 * SlotCoverReach / World.CellSize);
            for (double oy = -SlotCoverReach; oy <= SlotCoverReach; oy += World.CellSize)
            {
                for (double ox = -SlotCoverReach; ox <= SlotCoverReach; ox += World.CellSize)
                {
                    int cell = world.CellAt(slotX + ox * mirror, slotY + oy * mirror);
                    if (!world.IsCoverCell(cell)) continue;
                    double x = world.CellX(cell);
                    double y = world.CellY(cell);
                    double fromSlot = Distance(slotX, slotY, x, y);
                    if (fromSlot > SlotCoverReach || pathfinder.Walk(cell) < 0.0) continue;
                    int kind = world.CoverAgainst(x, y, know.X[danger[0]], know.Y[danger[0]]);
                    if (kind == 0) continue;
                    int open = dangers > 1 ? Exposed(world, know, x, y, dangers) : 0;
                    double score = Spot(me, world, cell, x, y) - fromSlot - 0.5 * Distance(me.X, me.Y, x, y) + (kind == 1 ? 2.0 : 0.0) - 4.0 * open - 1.5 * Taken(me, world, cell) - 3.0 * Crowd(me, x, y) + (cell == me.Mind.GoalCell ? 5.0 : 0.0);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = cell;
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// F03-041: compañeros que ya ocupan esa casilla o la tienen como cobertura. Antes varios elegían el mismo
        /// sitio (el pozo de la Plaza) y se empujaban sin llegar nunca.
        /// </summary>
        private int Taken(Soldier me, World world, int cell)
        {
            int count = 0;
            foreach (Soldier f in friends)
            {
                if (f == me || !f.Alive) continue;
                if (f.Mind.CoverCell == cell || world.CellAt(f.X, f.Y) == cell) count++;
            }
            return count;
        }

        /// <summary>Un compañero vivo está ya en ese punto (a menos de 0,8 m).</summary>
        private bool GoalHeld(Soldier me, double x, double y)
        {
            foreach (Soldier f in friends)
            {
                if (f == me || !f.Alive) continue;
                double dx = f.X - x, dy = f.Y - y;
                if (dx * dx + dy * dy < 0.64) return true;
            }
            return false;
        }

        /// <summary>Lo mismo que hace el bot para ir a un sitio, para quien le dirige desde fuera (el transporte).</summary>
        public void TravelTo(Soldier me, World world, double x, double y, bool run, int tick)
        {
            me.Intent.Stop();
            Travel(me, world, x, y, run, tick);
        }

        /// <summary>
        /// Casillas que cada bando puede explorar por paso buscando rutas. Al cambiar las órdenes, en un mapa grande, todos
        /// buscaban en el mismo paso (hasta 60 ms). Quien no cabe sigue su ruta anterior y lo intenta en la decisión siguiente.
        /// </summary>
        private const int RouteBudget = 24000;
        private readonly long[] spent = new long[2];
        private int spentTick = -1;

        private bool Overspent(int side, int tick)
        {
            if (spentTick != tick)
            {
                spentTick = tick;
                spent[0] = spent[1] = 0;
            }
            return spent[side] >= RouteBudget;
        }

        private void Travel(Soldier me, World world, double x, double y, bool run, int tick)
        {
            BotMind mind = me.Mind;
            int cell = world.CellAt(x, y);
            if (!world.IsFree(cell)) cell = world.NearestFree(x, y, me.Side == 0 ? 1 : -1);
            bool stuck = false;
            if (tick - mind.ProgressTick >= 40)
            {
                stuck = Distance(me.X, me.Y, mind.ProgressX, mind.ProgressY) < 0.8;
                mind.ProgressX = me.X;
                mind.ProgressY = me.Y;
                mind.ProgressTick = tick;
            }
            bool wanted = cell != mind.GoalCell || stuck || tick >= mind.RepathTick;
            if (wanted && Overspent(me.Side, tick) && !stuck && Distance(me.X, me.Y, world.CellX(cell), world.CellY(cell)) > OwnRouteDistance)
            {
                // Sin ruta que seguir mientras tanto, espera su turno: son décimas de segundo.
                if (mind.PathIndex >= mind.Path.Length) return;
                wanted = false;
            }
            if (wanted)
            {
                long before = pathfinder.Visited;
                int start = world.StandCell(me.X, me.Y, me.Side == 0 ? 1 : -1);
                if (!world.IsFree(start)) start = world.NearestFree(me.X, me.Y, me.Side == 0 ? 1 : -1);
                // Cada uno por su ruta: con el camino más corto salían todos en fila por la misma puerta.
                bool far = Distance(me.X, me.Y, world.CellX(cell), world.CellY(cell)) > OwnRouteDistance;
                mind.Path = pathfinder.Find(start, cell, me.Side == 0 ? 1 : -1, far ? 1 + Array.IndexOf(friends, me) + routeOrder * 97 : 0);
                mind.PathIndex = 0;
                mind.GoalCell = cell;
                // Repaso cada diez segundos y pico, distinto en cada uno: con el mismo plazo repasaban todos a la vez.
                mind.RepathTick = tick + 200 + me.Id * 13 % 60;
                spent[me.Side] += pathfinder.Visited - before;
            }
            mind.GoalX = world.CellX(cell);
            mind.GoalY = world.CellY(cell);
            // P1 · Plaza: a menos de 1,5 m del destino y con un compañero ya en él, se da por llegado. Antes los dos se
            // empujaban (Separate) sin asentarse nunca: el 41 % del atasco de la Plaza estaba a 0,5-1,5 m del destino.
            double toGoal = Distance(me.X, me.Y, mind.GoalX, mind.GoalY);
            // En plena calle no se queda a medio paso: seguiría expuesto (F02-013).
            mind.Settled = toGoal < 0.5 || (toGoal < 1.5 && !world.IsStreet(world.CellAt(me.X, me.Y)) && GoalHeld(me, mind.GoalX, mind.GoalY));
            if (mind.Settled && toGoal >= 0.5) return;
            // F03-041: solo se da por alcanzado un punto si desde aquí se ve libre el siguiente; si no, al doblar una
            // esquina sin pasar por el centro de la casilla, el soldado apuntaba en diagonal contra ella.
            while (mind.PathIndex < mind.Path.Length - 1
                && Distance(me.X, me.Y, world.CellX(mind.Path[mind.PathIndex]), world.CellY(mind.Path[mind.PathIndex])) < 1.2
                && (Distance(me.X, me.Y, world.CellX(mind.Path[mind.PathIndex]), world.CellY(mind.Path[mind.PathIndex])) < 0.5
                    || world.WalkableLine(me.X, me.Y, world.CellX(mind.Path[mind.PathIndex + 1]), world.CellY(mind.Path[mind.PathIndex + 1]))))
            {
                mind.PathIndex++;
            }
            // Endereza el recorrido cuando hay paso libre.
            for (int skip = 0; skip < 4 && mind.PathIndex < mind.Path.Length - 1; skip++)
            {
                int next = mind.Path[mind.PathIndex + 1];
                if (!world.WalkableLine(me.X, me.Y, world.CellX(next), world.CellY(next))) break;
                mind.PathIndex++;
            }
            double tx = mind.GoalX;
            double ty = mind.GoalY;
            if (mind.PathIndex < mind.Path.Length)
            {
                tx = world.CellX(mind.Path[mind.PathIndex]);
                ty = world.CellY(mind.Path[mind.PathIndex]);
            }
            int here = world.StandCell(me.X, me.Y, me.Side == 0 ? 1 : -1);
            // F03-041: sin avanzar en dos segundos, primero vuelve al centro de su casilla, que está libre; desde ahí
            // el camino recién calculado ya no roza la esquina.
            if (stuck && world.IsFree(here) && Distance(me.X, me.Y, world.CellX(here), world.CellY(here)) > 0.3)
            {
                tx = world.CellX(here);
                ty = world.CellY(here);
            }
            else if (!world.IsFree(here) && !world.WalkableLine(me.X, me.Y, tx, ty))
            {
                // Pegado a un obstáculo: primero se separa y luego sigue su camino. F03-041: si el siguiente punto se
                // alcanza en línea recta, no se aparta (dentro del margen de 0,9 m oscilaba entre apartarse y volver).
                int free = world.NearestFree(me.X, me.Y, me.Side == 0 ? 1 : -1);
                tx = world.CellX(free);
                ty = world.CellY(free);
                // P5-14: si el paso hacia esa casilla choca (está al otro lado de la esquina de un murete), va a la
                // casilla libre vecina más cercana hacia la que sí puede dar el paso. Antes empujaba contra el
                // extremo del murete sin moverse: 106 s en La Vega, semilla 59, en (125,0, 132,7).
                if (!Steps(world, me, tx, ty))
                {
                    int side = SideStep(world, me, here);
                    if (side >= 0)
                    {
                        tx = world.CellX(side);
                        ty = world.CellY(side);
                    }
                }
            }
            double d = Distance(me.X, me.Y, tx, ty);
            if (d < 0.5) return;
            me.Intent.MoveX = (tx - me.X) / d;
            me.Intent.MoveY = (ty - me.Y) / d;
            me.Intent.LookX = me.Intent.MoveX;
            me.Intent.LookY = me.Intent.MoveY;
            me.Intent.Run = run && d > 1.0;
        }

        /// <summary>P5-14: si un paso de andar hacia ese punto mueve al soldado, con el mismo choque por ejes que el movimiento.</summary>
        private static bool Steps(World world, Soldier me, double tx, double ty)
        {
            double d = Distance(me.X, me.Y, tx, ty);
            if (d < 0.01) return true;
            const double step = 0.15;
            double nx = me.X + (tx - me.X) / d * step;
            double ny = me.Y + (ty - me.Y) / d * step;
            double x = world.Collides(nx, me.Y) ? me.X : nx;
            double y = world.Collides(x, ny) ? me.Y : ny;
            return Distance(me.X, me.Y, x, y) > 0.05;
        }

        /// <summary>P5-14: la casilla libre de alrededor más cercana hacia la que sí se puede dar el paso, o -1.</summary>
        private static int SideStep(World world, Soldier me, int here)
        {
            int column = here % world.Columns;
            int row = here / world.Columns;
            int best = -1;
            double bestD = 1e18;
            for (int dj = -1; dj <= 1; dj++)
            {
                for (int di = -1; di <= 1; di++)
                {
                    int i = column + di, j = row + dj;
                    if ((di == 0 && dj == 0) || i < 0 || j < 0 || i >= world.Columns || j >= world.Rows) continue;
                    int cell = j * world.Columns + i;
                    if (!world.IsFree(cell)) continue;
                    double x = world.CellX(cell), y = world.CellY(cell);
                    double d = Distance(me.X, me.Y, x, y);
                    if (d >= bestD || !Steps(world, me, x, y)) continue;
                    bestD = d;
                    best = cell;
                }
            }
            return best;
        }

        private static void Separate(Soldier me, World world, Soldier[] friends)
        {
            // En una puerta o un callejón no se empujan: pasan en fila.
            double push = world.IsNarrow(world.CellAt(me.X, me.Y)) ? 0.3 : 1.0;
            double px = 0.0;
            double py = 0.0;
            foreach (Soldier f in friends)
            {
                if (f == me || !f.Alive) continue;
                double dx = me.X - f.X;
                double dy = me.Y - f.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 1.4) continue;
                if (d < 0.01)
                {
                    dx = me.Id < f.Id ? 1.0 : -1.0;
                    d = 1.0;
                }
                px += dx / d * (1.4 - d);
                py += dy / d * (1.4 - d);
            }
            me.Intent.MoveX += px * push;
            me.Intent.MoveY += py * push;
        }

        /// <summary>Algún vivo de esa mitad de la escuadra está disparando o suprimiendo.</summary>
        private static bool Covering(Squad squad, int half)
        {
            foreach (Soldier s in squad.Members)
            {
                if (s.Alive && s.Member % 2 == half && (s.Mind.Action == BotAction.Engage || s.Mind.Action == BotAction.Suppress)) return true;
            }
            return false;
        }
    }
}
