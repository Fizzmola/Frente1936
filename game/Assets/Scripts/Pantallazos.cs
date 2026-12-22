using System;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Revisión visual sin manos: Frente1936.exe -pantallas DIR [-escenario offensive_32]
    /// Captura el menú, entra como jugador, captura el despliegue, despliega, captura el HUD propio y sale.
    /// Sin el argumento no hace nada.
    /// </summary>
    public sealed class Pantallazos : MonoBehaviour
    {
        private GameSession session;
        private string dir;
        private string scenarioName = "offensive_32";
        private float t;
        private int step;

        private int variant;

        public void Setup(GameSession owner)
        {
            session = owner;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-pantallas") dir = args[i + 1];
                if (args[i] == "-escenario") scenarioName = args[i + 1];
                if (args[i] == "-variante") int.TryParse(args[i + 1], out variant);
            }
            if (string.IsNullOrEmpty(dir)) enabled = false;
            else Directory.CreateDirectory(dir);
        }

        private void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            Debug.Log("[PANTALLAZO] " + name);
        }

        private void Update()
        {
            t += Time.unscaledDeltaTime;
            switch (step)
            {
                case 0:
                    if (t < 5f) return;
                    Shot("1_menu");
                    step++;
                    t = 0f;
                    return;
                case 1:
                    if (t < 1f) return;
                    string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", scenarioName + ".scenario");
                    ScenarioResult read = File.Exists(file) ? Scenario.Read(File.ReadAllText(file)) : null;
                    if (read == null || read.Scenario == null) { Debug.LogError("Pantallazos: no se pudo leer " + file); Application.Quit(1); enabled = false; return; }
                    session.StartBattle(read.Scenario, 0);
                    step++;
                    t = 0f;
                    return;
                case 2:
                    if (t < 3f) return;
                    // Con -variante N, todas las clases eligen su arma N antes de la captura del despliegue.
                    for (int k = 0; k < session.WantedVariants.Length; k++) session.WantedVariants[k] = variant;
                    Shot("2_despliegue");
                    step++;
                    t = 0f;
                    return;
                case 3:
                    if (t < 1f) return;
                    session.Deploy(-1);
                    step++;
                    t = 0f;
                    return;
                case 4:
                    if (t < 6f) return;
                    Shot("3_hud_jugador");
                    step++;
                    t = 0f;
                    return;
                case 5:
                    if (t < 4f) return;
                    Shot("4_hud_jugador");
                    step++;
                    t = 0f;
                    return;
                default:
                    if (t < 1.5f) return;
                    Application.Quit(0);
                    enabled = false;
                    return;
            }
        }
    }
}
