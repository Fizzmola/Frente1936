using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Revisión de gestos en tercera persona: Frente1936.exe -posturas DIR
    /// Un soldado suelto, fuera de la batalla, hace cada gesto y se fotografía en varios momentos. Sin -posturas no hace nada.
    /// </summary>
    public sealed class RevisionPosturas : MonoBehaviour
    {
        private Soldier who;
        private FiguraAnimada figure;
        private Transform body;
        private float clock, thrown = -10f;
        private Action<float> script;
        private float began;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Empieza()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-posturas") >= 0) new GameObject("Revisión de posturas").AddComponent<RevisionPosturas>();
        }

        private void Fresh(bool crouched, bool prone)
        {
            if (body != null) Destroy(body.gameObject);
            Arsenal arsenal = new Arsenal();
            who = new Soldier(1, 1, 0, 0, 0, 2) { Kind = 0, Crouched = crouched, Prone = prone, LookX = 0.0, LookY = -1.0 };
            who.Primary = arsenal.Long(1, 0, 0);
            who.Secondary = arsenal.GetSidearm(1, 0);
            who.Rounds = 5;
            body = new GameObject("Soldado de revisión").transform;
            body.position = new Vector3(0f, 900f, 0f);
            figure = new FiguraAnimada(body, who);
            thrown = -10f;
            clock = 100f;
            began = clock;
        }

        /// <summary>El especialista con su arma número variante, de pie o agachado.</summary>
        private void FreshHeavy(int variant, bool crouched)
        {
            Fresh(crouched, false);
            who.Kind = Arsenal.Heavy;
            who.Primary = new Arsenal().Long(1, Arsenal.Heavy, variant);
            who.Rounds = 1;
            Destroy(body.gameObject);
            body = new GameObject("Especialista de revisión").transform;
            body.position = new Vector3(0f, 900f, 0f);
            figure = new FiguraAnimada(body, who);
        }

        private void Update()
        {
            clock += Time.deltaTime * Simulation.TicksPerSecond;
            if (script != null) script((clock - began) / Simulation.TicksPerSecond);
        }

        private void LateUpdate()
        {
            if (figure != null) figure.Actualizar(who, clock, who.BandageProgress > 0 && !who.Prone, thrown, 0f);
        }

        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            string dir = args[Array.IndexOf(args, "-posturas") + 1];
            Directory.CreateDirectory(dir);
            yield return new WaitForSecondsRealtime(3f);
            Camera cam = new GameObject("Cámara de posturas").AddComponent<Camera>();
            cam.depth = 90f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.6f, 0.66f, 0.72f);
            cam.fieldOfView = 38f;
            cam.transform.position = new Vector3(2.6f, 901.6f, 2.0f);
            cam.transform.LookAt(new Vector3(0f, 900.6f, 0.2f));
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, 899.95f, 0f);
            floor.transform.localScale = new Vector3(12f, 0.1f, 12f);
            foreach (Hud hud in FindObjectsByType<Hud>(FindObjectsSortMode.None)) hud.enabled = false;
            foreach (MainMenu menu in FindObjectsByType<MainMenu>(FindObjectsSortMode.None)) menu.enabled = false;

            Vector3 front = cam.transform.position;
            Quaternion look = cam.transform.rotation;
            for (int v = 0; v < 3; v++)
            {
                foreach (bool low in new[] { false, true })
                {
                    FreshHeavy(v, low);
                    for (int side = 0; side < 2; side++)
                    {
                        cam.transform.position = side == 0 ? new Vector3(2.8f, 901.5f, 0.2f) : new Vector3(1.4f, 901.7f, -2.6f);
                        cam.transform.LookAt(new Vector3(0f, 900.9f, 0f));
                        yield return Serie(dir, "pesada_" + v + (low ? "_agachado_" : "_pie_") + side, null, 0.8f);
                    }
                }
            }
            cam.transform.position = front;
            cam.transform.rotation = look;

            Fresh(false, true);
            yield return Serie(dir, "tumbado_recarga", t => who.ReloadUntil = t < 3f ? (int)(began + 60f) : 0, 0.3f, 0.9f, 1.5f, 2.6f);
            Fresh(false, true);
            yield return Serie(dir, "tumbado_granada", Throw, 0.45f, 0.62f, 0.75f);
            Fresh(false, true);
            yield return Serie(dir, "tumbado_venda", t => { who.BandageProgress = 10; who.BandageTarget = 1; }, 0.5f, 0.8f);
            Fresh(false, true);
            yield return Serie(dir, "tumbado_cambio", t => { if (t > 0.35f && who.SwitchTick < 0) who.SwitchTick = (int)clock; }, 0.5f, 0.6f, 0.9f);
            Fresh(false, false);
            yield return Serie(dir, "pie_granada", Throw, 0.5f, 0.65f, 0.8f);
            Fresh(true, false);
            yield return Serie(dir, "agachado_frente", t => Walk(0, -1), 0.6f, 0.8f);
            Fresh(true, false);
            yield return Serie(dir, "agachado_derecha", t => Walk(1, 0), 0.6f, 0.8f);
            Fresh(true, false);
            yield return Serie(dir, "agachado_atras", t => Walk(0, 1), 0.6f, 0.8f);
            string[] states = { "pie", "agachado", "tumbado" };
            for (int i = 0; i < 3; i++)
            {
                Fresh(i == 1, i == 2);
                figure = null;
                Destroy(body.gameObject);
                body = null;
                GameObject dead = FiguraAnimada.Caido(null, who, new Vector3(0f, 900f, 0f), Quaternion.identity, 0);
                yield return Serie(dir, "caido_" + states[i], null, 0.15f, 2.2f);
                Destroy(dead);
            }
            Application.Quit(0);
        }

        private void Throw(float t)
        {
            if (t > 0.35f && thrown < 0f) thrown = Time.time;
        }

        private void Walk(double x, double y)
        {
            who.Speed = 1.5;
            who.Intent.MoveX = x;
            who.Intent.MoveY = y;
        }

        private IEnumerator Serie(string dir, string name, Action<float> what, params float[] at)
        {
            script = what;
            began = clock;
            for (int i = 0; i < at.Length; i++)
            {
                while ((clock - began) / Simulation.TicksPerSecond < at[i]) yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + "_" + i + ".png"));
                yield return null;
            }
            script = null;
        }
    }
}
