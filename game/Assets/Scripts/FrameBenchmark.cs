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
    /// </summary>
    public sealed class FrameBenchmark : MonoBehaviour
    {
        private const float WarmUp = 15f;
        private GameSession session;
        private readonly List<float> frames = new List<float>(60000);
        private string scenarioName;
        private string output;
        private float seconds = 60f;
        private float elapsed;
        private int perSide;
        private bool running;
        private bool follow;

        /// <summary>Se pidió una medida por la línea de órdenes: no hay menú ni batalla de fondo.</summary>
        public bool Requested { get { return !string.IsNullOrEmpty(scenarioName); } }

        public void Setup(GameSession owner)
        {
            session = owner;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-benchmark") scenarioName = args[i + 1];
                if (args[i] == "-side") int.TryParse(args[i + 1], out perSide);
                if (args[i] == "-view") follow = args[i + 1] == "player";
                if (args[i] == "-output") output = args[i + 1];
                if (args[i] == "-seconds") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
            }
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(scenarioName)) return;
            string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", scenarioName + ".scenario");
            ScenarioResult read = File.Exists(file) ? Scenario.Read(File.ReadAllText(file)) : null;
            if (read == null || read.Scenario == null)
            {
                Debug.LogError("Medida cancelada. " + (read == null ? "No existe " + file : read.Error));
                Application.Quit(1);
                return;
            }
            // Sin límite de fotogramas: con sincronización vertical se mediría el monitor.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            read.Scenario.Config.Seed = 7;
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
            if (follow) GetComponent<CameraRig>().WatchNext();
            running = true;
        }

        private void Update()
        {
            if (!running) return;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed > WarmUp) frames.Add(Time.unscaledDeltaTime * 1000f);
            if (elapsed < WarmUp + seconds && !session.Sim.Finished) return;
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
            o.Append("# motor;").Append(Application.unityVersion).Append(";grafica;").Append(SystemInfo.graphicsDeviceName);
            o.Append(";procesador;").Append(SystemInfo.processorType).Append(";resolucion;").Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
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
