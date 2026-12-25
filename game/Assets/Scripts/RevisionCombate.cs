using System;
using System.Collections;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// -combate CARPETA: juega sola una secuencia en Arén grande y guarda capturas del tanque, el avión, las bombas, las casas que
    /// caen, los árboles, el paracaídas, el lanzacohetes y las minas. Solo para revisar; sin el argumento no hace nada.
    /// </summary>
    public sealed partial class RevisionCombate : MonoBehaviour
    {
        private GameSession session;
        private CameraRig rig;
        private string dir;
        private Camera fuera;
        private Action<Soldier, Intent> maneja;

        public void Setup(GameSession owner)
        {
            session = owner;
            rig = owner.Rig;
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-combate");
            if (i < 0 || i + 1 >= args.Length) { enabled = false; return; }
            dir = args[i + 1];
            Directory.CreateDirectory(dir);
            StartCoroutine(Secuencia());
        }

        private void Foto(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            Debug.Log("[COMBATE] " + name);
        }

        private static WaitForSecondsRealtime Pausa(float s) { return new WaitForSecondsRealtime(s); }

        private void Mira(Vector3 desde, Vector3 a)
        {
            if (fuera == null)
            {
                fuera = new GameObject("Cámara de revisión").AddComponent<Camera>();
                fuera.depth = 60f;
                Acabado.Poner(fuera);
                fuera.farClipPlane = 2000f;
            }
            fuera.enabled = true;
            fuera.transform.position = desde;
            fuera.transform.LookAt(a);
        }

        private int Busca(VehicleModel m)
        {
            foreach (Vehicle v in session.Sim.World.Vehicles) if (v.Side == 0 && v.Model == m) return v.Id;
            return -1;
        }

        private void Suelta(double x, double y, int kind, double alto)
        {
            session.Sim.Projectiles.Add(new Projectile { Kind = kind, Owner = session.Seat.SoldierId, Side = 0, Born = session.Sim.Tick, X = x, Y = y, Z = session.Sim.World.Ground(x, y) + alto, VZ = -10.0 });
        }

        /// <summary>Con -mapa NOMBRE: una bomba en la arboleda de cualquier otro mapa.</summary>
        private IEnumerator Arboleda(string mapa)
        {
            string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", mapa + ".scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(file), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), name)));
            session.StartBattle(read.Scenario, 0);
            yield return Pausa(4f);
            session.Deploy(-1);
            yield return Pausa(3f);
            World world = session.Sim.World;
            BattlefieldView vista = session.GetComponent<BattlefieldView>();
            Vector3 b = vista.MasArboles();
            int antes = vista.ArbolesSueltos;
            double x = b.x + 1.2, y = world.Height - b.z + 1.2;
            // El suelo se abre alrededor del jugador: que esté cerca.
            Soldier yo = session.Sim.Soldiers[session.Seat.SoldierId];
            yo.X = x + 22.0;
            yo.Y = y + 22.0;
            Mira(b + new Vector3(15f, 7f, -15f), b + Vector3.up * 1.5f);
            yield return Pausa(3f);
            Foto("20_antes");
            yield return Pausa(0.4f);
            Suelta(x, y, BlastKind.Bomb, 20.0);
            yield return Pausa(2.6f);
            Foto("21_cayendo");
            yield return Pausa(5f);
            Foto("22_caidos");
            Debug.Log("[COMBATE] árboles sueltos " + antes + ", quedan " + vista.ArbolesSueltos + ", hoyos " + world.Craters.Count);
            yield return Pausa(1f);
            Application.Quit(0);
        }

        /// <summary>Con -canon: el Asalto por sectores y el cañón del castillo, por fuera, por dentro y disparando.</summary>
        private IEnumerator Castillo()
        {
            string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", "aren_grande_ofensiva.scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(file), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), name)));
            session.StartBattle(read.Scenario, 0);
            yield return Pausa(4f);
            Simulation sim = session.Sim;
            int id = Busca(VehicleModel.Cannon);
            Vehicle gun = sim.World.Vehicles[id];
            // Que no lo ocupe la IA: es para quien mira.
            session.WantedKind = 0;
            session.WantedVehicle = id;
            yield return Pausa(1f);
            Foto("01_despliegue");
            yield return Pausa(0.4f);
            PlayerInput.Prueba = (s, i) => { if (maneja != null) maneja(s, i); };
            session.Deploy(-1);
            yield return Pausa(2f);
            Soldier me = sim.Soldiers[session.Seat.SoldierId];
            Debug.Log("[COMBATE] montado en " + me.Riding + " de " + id + " motivo " + sim.VehicleFor(0, id));
            if (me.Riding != id)
            {
                foreach (int seat in gun.Seats) if (seat >= 0) sim.Soldiers[seat].Intent.Use = true;
                yield return Pausa(0.5f);
                Debug.Log("[COMBATE] otra vez: " + sim.TakeVehicle(GameSession.PlayerId, me.Id, id));
            }
            rig.Mode = ViewMode.ThirdPerson;
            rig.Yaw = TruckYawOf(gun);
            rig.Pitch = 6f;
            yield return Pausa(3f);
            Foto("02_canon_fuera");
            yield return Pausa(0.4f);
            Vector3 en = session.ToWorld(gun.X, gun.Y), f = Quaternion.Euler(0f, rig.Yaw, 0f) * Vector3.forward, lado = new Vector3(f.z, 0f, -f.x);
            Mira(en + f * 3.2f + lado * 3f + Vector3.up * 1.9f, en + Vector3.up * 0.8f);
            yield return Pausa(1f);
            Foto("03_canon_delante");
            Mira(en - f * 3.4f + lado * 2.4f + Vector3.up * 2f, en + Vector3.up * 0.8f);
            yield return Pausa(1f);
            Foto("04_canon_detras");
            Mira(en + lado * 4.2f + Vector3.up * 1.1f, en + Vector3.up * 0.8f);
            yield return Pausa(1f);
            Foto("05_canon_lado");
            maneja = (s, i) => i.Fire = true;
            yield return Pausa(0.12f);
            Foto("06_canon_dispara");
            yield return Pausa(0.3f);
            maneja = null;
            fuera.enabled = false;
            rig.Mode = ViewMode.FirstPerson;
            // Hacia la Entrada, que es lo que domina.
            Sector to = null;
            foreach (Sector s in sim.World.Sectors) if (s.Name == "Entrada") to = s;
            Vector3 a = session.ToWorld(to.X, to.Y) - en;
            rig.Yaw = Mathf.Atan2(a.x, a.z) * Mathf.Rad2Deg;
            rig.Pitch = -Mathf.Atan2(a.y - 1.7f, new Vector2(a.x, a.z).magnitude) * Mathf.Rad2Deg;
            yield return Pausa(7f);
            Foto("07_canon_dentro");
            yield return Pausa(0.3f);
            maneja = (s, i) => i.Fire = true;
            yield return Pausa(0.1f);
            Foto("08_canon_dentro_dispara");
            maneja = null;
            int antes = gun.Shells;
            for (int n = 0; n < 200 && sim.Projectiles.Count > 0; n++)
            {
                Projectile p = sim.Projectiles[sim.Projectiles.Count - 1];
                Mira(session.ToWorld(to.X, to.Y) + new Vector3(-30f, 25f, 30f), session.ToWorld(to.X, to.Y));
                yield return null;
            }
            Foto("09_llega_a_la_entrada");
            yield return Pausa(0.5f);
            Debug.Log("[COMBATE] proyectiles " + antes + " bando " + gun.Side + " fase " + sim.Offensive.Current);
            if (fuera != null) fuera.enabled = false;
            // Un ayudante de la IA y la bandera del castillo desde fuera.
            Mira(en + new Vector3(16f, 9f, -16f), en + Vector3.up);
            yield return Pausa(3f);
            Foto("10_castillo");
            // Cambia la bandera: el cañón debe soltar a quien lo lleva y cambiar de distintivo.
            Sector flag = sim.World.Sectors[gun.Flag];
            flag.Owner = 1;
            flag.Control = 1.0;
            Mira(en - f * 3.4f + lado * 3f + Vector3.up * 2f, en + Vector3.up * 0.8f);
            yield return Pausa(1f);
            Foto("11_cambia_de_bando");
            Debug.Log("[COMBATE] tras la bandera: bando " + gun.Side + ", jugador en " + me.Riding);
            fuera.enabled = false;
            yield return Pausa(1.5f);
            Foto("12_aviso");
            yield return Pausa(1f);
            Application.Quit(0);
        }

        private static float TruckYawOf(Vehicle v) { return BattlefieldView.TruckYaw(v.Turret); }

        private IEnumerator Secuencia()
        {
            yield return Pausa(5f);
            int otro = Array.IndexOf(Environment.GetCommandLineArgs(), "-mapa");
            if (otro >= 0)
            {
                yield return Arboleda(Environment.GetCommandLineArgs()[otro + 1]);
                yield break;
            }
            int nuevo = Array.IndexOf(Environment.GetCommandLineArgs(), "-v2");
            if (nuevo >= 0)
            {
                yield return Moderno(Environment.GetCommandLineArgs()[nuevo + 1]);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-canon") >= 0)
            {
                yield return Castillo();
                yield break;
            }
            string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", "aren_grande.scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(file), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), name)));
            session.StartBattle(read.Scenario, 0);
            yield return Pausa(4f);
            Simulation sim = session.Sim;
            World world = sim.World;
            PlayerInput input = session.GetComponent<PlayerInput>();
            session.WantedKind = Arsenal.Engineer;
            session.WantedVehicle = Busca(VehicleModel.Tank);
            yield return Pausa(1f);
            Foto("01_despliegue");
            yield return Pausa(0.5f);
            PlayerInput.Prueba = (s, i) => { if (maneja != null) maneja(s, i); };
            session.Deploy(-1);
            yield return Pausa(2.5f);
            Soldier me = sim.Soldiers[session.Seat.SoldierId];
            Debug.Log("[COMBATE] montado en " + me.Riding + " clase " + me.Kind);
            if (me.Riding < 0) Debug.Log("[COMBATE] motivo: " + sim.VehicleFor(0, Busca(VehicleModel.Tank)) + " / " + sim.TakeVehicle(GameSession.PlayerId, me.Id, Busca(VehicleModel.Tank)));
            Vehicle tank = world.Vehicles[Busca(VehicleModel.Tank)];
            rig.Mode = ViewMode.ThirdPerson;
            yield return Pausa(2f);
            Foto("02_tanque_fuera");
            maneja = (s, i) => { i.Drive = 1.0; i.Turn = 0.25; };
            yield return Pausa(3f);
            Foto("03_tanque_marcha");
            maneja = null;
            rig.Yaw += 50f;
            yield return Pausa(3f);
            Vector3 en = session.ToWorld(tank.X, tank.Y);
            maneja = (s, i) => i.Fire = true;
            yield return Pausa(0.12f);
            Foto("04_tanque_dispara");
            yield return Pausa(0.5f);
            Foto("05_tanque_impacto");
            maneja = null;
            rig.Mode = ViewMode.FirstPerson;
            yield return Pausa(1f);
            Foto("06_tanque_dentro");
            yield return Pausa(0.4f);
            Vector3 f = new Vector3((float)tank.ForwardX, 0f, -(float)tank.ForwardY), lado = new Vector3(f.z, 0f, -f.x);
            en = session.ToWorld(tank.X, tank.Y);
            Mira(en + f * 5f + lado * 4f + Vector3.up * 2f, en + Vector3.up);
            yield return Pausa(1f);
            Foto("07_tanque_cerca");
            yield return Pausa(0.4f);

            Vehicle plane = world.Vehicles[Busca(VehicleModel.Plane)];
            Vector3 pf = new Vector3((float)plane.ForwardX, 0f, -(float)plane.ForwardY);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-corta") >= 0) goto Avion;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sueltos") >= 0)
            {
                // Tapias, trastos y una casa tocada: antes y después de unas bombas.
                double[][] sitios = { new[] { 3946.0, 1842.0, -16.0, 7.0, 3.0 }, new[] { 3968.0, 1850.0, -14.0, 8.0, -9.0 }, new[] { 3340.0, 1562.0, -13.0, 9.0, 12.0 } };
                for (int i = 0; i < sitios.Length; i++)
                {
                    Vector3 blanco = session.ToWorld(sitios[i][0], sitios[i][1]);
                    Mira(blanco + new Vector3((float)sitios[i][2], (float)sitios[i][3], (float)sitios[i][4]), blanco + Vector3.up);
                    yield return Pausa(5f);
                    Foto("s" + i + "_antes");
                    yield return Pausa(0.4f);
                    Suelta(sitios[i][0], sitios[i][1], BlastKind.Bomb, 25.0);
                    yield return Pausa(3f);
                    Suelta(sitios[i][0] + 3.0, sitios[i][1] + 4.0, BlastKind.Bomb, 20.0);
                    yield return Pausa(9f);
                    Foto("s" + i + "_despues");
                    yield return Pausa(0.4f);
                }
                Application.Quit();
                yield break;
            }


            // Una casa de Sobrecastell: tres bombas, y lo que queda.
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
            Vector3 c = session.ToWorld(cx, cy), ojo = c + new Vector3(17f, 13f, -19f);
            Mira(ojo, c + Vector3.up * 2f);
            yield return Pausa(6f);
            Foto("10_casa_antes");
            yield return Pausa(0.5f);
            for (int i = 0; i < 4 && !world.PlantaRuined[casa]; i++)
            {
                Suelta(cx + i * 0.5, cy, BlastKind.Bomb, 30.0);
                yield return Pausa(1.9f);
                if (i == 0) Foto("11_casa_bomba");
                yield return Pausa(1f);
            }
            Debug.Log("[COMBATE] casa " + casa + " caída: " + world.PlantaRuined[casa] + " salud " + world.PlantaHealth(casa));
            Foto("12_casa_cae");
            yield return Pausa(3f);
            Foto("13_casa_polvo");
            yield return Pausa(6f);
            Foto("14_casa_ruina");
            Mira(c + new Vector3(9f, 2.2f, -10f), c + Vector3.up * 0.5f);
            yield return Pausa(3f);
            Foto("15_ruina_a_pie");
            yield return Pausa(0.4f);

            // Bosque: donde haya más árboles juntos cerca de la pista.
            double tx = 0, ty = 0;
            int most = 0;
            for (int i = 0; i < world.Trees.Length; i += 3)
            {
                double[] t = world.Trees[i];
                if (Math.Abs(t[0] - tank.X) > 500 || Math.Abs(t[1] - tank.Y) > 500) continue;
                int n = 0;
                foreach (double[] o in world.Trees) if (Math.Abs(o[0] - t[0]) < 9 && Math.Abs(o[1] - t[1]) < 9) n++;
                if (n > most) { most = n; tx = t[0]; ty = t[1]; }
            }
            Vector3 b = session.ToWorld(tx, ty);
            Mira(b + new Vector3(20f, 9f, -20f), b + Vector3.up * 2f);
            yield return Pausa(5f);
            Foto("20_arboles_antes");
            yield return Pausa(0.4f);
            Suelta(tx + 1.5, ty + 1.5, BlastKind.Bomb, 20.0);
            yield return Pausa(1.45f);
            Foto("21_bomba");
            yield return Pausa(0.5f);
            Foto("22_bomba_medio");
            yield return Pausa(1.1f);
            Foto("23_arboles_cayendo");
            yield return Pausa(5f);
            Debug.Log("[COMBATE] árboles caídos " + world.Fallen.Count + " hoyos " + world.Craters.Count);
            Foto("24_arboles_caidos");
            Mira(b + new Vector3(8f, 3f, -8f), session.ToWorld(tx + 1.5, ty + 1.5));
            yield return Pausa(2f);
            Foto("25_hoyo");
            Vector3 centro = session.ToWorld(tx + 1.5, ty + 1.5);
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if ((r.bounds.center - centro).magnitude < 6f && r.bounds.size.magnitude < 12f) Debug.Log("[COMBATE] en el hoyo: " + r.transform.parent.name + "/" + r.name + " " + r.bounds.center + " " + r.bounds.size);
            yield return Pausa(0.4f);

            // Los cuatro tamaños de explosión, en la pista.
            int[] kinds = { BlastKind.Rocket, BlastKind.Cannon, BlastKind.Mortar, BlastKind.Mine };
            Vector3 pp = session.ToWorld(plane.X, plane.Y), lp = new Vector3(pf.z, 0f, -pf.x);
            Mira(pp + pf * 9f + lp * 7f + Vector3.up * 3f, pp + Vector3.up);
            yield return Pausa(3f);
            Foto("30_avion_cerca");
            yield return Pausa(0.4f);
            Vector3 campo = pp + pf * 70f;
            Mira(campo - pf * 22f + Vector3.up * 5f, campo);
            yield return Pausa(2f);
            for (int i = 0; i < 4; i++) Suelta(campo.x + lp.x * (i - 1.5f) * 9f, world.Height - (campo.z + lp.z * (i - 1.5f) * 9f), kinds[i], 6.0);
            yield return Pausa(0.6f);
            Foto("31_cuatro_explosiones");
            yield return Pausa(6f);
            Foto("32_cuatro_hoyos");
            yield return Pausa(0.4f);
            Avion:
            fuera.enabled = false;

            // Avión: despegar, volar, soltar una bomba y saltar.
            Debug.Log("[COMBATE] avión: '" + sim.TakeVehicle(GameSession.PlayerId, me.Id, plane.Id) + "'");
            rig.Mode = ViewMode.ThirdPerson;
            rig.Yaw = Quaternion.LookRotation(pf).eulerAngles.y;
            rig.Pitch = 0f;
            maneja = (s, i) => i.Drive = 1.0;
            yield return Pausa(3f);
            Foto("33_avion_carrera");
            for (int i = 0; i < 40 && plane.Speed < 24.0; i++) yield return Pausa(0.25f);
            rig.Pitch = -14f;
            yield return Pausa(3f);
            Debug.Log("[COMBATE] vuela " + plane.Flying + " alto " + plane.Lift + " vel " + plane.Speed + " salud " + plane.Health);
            Foto("34_avion_despega");
            yield return Pausa(5f);
            rig.Yaw += 40f;
            rig.Pitch = -8f;
            yield return Pausa(1.6f);
            Debug.Log("[COMBATE] vuela " + plane.Flying + " alto " + plane.Lift + " vel " + plane.Speed + " ladeo " + plane.Roll);
            Foto("35_avion_vira");
            rig.Mode = ViewMode.FirstPerson;
            yield return Pausa(1f);
            maneja = (s, i) => { i.Drive = 1.0; i.Fire = true; };
            yield return Pausa(0.3f);
            Foto("36_avion_cabina");
            rig.Mode = ViewMode.ThirdPerson;
            maneja = (s, i) => { i.Drive = 1.0; i.Aim = true; };
            yield return Pausa(0.6f);
            Foto("37_avion_bomba");
            maneja = (s, i) => i.Drive = 1.0;
            yield return Pausa(2f);
            bool pulsa = true;
            maneja = (s, i) => { i.Use = pulsa; pulsa = false; };
            yield return Pausa(1.2f);
            Debug.Log("[COMBATE] saltó: montado " + me.Riding + " paracaídas " + me.ChuteZ + " vivo " + me.Alive);
            Foto("38_paracaidas");
            for (int i = 0; i < 160 && me.ChuteZ > 0.0; i++) yield return Pausa(0.25f);
            maneja = null;
            yield return Pausa(2f);
            Debug.Log("[COMBATE] en el suelo, vivo " + me.Alive + " cohetes " + me.Rockets + " minas " + me.Mines + " avión salud " + plane.Health + " destruido " + plane.Wrecked);
            Foto("39_en_el_suelo");
            rig.Mode = ViewMode.FirstPerson;
            maneja = (s, i) => i.SwitchWeapon = s.Slot == 0;
            yield return Pausa(4f);
            maneja = null;
            Foto("40_lanzacohetes");
            yield return Pausa(0.4f);
            // Alto: un cohete a los pies mata al que lo tira.
            rig.Pitch = -4f;
            maneja = (s, i) => i.Aim = true;
            yield return Pausa(1.5f);
            maneja = (s, i) => { i.Aim = true; i.Fire = s.Rounds > 0; };
            yield return Pausa(0.2f);
            Foto("41_cohete_sale");
            yield return Pausa(0.5f);
            maneja = (s, i) => i.Reload = true;
            yield return Pausa(1.6f);
            Foto("42_recarga");
            maneja = null;
            rig.Mode = ViewMode.ThirdPerson;
            yield return Pausa(5f);
            Foto("43_lanzacohetes_fuera");
            en = session.PositionOf(me.Id);
            f = Quaternion.Euler(0f, rig.Yaw, 0f) * Vector3.forward;
            Mira(en + f * 2f + new Vector3(f.z, 0f, -f.x) * 1.6f + Vector3.up * 1.6f, en + Vector3.up * 1.2f);
            yield return Pausa(1.5f);
            Foto("44_lanzacohetes_cerca");
            yield return Pausa(0.4f);
            fuera.enabled = false;
            rig.Mode = ViewMode.FirstPerson;
            maneja = (s, i) => i.SwitchWeapon = s.Slot == 1;
            yield return Pausa(2f);
            maneja = null;
            input.ForzarEquipo(3);
            yield return Pausa(2f);
            Foto("45_mina_en_mano");
            pulsa = true;
            maneja = (s, i) => { i.Supply = pulsa; pulsa = false; };
            yield return Pausa(1f);
            maneja = null;
            input.ForzarEquipo(0);
            maneja = (s, i) => { i.MoveX = -s.LookX; i.MoveY = -s.LookY; };
            yield return Pausa(0.8f);
            maneja = null;
            rig.Pitch = 30f;
            yield return Pausa(1.5f);
            Debug.Log("[COMBATE] minas puestas " + sim.Mines.Count);
            Foto("46_mina_puesta");
            yield return Pausa(1f);
            Application.Quit(0);
        }
    }
}
