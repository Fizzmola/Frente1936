using System;
using System.Collections;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Con -v2 [ESCENARIO]: ejercita lo propio de los mapas v2 (reunión, deslizarse, supresión, arrastrar, relevo, incendio y derrumbe).</summary>
    public sealed partial class RevisionCombate
    {
        /// <summary>Con -costes: lo que tarda la gráfica jugando de verdad, y qué parte son la interfaz, el arma y el ampliado.</summary>
        private IEnumerator Costes(Simulation sim, Soldier me)
        {
            Prefs.Escala = 5;
            bool corto = Array.IndexOf(Environment.GetCommandLineArgs(), "-corto") >= 0;
            double[][] sitios = { new[] { 3440.0, 1900, 350, -4 }, new[] { 3391.0, 1425, 180, 10 }, new[] { 3330.0, 1605, 90, -6 }, new[] { 3409.0, 1650, 20, -3 }, new[] { 3446.0, 1735, 110, -2 } };
            for (int k = 0; k < sitios.Length && !corto; k++)
            {
                Lleva(sim, me, sitios[k][0], sitios[k][1]);
                rig.Mode = ViewMode.FirstPerson;
                rig.Yaw = (float)sitios[k][2];
                rig.Pitch = (float)sitios[k][3];
                yield return Pausa(k == 0 ? 9f : 4f);
                Foto("sitio" + k);
                yield return Pausa(0.3f);
            }
            Lleva(sim, me, 3423.0, 1632.0);
            rig.Mode = ViewMode.FirstPerson;
            rig.Yaw = 250f;
            rig.Pitch = 0f;
            yield return Pausa(4f);
            HeldWeapon arma = rig.gameObject.GetComponentInChildren<HeldWeapon>(true);
            Hud hud = session.gameObject.GetComponentInChildren<Hud>(true);
            Debug.Log("[COMBATE] arma " + (arma != null) + " interfaz " + (hud != null));
            FrameTiming[] ft = new FrameTiming[1];
            string[] casos = { "todo", "sin humo", "todo" };
            for (int c = 0; c < casos.Length; c++)
            {
                if (hud != null) hud.enabled = casos[c] != "sin interfaz";
                Renderer[] piezas = Camera.main.gameObject.GetComponentsInChildren<Renderer>(false);
                if (casos[c] == "sin arma") foreach (Renderer r in piezas) r.forceRenderingOff = true;
                Acabado fin = Camera.main.GetComponent<Acabado>();
                if (fin != null) fin.enabled = casos[c] != "sin acabado";
                Shader.SetGlobalFloat("_SinRealce", casos[c] == "sin realce" ? 1f : 0f);
                BattlefieldView.SinRescoldos = casos[c] == "sin humo";
                QualitySettings.shadows = casos[c] == "sin sombras" ? ShadowQuality.Disable : ShadowQuality.All;
                QualitySettings.antiAliasing = casos[c].EndsWith("bordes") ? 2 : 4;
                Prefs.Escala = casos[c].StartsWith("al 70") ? 4 : 5;
                yield return Pausa(casos[c] == "sin humo" ? 6f : 1f);
                double suma = 0.0;
                int n = 0;
                float fin2 = Time.unscaledTime + 4f;
                while (Time.unscaledTime < fin2)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0.0) { suma += ft[0].gpuFrameTime; n++; }
                    yield return null;
                }
                Debug.Log("[COMBATE] " + casos[c] + ": " + (suma / Math.Max(1, n)).ToString("0.0") + " ms, piezas " + piezas.Length);
                foreach (Renderer r in piezas) if (r != null) r.forceRenderingOff = false;
                me.Health = 100.0;
            }
            Foto("costes");
            yield return Pausa(1f);
            Application.Quit();
        }

        /// <summary>Con -mortero: dos minutos montado, con el mapa de tiro abierto y cerrado, disparando sin parar.</summary>
        private IEnumerator Mortero(Simulation sim, Soldier me)
        {
            PlayerInput input = session.gameObject.GetComponentInChildren<PlayerInput>();
            Lleva(sim, me, 3423.0, 1632.0);
            me.Kind = Arsenal.Heavy;
            me.Variant = 1;
            me.Primary = sim.Arsenal.Long(me.Side, me.Kind, me.Variant);
            me.Slot = 0;
            me.Rounds = me.Primary.Rounds;
            rig.Mode = ViewMode.FirstPerson;
            yield return Pausa(1.5f);
            Debug.Log("[COMBATE] arma " + me.Primary.Name + " problema '" + sim.DeployProblem(me) + "'");
            input.ToggleMount();
            yield return Pausa(4f);
            Foto("m0_montado");
            int antes = sim.Metrics.MortarShots;
            PlayerInput.Prueba = null;
            FrameTiming[] ft = new FrameTiming[1];
            for (int i = 0; i < 24; i++)
            {
                me.Health = 100.0;
                me.Reserve = 20;
                if (i == 8) { QualitySettings.vSyncCount = 0; Debug.Log("[COMBATE] sin vsync"); }
                if (i == 14) { Prefs.Escala = 1; Debug.Log("[COMBATE] sin vsync al 100"); }
                if (i == 19) { QualitySettings.vSyncCount = 1; Debug.Log("[COMBATE] vsync al 100"); }
                bool mapa = i % 4 != 3;
                if (sim.GunReady(me)) input.OpenFireMap(mapa);
                double a = i * 2.399, d = 45.0 + i * 37 % 160;
                input.FireMortarAt(me.X + Math.Cos(a) * d, me.Y + Math.Sin(a) * d);
                yield return Pausa(4.6f);
                if (i % 6 == 0) Foto("m1_" + i);
                Debug.Log("[COMBATE] vuelta " + i + " vivo " + me.Alive + " listo " + sim.GunReady(me) + " tiros " + (sim.Metrics.MortarShots - antes) + " memoria " + (System.GC.GetTotalMemory(false) >> 20) + " MB escala " + Reescalado.Actual + " ms " + (Time.deltaTime * 1000f).ToString("0.0") + " gráfica " + (FrameTimingManager.GetLatestTimings(1, ft) > 0 ? ft[0].gpuFrameTime.ToString("0.0") + " hilo " + ft[0].cpuFrameTime.ToString("0.0") : "?"));
            }
            Debug.Log("[COMBATE] mortero terminado");
            Application.Quit();
        }

        private IEnumerator Moderno(string mapa)
        {
            string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", mapa + ".scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(file), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), name)));
            session.StartBattle(read.Scenario, 0);
            yield return Pausa(3f);
            Simulation sim = session.Sim;
            World world = sim.World;
            session.WantedKind = 0;
            PlayerInput.Prueba = (s, i) => { if (maneja != null) maneja(s, i); };
            session.Deploy(-1);
            yield return Pausa(2f);
            Soldier me = sim.Soldiers[session.Seat.SoldierId];
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-costes") >= 0)
            {
                yield return Costes(sim, me);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-mortero") >= 0)
            {
                yield return Mortero(sim, me);
                yield break;
            }
            // A una calle del pueblo, con un compañero al lado.
            Lleva(sim, me, 3330.0, 1570.0);
            rig.Mode = ViewMode.FirstPerson;
            rig.Yaw = 200f;
            rig.Pitch = 0f;
            yield return Pausa(3f);
            Foto("01_calle");
            string problema = sim.OrderRally(GameSession.PlayerId, me.Id);
            yield return Pausa(0.6f);
            foreach (Soldier s in sim.Soldiers)
                if (s != me && s.Side == me.Side && s.SquadIndex == me.SquadIndex && s.Alive) Lleva(sim, s, me.X + 1.5 + s.Member * 0.3, me.Y + 1.0);
            rig.Yaw = 20f;
            rig.Pitch = 8f;
            yield return Pausa(6f);
            Foto("02_reunion");
            Rally r = sim.RallyOf(me.Side, me.SquadIndex);
            Debug.Log("[COMBATE] reunión: '" + problema + "' " + (r == null ? "no hay" : r.Progress + " hecha " + r.Built));
            yield return Pausa(0.4f);

            // Carrera y deslizamiento, calle arriba.
            Lleva(sim, me, 3330.0, 1566.0);
            rig.Yaw = 25f;
            rig.Pitch = 0f;
            bool deslizo = false;
            float desde = Time.time;
            maneja = (s, i) =>
            {
                Vector3 f = Quaternion.Euler(0f, rig.Yaw, 0f) * Vector3.forward;
                i.MoveX = f.x; i.MoveY = -f.z; i.Run = true;
                i.Slide = Time.time - desde > 1.3f;
            };
            while (Time.time - desde < 2.6f)
            {
                if (!deslizo && sim.Sliding(me)) { deslizo = true; yield return Pausa(0.2f); Foto("03_desliza"); }
                yield return null;
            }
            maneja = null;
            Debug.Log("[COMBATE] desliza " + deslizo);

            me.Suppression = 1.0;
            yield return Pausa(0.15f);
            Foto("04_supresion");
            yield return Pausa(0.5f);

            // Un compañero cae a los pies y se le arrastra.
            Soldier mate = null;
            foreach (Soldier s in sim.Soldiers) if (s != me && s.Side == me.Side && s.SquadIndex == me.SquadIndex && s.Alive && s.Riding < 0) mate = s;
            if (mate != null)
            {
                Lleva(sim, mate, me.X + 1.0, me.Y);
                mate.PendingDamage = mate.Health + 5.0;
                mate.PendingFrom = me.Id;
                yield return Pausa(1.2f);
                Debug.Log("[COMBATE] caído a " + Math.Sqrt((mate.X - me.X) * (mate.X - me.X) + (mate.Y - me.Y) * (mate.Y - me.Y)).ToString("0.0") + " m");
                Lleva(sim, me, mate.X - 0.8, mate.Y);
                double x0 = mate.X, y0 = mate.Y;
                rig.Mode = ViewMode.ThirdPerson;
                maneja = (s, i) => { Vector3 f = Quaternion.Euler(0f, rig.Yaw, 0f) * Vector3.back; i.MoveX = f.x; i.MoveY = -f.z; i.Drag = true; };
                yield return Pausa(2.2f);
                Foto("05_arrastra");
                Debug.Log("[COMBATE] arrastra a " + me.Dragging + " (caído " + mate.Id + "), movido " + Math.Sqrt((mate.X - x0) * (mate.X - x0) + (mate.Y - y0) * (mate.Y - y0)).ToString("0.0") + " m");
                yield return Pausa(0.3f);
                maneja = null;
                rig.Mode = ViewMode.FirstPerson;
            }

            // Casa ardiendo, tocada y caída.
            int casa = -1;
            double mejor = 1e9;
            for (int i = 0; i < world.Plantas.Length; i++)
            {
                Planta p = world.Plantas[i];
                double d = Math.Abs((p.X0 + p.X1) / 2 - 3362) + Math.Abs((p.Y0 + p.Y1) / 2 - 690);
                if (d < mejor && p.X1 - p.X0 < 16 && p.X1 - p.X0 > 7) { mejor = d; casa = i; }
            }
            Planta q = world.Plantas[casa];
            double cx = (q.X0 + q.X1) / 2, cy = (q.Y0 + q.Y1) / 2;
            Vector3 c = session.ToWorld(cx, cy);
            Mira(c + new Vector3(9f, 17f, -13f), c + Vector3.up * 2.5f);
            sim.HouseFires.Add(new HouseFire { House = casa, Since = sim.Tick, Until = sim.Tick + HouseFire.BurnTicks, Owner = me.Id });
            // Desde los ojos del jugador: las partículas se orientan a su cámara.
            fuera.enabled = false;
            double lejos = 0.0, sx = cx, sy = cy;
            for (int k = 0; k < 24; k++)
                for (double d = 14.0; d < 30.0; d += 4.0)
                {
                    double x = cx + Math.Cos(k * Math.PI / 12) * d, y = cy + Math.Sin(k * Math.PI / 12) * d;
                    if (d <= lejos || !world.IsFree(world.CellAt(x, y)) || world.InsideHouse(x, y) || !world.LineOfSight(x, y, cx + (x - cx) * 0.62, cy + (y - cy) * 0.62)) continue;
                    bool copa = false;
                    foreach (double[] a in session.Scenario.Trees)
                    {
                        double t = Math.Max(0.0, Math.Min(1.0, ((a[0] - x) * (cx - x) + (a[1] - y) * (cy - y)) / (d * d))), ax = x + (cx - x) * t - a[0], ay = y + (cy - y) * t - a[1];
                        if (ax * ax + ay * ay < 25.0) { copa = true; break; }
                    }
                    if (copa) continue;
                    lejos = d; sx = x; sy = y;
                }
            Lleva(sim, me, sx, sy);
            Vector3 hacia = c - session.ToWorld(sx, sy);
            rig.Yaw = Mathf.Atan2(hacia.x, hacia.z) * Mathf.Rad2Deg;
            rig.Pitch = -8f;
            yield return Pausa(11f);
            Foto("06_arde");
            yield return Pausa(0.4f);
            for (int i = 0; i < 6 && !world.PlantaRuined[casa]; i++)
            {
                Suelta(cx + i * 0.5, cy, BlastKind.Bomb, 25.0);
                yield return Pausa(2f);
            }
            yield return Pausa(9f);
            Foto("07_ruina");
            Mira(c + new Vector3(7f, 1.8f, -8f), c + Vector3.up * 0.8f);
            yield return Pausa(2f);
            Foto("08_ruina_cerca");
            yield return Pausa(0.4f);
            fuera.enabled = false;

            // Cae el jugador: relevo al siguiente sin pasar por el despliegue.
            int antes = me.Id;
            me.PendingDamage = me.Health + 200.0;
            me.PendingFrom = me.Id;
            yield return Pausa(0.8f);
            Foto("09_relevo");
            yield return Pausa(2f);
            Foto("10_sigue");
            int ahora = session.Seat.SoldierId;
            Debug.Log("[COMBATE] relevo de " + antes + " a " + ahora + (ahora >= 0 ? " misma escuadra " + (sim.Soldiers[ahora].SquadIndex == me.SquadIndex) + ", a " + Vector3.Distance(session.PositionOf(ahora), session.PositionOf(antes)).ToString("0") + " m; los demás " + Lejos(sim, me) : ""));
            yield return Pausa(0.6f);
            Application.Quit(0);
        }

        private static string Lejos(Simulation sim, Soldier me)
        {
            string s = "";
            foreach (Soldier o in sim.Soldiers) if (o != me && o.Side == me.Side && o.SquadIndex == me.SquadIndex) s += o.Id + ":" + (o.Alive ? Math.Sqrt((o.X - me.X) * (o.X - me.X) + (o.Y - me.Y) * (o.Y - me.Y)).ToString("0") : "caído") + " ";
            return s;
        }

        private static void Lleva(Simulation sim, Soldier s, double x, double y)
        {
            int cell = sim.World.NearestFree(x, y, 1, true);
            s.X = sim.World.CellX(cell);
            s.Y = sim.World.CellY(cell);
        }
    }
}
