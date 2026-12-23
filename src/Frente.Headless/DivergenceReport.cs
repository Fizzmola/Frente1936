using System;
using System.IO;
using Frente.Core;

namespace Frente.Headless
{
    /// <summary>
    /// Juega dos veces la misma batalla y dice en qué paso, y en qué soldado y campo, dejan de ser iguales.
    /// Con guardar_en_tick, la segunda se guarda y se carga en ese paso: así se encuentra lo que falta en el guardado.
    /// Con una regla de FRENTE_SIN, dice cuándo empieza a notarse esa regla.
    /// </summary>
    public static class DivergenceReport
    {
        public static int Run(string[] args)
        {
            long seed = long.Parse(args[2]);
            int every = args.Length > 3 ? Math.Max(1, int.Parse(args[3])) : 100;
            int save = args.Length > 4 ? int.Parse(args[4]) : -1;
            string off = args.Length > 5 ? args[5] : "";
            Scenario scenario;
            Simulation a = Start(args[1], seed, "", out scenario);
            Simulation b = Start(args[1], seed, off, out scenario);
            if (a == null || b == null) return 2;
            while (!a.Finished && !b.Finished)
            {
                int checkpoint = a.Tick;
                for (int i = 0; i < every && !a.Finished && !b.Finished; i++) Both(a, ref b, scenario, save);
                if (State(a) == State(b)) continue;
                // Se repite desde el principio hasta donde aún coincidían, y desde ahí paso a paso.
                Simulation c = Start(args[1], seed, "", out scenario);
                Simulation d = Start(args[1], seed, off, out scenario);
                while (c.Tick < checkpoint) Both(c, ref d, scenario, save);
                while (State(c) == State(d) && c.Tick < checkpoint + every + 1) Both(c, ref d, scenario, save);
                if (State(c) == State(d))
                {
                    Console.WriteLine("Se separan entre los pasos " + checkpoint + " y " + a.Tick + ", pero no al repetir: la batalla no es reproducible.");
                    return 1;
                }
                Console.WriteLine("Primera diferencia en el paso " + c.Tick + " (" + (c.Tick / (double)Simulation.TicksPerSecond).ToString("0.0") + " s)");
                Explain(c, d);
                return 1;
            }
            Console.WriteLine("Iguales hasta el final: paso " + a.Tick + ", huella " + a.Checksum());
            return 0;
        }

        private static void Both(Simulation a, ref Simulation b, Scenario scenario, int save)
        {
            if (b.Tick == save) b = SaveGame.Load(SaveGame.Save(scenario, b)).Sim;
            a.Step();
            b.Step();
        }

        private static Simulation Start(string path, long seed, string off, out Scenario scenario)
        {
            ScenarioResult read = Program.ReadScenario(Path.GetFullPath(path));
            scenario = read.Scenario;
            if (scenario == null)
            {
                Console.WriteLine("Escenario no válido. " + read.Error);
                return null;
            }
            scenario.Config.Seed = seed;
            Program.Disable(scenario.Config, off);
            return scenario.Start();
        }

        private static string State(Simulation sim)
        {
            StateCodec codec = new StateCodec();
            sim.Sync(codec);
            return codec.Text();
        }

        private static void Explain(Simulation a, Simulation b)
        {
            int shown = 0;
            for (int i = 0; i < a.Soldiers.Length && shown < 5; i++)
            {
                StateCodec x = new StateCodec();
                StateCodec y = new StateCodec();
                a.Soldiers[i].Sync(x);
                b.Soldiers[i].Sync(y);
                if (x.Text() == y.Text()) continue;
                Soldier s = a.Soldiers[i];
                Soldier t = b.Soldiers[i];
                Console.WriteLine("soldado " + i + " (bando " + s.Side + ", clase " + s.Kind + "): "
                    + s.Mind.Action + " «" + s.Mind.Reason + "» / " + t.Mind.Action + " «" + t.Mind.Reason + "»");
                foreach (System.Reflection.FieldInfo f in typeof(Soldier).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    object u = f.GetValue(s);
                    object v = f.GetValue(t);
                    if (f.FieldType.IsPrimitive && !u.Equals(v)) Console.WriteLine("  " + f.Name + ": " + u + " / " + v);
                }
                shown++;
            }
            if (shown == 0) Console.WriteLine("Los soldados coinciden: la diferencia está en el azar, el mando, las escuadras o el terreno.");
        }
    }
}
