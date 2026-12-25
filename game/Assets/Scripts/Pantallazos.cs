using System.Collections.Generic;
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
        private bool otraPortada;
        private bool tercera;
        /// <summary>Con -vistas: tras la tercera persona, vistas del mapa desde el aire y en cada sector.</summary>
        private bool vistas;
        /// <summary>-equipo N: el jugador lleva en la mano la ranura N de su equipo en las capturas del HUD.</summary>
        private int equipo;
        /// <summary>-mortero: con -clase 7 -variante 1, capturas del mortero en brazos y montado, la pistola y los mapas.</summary>
        private bool mortero;
        private int vista;
        private Camera vistaCam;
        private readonly System.Collections.Generic.List<KeyValuePair<string, Vector3[]>> poses = new System.Collections.Generic.List<KeyValuePair<string, Vector3[]>>();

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
                if (args[i] == "-mirar") miradas.Add(args[i + 1]);
                if (args[i] == "-equipo") int.TryParse(args[i + 1], out equipo);
            }
            foreach (string a in args) if (a == "-vistas") vistas = true;
            foreach (string a in args) if (a == "-usar") HeldWeapon.PruebaUso = true;
            foreach (string a in args) if (a == "-mortero") mortero = true;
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

        /// <summary>Vista cenital, una oblicua y, por sector, una a pie de calle y otra elevada mirando al centro.</summary>
        /// <summary>Vistas a medida: -mirar nombre:x:y:alto:tx:ty (coordenadas del escenario; mira a 1 m del suelo).</summary>
        private readonly List<string> miradas = new List<string>();

        private void PrepararVistas()
        {
            poses.Clear();
            Scenario sc = session.Scenario;
            foreach (string m in miradas)
            {
                string[] p = m.Split(':');
                if (p.Length != 6) continue;
                float[] v = new float[5];
                bool ok = true;
                for (int i = 0; i < 5; i++) ok &= float.TryParse(p[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v[i]);
                if (!ok) continue;
                poses.Add(new KeyValuePair<string, Vector3[]>("m_" + p[0], new[] { session.ToWorld(v[0], v[1]) + Vector3.up * v[2], session.ToWorld(v[3], v[4]) + Vector3.up }));
            }
            if (miradas.Count > 0) return;
            float w = (float)sc.Width, h = (float)sc.Height;
            Vector3 centro = session.ToWorld(w / 2, h / 2);
            float alto = Mathf.Max(w, h) * 0.62f;
            poses.Add(new KeyValuePair<string, Vector3[]>("00_cenital", new[] { centro + Vector3.up * alto + new Vector3(0f, 0f, -0.01f), centro }));
            poses.Add(new KeyValuePair<string, Vector3[]>("01_oblicua", new[] { session.ToWorld(w * 0.1f, h * 1.05f) + Vector3.up * alto * 0.45f, centro }));
            int n = 2;
            foreach (Sector q in session.Sim.World.Sectors)
            {
                Vector3 p = session.ToWorld(q.X, q.Y);
                double dx = w / 2 - q.X, dy = h / 2 - q.Y, d = Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy));
                // A pie: a un radio y medio del centro del sector, del lado del centro del mapa, mirando al sector.
                double ox = q.X + dx / d * q.Radius * 1.5, oy = q.Y + dy / d * q.Radius * 1.5;
                int libre = session.Sim.World.NearestFree(ox, oy, 1);
                if (session.Sim.World.Plantas.Length > 0)
                {
                    // En un casco apretado ese punto suele mirar a una pared: se busca el más alejado que vea el sector.
                    double lejos = 0;
                    for (int k = 0; k < 32; k++)
                        for (double r = q.Radius * 2.2; r > 5 && r > lejos; r -= 1)
                        {
                            double a = k * Math.PI / 16, x = q.X + Math.Cos(a) * r, y = q.Y + Math.Sin(a) * r;
                            if (x < 1 || y < 1 || x > w - 1 || y > h - 1 || session.Sim.World.Collides(x, y) || session.Sim.World.InsideHouse(x, y) || !session.Sim.World.LineOfSight(x, y, q.X, q.Y)) continue;
                            lejos = r;
                            libre = session.Sim.World.CellAt(x, y);
                        }
                }
                Vector3 pie = session.ToWorld(session.Sim.World.CellX(libre), session.Sim.World.CellY(libre)) + Vector3.up * 1.7f;
                poses.Add(new KeyValuePair<string, Vector3[]>((n++).ToString("00") + "_" + q.Name + "_a_pie", new[] { pie, p + Vector3.up * 1.5f }));
                poses.Add(new KeyValuePair<string, Vector3[]>((n++).ToString("00") + "_" + q.Name + "_elevada",
                    new[] { session.ToWorld(q.X + dx / d * 45, q.Y + dy / d * 45) + Vector3.up * 30f, p }));
            }
            foreach (ScenarioCamera c in sc.Cameras)
            {
                Vector3 p = session.ToWorld(c.X, c.Y) + Vector3.up * (float)c.Height;
                poses.Add(new KeyValuePair<string, Vector3[]>((n++).ToString("00") + "_camara_" + c.Name, new[] { p, p + Quaternion.Euler((float)c.Pitch, 180f - (float)c.Heading, 0f) * Vector3.forward }));
            }
            int interiores = 0;
            foreach (Planta q in session.Sim.World.Plantas)
            {
                if (!q.Hollow || (q.Style != "silleria" && interiores >= 4)) continue;
                double[] fuera = q.AtDoor(-3.5), dentro = q.AtDoor(0.9), fondo = q.AtDoor(4);
                poses.Add(new KeyValuePair<string, Vector3[]>((n++).ToString("00") + "_puerta", new[] { session.ToWorld(fuera[0], fuera[1]) + Vector3.up * 1.7f, session.ToWorld(dentro[0], dentro[1]) + Vector3.up * 1.6f }));
                poses.Add(new KeyValuePair<string, Vector3[]>((n++).ToString("00") + "_dentro", new[] { session.ToWorld(dentro[0], dentro[1]) + Vector3.up * 1.7f, session.ToWorld(fondo[0], fondo[1]) + Vector3.up * 1.2f }));
                interiores++;
            }
        }

        private System.Collections.IEnumerator Mortero()
        {
            PlayerInput pi = session.GetComponent<PlayerInput>();
            Soldier me = session.Sim.Soldiers[session.Seat.SoldierId];
            yield return new WaitForSecondsRealtime(0.5f);
            me.Slot = 1;
            yield return new WaitForSecondsRealtime(5f);
            Shot("m1_pistola");
            int piezas = 0;
            foreach (Transform t in rig.CameraTransform.GetComponentsInChildren<Transform>(true)) if (t.name == "Cartucho") piezas++;
            Debug.Log("[MORTERO] cartuchos en las armas de primera persona: " + piezas);
            yield return new WaitForSecondsRealtime(0.5f);
            me.Slot = 0;
            yield return new WaitForSecondsRealtime(1.5f);
            Shot("m2_en_brazos");
            yield return new WaitForSecondsRealtime(0.5f);
            pi.ToggleMount();
            yield return new WaitForSecondsRealtime(6f);
            Debug.Log("[MORTERO] montado: " + me.Deployed + " vivo: " + me.Alive);
            Shot("m3_montado");
            yield return new WaitForSecondsRealtime(0.5f);
            pi.OpenFireMap(true);
            yield return new WaitForSecondsRealtime(1f);
            Shot("m4_mapa_tiro");
            yield return new WaitForSecondsRealtime(0.5f);
            pi.OpenMap(true);
            yield return new WaitForSecondsRealtime(1f);
            Shot("m5_mapa_tactico");
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit(0);
        }

        private void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            Debug.Log("[PANTALLAZO] " + name);
        }

        private void Update()
        {
            // Un tirón de carga cuenta poco: si no, la captura del menú caía en la pantalla de arranque.
            t += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            switch (step)
            {
                case 0:
                    // La portada cambia de bando cada ocho segundos: una captura de cada uno.
                    if (t > 10f && !otraPortada) { otraPortada = true; Shot("1_menu"); }
                    if (t < 18f) return;
                    Shot("1_menu_otro_bando");
                    step++;
                    t = 0f;
                    return;
                case 1:
                    if (t < 1f) return;
                    string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", scenarioName + ".scenario");
                    ScenarioResult read = File.Exists(file) ? Scenario.Read(File.ReadAllText(file), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), name))) : null;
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
                    if (equipo > 0 && t < 0.1f)
                    {
                        PlayerInput pi = session.GetComponent<PlayerInput>();
                        if (pi != null) pi.ForzarEquipo(equipo);
                    }
                    if (t < 4f) return;
                    Shot("4_hud_jugador");
                    if (mortero) { StartCoroutine(Mortero()); enabled = false; return; }
                    step++;
                    t = 0f;
                    return;
                case 6:
                    if (t < 0.5f) return;
                    if (!tercera) { rig.ToggleView(); tercera = true; }
                    if (t < 3f) return;
                    Shot("5_tercera_persona");
                    step = vistas ? 100 : step + 1;
                    t = 0f;
                    return;
                case 100:
                    // Vistas de revisión del mapa: se calculan con el escenario cargado y se recorren de una en una.
                    if (vistaCam == null)
                    {
                        PrepararVistas();
                        GameObject c = new GameObject("Cámara de vistas");
                        vistaCam = c.AddComponent<Camera>();
                        vistaCam.depth = 60f;
                        Acabado.Poner(vistaCam);
                        vistaCam.farClipPlane = 2000f;
                        vista = 0;
                        t = 0f;
                    }
                    if (vista >= poses.Count)
                    {
                        Destroy(vistaCam.gameObject);
                        step = 7;
                        t = 0f;
                        return;
                    }
                    if (t < 0.3f)
                    {
                        vistaCam.transform.position = poses[vista].Value[0];
                        // La cenital mira recta hacia abajo con el norte del plano arriba; las demás, a su objetivo.
                        if (vista == 0) vistaCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                        else vistaCam.transform.LookAt(poses[vista].Value[1]);
                        return;
                    }
                    if (t < 1.2f) return;
                    Shot("9_vista_" + poses[vista].Key);
                    vista++;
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
