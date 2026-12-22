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
        private int kind = -1;

        private CameraRig rig;
        private GameObject control;
        private bool cambiada;
        private bool tercera;

        public void Setup(GameSession owner)
        {
            session = owner;
            rig = owner.Rig;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-pantallas") dir = args[i + 1];
                if (args[i] == "-escenario") scenarioName = args[i + 1];
                if (args[i] == "-variante") int.TryParse(args[i + 1], out variant);
                if (args[i] == "-clase") int.TryParse(args[i + 1], out kind);
            }
            if (string.IsNullOrEmpty(dir)) enabled = false;
            else Directory.CreateDirectory(dir);
        }

        /// <summary>Estado de la cámara y del muñeco de la galería, al registro.</summary>
        private void Diagnostico()
        {
            Galeria g = Galeria.Instancia;
            if (g == null || g.Jugador == null) { Debug.Log("[DIAG] sin galería"); return; }
            GaleriaJugador j = g.Jugador;
            int on = 0, total = 0;
            Bounds b = new Bounds(j.transform.position, Vector3.zero);
            foreach (Renderer r in j.Muneco.Modelo.GetComponentsInChildren<Renderer>(true))
            {
                total++;
                if (r.enabled && r.gameObject.activeInHierarchy) { on++; b.Encapsulate(r.bounds); }
            }
            Debug.Log("[DIAG] fp=" + j.PrimeraPersona + " jugador=" + j.transform.position + " cam=" + j.Cam.transform.position + " fwd=" + j.Cam.transform.forward
                + " camOn=" + j.Cam.enabled + " render=" + on + "/" + total + " caja=" + b.center + " " + b.size
                + " main=" + (Camera.main != null ? Camera.main.name : "null") + " mask=" + j.Cam.cullingMask);
            foreach (Camera c in Camera.allCameras)
                Debug.Log("[DIAG] cámara " + c.name + " activa=" + c.enabled + " prof=" + c.depth + " pos=" + c.transform.position + " fwd=" + c.transform.forward + " rt=" + (c.targetTexture != null));
            int n = 0;
            foreach (Renderer r in j.Muneco.Modelo.GetComponentsInChildren<Renderer>(true))
            {
                if (n++ > 6) break;
                Debug.Log("[DIAG] r " + r.name + " capa=" + r.gameObject.layer + " visible=" + r.isVisible + " sombra=" + r.shadowCastingMode
                    + " escala=" + r.transform.lossyScale + " mat=" + (r.sharedMaterial != null ? r.sharedMaterial.shader.name : "null"));
            }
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
                    // Con -clase N, la clase queda elegida y el despliegue muestra su arma y el selector ‹ ›.
                    if (kind >= 0) session.WantedKind = kind;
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
                case 6:
                    if (t < 0.5f) return;
                    if (!tercera) { rig.ToggleView(); tercera = true; }
                    if (t < 3f) return;
                    Shot("5_tercera_persona");
                    step++;
                    t = 0f;
                    return;
                case 7:
                    if (t < 1f) return;
                    if (t < 2f) { if (session.Sim != null) session.EndBattle(); return; }
                    Galeria.Abrir(session);
                    step++;
                    t = 0f;
                    return;
                case 8:
                    if (t < 4f) return;
                    Shot("6_galeria_inicio");
                    Diagnostico();
                    step++;
                    t = 0f;
                    return;
                case 9:
                    // La captura se hace al final del fotograma: cambiar la vista en el mismo fotograma la estropearía.
                    if (t < 0.5f) return;
                    if (t < 2.5f)
                    {
                        if (Galeria.Instancia != null && Galeria.Instancia.Jugador != null && !cambiada)
                        {
                            Galeria.Instancia.Jugador.PrimeraPersona = !Galeria.Instancia.Jugador.PrimeraPersona;
                            cambiada = true;
                        }
                        return;
                    }
                    Shot("7_galeria_cambio_vista");
                    Diagnostico();
                    step++;
                    t = 0f;
                    return;
                case 10:
                    if (t < 0.5f) return;
                    if (Galeria.Instancia != null && Galeria.Instancia.Jugador != null)
                    {
                        // Cámara de control desde fuera, para ver dónde está de verdad el muñeco del jugador.
                        Transform j = Galeria.Instancia.Jugador.transform;
                        GameObject c = new GameObject("Cámara de control");
                        Camera cc = c.AddComponent<Camera>();
                        cc.depth = 50f;
                        c.transform.position = j.position + new Vector3(4f, 4f, -7f);
                        c.transform.LookAt(j.position + Vector3.up);
                        control = c;
                    }
                    step++;
                    t = 0f;
                    return;
                case 11:
                    if (t < 1f) return;
                    Shot("8_galeria_control");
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
