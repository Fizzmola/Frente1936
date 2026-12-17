using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Instructor del campo de entrenamiento: una lista de ejercicios que se marcan solos al cumplirlos.
    /// Solo mira lo que el jugador hace; no cambia nada en la simulación.
    /// </summary>
    public sealed class TrainingCoach : MonoBehaviour
    {
        private static readonly string[] Tasks =
        {
            "Aléjate 8 m del punto de salida",
            "Corre un trecho",
            "Agáchate",
            "Échate cuerpo a tierra",
            "Apunta con la mira",
            "Dispara",
            "Recarga",
            "Abate un blanco a unos 50 m",
            "Abate un blanco a unos 100 m",
            "Abate un blanco a unos 150 m o más",
            "Da una orden a la escuadra",
            "Cambia de soldado",
            "Salta o franquea el parapeto bajo",
            "Saca la pistola",
            "Abre el mapa táctico"
        };

        private GameSession session;
        private readonly bool[] done = new bool[Tasks.Length];
        private Vector2 start;
        private int lastSoldier = -1;
        private int orders;
        private float shown;

        public void Setup(GameSession owner)
        {
            session = owner;
            session.Happened += Seen;
            session.BattleStarted += ResetProgress;
        }

        private bool Active
        {
            get { return session != null && session.Sim != null && !session.InMenu && session.Seat != null && session.Scenario.Config.Training; }
        }

        private void ResetProgress()
        {
            for (int i = 0; i < done.Length; i++) done[i] = false;
            lastSoldier = -1;
            orders = session.OrdersGiven;
            shown = float.NegativeInfinity;
        }

        private void Seen(GameEvent e)
        {
            if (!Active || session.Seat.SoldierId < 0) return;
            if (e.Type == GameEvent.Shot && e.A == session.Seat.SoldierId) Mark(5);
            if (e.Type != GameEvent.Death || e.B != session.Seat.SoldierId || session.Sim.Soldiers[e.A].Side != 1) return;
            Soldier killer = session.Sim.Soldiers[e.B];
            double dx = e.X - killer.X;
            double dy = e.Y - killer.Y;
            double range = System.Math.Sqrt(dx * dx + dy * dy);
            if (range >= 35.0 && range < 75.0) Mark(7);
            else if (range >= 75.0 && range < 125.0) Mark(8);
            else if (range >= 125.0) Mark(9);
        }

        private void Mark(int task)
        {
            if (done[task]) return;
            done[task] = true;
            Look.PlayClick();
            shown = Time.unscaledTime;
        }

        private void Update()
        {
            if (!Active || session.Paused || session.AwaitingDeploy || session.Sim.Finished) return;
            int id = session.Seat.SoldierId;
            if (id < 0) return;
            Soldier me = session.Sim.Soldiers[id];
            if (!me.Alive) return;
            if (id != lastSoldier)
            {
                if (lastSoldier >= 0) Mark(11);
                lastSoldier = id;
                start = new Vector2((float)me.X, (float)me.Y);
            }
            if (Vector2.Distance(start, new Vector2((float)me.X, (float)me.Y)) > 8f) Mark(0);
            if (me.Intent.Run && me.Speed > 3.5) Mark(1);
            if (me.Crouched && !me.Prone) Mark(2);
            if (me.Prone) Mark(3);
            if (me.Intent.Aim) Mark(4);
            if (me.ReloadUntil > session.Sim.Tick) Mark(6);
            if (session.OrdersGiven != orders) Mark(10);
            if (session.Sim.Airborne(me)) Mark(12);
            if (me.Slot == 1) Mark(13);
            PlayerInput input = GetComponent<PlayerInput>();
            if (input != null && input.MapOpen) Mark(14);
        }

        private void OnGUI()
        {
            if (!Active || session.Paused || session.AwaitingDeploy || session.Sim.Finished || session.Seat.SoldierId < 0) return;
            Look.Styles();
            float scale = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            Rect box = new Rect(width - 350f, 120f, 330f, 82f + Tasks.Length * 24f);
            Look.Fill(box, Look.InkSoft);
            Look.Frame(box, Time.unscaledTime - shown < 0.6f ? Look.Good : Look.InkLight, 1f);
            int count = 0;
            int next = -1;
            for (int i = 0; i < done.Length; i++)
            {
                if (done[i]) count++;
                else if (next < 0) next = i;
            }
            Look.Text(new Rect(box.x + 14f, box.y + 8f, box.width, 22f), "INSTRUCCIÓN · " + count + " de " + Tasks.Length, Look.Small, Look.Gold);
            for (int i = 0; i < Tasks.Length; i++)
            {
                Look.Text(new Rect(box.x + 14f, box.y + 36f + i * 24f, box.width - 20f, 22f), (done[i] ? "✔  " : "·  ") + Tasks[i], Look.Tiny, done[i] ? Look.Good : Look.Paper);
            }
            string footer = next < 0 ? "Instrucción completa. Ya puedes ir al frente." : Hint(next);
            Look.Text(new Rect(box.x + 14f, box.yMax - 43f, box.width - 28f, 38f), footer, Look.Small, next < 0 ? Look.Good : Look.PaperDim);
            GUI.matrix = Matrix4x4.identity;
        }

        private static string Hint(int task)
        {
            switch (task)
            {
                case 0: return "Avanza con " + Keys.Name(Act.Forward) + ".";
                case 1: return "Mantén " + Keys.Name(Act.Run) + " mientras avanzas.";
                case 2: return "Pulsa " + Keys.Name(Act.Crouch) + " o mantén " + Keys.Name(Act.CrouchHold) + " para agacharte.";
                case 3: return "Pulsa " + Keys.Name(Act.Prone) + " para tumbarte.";
                case 4: return "Mantén el botón derecho para apuntar.";
                case 5: return "Pulsa el botón izquierdo para disparar.";
                case 6: return "Pulsa " + Keys.Name(Act.Reload) + " después de disparar.";
                case 10: return "Con el jefe (★), pulsa " + Keys.Name(Act.OrderFollow) + " para reunir a la escuadra.";
                case 11: return "Pulsa " + Keys.Name(Act.NextSoldier) + " para tomar otro soldado.";
                case 12: return "Corre hacia el parapeto bajo y pulsa " + Keys.Name(Act.Jump) + ".";
                case 13: return "Pulsa " + Keys.Name(Act.Sidearm) + " para la pistola y " + Keys.Name(Act.Primary) + " para volver al arma principal.";
                case 14: return "Pulsa " + Keys.Name(Act.TacticalMap) + " para el mapa táctico.";
                default: return "Apunta a una diana de la distancia indicada. Vuelven por tandas.";
            }
        }
    }
}
