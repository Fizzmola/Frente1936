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
            "Camina hasta el parapeto",
            "Corre un trecho",
            "Agáchate",
            "Échate cuerpo a tierra",
            "Apunta con la mira",
            "Dispara",
            "Recarga",
            "Abate un blanco a 50 m",
            "Abate un blanco a 100 m",
            "Abate un blanco a 150 m o más",
            "Da una orden a la escuadra",
            "Cambia de soldado"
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
        }

        private bool Active
        {
            get { return session != null && session.Sim != null && !session.InMenu && session.Seat != null && session.Scenario != null && session.Scenario.Config.Training; }
        }

        private void Reset()
        {
            for (int i = 0; i < done.Length; i++) done[i] = false;
            lastSoldier = -1;
            orders = session.OrdersGiven;
        }

        private void Seen(GameEvent e)
        {
            if (!Active || e.Type != GameEvent.Death || e.B != session.Seat.SoldierId) return;
            Soldier killer = session.Sim.Soldiers[e.B];
            Soldier target = session.Sim.Soldiers[e.A];
            double dx = target.X - killer.X;
            double dy = target.Y - killer.Y;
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
            if (!Active)
            {
                lastSoldier = -1;
                return;
            }
            int id = session.Seat.SoldierId;
            if (lastSoldier < 0 || session.Sim.Tick < 5)
            {
                if (session.Sim.Tick < 5) Reset();
                lastSoldier = id;
                start = new Vector2((float)session.Sim.Soldiers[id].X, (float)session.Sim.Soldiers[id].Y);
                return;
            }
            if (id != lastSoldier) Mark(11);
            lastSoldier = id;
            Soldier me = session.Sim.Soldiers[id];
            if (!me.Alive) return;
            if (Vector2.Distance(start, new Vector2((float)me.X, (float)me.Y)) > 8f) Mark(0);
            if (me.Intent.Run && (me.Intent.MoveX != 0.0 || me.Intent.MoveY != 0.0)) Mark(1);
            if (me.Crouched) Mark(2);
            if (me.Prone) Mark(3);
            if (me.Intent.Aim) Mark(4);
            if (me.LastShotTick > 0 && session.Sim.Tick - me.LastShotTick < 10) Mark(5);
            if (me.ReloadUntil > session.Sim.Tick) Mark(6);
            if (session.OrdersGiven != orders) Mark(10);
        }

        private void OnGUI()
        {
            if (!Active) return;
            Look.Styles();
            float scale = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            Rect box = new Rect(width - 330f, 120f, 310f, 64f + Tasks.Length * 24f);
            Look.Fill(box, Look.InkSoft);
            Look.Frame(box, Time.unscaledTime - shown < 0.6f ? Look.Good : Look.InkLight, 1f);
            int count = 0;
            foreach (bool d in done) if (d) count++;
            Look.Text(new Rect(box.x + 14f, box.y + 8f, box.width, 22f), "INSTRUCCIÓN · " + count + " de " + Tasks.Length, Look.Small, Look.Gold);
            for (int i = 0; i < Tasks.Length; i++)
            {
                Look.Text(new Rect(box.x + 14f, box.y + 36f + i * 24f, box.width - 20f, 22f), (done[i] ? "✔  " : "·  ") + Tasks[i], Look.Tiny, done[i] ? Look.Good : Look.Paper);
            }
            string footer = count == Tasks.Length ? "Instrucción completa. Ya puedes ir al frente." : "Los blancos reaparecen. Esc: salir.";
            Look.Text(new Rect(box.x + 14f, box.yMax - 26f, box.width - 20f, 22f), footer, Look.Tiny, count == Tasks.Length ? Look.Good : Look.PaperDim);
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
