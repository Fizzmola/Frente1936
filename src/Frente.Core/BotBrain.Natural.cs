using System;

namespace Frente.Core
{
    /// <summary>
    /// Naturalidad al avanzar: salida escalonada, pareja que se espera y vistazos a los lados. Todo sale del reloj, del
    /// soldado y de lo que ya sabe: no guarda nada nuevo ni consume azar, así que una partida cargada sigue igual.
    /// </summary>
    public sealed partial class BotBrain
    {
        /// <summary>Entre que salen el primero y el último de una escuadra al recibir una orden, en pasos.</summary>
        public const int StartSpread = 16;
        /// <summary>Metros que puede adelantarse a su pareja con el enemigo cerca.</summary>
        public const double PairLead = 13.0;
        private const double PairReach = 32.0;

        /// <summary>El compañero de pareja: 0 con 1, 2 con 3… Cada uno es de una mitad distinta de la escuadra.</summary>
        public static Soldier Partner(Soldier me, Squad squad)
        {
            int index = Array.IndexOf(squad.Members, me);
            int other = index < 0 ? -1 : index ^ 1;
            if (other < 0 || other >= squad.Members.Length) return null;
            Soldier p = squad.Members[other];
            return p.Alive && p.Riding < 0 && p.ControllerId == Soldier.AiController ? p : null;
        }

        /// <summary>Si en este momento le toca quedarse rodilla en tierra en vez de avanzar con los demás.</summary>
        private static bool Waits(Soldier me, BotView view, double goalX, double goalY, bool threatened, bool inStreet, int cover)
        {
            World world = view.World;
            // En una calle batida, una puerta o un paso estrecho no se para nadie.
            if (inStreet || view.Squad.Following || world.IsNarrow(world.CellAt(me.X, me.Y)) || Sheltering(world, me)) return false;
            int tick = view.Tick;
            int since = tick - view.Squad.OrderTick;
            if (!threatened)
            {
                // Sale primero el jefe y los demás detrás, cada uno con su demora.
                int delay = me.Id == view.Squad.LeaderId ? 0 : (me.Id * 7 + view.Squad.OrderTick) % StartSpread;
                return view.Squad.OrderTick > 0 && since >= 0 && since < delay;
            }
            // Solo espera quien ya está a cubierto: medido, pararse al descubierto hundía al atacante en Arén.
            if (cover == 0) return false;
            Soldier mate = Partner(me, view.Squad);
            if (mate == null || mate.Mind.Settled || mate.Mind.Action != BotAction.Advance) return false;
            if (Distance(me.X, me.Y, mate.X, mate.Y) > PairReach) return false;
            // Como mucho la mitad del tiempo: si la pareja se atasca, no se queda aquí esperándola.
            if ((tick + me.Id * 11) % 160 >= 80) return false;
            return Distance(me.X, me.Y, goalX, goalY) + PairLead < Distance(mate.X, mate.Y, goalX, goalY);
        }

        private static bool Sheltering(World world, Soldier me)
        {
            return world.InsideHouse(me.X, me.Y);
        }

        /// <summary>
        /// Al paso y sin nadie a la vista, un vistazo de medio segundo a un lado cada varios. La pareja mira al contrario y
        /// el último de la escuadra, de vez en cuando, atrás.
        /// </summary>
        private static void Glance(Soldier me, Squad squad, int tick)
        {
            if (me.Intent.Run || me.Intent.MoveX == 0.0 && me.Intent.MoveY == 0.0) return;
            int period = 74 + me.Id * 13 % 40, beat = (tick + me.Id * 29) % period;
            if (beat >= 13) return;
            int turn = (tick + me.Id * 29) / period;
            double side = (me.Member + turn) % 2 == 0 ? 1.0 : -1.0;
            bool rear = me.Member == squad.Members.Length - 1 && turn % 3 == 0;
            double angle = side * (rear ? 2.3 : 0.75 + 0.1 * (me.Id % 4)), c = Math.Cos(angle), s = Math.Sin(angle);
            double x = me.Intent.LookX, y = me.Intent.LookY;
            me.Intent.LookX = x * c - y * s;
            me.Intent.LookY = x * s + y * c;
        }
    }
}
