using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Frente.Core;
using Unity.Profiling;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Medida de rendimiento repetible. Uso:
    /// Frente1936.exe -benchmark conquest_32 -seconds 60 -output resultado.csv
    /// Con -side 50 cambia los soldados por bando. Con -view player sigue a un soldado en primera persona y con
    /// -view tour recorre siempre los mismos puntos: cada sector a la altura de los ojos y una vista general.
    /// Con -view fijas, seis cámaras quietas de la Plaza Mayor de Arén (o las de -camaras "nombre,x,y,alto,rumbo,cabeceo;..."):
    /// sirven para comparar el antes y el después de un cambio de aspecto.
    /// Si no, observa la batalla desde una cámara fija; 15 s de calentamiento no se cuentan.
    /// Con -capturas DIR guarda capturas de pantalla (seis, o una por punto del recorrido).
    /// Con -calidad 0..3 y -sombras 0..2 cambia los gráficos solo durante la medida. -apagar quita partes para saber
    /// cuánto cuesta cada una (-escala 0..5 fija la resolución interna; 0, automática): sombras, acabado, plantas, soldados, pueblo (separadas por comas).
    /// Junto al CSV deja un .txt con el resumen y qué limita: procesador, gráfica, simulación o paradas.
    /// </summary>
    [DefaultExecutionOrder(-30000)]
    public sealed class FrameBenchmark : MonoBehaviour
    {
        /// <summary>Lo que se anota de cada fotograma. Los valores que la build no da quedan en -1.</summary>
        private struct Muestra
        {
            public float Frame, Principal, Dibujo, Grafica, Simulacion, Soldados, Plantas;
            public int Llamadas, Cambios, Triangulos, Punto;
            public bool Recogida;
        }

        private struct Parada
        {
            public string Nombre;
            public Vector3 Ojo;
            public float Rumbo, Cabeceo, Giro;
        }

        private GameSession session;
        private CameraRig rig;
        private readonly List<Muestra> frames = new List<Muestra>(60000);
        private readonly List<Parada> tour = new List<Parada>();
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
        private bool touring;
        private bool fixedViews;
        private string cameras = PlazaMayor;

        /// <summary>Tres a la altura de los ojos, dos a un metro de un muro y una aérea.</summary>
        private const string PlazaMayor = "1_ojos_este,205,205,1.7,110,-4;2_ojos_oeste,206,204,1.7,290,-4;3_ojos_norte,206,211,1.7,8,-3;"
            + "4_muro_revoco,206.1,193.2,1.6,347,4;5_muro_piedra,198.1,204,1.6,250,2;6_aerea,207,232,34,0,48";
        private bool validSeed = true;
        private string captures;
        private string off = "";
        private int quality = -1;
        private int shadows = -1;
        /// <summary>A resolución completa si no se pide otra cosa: en automático no se podrían comparar dos medidas.</summary>
        private int escala = 1;
        private int shots;
        private int stop = -1;
        private float settle;

        private readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private ProfilerRecorder calls, passes, triangles, used, heap;
        private float busy = -1f;
        private int collections;
        private long peakUsed, peakHeap;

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
                if (args[i] == "-view") { follow = args[i + 1] == "player"; fixedViews = args[i + 1] == "fijas"; touring = fixedViews || args[i + 1] == "tour"; }
                if (args[i] == "-camaras") cameras = args[i + 1];
                if (args[i] == "-output") output = args[i + 1];
                if (args[i] == "-seconds") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
                if (args[i] == "-warmup" && !float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out warmUp)) warmUp = -1f;
                if (args[i] == "-capturas") captures = args[i + 1];
                if (args[i] == "-apagar") off = args[i + 1];
                if (args[i] == "-calidad") int.TryParse(args[i + 1], out quality);
                if (args[i] == "-escala") int.TryParse(args[i + 1], out escala);
                if (args[i] == "-sombras") int.TryParse(args[i + 1], out shadows);
                if (args[i] == "-seed") validSeed = long.TryParse(args[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out seed);
            }
            // Antes de que se construya el mapa: los materiales miran la calidad al crearse. No se guarda.
            if (quality >= 0) Prefs.Preset(quality);
            if (shadows >= 0) Prefs.Shadows = shadows;
            Prefs.Escala = Mathf.Clamp(escala, 0, Prefs.EscalaNames.Length - 1);
        }

        private bool Apagado(string part) { return Array.IndexOf(off.Split(','), part) >= 0; }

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
            Prefs.VSync = false;
            Prefs.Fps = 0;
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
            if (fixedViews) Fijas();
            else if (touring) Recorrido();
            if (off.Length > 0) Apaga();
            calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            used = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            heap = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
            StartCoroutine(Cierre());
            running = true;
        }

        private void OnDestroy()
        {
            if (!running && frames.Count == 0) return;
            calls.Dispose();
            passes.Dispose();
            triangles.Dispose();
            used.Dispose();
            heap.Dispose();
        }

        private void Apaga()
        {
            if (Apagado("sombras")) QualitySettings.shadows = ShadowQuality.Disable;
            // Pruebas de coste por píxel.
            if (Apagado("tapar")) BattlefieldView.Tapar = false;
            BattlefieldView.SinRetratos = Apagado("retratos");
            if (Apagado("campo8")) BattlefieldView.FiltroCampo = 8;
            if (Apagado("campo2")) BattlefieldView.FiltroCampo = 2;
            BattlefieldView.SinPrevia = Apagado("previa");
            BattlefieldView.SinHierba = Apagado("hierba");
            BattlefieldView.SinNiveles = new[] { Apagado("arbol0"), Apagado("arbol1"), Apagado("arbol2") };
            if (Apagado("penumbra"))
            {
                Prefs.SinPenumbra = true;
                Prefs.Apply(false);
            }
            if (Apagado("bordes")) QualitySettings.antiAliasing = 0;
            if (Apagado("oblicuo")) QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            if (Apagado("oblicuo8")) QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            if (Apagado("orden"))
                foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    if (r.sharedMaterial != null && r.sharedMaterial.renderQueue > 2000 && r.sharedMaterial.renderQueue < 2100) r.sharedMaterial.renderQueue = 2000;
            if (Apagado("acabado"))
                foreach (Acabado a in FindObjectsByType<Acabado>(FindObjectsSortMode.None)) a.enabled = false;
            GetComponent<BattlefieldView>().ApagaParaMedir(Apagado("plantas"), Apagado("soldados"), Apagado("pueblo"));
        }

        /// <summary>Un punto por sector, girando despacio a la altura de los ojos, y dos vistas altas del mapa.</summary>
        private void Recorrido()
        {
            World world = session.Sim.World;
            float w = (float)world.Width, h = (float)world.Height;
            Vector3 middle = Vector3.zero;
            foreach (Sector s in world.Sectors)
            {
                Vector3 at = session.ToWorld(s.X, s.Y);
                middle += at / world.Sectors.Length;
                tour.Add(new Parada { Nombre = s.Name, Ojo = at + Vector3.up * 1.7f, Rumbo = 0f, Cabeceo = 2f, Giro = 360f });
            }
            Vector3 high = session.ToWorld(w * 0.1, h * 0.9) + Vector3.up * 45f;
            tour.Add(new Parada { Nombre = "Vista general", Ojo = high, Rumbo = Hacia(high, middle), Cabeceo = 9f, Giro = 30f });
            high = middle + Vector3.up * 60f;
            tour.Add(new Parada { Nombre = "Sobre el pueblo", Ojo = high, Rumbo = 0f, Cabeceo = 24f, Giro = 360f });
        }

        private void Fijas()
        {
            foreach (string text in cameras.Split(';'))
            {
                string[] p = text.Split(',');
                float[] v = new float[5];
                bool valid = p.Length == 6;
                for (int i = 0; valid && i < 5; i++) valid = float.TryParse(p[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]);
                if (!valid) { Debug.LogError("Cámara fija mal escrita: " + text); continue; }
                tour.Add(new Parada { Nombre = p[0], Ojo = session.ToWorld(v[0], v[1]) + Vector3.up * v[2], Rumbo = v[3], Cabeceo = v[4] });
            }
            foreach (Hud hud in FindObjectsByType<Hud>(FindObjectsSortMode.None)) hud.enabled = false;
        }

        /// <summary>Las cámaras fijas mandan sobre la cámara del juego, con el mismo ángulo de visión siempre.</summary>
        private void LateUpdate()
        {
            if (!running || !fixedViews) return;
            Mueve();
            if (Camera.main != null) Camera.main.fieldOfView = 62f;
        }

        private static float Hacia(Vector3 from, Vector3 to) { return Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg; }

        /// <summary>Coloca la cámara según lo medido: la misma vista a la misma fracción de la prueba, vaya a los FPS que vaya.</summary>
        private void Mueve()
        {
            if (!touring || Camera.main == null) return;
            float part = warmed < warmUp ? 0f : Mathf.Clamp01((float)(measured / seconds)) * tour.Count;
            if (tour.Count == 0) return;
            int now = Mathf.Min(tour.Count - 1, (int)part);
            if (now != stop)
            {
                stop = now;
                // Al llegar a un sitio nuevo se siembra la hierba y se cargan texturas: medio segundo sin contar.
                settle = 0.5f;
            }
            Parada p = tour[now];
            Transform eye = Camera.main.transform;
            eye.position = p.Ojo;
            eye.rotation = Quaternion.Euler(p.Cabeceo, p.Rumbo + p.Giro * (part - now), 0f);
        }

        /// <summary>Fin del trabajo del hilo principal: de aquí al fotograma siguiente solo queda esperar al dibujo.</summary>
        private IEnumerator Cierre()
        {
            WaitForEndOfFrame end = new WaitForEndOfFrame();
            while (true)
            {
                yield return end;
                busy = (float)clock.Elapsed.TotalMilliseconds;
            }
        }

        private void Update()
        {
            if (!running) return;
            clock.Restart();
            if (session.Sim.Finished)
            {
                running = false;
                Debug.LogError("Medida cancelada. La partida terminó antes de completar la captura.");
                Application.Quit(1);
                return;
            }
            if (follow && (rig.Watched < 0 || !session.Sim.Soldiers[rig.Watched].Alive)) rig.WatchNext();
            float delta = Time.unscaledDeltaTime;
            FrameTimingManager.CaptureFrameTimings();
            int passed = GC.CollectionCount(0);
            bool collected = passed > collections;
            collections = passed;
            if (warmed < warmUp)
            {
                warmed += delta;
                Mueve();
                return;
            }
            if (fixedViews && Array.IndexOf(Environment.GetCommandLineArgs(), "-partes") >= 0)
            {
                if (!porPartes) StartCoroutine(MidePartes());
                porPartes = true;
                return;
            }
            if (settle > 0f && touring)
            {
                settle -= delta;
                Mueve();
                return;
            }
            Muestra m = new Muestra { Frame = delta * 1000f, Principal = busy, Dibujo = -1f, Grafica = -1f, Simulacion = (float)session.StepMs, Punto = stop, Recogida = collected };
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                if (timing[0].gpuFrameTime > 0.0) m.Grafica = (float)timing[0].gpuFrameTime;
                if (timing[0].cpuRenderThreadFrameTime > 0.0) m.Dibujo = (float)timing[0].cpuRenderThreadFrameTime;
            }
            BattlefieldView view = GetComponent<BattlefieldView>();
            m.Soldados = view.CosteSoldados;
            m.Plantas = view.CostePlantas;
            m.Llamadas = Cuenta(calls);
            m.Cambios = Cuenta(passes);
            m.Triangulos = Cuenta(triangles);
            if (used.Valid) peakUsed = Math.Max(peakUsed, used.LastValue);
            if (heap.Valid) peakHeap = Math.Max(peakHeap, heap.LastValue);
            frames.Add(m);
            measured += delta;
            int wanted = touring ? tour.Count : 6;
            if (!string.IsNullOrEmpty(captures) && shots < wanted && measured >= seconds * (shots + 0.5f) / wanted)
            {
                Directory.CreateDirectory(captures);
                ScreenCapture.CaptureScreenshot(Path.Combine(captures, scenarioName + "_" + (fixedViews ? tour[Mathf.Min(shots, tour.Count - 1)].Nombre : Vista + "_" + shots.ToString("00")) + ".png"));
                shots++;
            }
            if (measured < seconds)
            {
                Mueve();
                return;
            }
            running = false;
            Write();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-memoria") >= 0)
                File.WriteAllText(Path.ChangeExtension(string.IsNullOrEmpty(output) ? Path.Combine(Application.persistentDataPath, "rendimiento.csv") : output, ".memoria.txt"), Inventario.Texto());
            Application.Quit(0);
        }

        private bool porPartes;

        /// <summary>
        /// Qué cuesta cada cosa en cada cámara (-partes): se apaga una, se mide y se vuelve a encender, alternando con la escena
        /// entera dentro de la misma partida. Así da igual lo que haga el resto del ordenador.
        /// </summary>
        private IEnumerator MidePartes()
        {
            BattlefieldView view = GetComponent<BattlefieldView>();
            StringBuilder o = new StringBuilder();
            for (int stopAt = 0; stopAt < tour.Count; stopAt++)
            {
                measured = seconds * (stopAt + 0.5) / tour.Count;
                yield return new WaitForSecondsRealtime(5f);
                List<KeyValuePair<string, Action<bool>>> parts = new List<KeyValuePair<string, Action<bool>>>();
                Action<string, Action<bool>> add = (n, a) => parts.Add(new KeyValuePair<string, Action<bool>>(n, a));
                ShadowQuality sun = QualitySettings.shadows;
                int edges = QualitySettings.antiAliasing;
                add("sombras", x => QualitySettings.shadows = x ? ShadowQuality.Disable : sun);
                add("bordes", x => QualitySettings.antiAliasing = x ? 0 : edges);
                add("hierba", x => BattlefieldView.SinHierba = x);
                for (int k = 0; k < 3; k++)
                {
                    int level = k;
                    add("arbol" + k, x => { BattlefieldView.SinNiveles = new bool[3]; BattlefieldView.SinNiveles[level] = x; });
                }
                Material soil = null;
                foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name == "Pueblo: campo") { soil = r.sharedMaterial; break; }
                if (soil != null) add("campo_antes", x => soil.renderQueue = x ? 2030 : 2455);
                Shader full = soil != null ? soil.shader : null;
                if (soil != null) add("campo liso", x => { soil.shader = x ? Shader.Find("Standard") : full; soil.renderQueue = 2455; });
                add("casas_sin_tapar", x => { BattlefieldView.TapaCasas = !x; view.RehazVista(); });
                add("sombra_fina", x => BattlefieldView.SombraFina = x);
                add("penumbra", x => { Prefs.SinPenumbra = x; Prefs.Apply(false); });
                add("cascadas", x => QualitySettings.shadowCascades = x ? 1 : 4);
                add("plantas", x => view.ApagaParaMedir(x, false, false));
                add("soldados", x => view.ApagaParaMedir(false, x, false));
                add("acabado", x => { foreach (Acabado a in FindObjectsByType<Acabado>(FindObjectsSortMode.None)) a.enabled = !x; });
                // Lo demás, por material: lo que más caras tenga a la vista.
                Dictionary<string, List<MeshRenderer>> groups = new Dictionary<string, List<MeshRenderer>>();
                Dictionary<string, long> faces = new Dictionary<string, long>();
                foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    MeshFilter f = r.GetComponent<MeshFilter>();
                    if (f == null || f.sharedMesh == null || !r.enabled || !r.isVisible) continue;
                    string key = r.name + "/" + (r.sharedMaterial != null ? r.sharedMaterial.name : "-") + (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off ? "" : "/" + r.shadowCastingMode);
                    if (!groups.ContainsKey(key)) { groups[key] = new List<MeshRenderer>(); faces[key] = 0; }
                    groups[key].Add(r);
                    for (int i = 0; i < f.sharedMesh.subMeshCount; i++) faces[key] += f.sharedMesh.GetIndexCount(i) / 3;
                }
                List<string> names = new List<string>(groups.Keys);
                names.Sort((a, b) => faces[b].CompareTo(faces[a]));
                for (int i = 0; i < names.Count && i < 14; i++)
                {
                    List<MeshRenderer> list = groups[names[i]];
                    add(names[i] + " (" + list.Count + ")", x => { foreach (MeshRenderer r in list) if (r != null) r.forceRenderingOff = x; });
                }
                // -solo a,b,c: solo esas partes y con más vueltas, para diferencias pequeñas.
                string[] args = Environment.GetCommandLineArgs();
                int only = Array.IndexOf(args, "-solo"), rounds = only < 0 ? 2 : 10;
                if (only >= 0) parts.RemoveAll(p => Array.IndexOf(args[only + 1].Split(','), p.Key) < 0);
                float[][] sum = new float[parts.Count][];
                for (int i = 0; i < parts.Count; i++) sum[i] = new float[5];
                float[] whole = new float[5], last = new float[5], now = new float[5];
                yield return Toma(last);
                for (int round = 0; round < rounds; round++)
                    for (int i = 0; i < parts.Count; i += 3)
                    {
                        float[][] taken = new float[3][];
                        for (int k = 0; k < 3 && i + k < parts.Count; k++)
                        {
                            parts[i + k].Value(true);
                            yield return Toma(taken[k] = new float[5]);
                            parts[i + k].Value(false);
                        }
                        yield return Toma(now = new float[5]);
                        for (int v = 0; v < 5; v++)
                        {
                            float level = (last[v] + now[v]) / 2f;
                            whole[v] += level;
                            for (int k = 0; k < 3 && i + k < parts.Count; k++) sum[i + k][v] += (level - taken[k][v]) / rounds;
                        }
                        last = now;
                    }
                int times = (parts.Count + 2) / 3 * rounds;
                o.Append("== ").Append(tour[stopAt].Nombre).Append(": grafica ").Append((whole[0] / times).ToString("0.0")).Append(" ms, principal ").Append((whole[1] / times).ToString("0.0"))
                    .Append(", dibujo ").Append((whole[2] / times).ToString("0.0")).Append(", triangulos ").Append((whole[3] / times).ToString("0")).Append(", llamadas ").Append((whole[4] / times).ToString("0")).Append('\n');
                if (stopAt == 0) o.Append("caras por especie y nivel, hojas+tronco:").Append(view.CarasDeArbol()).Append('\n');
                o.Append("  grafica principal dibujo triangulos llamadas\n");
                for (int i = 0; i < parts.Count; i++)
                    o.Append(sum[i][0].ToString("0.0").PadLeft(9)).Append(sum[i][1].ToString("0.0").PadLeft(9)).Append(sum[i][2].ToString("0.0").PadLeft(8)).Append(sum[i][3].ToString("0").PadLeft(10)).Append(sum[i][4].ToString("0").PadLeft(8)).Append("  ").Append(parts[i].Key).Append('\n');
            }
            File.WriteAllText(Path.ChangeExtension(output, ".partes.txt"), o.ToString());
            Application.Quit(0);
        }

        /// <summary>Mediana de unos fotogramas seguidos, sin contar los primeros: gráfica, hilo principal, hilo de dibujo, triángulos y llamadas.</summary>
        private IEnumerator Toma(float[] into)
        {
            for (int i = 0; i < 6; i++) yield return null;
            List<float>[] seen = new List<float>[5];
            for (int v = 0; v < 5; v++) seen[v] = new List<float>();
            System.Diagnostics.Stopwatch taken = System.Diagnostics.Stopwatch.StartNew();
            while ((float)taken.Elapsed.TotalSeconds < 0.3f || seen[1].Count < 7)
            {
                yield return null;
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                {
                    seen[0].Add((float)timing[0].gpuFrameTime);
                    seen[2].Add((float)timing[0].cpuRenderThreadFrameTime);
                }
                seen[1].Add(busy);
                seen[3].Add(Cuenta(triangles));
                seen[4].Add(Cuenta(calls));
            }
            for (int v = 0; v < 5; v++)
            {
                seen[v].Sort();
                into[v] = seen[v].Count == 0 ? 0f : seen[v][seen[v].Count / 2];
            }
        }

        private string Vista { get { return fixedViews ? "fijas" : touring ? "tour" : follow ? "player" : "free"; } }

        private static int Cuenta(ProfilerRecorder r) { return r.Valid ? (int)r.LastValue : -1; }

        private void Write()
        {
            string path = string.IsNullOrEmpty(output) ? Path.Combine(Application.persistentDataPath, "rendimiento.csv") : output;
            float[] sorted = Ordena(frames, m => m.Frame, m => true);
            double total = 0.0;
            foreach (float f in sorted) total += f;
            StringBuilder o = new StringBuilder();
            CultureInfo c = CultureInfo.InvariantCulture;
            o.Append("# escenario;").Append(scenarioName).Append(";combatientes;").Append(session.Sim.Soldiers.Length).Append('\n');
            o.Append("# version;").Append(Application.version).Append(";motor;").Append(Application.unityVersion).Append(";grafica;").Append(SystemInfo.graphicsDeviceName);
            o.Append(";procesador;").Append(SystemInfo.processorType).Append(";resolucion;").Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
            o.Append("# semilla;").Append(seed).Append(";vista;").Append(Vista);
            o.Append(";calentamiento_s;").Append(warmUp.ToString("R", c)).Append(";duracion_s;").Append(seconds.ToString("R", c)).Append('\n');
            o.Append("# modo_pantalla;").Append(Screen.fullScreenMode).Append(";calidad;").Append(Prefs.Quality).Append(";sombras;").Append(Prefs.Shadows);
            o.Append(";distancia;").Append(Prefs.DrawDistance.ToString("R", c)).Append(";fov;").Append(Prefs.Fov.ToString("R", c)).Append(";apagado;").Append(off).Append('\n');
            if (sorted.Length > 0)
            {
                o.Append("# fotogramas;").Append(sorted.Length).Append(";media_ms;").Append((total / sorted.Length).ToString("F3", c));
                o.Append(";p95_ms;").Append(At(sorted, 0.95f).ToString("F3", c)).Append(";p99_ms;").Append(At(sorted, 0.99f).ToString("F3", c));
                o.Append(";max_ms;").Append(sorted[sorted.Length - 1].ToString("F3", c)).Append('\n');
            }
            // La primera columna sigue siendo el fotograma: benchmarks/analyze.py lee lo de antes y lo de ahora.
            o.Append("ms;principal_ms;dibujo_ms;grafica_ms;simulacion_ms;soldados_ms;plantas_ms;llamadas;cambios;triangulos;punto;recogida\n");
            foreach (Muestra m in frames)
            {
                o.Append(m.Frame.ToString("F3", c)).Append(';').Append(m.Principal.ToString("F3", c)).Append(';').Append(m.Dibujo.ToString("F3", c)).Append(';').Append(m.Grafica.ToString("F3", c));
                o.Append(';').Append(m.Simulacion.ToString("F3", c)).Append(';').Append(m.Soldados.ToString("F3", c)).Append(';').Append(m.Plantas.ToString("F3", c)).Append(';').Append(m.Llamadas).Append(';').Append(m.Cambios).Append(';').Append(m.Triangulos).Append(';').Append(m.Punto).Append(';').Append(m.Recogida ? 1 : 0).Append('\n');
            }
            File.WriteAllText(path, o.ToString());
            string summary = Resumen(sorted, total);
            File.WriteAllText(Path.ChangeExtension(path, ".txt"), summary);
            Debug.Log("Medida guardada en " + path + "\n" + summary);
        }

        // ---- resumen ----------------------------------------------------------

        private static float[] Ordena(List<Muestra> from, Func<Muestra, float> value, Func<Muestra, bool> which)
        {
            List<float> list = new List<float>();
            foreach (Muestra m in from)
                if (which(m) && value(m) >= 0f) list.Add(value(m));
            float[] sorted = list.ToArray();
            Array.Sort(sorted);
            return sorted;
        }

        private static float Media(float[] v)
        {
            double sum = 0.0;
            foreach (float f in v) sum += f;
            return v.Length == 0 ? -1f : (float)(sum / v.Length);
        }

        /// <summary>FPS del 1 % peor: media de los fotogramas más lentos.</summary>
        private static float Peor(float[] sorted)
        {
            int n = Math.Max(1, sorted.Length / 100);
            double sum = 0.0;
            for (int i = sorted.Length - n; i < sorted.Length; i++) sum += sorted[i];
            return (float)(1000.0 * n / sum);
        }

        private static string Ms(float v) { return v < 0f ? "sin dato" : v.ToString("0.00", CultureInfo.InvariantCulture) + " ms"; }

        private static string Miles(float v) { return v < 0f ? "sin dato" : ((long)v).ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.'); }

        private string Resumen(float[] sorted, double total)
        {
            StringBuilder o = new StringBuilder();
            if (sorted.Length == 0) return "Sin fotogramas medidos.";
            float mean = (float)(total / sorted.Length);
            float main = Media(Ordena(frames, m => m.Principal, m => true)), draw = Media(Ordena(frames, m => m.Dibujo, m => true));
            float gpu = Media(Ordena(frames, m => m.Grafica, m => true));
            float[] steps = Ordena(frames, m => m.Simulacion, m => m.Simulacion > 0f);
            o.AppendLine("Medida de " + scenarioName + " (" + Vista + "), " + session.Sim.Soldiers.Length + " combatientes, " + Screen.width + " x " + Screen.height + ", calidad " + Prefs.QualityNames[Prefs.Quality] + (off.Length > 0 ? ", sin " + off : ""));
            o.AppendLine("FPS medios:            " + (1000f / mean).ToString("0") + "   (" + Ms(mean) + ")");
            o.AppendLine("FPS del 1 % peor:      " + Peor(sorted).ToString("0"));
            o.AppendLine("Fotograma p95 / p99:   " + Ms(At(sorted, 0.95f)) + " / " + Ms(At(sorted, 0.99f)) + "   máximo " + Ms(sorted[sorted.Length - 1]));
            o.AppendLine("Hilo principal:        " + Ms(main));
            o.AppendLine("Hilo de dibujo:        " + Ms(draw));
            o.AppendLine("Gráfica:               " + Ms(gpu));
            o.AppendLine("Simulación por paso:   " + Ms(Media(steps)) + "   p99 " + (steps.Length > 0 ? Ms(At(steps, 0.99f)) : "sin dato") + "   máximo " + (steps.Length > 0 ? Ms(steps[steps.Length - 1]) : "sin dato"));
            o.AppendLine("Colocar soldados:      " + Ms(Media(Ordena(frames, m => m.Soldados, m => true))) + "   preparar plantas " + Ms(Media(Ordena(frames, m => m.Plantas, m => true))));
            o.AppendLine("Triángulos:            " + Miles(Media(Ordena(frames, m => m.Triangulos, m => true))) + "   (con sombras y profundidad)");
            o.AppendLine("Llamadas de dibujo:    " + Miles(Media(Ordena(frames, m => m.Llamadas, m => true))) + "   cambios de material " + Miles(Media(Ordena(frames, m => m.Cambios, m => true))));
            o.AppendLine("Memoria:               " + (peakUsed > 0 ? peakUsed / 1048576 + " MB del proceso" : "sin dato") + ", " + (peakHeap > 0 ? peakHeap / 1048576 + " MB de C#" : "sin dato"));
            BattlefieldView town = GetComponent<BattlefieldView>();
            if (town.ZonasTotal > 0) o.AppendLine("Zonas con detalle:     " + town.ZonasCerca + " de " + town.ZonasTotal + "   levantadas " + town.ZonasHechas + ", " + (town.ZonaMs / Math.Max(1, town.ZonasHechas)).ToString("F0") + " ms cada una");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-desglose") >= 0) o.AppendLine("Mallas en el último punto (caras, piezas):").Append(town.Desglose());
            int hitches = 0, bySim = 0, byMemory = 0;
            foreach (Muestra m in frames)
            {
                if (m.Frame < Mathf.Max(25f, mean * 2.5f)) continue;
                hitches++;
                if (m.Simulacion > m.Frame * 0.4f) bySim++;
                else if (m.Recogida) byMemory++;
            }
            o.AppendLine("Tirones:               " + hitches + "   (" + bySim + " de la simulación, " + byMemory + " con recogida de memoria, " + (hitches - bySim - byMemory) + " de otra causa, como carga de recursos)");
            string limit;
            if (gpu > 0f && gpu > mean * 0.85f) limit = "la GRÁFICA. Baja sombras, efectos o resolución.";
            else if (main > mean * 0.85f) limit = Media(steps) > mean * 0.5f ? "la SIMULACIÓN, en el hilo principal." : "el PROCESADOR, en el hilo principal (soldados, plantas y preparación del dibujo).";
            else if (draw > mean * 0.85f) limit = "el PROCESADOR, en el hilo de dibujo (demasiadas llamadas).";
            else limit = "el DIBUJO: el hilo principal espera " + Ms(mean - main) + ". Sin tiempos de gráfica, repite con -screen-height 720: si mejora mucho es la gráfica; si no, las llamadas de dibujo.";
            o.AppendLine("Limita:                " + limit);
            if (touring)
            {
                o.AppendLine();
                o.AppendLine("Punto                  FPS   1 % peor   triángulos   llamadas");
                for (int k = 0; k < tour.Count; k++)
                {
                    int at = k;
                    float[] here = Ordena(frames, m => m.Frame, m => m.Punto == at);
                    if (here.Length == 0) continue;
                    o.AppendLine(tour[k].Nombre.PadRight(20) + (1000f / Media(here)).ToString("0").PadLeft(6) + Peor(here).ToString("0").PadLeft(11)
                        + Miles(Media(Ordena(frames, m => m.Triangulos, m => m.Punto == at))).PadLeft(13) + Miles(Media(Ordena(frames, m => m.Llamadas, m => m.Punto == at))).PadLeft(11));
                }
            }
            return o.ToString();
        }

        private static float At(float[] sorted, float fraction)
        {
            return sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * fraction))];
        }
    }
}
