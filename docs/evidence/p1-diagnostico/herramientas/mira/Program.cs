using System;
using System.Globalization;
using System.IO;
using Frente.Core;

// P1-02: mira e impacto, prueba del núcleo (no es Unity).
// Reproduce lo que hace PlayerInput.cs:371-384 en primera persona: la intención se construye con
// Quaternion.Euler(0, Yaw, 0) * forward, es decir, solo con el rumbo; CameraRig.Pitch no entra.
// Aquí se calcula también el vector 3D de la cámara (con inclinación) para mostrar la componente que se pierde.
// Cada intento: escenario de entrenamiento recién creado, semilla fija, tirador y blanco colocados a mano,
// el resto de soldados apartados a una esquina, 30 pasos apuntando quieto y un disparo.
public static class Program
{
    const int Controller = 7;
    static string F(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }

    sealed class Case
    {
        public string Name;
        public double Pitch;      // grados de la cámara en Unity; positivo hacia arriba
        public double Sx, Sy, Tx, Ty;
        public bool TargetCrouched;
        public string Expected;
    }

    public static void Main(string[] args)
    {
        string path = Path.GetFullPath(args[0]);
        string folder = Path.GetDirectoryName(path);
        long firstSeed = args.Length > 1 ? long.Parse(args[1]) : 1936;
        // Elevaciones de referencia: un blanco 10 m más alto o más bajo a 50 m pide ±11,3° de cámara.
        double up = Math.Atan2(10.0, 50.0) * 180.0 / Math.PI;
        Case[] cases =
        {
            new Case { Name = "1 a nivel", Pitch = 0, Sx = 60, Sy = 60, Tx = 110, Ty = 60, Expected = "impacto" },
            new Case { Name = "2 arriba (blanco +10 m, mira +11,3°)", Pitch = up, Sx = 60, Sy = 60, Tx = 110, Ty = 60, Expected = "impacto si la altura contara; aquí no cuenta" },
            new Case { Name = "3 abajo (blanco -10 m, mira -11,3°)", Pitch = -up, Sx = 60, Sy = 60, Tx = 110, Ty = 60, Expected = "impacto si la altura contara; aquí no cuenta" },
            new Case { Name = "4 al aire (mira +30°, mismo rumbo)", Pitch = 30, Sx = 60, Sy = 60, Tx = 110, Ty = 60, Expected = "FALLO: la bala va al cielo" },
            new Case { Name = "5 tras muro alto (wall 168 50 4 6)", Pitch = 0, Sx = 140, Sy = 53, Tx = 190, Ty = 53, Expected = "fallo: el muro tapa" },
            new Case { Name = "extra tras parapeto bajo, blanco agachado (cover 22 30 2 10)", Pitch = 0, Sx = 74, Sy = 35, Tx = 21, Ty = 35, TargetCrouched = true, Expected = "depende de la altura del parapeto; el núcleo sortea 70 %" },
        };
        Console.WriteLine("caso;intento;semilla;pitch_camara;vector_camara_3d(x,y,z);intencion_nucleo(LookX,LookY);dispara;resultado;victima;esperado;huella");
        foreach (Case c in cases)
        {
            for (int k = 0; k < 3; k++)
            {
                long seed = firstSeed + k;
                ScenarioResult read = Scenario.Read(File.ReadAllText(path), rel => File.ReadAllText(Path.Combine(folder, rel)));
                read.Scenario.Config.Seed = seed;
                read.Scenario.Config.HumanSide = 0;
                Simulation sim = read.Scenario.Start();
                int shooterId = -1, targetId = -1;
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.Side == 0 && shooterId < 0) shooterId = s.Id;
                    else if (s.Side == 1 && targetId < 0) targetId = s.Id;
                }
                PlayerSeat seat = new PlayerSeat(Controller, 0);
                seat.Take(sim, shooterId);
                Soldier me = sim.Soldiers[shooterId];
                Soldier target = sim.Soldiers[targetId];
                // Resto de soldados a esquinas opuestas, a más de 150 m entre bandos (alcance máximo):
                // no cruzan la línea de tiro ni se disparan entre ellos.
                int[] parked = new int[2];
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.Id == shooterId || s.Id == targetId) continue;
                    int n = parked[s.Side]++;
                    s.X = s.Side == 0 ? 2.0 + (n % 8) * 0.9 : 255.0 - (n % 8) * 0.9;
                    s.Y = s.Side == 0 ? 116.0 - (n / 8) * 0.9 : 3.0 + (n / 8) * 0.9;
                }
                // Dirección horizontal al blanco (núcleo: x a la derecha, y hacia abajo del plano).
                double hx = c.Tx - c.Sx, hy = c.Ty - c.Sy, hn = Math.Sqrt(hx * hx + hy * hy);
                hx /= hn; hy /= hn;
                // Unity: yaw desde (LookX, -LookY); la cámara con inclinación mira (cos p · h, sin p).
                double p = c.Pitch * Math.PI / 180.0;
                double camX = Math.Cos(p) * hx, camUp = Math.Sin(p), camZ = -Math.Cos(p) * hy;
                // PlayerInput.cs:371-384: Quaternion.Euler(0, Yaw, 0) * forward -> solo (hx, hy).
                double lookX = hx, lookY = hy;
                Intent wanted = new Intent { LookX = lookX, LookY = lookY, Aim = true };
                for (int t = 0; t < 30; t++)
                {
                    me.X = c.Sx; me.Y = c.Sy; target.X = c.Tx; target.Y = c.Ty;
                    sim.Submit(Controller, shooterId, wanted);
                    sim.Step();
                }
                if (c.TargetCrouched) target.Crouched = true;
                if (Environment.GetEnvironmentVariable("MIRA_DEBUG") == "1")
                    Console.WriteLine("debug: vivo=" + me.Alive + " control=" + me.ControllerId + " balas=" + me.Rounds + " siguiente=" + me.NextShotTick + " tic=" + sim.Tick + " recarga=" + me.ReloadUntil + " steady=" + F(me.Steady) + " salud=" + F(me.Health) + " fin=" + sim.Finished);
                wanted.Fire = true;
                string result = "no dispara";
                string victim = "-";
                bool fired = false;
                for (int t = 0; t < 40 && !fired; t++)
                {
                    me.X = c.Sx; me.Y = c.Sy; target.X = c.Tx; target.Y = c.Ty;
                    if (c.TargetCrouched) target.Crouched = true;
                    sim.Events.Clear();
                    sim.Submit(Controller, shooterId, wanted);
                    int lastShot = me.LastShotTick;
                    sim.Step();
                    if (me.LastShotTick == lastShot) continue;
                    fired = true;
                    result = "FALLO";
                    foreach (GameEvent e in sim.Events)
                    {
                        if (e.Type == GameEvent.Hit && e.B == shooterId)
                        {
                            result = "IMPACTO";
                            victim = e.A == targetId ? "blanco" : "otro " + e.A;
                        }
                    }
                }
                Console.WriteLine(c.Name + ";" + (k + 1) + ";" + seed + ";" + F(c.Pitch) + ";(" + F(camX) + "," + F(camUp) + "," + F(camZ) + ");(" + F(me.Intent.LookX) + "," + F(me.Intent.LookY) + ");"
                    + (fired ? "sí" : "no") + ";" + result + ";" + victim + ";" + c.Expected + ";" + sim.Checksum());
            }
        }
    }
}
