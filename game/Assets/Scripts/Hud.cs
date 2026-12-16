using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Menú, marcador y diagnóstico mínimos. Provisional.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private static readonly string[] SideName = { "Azul", "Rojo" };
        private GameSession session;
        private CameraRig rig;
        private string seed = "8";
        private bool large;
        private bool diagnosis;
        private GUIStyle title;
        private GUIStyle text;
        private GUIStyle button;

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) diagnosis = !diagnosis;
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
                text = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
                button = new GUIStyle(GUI.skin.button) { fontSize = 18 };
            }
            if (session.Sim == null) Menu(width, height);
            else Battle(width, height);
        }

        private void Menu(float width, float height)
        {
            GUILayout.BeginArea(new Rect(width / 2f - 220f, height / 2f - 210f, 440f, 420f), GUI.skin.box);
            GUILayout.Label("Frente 1936", title);
            GUILayout.Label("Conquista en el campo de pruebas", text);
            if (GUILayout.Button(large ? "Tamaño: 32 contra 32" : "Tamaño: 10 contra 10", button, GUILayout.Height(40f))) large = !large;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Semilla", text, GUILayout.Width(90f));
            seed = GUILayout.TextField(seed, 9, GUILayout.Height(30f));
            GUILayout.EndHorizontal();
            GUILayout.Space(12f);
            if (GUILayout.Button("Jugar con el bando azul", button, GUILayout.Height(44f))) Begin(0);
            if (GUILayout.Button("Jugar con el bando rojo", button, GUILayout.Height(44f))) Begin(1);
            if (GUILayout.Button("Observar", button, GUILayout.Height(44f))) Begin(-1);
            if (GUILayout.Button("Salir", button, GUILayout.Height(34f))) Application.Quit();
            GUILayout.EndArea();
        }

        private void Begin(int side)
        {
            long value;
            if (!long.TryParse(seed, out value)) value = 1;
            session.TimeScale = 1f;
            session.StartBattle(large ? MatchConfig.Battle32(value) : MatchConfig.Skirmish10(value), side);
        }

        private void Battle(float width, float height)
        {
            Simulation sim = session.Sim;
            GUI.Box(new Rect(width / 2f - 250f, 8f, 500f, 62f), "");
            Line(new Rect(width / 2f - 235f, 12f, 180f, 54f), SideName[0] + ": " + sim.AliveCount(0) + " en pie\nRefuerzos " + sim.Reinforcements[0], BattlefieldView.SideColor[0]);
            Line(new Rect(width / 2f + 90f, 12f, 180f, 54f), SideName[1] + ": " + sim.AliveCount(1) + " en pie\nRefuerzos " + sim.Reinforcements[1], BattlefieldView.SideColor[1]);
            for (int i = 0; i < sim.World.Sectors.Length; i++)
            {
                Sector s = sim.World.Sectors[i];
                int percent = (int)(System.Math.Abs(s.Control) * 100.0);
                Line(new Rect(width / 2f - 50f + i * 42f, 14f, 60f, 50f), s.Name + "\n" + percent, s.Owner < 0 ? Color.white : BattlefieldView.SideColor[s.Owner]);
            }

            int subject = rig.Subject();
            if (rig.Mode != ViewMode.Free && subject >= 0)
            {
                Soldier me = sim.Soldiers[subject];
                string state = "Salud " + (int)me.Health + "   Ánimo " + (int)(me.Morale * 100) + "   Cansancio " + (int)(me.Fatigue * 100) + (me.Winded ? " (sin aliento)" : "");
                GUI.Box(new Rect(12f, height - 78f, 460f, 66f), "");
                Line(new Rect(24f, height - 74f, 440f, 60f), state + "\nEscuadra " + (me.SquadIndex + 1) + (me.Role == Role.Leader ? ", al mando" : ""), Color.white);
                if (me.ControllerId == GameSession.PlayerId) Line(new Rect(width / 2f - 6f, height / 2f - 14f, 20f, 28f), "+", Color.white);
                if (diagnosis && me.ControllerId == Soldier.AiController) Line(new Rect(24f, height - 112f, 600f, 30f), "IA: " + me.Mind.Reason, Color.yellow);
            }
            string help = session.Seat == null
                ? "Tab: seguir a un soldado · F: cámara libre · V: primera o tercera persona · F1: motivo de la IA · P: pausa"
                : "Ratón y WASD · Mayús: correr · C: agacharse · Tab: otro soldado · V: cámara · F: observar · P: pausa · Esc: cursor";
            Line(new Rect(12f, 76f, width - 24f, 28f), help, new Color(1f, 1f, 1f, 0.75f));

            if (session.Paused || sim.Finished) Panel(width, height, sim);
        }

        private void Panel(float width, float height, Simulation sim)
        {
            GUILayout.BeginArea(new Rect(width / 2f - 200f, height / 2f - 140f, 400f, 280f), GUI.skin.box);
            if (sim.Finished)
            {
                GUILayout.Label(sim.Winner < 0 ? "Empate" : "Gana el bando " + SideName[sim.Winner].ToLower(), title);
                GUILayout.Label("Motivo: " + sim.EndReason + ". Duración: " + sim.Tick / Simulation.TicksPerSecond / 60 + " min.", text);
                if (GUILayout.Button("Repetir con la misma semilla", button, GUILayout.Height(42f))) session.StartBattle(session.Config, session.Seat == null ? -1 : session.Seat.Side);
            }
            else
            {
                GUILayout.Label("Pausa", title);
                if (GUILayout.Button("Continuar", button, GUILayout.Height(42f))) session.Paused = false;
                if (GUILayout.Button("Velocidad: " + session.TimeScale + "×", button, GUILayout.Height(42f))) session.TimeScale = session.TimeScale >= 4f ? 1f : session.TimeScale * 2f;
            }
            if (session.Sim != null && GUILayout.Button("Volver al menú", button, GUILayout.Height(42f))) session.EndBattle();
            GUILayout.EndArea();
        }

        private void Line(Rect area, string content, Color color)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.Label(area, content, text);
            GUI.color = before;
        }
    }
}
