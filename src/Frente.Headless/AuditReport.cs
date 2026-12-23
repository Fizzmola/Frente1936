using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Frente.Core;

namespace Frente.Headless
{
    /// <summary>
    /// Auditor de mapas: Frente.Headless auditar archivo.scenario|carpeta [--antes revision_git] [--todo] [--plano carpeta]
    /// Con --antes compara los edificios con los de esa revisión. Sale con código 1 si hay algo grave.
    /// </summary>
    public static class AuditReport
    {
        private const int Shown = 6;

        public static int Run(string[] args)
        {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            string target = args[1], revision = null, plans = null;
            bool everything = false;
            for (int i = 2; i < args.Length; i++)
            {
                if (args[i].Equals("--todo")) everything = true;
                if (args[i].Equals("--plano") && i + 1 < args.Length) plans = args[++i];
                else if (args[i].Equals("--antes") && i + 1 < args.Length) revision = args[++i];
            }
            string[] files = Directory.Exists(target) ? Directory.GetFiles(target, "*.scenario") : new[] { target };
            Array.Sort(files, StringComparer.Ordinal);
            int graves = 0;
            foreach (string file in files)
            {
                Stopwatch clock = Stopwatch.StartNew();
                ScenarioResult read = Program.ReadScenario(file);
                string name = Path.GetFileNameWithoutExtension(file);
                if (read.Scenario == null)
                {
                    Console.WriteLine("== " + name + ": NO VÁLIDO. " + read.Error);
                    graves++;
                    continue;
                }
                MapAudit audit = MapAudit.Run(read.Scenario);
                List<MapIssue> issues = audit.Issues;
                if (plans != null) Plan(audit, Path.Combine(plans, name + ".png"));
                if (revision != null)
                {
                    Scenario before = Earlier(file, revision);
                    if (before == null) Console.WriteLine("   (" + name + " no existe o no se lee en " + revision + ")");
                    else issues.AddRange(MapAudit.Missing(before, read.Scenario));
                }
                int[] kinds = new int[6];
                foreach (Edificio e in audit.World.Edificios) kinds[(int)e.Kind]++;
                graves += audit.Graves;
                Console.WriteLine("== " + name + ": " + audit.Graves + " graves, " + (issues.Count - audit.Graves) + " avisos · edificios " + audit.World.Edificios.Length
                    + " (macizos " + kinds[1] + ", interiores " + kinds[2] + ", con patio " + kinds[3] + ", ruinas " + kinds[4] + ", pasadizos " + kinds[5] + ", abiertos " + kinds[0] + ") · " + clock.ElapsedMilliseconds / 1000.0 + " s");
                Dictionary<string, int> seen = new Dictionary<string, int>();
                issues.Sort((a, b) => a.Grave != b.Grave ? (a.Grave ? -1 : 1) : string.CompareOrdinal(a.Check, b.Check));
                foreach (MapIssue i in issues)
                {
                    string key = i.Grave + i.Check;
                    int n;
                    seen.TryGetValue(key, out n);
                    seen[key] = n + 1;
                    if (n < Shown || everything) Console.WriteLine("   " + i);
                }
                if (everything) continue;
                foreach (KeyValuePair<string, int> k in seen)
                    if (k.Value > Shown) Console.WriteLine("   ... y " + (k.Value - Shown) + " más de '" + k.Key.Replace("True", "").Replace("False", "") + "' (--todo)");
            }
            Console.WriteLine(files.Length + " mapas, " + graves + " hallazgos graves");
            return graves > 0 ? 1 : 0;
        }

        // No cabe, calle, bajo techo, patio, sin salida, cuesta.
        private static readonly byte[][] Colors =
        {
            new byte[] { 45, 45, 50 }, new byte[] { 226, 220, 200 }, new byte[] { 90, 140, 200 }, new byte[] { 130, 180, 110 }, new byte[] { 220, 50, 40 }, new byte[] { 240, 160, 60 }
        };

        /// <summary>Plano en PNG de lo que se pisa, a 0,5 m por punto (1 m en mapas de más de 800 m).</summary>
        private static void Plan(MapAudit audit, string file)
        {
            double step = audit.World.Width > 800.0 ? 1.0 : 0.5;
            int w = (int)(audit.World.Width / step), h = (int)(audit.World.Height / step);
            using (MemoryStream raw = new MemoryStream())
            {
                using (System.IO.Compression.ZLibStream z = new System.IO.Compression.ZLibStream(raw, System.IO.Compression.CompressionLevel.Optimal, true))
                    for (int r = 0; r < h; r++)
                    {
                        z.WriteByte(0);
                        for (int c = 0; c < w; c++) z.Write(Colors[audit.Mark((c + 0.5) * step, (r + 0.5) * step)], 0, 3);
                    }
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
                using (FileStream o = File.Create(file))
                {
                    o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
                    byte[] head = new byte[13];
                    System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(head, w);
                    System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(new Span<byte>(head, 4, 4), h);
                    head[8] = 8;
                    head[9] = 2;
                    Chunk(o, "IHDR", head);
                    Chunk(o, "IDAT", raw.ToArray());
                    Chunk(o, "IEND", new byte[0]);
                }
            }
        }

        private static void Chunk(Stream o, string kind, byte[] data)
        {
            byte[] body = new byte[data.Length + 4], number = new byte[4];
            System.Text.Encoding.ASCII.GetBytes(kind).CopyTo(body, 0);
            data.CopyTo(body, 4);
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            o.Write(number, 0, 4);
            o.Write(body, 0, body.Length);
            uint crc = 0xffffffff;
            foreach (byte b in body)
            {
                crc ^= b;
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1;
            }
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(number, crc ^ 0xffffffff);
            o.Write(number, 0, 4);
        }

        /// <summary>El mismo escenario, con sus plantas, como estaba en una revisión de Git.</summary>
        private static Scenario Earlier(string file, string revision)
        {
            string text = Show(file, revision);
            if (text == null) return null;
            string folder = Path.GetDirectoryName(Path.GetFullPath(file));
            return Scenario.Read(text, relative => Show(Path.Combine(folder, relative), revision)).Scenario;
        }

        private static string Show(string file, string revision)
        {
            ProcessStartInfo start = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = System.Text.Encoding.UTF8, WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(file)) };
            start.ArgumentList.Add("show");
            start.ArgumentList.Add(revision + ":./" + Path.GetFileName(file));
            using (Process git = Process.Start(start))
            {
                git.ErrorDataReceived += (s, e) => { };
                git.BeginErrorReadLine();
                string text = git.StandardOutput.ReadToEnd();
                git.WaitForExit();
                return git.ExitCode == 0 ? text : null;
            }
        }
    }
}
