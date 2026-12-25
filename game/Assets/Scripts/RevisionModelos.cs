using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// -modelos CARPETA: retrata de cerca, en Arén grande y con su luz, un vehículo de cada clase y una fila de soldados de los
    /// dos bandos. Solo para comparar antes y después; sin el argumento no hace nada.
    /// </summary>
    public sealed class RevisionModelos : MonoBehaviour
    {
        private readonly List<FiguraAnimada> figuras = new List<FiguraAnimada>();
        private readonly List<Soldier> quienes = new List<Soldier>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Empieza()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-modelos") >= 0) new GameObject("Revisión de modelos").AddComponent<RevisionModelos>();
        }

        private void LateUpdate()
        {
            for (int i = 0; i < figuras.Count; i++) figuras[i].Actualizar(quienes[i], Time.time * Simulation.TicksPerSecond, false, -10f, 0f);
        }

        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            string dir = args[Array.IndexOf(args, "-modelos") + 1];
            Directory.CreateDirectory(dir);
            yield return new WaitForSecondsRealtime(4f);
            GameSession session = FindFirstObjectByType<GameSession>();
            string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", "aren_grande.scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(file), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), name)));
            session.StartBattle(read.Scenario, 0);
            yield return new WaitForSecondsRealtime(3f);
            foreach (Hud hud in FindObjectsByType<Hud>(FindObjectsSortMode.None)) hud.enabled = false;
            Camera cam = new GameObject("Cámara de modelos").AddComponent<Camera>();
            cam.depth = 90f;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1500f;
            Acabado.Poner(cam);
            var hechos = new HashSet<VehicleModel>();
            foreach (Vehicle v in session.Sim.World.Vehicles)
            {
                if (!hechos.Add(v.Model)) continue;
                Vector3 en = session.ToWorld(v.X, v.Y), f = new Vector3((float)v.ForwardX, 0f, -(float)v.ForwardY), l = new Vector3(f.z, 0f, -f.x);
                float r = v.Model.Flies ? 8f : v.Model.Small ? 2.1f : 5f;
                Vector3 centro = en + Vector3.up * (v.Model.Small ? 0.6f : 1.05f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 d = i == 0 ? f * 0.8f + l * 0.65f : i == 1 ? -f * 0.8f - l * 0.65f : f * 0.35f + l * 0.4f;
                    cam.transform.position = centro + d * r + Vector3.up * r * (i == 2 ? 0.12f : 0.25f);
                    cam.transform.LookAt(centro + (i == 2 ? f * 0.3f * r * 0.5f : Vector3.zero));
                    yield return new WaitForSecondsRealtime(i == 0 ? 1.6f : 0.4f);
                    yield return Foto(dir, v.Model.Key + "_" + i);
                }
            }
            // Fila de soldados: tres clases por bando, en la plaza del camión.
            Vector3 suelo = session.ToWorld(3121, 1500);
            Vehicle camion = Array.Find(session.Sim.World.Vehicles, v => v.Model == VehicleModel.Truck);
            Vector3 lado = new Vector3(-(float)camion.ForwardY, 0f, -(float)camion.ForwardX);
            double cx = camion.X + camion.ForwardX * 9.0, cy = camion.Y + camion.ForwardY * 9.0;
            suelo = session.ToWorld(cx, cy);
            Arsenal arsenal = new Arsenal();
            for (int i = 0; i < 6; i++)
            {
                int bando = i / 3, clase = i % 3 * 2;
                Soldier s = new Soldier(900 + i * 7, bando, 0, 0, 0, 2) { Kind = clase, LookX = camion.ForwardX, LookY = camion.ForwardY };
                s.Primary = arsenal.Long(bando, clase, i % 2);
                s.Secondary = arsenal.GetSidearm(bando, 0);
                s.Rounds = 5;
                Transform cuerpo = new GameObject("Retrato " + i).transform;
                Vector3 p = suelo + lado * ((i - 2.5f) * 0.95f);
                p.y = (float)session.Sim.World.Ground(p.x, session.Sim.World.Height - p.z);
                cuerpo.position = p;
                quienes.Add(s);
                figuras.Add(new FiguraAnimada(cuerpo, s));
            }
            Vector3 mira = new Vector3((float)camion.ForwardX, 0f, -(float)camion.ForwardY);
            cam.transform.position = suelo + mira * 5.2f + Vector3.up * 1.7f;
            cam.transform.LookAt(suelo + Vector3.up * 1.0f);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Foto(dir, "soldados_0");
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = suelo + lado * ((i - 2.5f) * 0.95f);
                cam.transform.position = p + mira * 1.35f + lado * 0.35f + Vector3.up * 1.65f;
                cam.transform.LookAt(p + Vector3.up * 1.38f);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Foto(dir, "soldados_cerca_" + i);
            }
            Application.Quit(0);
        }

        private static IEnumerator Foto(string dir, string nombre)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, nombre + ".png"));
            yield return null;
            yield return null;
        }
    }
}
