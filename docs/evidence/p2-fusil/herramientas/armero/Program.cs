// Armero: mide las armas de Gunsmith.cs fuera de Unity.
//   stats                 triángulos por material, medidas y piezas móviles de cada modelo
//   obj <carpeta> [pose]  exporta cada modelo a OBJ+MTL; pose = "reposo" (defecto), "cerrojo" (0,54 s tras el
//                         disparo, cerrojo atrás) o "peine" (recarga al 55 %, peine puesto). Incluye las manos.
//   checks                expulsión de la vaina, mano sobre la manilla del cerrojo y peine (fusiles)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Frente.Game;
using UnityEngine;

internal static class Program
{
    private static readonly CultureInfo C = CultureInfo.InvariantCulture;
    private static readonly string[] MaterialNames = { "madera", "acero", "oscuro", "laton" };
    private static readonly int[] Rifles = { Gunsmith.Mauser, Gunsmith.Mosin, Gunsmith.Mosqueton, Gunsmith.ScopedRifle };

    private static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = C;
        string cmd = args.Length > 0 ? args[0] : "stats";
        if (cmd == "stats") return Stats();
        if (cmd == "obj") return Obj(args.Length > 1 ? args[1] : "obj", args.Length > 2 ? args[2] : "reposo");
        if (cmd == "checks") return Checks();
        Console.Error.WriteLine("uso: stats | obj <carpeta> [reposo|cerrojo|peine] | checks");
        return 2;
    }

    private static GunModel Build(int model)
    {
        return Gunsmith.Build(model, null, new BattlefieldView(), true);
    }

    /// <summary>Triángulos en coordenadas del arma: (material, a, b, c) de las piezas activas.</summary>
    private static List<(int mat, string part, Vector3 a, Vector3 b, Vector3 c)> Triangles(GunModel g, bool all)
    {
        var list = new List<(int, string, Vector3, Vector3, Vector3)>();
        foreach (Transform holder in g.Root.transform.children)
        {
            if (!all && !holder.gameObject.activeSelf) continue;
            foreach (Transform piece in holder.children)
            {
                MeshFilter f = piece.gameObject.GetComponent<MeshFilter>();
                MeshRenderer r = piece.gameObject.GetComponent<MeshRenderer>();
                if (f == null || f.sharedMesh == null) continue;
                int mat = int.Parse(r.sharedMaterial.name, C);
                Vector3[] v = f.sharedMesh.vertices;
                for (int i = 0; i + 2 < v.Length; i += 3)
                    list.Add((mat, holder.name, holder.ToRoot(v[i]), holder.ToRoot(v[i + 1]), holder.ToRoot(v[i + 2])));
            }
        }
        return list;
    }

    private static int Stats()
    {
        Console.WriteLine("modelo;nombre;triangulos;madera;acero;oscuro;laton;largo_m;alto_m;ancho_m;piezas_moviles");
        for (int m = 0; m < Gunsmith.Names.Length; m++)
        {
            GunModel g = Build(m);
            var tris = Triangles(g, true);
            int[] per = new int[4];
            foreach (var t in tris) per[t.mat]++;
            var body = Triangles(g, false).Where(t => t.part == "cuerpo").ToList();
            Bounds(body, out Vector3 lo, out Vector3 hi);
            string moving = string.Join("+", g.Root.transform.children.Select(h => h.name).Where(n => n != "cuerpo"));
            Console.WriteLine(string.Format(C, "{0};{1};{2};{3};{4};{5};{6};{7:0.000};{8:0.000};{9:0.000};{10}",
                m, Gunsmith.Names[m], tris.Count, per[0], per[1], per[2], per[3], hi.z - lo.z, hi.y - lo.y, hi.x - lo.x, moving));
        }
        return 0;
    }

    private static void Bounds(IEnumerable<(int mat, string part, Vector3 a, Vector3 b, Vector3 c)> tris, out Vector3 lo, out Vector3 hi)
    {
        lo = new Vector3(1e9f, 1e9f, 1e9f);
        hi = new Vector3(-1e9f, -1e9f, -1e9f);
        foreach (var t in tris)
        {
            foreach (Vector3 p in new[] { t.a, t.b, t.c })
            {
                lo = new Vector3(Math.Min(lo.x, p.x), Math.Min(lo.y, p.y), Math.Min(lo.z, p.z));
                hi = new Vector3(Math.Max(hi.x, p.x), Math.Max(hi.y, p.y), Math.Max(hi.z, p.z));
            }
        }
    }

    private static void Pose(GunModel g, string pose, out Vector3 right, out Vector3 left)
    {
        Vector3 tilt;
        if (pose == "cerrojo") Gunsmith.Work(g, -1f, 0.535f, false, out right, out left, out tilt);
        else if (pose == "peine") Gunsmith.Work(g, 0.55f, 10f, false, out right, out left, out tilt);
        else Gunsmith.Work(g, -1f, 10f, false, out right, out left, out tilt);
    }

    private static int Obj(string folder, string pose)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "armas.mtl"),
            "newmtl madera\nKd 0.45 0.28 0.15\nnewmtl acero\nKd 0.22 0.23 0.25\nnewmtl oscuro\nKd 0.08 0.08 0.08\nnewmtl laton\nKd 0.75 0.6 0.25\nnewmtl mano\nKd 0.8 0.6 0.47\n");
        for (int m = 0; m < Gunsmith.Names.Length; m++)
        {
            if (m == Gunsmith.Pistol) continue;
            GunModel g = Build(m);
            Pose(g, pose, out Vector3 right, out Vector3 left);
            var tris = Triangles(g, false);
            using StreamWriter w = new StreamWriter(Path.Combine(folder, $"arma_{m:00}_{pose}.obj"));
            w.WriteLine($"# {Gunsmith.Names[m]} — Gunsmith.cs, pose {pose}. Ejes de Unity: z boca, y arriba, x derecha.");
            w.WriteLine("mtllib armas.mtl");
            int n = 1;
            foreach (var group in tris.GroupBy(t => t.mat))
            {
                w.WriteLine($"o {MaterialNames[group.Key]}");
                w.WriteLine($"usemtl {MaterialNames[group.Key]}");
                foreach (var t in group)
                {
                    // Unity es zurdo: se invierte x y el orden del triángulo para conservar las caras al importar.
                    foreach (Vector3 p in new[] { t.a, t.c, t.b }) w.WriteLine(string.Format(C, "v {0} {1} {2}", -p.x, p.y, p.z));
                    w.WriteLine($"f {n} {n + 1} {n + 2}");
                    n += 3;
                }
            }
            foreach (var (name, at) in new[] { ("mano_derecha", right), ("mano_izquierda", left) })
            {
                w.WriteLine($"o {name}");
                w.WriteLine("usemtl mano");
                n = Cube(w, at, 0.012f, n);
            }
        }
        Console.WriteLine($"OBJ en {Path.GetFullPath(folder)} (pose {pose})");
        return 0;
    }

    private static int Cube(StreamWriter w, Vector3 c, float h, int n)
    {
        for (int i = 0; i < 8; i++)
            w.WriteLine(string.Format(C, "v {0} {1} {2}", -(c.x + ((i & 1) == 0 ? -h : h)), c.y + ((i & 2) == 0 ? -h : h), c.z + ((i & 4) == 0 ? -h : h)));
        int[][] faces = { new[] { 0, 1, 3, 2 }, new[] { 4, 6, 7, 5 }, new[] { 0, 4, 5, 1 }, new[] { 2, 3, 7, 6 }, new[] { 0, 2, 6, 4 }, new[] { 1, 5, 7, 3 } };
        foreach (int[] f in faces) w.WriteLine($"f {n + f[0]} {n + f[1]} {n + f[2]} {n + f[3]}");
        return n + 8;
    }

    // ---- comprobaciones -------------------------------------------------------

    private static int Checks()
    {
        int failures = 0;
        FieldInfo ejection = typeof(GunModel).GetField("Ejection");
        Console.WriteLine("== Expulsión de la vaina (primera persona, fusiles) ==");
        Console.WriteLine("Antes de P2-13, HeldWeapon la sacaba en Sight + (0,02; -0,01; 0,06). El cajón (acero) acaba en z = 0,13.");
        foreach (int m in Rifles.Concat(new[] { Gunsmith.LeverCarbine, Gunsmith.Shotgun }))
        {
            GunModel g = Build(m);
            Vector3 old = g.Sight + new Vector3(0.02f, -0.01f, 0.06f);
            Vector3 now = ejection == null ? old : (Vector3)ejection.GetValue(g);
            float depth = Math.Max(0.13f, 0.18f - g.Sight.z);
            Vector3 eye = new Vector3(g.Sight.x, g.Sight.y, -depth);
            bool receiver = now.z > -0.04f && now.z < 0.12f;
            if (!receiver) failures++;
            Console.WriteLine(string.Format(C, "{0,-45} antes {1} a {2:0.0}° de la línea de mira | ahora {3} a {4:0.0}° | sobre el cajón: {5}",
                Gunsmith.Names[m], old, Angle(eye, old), now, Angle(eye, now), receiver ? "sí" : "NO"));
        }

        Console.WriteLine();
        Console.WriteLine("== Mano derecha sobre la bola de la manilla durante el ciclo del cerrojo ==");
        foreach (int m in Rifles)
        {
            GunModel g = Build(m);
            Vector3 knobLocal = g.BoltHand - g.BoltHome;
            float worst = 0f, at = 0f, jump = 0f, jumpAt = 0f;
            const float frame = 1f / 60f;
            Gunsmith.Work(g, -1f, 0.1f, false, out Vector3 previous, out _, out _);
            for (float s = 0.1f; s <= 1.0f; s += frame)
            {
                Gunsmith.Work(g, -1f, s, false, out Vector3 right, out _, out _);
                // La manilla gira 80° (primera mitad) y retrocede (segunda): con el cerrojo movido, la mano va en la bola.
                float lifted = Quaternion.Angle(g.Bolt.localRotation);
                bool moving = lifted > 1f || (g.Bolt.localPosition - g.BoltHome).magnitude > 0.001f;
                Vector3 knob = g.Bolt.localPosition + g.Bolt.localRotation * knobLocal;
                float gap = Vector3.Distance(right, knob);
                if (moving && gap > worst) { worst = gap; at = s; }
                float step = Vector3.Distance(right, previous);
                if (step > jump) { jump = step; jumpAt = s; }
                previous = right;
            }
            // Recarga de 3 s (ReloadTicks del fusil) a 60 Hz, entrando y saliendo de la pose de reposo.
            float reloadJump = 0f, reloadJumpAt = 0f;
            Gunsmith.Work(g, -1f, 10f, false, out previous, out _, out _);
            for (int i = 0; i <= 181; i++)
            {
                float r = i <= 180 ? i / 180f : -1f;
                Gunsmith.Work(g, r, 10f, false, out Vector3 right, out _, out _);
                float step = Vector3.Distance(right, previous);
                if (step > reloadJump) { reloadJump = step; reloadJumpAt = r; }
                previous = right;
            }
            Console.WriteLine(string.Format(C, "{0,-45} recarga: salto mayor de la mano derecha {1:0.0} mm (progreso {2:0.00}){3}",
                Gunsmith.Names[m], reloadJump * 1000f, reloadJumpAt, reloadJump > 0.02f ? "  (> 20 mm)" : ""));
            if (reloadJump > 0.02f) failures++;
            bool bad = worst > 0.005f || jump > 0.02f;
            if (bad) failures++;
            Console.WriteLine(string.Format(C, "{0,-45} con el cerrojo en marcha, a {1:0.0} mm de la bola como mucho ({2:0.000} s); salto mayor de la mano en un fotograma a 60 Hz: {3:0.0} mm ({4:0.000} s){5}",
                Gunsmith.Names[m], worst * 1000f, at, jump * 1000f, jumpAt, bad ? "  (> 5 mm o salto > 20 mm)" : ""));
        }

        Console.WriteLine();
        Console.WriteLine("== Peine de cinco cartuchos (recarga al 55 %) ==");
        foreach (int m in new[] { Gunsmith.Mauser, Gunsmith.Mosin, Gunsmith.Mosqueton })
        {
            GunModel g = Build(m);
            Gunsmith.Work(g, 0.55f, 10f, false, out _, out Vector3 left, out _);
            var brass = Triangles(g, false).Where(t => t.part == "peine" && t.mat == 3).ToList();
            Bounds(brass, out Vector3 lo, out Vector3 hi);
            Vector3 size = hi - lo;
            // Eje de los cartuchos: suma de las aristas más largas de cada triángulo del latón (las caras laterales de los tubos).
            Vector3 axis = Vector3.zero;
            foreach (var t in brass)
            {
                Vector3[] e = { t.b - t.a, t.c - t.b, t.a - t.c };
                Vector3 longest = e.OrderByDescending(x => x.magnitude).First();
                axis += new Vector3(Math.Abs(longest.x), Math.Abs(longest.y), Math.Abs(longest.z));
            }
            bool forward = axis.z > 2f * axis.y && axis.z > 2f * axis.x;
            if (!forward) failures++;
            // La mano izquierda, fotograma a fotograma (3 s a 60 Hz), y su altura sobre el peine al 30 %.
            float leftJump = 0f, leftJumpAt = 0f;
            Gunsmith.Work(g, -1f, 10f, false, out _, out Vector3 previous, out _);
            for (int i = 0; i <= 181; i++)
            {
                float r = i <= 180 ? i / 180f : -1f;
                Gunsmith.Work(g, r, 10f, false, out _, out Vector3 l, out _);
                float step = Vector3.Distance(l, previous);
                if (step > leftJump) { leftJump = step; leftJumpAt = r; }
                previous = l;
            }
            if (leftJump > 0.05f) failures++;
            Gunsmith.Work(g, 0.3f, 10f, false, out _, out Vector3 leftStart, out _);
            var clipAtStart = Triangles(g, false).Where(t => t.part == "peine").ToList();
            Bounds(clipAtStart, out Vector3 clo, out Vector3 chi);
            float handGap = leftStart.y - 0.017f - chi.y;
            Console.WriteLine(string.Format(C, "{0,-45} latón {1:0.000} × {2:0.000} × {3:0.000} m (x, y, z) → cartuchos {4}; mano izquierda {5:0.0} mm sobre el peine al 30 %; salto mayor de la mano izquierda {6:0.0} mm por fotograma (progreso {7:0.00}){8}",
                Gunsmith.Names[m], size.x, size.y, size.z, forward ? "hacia la boca" : "DE PIE", handGap * 1000f, leftJump * 1000f, leftJumpAt, leftJump > 0.05f ? "  (> 50 mm)" : ""));
        }
        Console.WriteLine();
        Console.WriteLine("== Rendijas vistas de lado entre la caja y el cañón (z de 0,13 a la abrazadera delantera) ==");
        foreach (int m in Rifles)
        {
            GunModel g = Build(m);
            var body = Triangles(g, false).Where(t => t.part == "cuerpo").ToList();
            float worst = 0f, worstZ = 0f, worstY = 0f;
            float end = g.LeftHand.z + (m == Gunsmith.Mosqueton ? 0.2f : 0.35f);
            for (float z = 0.13f; z < end; z += 0.01f)
            {
                float lowest = float.NaN, highest = float.NaN, gapStart = float.NaN, gap = 0f, gapAt = 0f;
                for (float y = -0.03f; y <= 0.03f; y += 0.0005f)
                {
                    bool hit = body.Any(t => RayX(new Vector3(-1f, y, z), t.a, t.b, t.c));
                    if (hit)
                    {
                        if (float.IsNaN(lowest)) lowest = y;
                        if (!float.IsNaN(gapStart) && y - gapStart > gap) { gap = y - gapStart; gapAt = gapStart; }
                        gapStart = float.NaN;
                        highest = y;
                    }
                    else if (!float.IsNaN(lowest) && float.IsNaN(gapStart)) gapStart = y;
                }
                if (gap > worst) { worst = gap; worstZ = z; worstY = gapAt; }
            }
            if (worst > 0.001f) failures++;
            Console.WriteLine(string.Format(C, "{0,-45} rendija mayor {1:0.0} mm (z = {2:0.00}, desde y = {3:0.000}){4}",
                Gunsmith.Names[m], worst * 1000f, worstZ, worstY, worst > 0.001f ? "  (se ve el fondo a través del arma)" : ""));
        }

        Console.WriteLine();
        Console.WriteLine(failures == 0 ? "RESULTADO: todo dentro de lo esperado" : $"RESULTADO: {failures} comprobaciones fuera de lo esperado");
        return failures == 0 ? 0 : 1;
    }

    /// <summary>¿Corta el rayo que sale de o hacia +x el triángulo abc? (Möller–Trumbore)</summary>
    private static bool RayX(Vector3 o, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 d = Vector3.right;
        Vector3 e1 = b - a, e2 = c - a;
        Vector3 p = Vector3.Cross(d, e2);
        float det = Vector3.Dot(e1, p);
        if (Math.Abs(det) < 1e-12f) return false;
        float inv = 1f / det;
        Vector3 s = o - a;
        float u = Vector3.Dot(s, p) * inv;
        if (u < 0f || u > 1f) return false;
        Vector3 q = Vector3.Cross(s, e1);
        float v = Vector3.Dot(d, q) * inv;
        if (v < 0f || u + v > 1f) return false;
        return Vector3.Dot(e2, q) * inv > 0f;
    }

    private static float Angle(Vector3 eye, Vector3 p)
    {
        Vector3 d = (p - eye).normalized;
        return (float)(Math.Acos(Math.Clamp(d.z, -1f, 1f)) * 180.0 / Math.PI);
    }
}
