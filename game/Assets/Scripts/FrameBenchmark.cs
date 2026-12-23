using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Medida de rendimiento repetible. Uso:
    /// Frente1936.exe -benchmark conquest_32 -seconds 60 -output resultado.csv
    /// Con -side 50 cambia los soldados por bando. Con -view player sigue a un soldado en primera persona.
    /// Si no, observa la batalla desde una cámara fija; 15 s de calentamiento no se cuentan.
    /// Con -capturas DIR guarda seis capturas de pantalla repartidas por la medida (revisión visual sin Play).
    /// </summary>
    public sealed class FrameBenchmark : MonoBehaviour
    {
        private GameSession session;
        private CameraRig rig;
        private readonly List<float> frames = new List<float>(60000);
        private string scenarioName;
        private string output;
        private float warmUp = 15f;
        private float seconds = 60f;
        private double warmed;
        private double measured;
        private long seed = 7;
        private int perSide;
        private bool running;
        private bool follow;
        private bool validSeed = true;
        private string captures;
        private int shots;

        /// <summary>Se pidió una medida por la línea de órdenes: no hay menú ni batalla de fondo.</summary>
        public bool Requested { get; private set; }

        public void Setup(GameSession owner)
        {
            session = owner;
            string[] args = Environment.GetCommandLineArgs();
            Requested = Array.IndexOf(args, "-benchmark") >= 0;
            if (!Requested) return;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-benchmark") scenarioName = args[i + 1];
                if (args[i] == "-side") int.TryParse(args[i + 1], out perSide);
                if (args[i] == "-view") follow = args[i + 1] == "player";
                if (args[i] == "-output") output = args[i + 1];
                if (args[i] == "-seconds") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
                if (args[i] == "-warmup" && !float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out warmUp)) warmUp = -1f;
                if (args[i] == "-capturas") captures = args[i + 1];
                if (args[i] == "-seed") validSeed = long.TryParse(args[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out seed);
            }
        }

        private void Start()
        {
            if (!Requested) return;
            if (string.IsNullOrEmpty(scenarioName) || !validSeed || !(seconds > 0f) || !(warmUp >= 0f) ||
                float.IsInfinity(seconds) || float.IsInfinity(warmUp) || perSide < 0 || perSide > int.MaxValue / 20)
            {
                Debug.LogError("Medida cancelada. Revisa el escenario, la semilla, la duración, el calentamiento y el tamaño.");
                Application.Quit(1);
                return;
            }
            string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", scenarioName + ".scenario");
            ScenarioResult read = File.Exists(file) ? Scenario.Read(File.ReadAllText(file), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), name))) : null;
            if (read == null || read.Scenario == null)
            {
                Debug.LogError("Medida cancelada. " + (read == null ? "No existe " + file : read.Error));
                Application.Quit(1);
                return;
            }
            // Sin límite de fotogramas: con sincronización vertical se mediría el monitor.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            read.Scenario.Config.Seed = seed;
            if (perSide > 0)
            {
                MatchConfig c = read.Scenario.Config;
                // Refuerzos de sobra: la batalla no debe terminar durante la medida.
                c.Size0 = perSide;
                c.Size1 = perSide;
                c.Reinforcements0 = perSide * 20;
                c.Reinforcements1 = perSide * 20;
            }
            session.StartBattle(read.Scenario, -1);
            rig = GetComponent<CameraRig>();
            if (follow) rig.WatchNext();
            running = true;
        }

        private void Update()
        {
            if (!running) return;
            if (session.Sim.Finished)
            {
                running = false;
                Debug.LogError("Medida cancelada. La partida terminó antes de completar la captura.");
                Application.Quit(1);
                return;
            }
            if (follow && (rig.Watched < 0 || !session.Sim.Soldiers[rig.Watched].Alive)) rig.WatchNext();
            float delta = Time.unscaledDeltaTime;
            if (warmed < warmUp)
            {
                warmed += delta;
                return;
            }
            frames.Add(delta * 1000f);
            measured += delta;
            if (!string.IsNullOrEmpty(captures) && shots < 6 && measured >= seconds * (shots + 0.5f) / 6f)
            {
                Directory.CreateDirectory(captures);
                ScreenCapture.CaptureScreenshot(Path.Combine(captures, scenarioName + "_" + (follow ? "jugador" : "libre") + "_" + shots + ".png"));
                shots++;
            }
            if (measured < seconds) return;
            running = false;
            Write();
            Application.Quit(0);
        }

        private void Write()
        {
            string path = string.IsNullOrEmpty(output) ? Path.Combine(Application.persistentDataPath, "rendimiento.csv") : output;
            float[] sorted = frames.ToArray();
            Array.Sort(sorted);
            double total = 0.0;
            foreach (float f in sorted) total += f;
            StringBuilder o = new StringBuilder();
            CultureInfo c = CultureInfo.InvariantCulture;
            o.Append("# escenario;").Append(scenarioName).Append(";combatientes;").Append(session.Sim.Soldiers.Length).Append('\n');
            o.Append("# version;").Append(Application.version).Append(";motor;").Append(Application.unityVersion).Append(";grafica;").Append(SystemInfo.graphicsDeviceName);
            o.Append(";procesador;").Append(SystemInfo.processorType).Append(";resolucion;").Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
            o.Append("# semilla;").Append(seed).Append(";vista;").Append(follow ? "player" : "free");
            o.Append(";calentamiento_s;").Append(warmUp.ToString("R", c)).Append(";duracion_s;").Append(seconds.ToString("R", c)).Append('\n');
            o.Append("# modo_pantalla;").Append(Screen.fullScreenMode).Append(";calidad;").Append(Prefs.Quality).Append(";sombras;").Append(Prefs.Shadows);
            o.Append(";distancia;").Append(Prefs.DrawDistance.ToString("R", c)).Append(";fov;").Append(Prefs.Fov.ToString("R", c)).Append('\n');
            if (sorted.Length > 0)
            {
                o.Append("# fotogramas;").Append(sorted.Length).Append(";media_ms;").Append((total / sorted.Length).ToString("F3", c));
                o.Append(";p95_ms;").Append(At(sorted, 0.95f).ToString("F3", c)).Append(";p99_ms;").Append(At(sorted, 0.99f).ToString("F3", c));
                o.Append(";max_ms;").Append(sorted[sorted.Length - 1].ToString("F3", c)).Append('\n');
            }
            o.Append("ms\n");
            foreach (float f in frames) o.Append(f.ToString("F3", c)).Append('\n');
            File.WriteAllText(path, o.ToString());
            Debug.Log("Medida guardada en " + path);
        }

        private static float At(float[] sorted, float fraction)
        {
            return sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * fraction))];
        }
    }
}
