// Levanta un pueblo con el código del juego y escribe, por cada cámara, lo que se dibujaría: visor.html lo pinta.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Frente.Core;
using Frente.Game;
using UnityEngine;

public static class Volcado
{
    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    private static void Set(object o, string field, object value) { o.GetType().GetField(field, All).SetValue(o, value); }
    private static string N(float v) { return v.ToString("0.#####", CultureInfo.InvariantCulture); }
    private static string C(Color c) { return "[" + N(c.r) + "," + N(c.g) + "," + N(c.b) + "]"; }

    /// <summary>Uso: Visor escenario carpetaDeSalida nombre:x,y,altura,rumbo,cabeceo[,campo] | nombre:casaN | nombre:plantaN ... con x, y en metros del núcleo y rumbo 0 al norte.</summary>
    public static int Main(string[] args)
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "CLAUDE.md"))) root = Path.GetDirectoryName(root.TrimEnd('/', '\\'));
        UnityEngine.Resources.Carpeta = Path.Combine(root, "game/Assets/Resources");
        Stopwatch clock = Stopwatch.StartNew();
        string folder = Path.Combine(root, "game/Assets/StreamingAssets/Scenarios");
        Scenario scenario = Scenario.Read(File.ReadAllText(Path.Combine(folder, args[0] + ".scenario")), name => File.ReadAllText(Path.Combine(folder, name))).Scenario;
        World world = scenario.CreateWorld();
        GameSession session = new GameSession();
        typeof(GameSession).GetProperty("Scenario", All).SetValue(session, scenario);
        BattlefieldView view = new BattlefieldView();
        Set(view, "session", session);
        GameObject eye = new GameObject("Cámara");
        Camera.main = eye.AddComponent<Camera>();
        Set(view, "root", new GameObject("Raíz"));
        typeof(BattlefieldView).GetMethod("Sky", All).Invoke(view, null);
        Console.WriteLine("escenario " + clock.ElapsedMilliseconds + " ms");
        clock.Restart();
        bool real = scenario.MapName != "Pueblo Mediterráneo";
        if (real)
        {
            typeof(GameSession).GetProperty("Sim", All).SetValue(session, scenario.Start());
            world = session.Sim.World;
        }
        if (!real) Mediterraneo(session, view, scenario);
        else typeof(BattlefieldView).GetMethod("PuebloReal", All).Invoke(view, new object[] { world });
        Console.WriteLine("mallas " + clock.ElapsedMilliseconds + " ms");
        Dictionary<string, long> count = new Dictionary<string, long>();
        List<GameObject> drawn = new List<GameObject>();
        long total = 0;
        foreach (GameObject g in GameObject.Todos)
        {
            MeshFilter f = g.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null) continue;
            drawn.Add(g);
            string key = g.name + (g.layer > 0 ? " (detalle)" : "");
            long old;
            count.TryGetValue(key, out old);
            count[key] = old + f.sharedMesh.triangles.Length / 3;
            total += f.sharedMesh.vertices.Length;
        }
        foreach (KeyValuePair<string, long> p in count) Console.WriteLine("  " + p.Key + ": " + p.Value + " triángulos");
        Console.WriteLine("  " + drawn.Count + " piezas, " + total + " vértices");
        Directory.CreateDirectory(args[1]);
        for (int i = 2; i < args.Length; i++)
        {
            string[] named = args[i].Split(':');
            // «nombre:casa7»: desde la puerta de la séptima planta hueca, mirando hacia dentro.
            if (named[1].StartsWith("casa"))
            {
                Planta q = Array.FindAll(world.Plantas, p => p.Hollow)[int.Parse(named[1].Substring(4))];
                double[] door = q.AtDoor(0.7), back = q.AtDoor(4);
                named[1] = string.Format(CultureInfo.InvariantCulture, "{0},{1},1.7,{2},6,85", door[0], door[1], Math.Atan2(back[0] - door[0], door[1] - back[1]) * 180 / Math.PI);
                Console.WriteLine(named[0] + " " + q.Style + " " + named[1]);
            }
            // «nombre:planta7»: la séptima planta vista desde fuera, de frente a su puerta o a su lado más largo.
            if (named[1].StartsWith("planta"))
            {
                Planta q = world.Plantas[int.Parse(named[1].Substring(6))];
                int side = q.DoorEdge;
                for (int k = 0; k < q.Sides && q.DoorEdge < 0; k++) if (side < 0 || q.Side(k)[4] > q.Side(side)[4]) side = k;
                double[] s = q.Side(side);
                double far = Math.Max(q.Eaves, s[4]) * 0.95 + 4.0, turn = 0.45;
                double nx = s[3] * Math.Cos(turn) + s[2] * Math.Sin(turn), ny = -s[2] * Math.Cos(turn) + s[3] * Math.Sin(turn);
                double mx = s[0] + s[2] * s[4] / 2, my = s[1] + s[3] * s[4] / 2, x = mx + nx * far, y = my + ny * far;
                double ground = world.Ground(x, y), aim = world.Ground(mx, my) + q.Eaves * 0.5;
                named[1] = string.Format(CultureInfo.InvariantCulture, "{0},{1},2.2,{2},{3},62", x, y, Math.Atan2(mx - x, y - my) * 180 / Math.PI, -Math.Atan2(aim - ground - 2.2, far) * 180 / Math.PI);
                Console.WriteLine(named[0] + " " + q.Kind + " " + q.Style + " " + named[1]);
            }
            float[] v = Array.ConvertAll(named[1].Split(','), s => float.Parse(s, CultureInfo.InvariantCulture));
            Vector3 at = new Vector3(v[0], (float)world.Ground(v[0], v[1]) + v[2], (float)world.Height - v[1]);
            eye.transform.position = at;
            MethodInfo plants = typeof(BattlefieldView).GetMethod("DibujaPlantas", All);
            for (int k = 0; k < 60; k++)
            {
                UnityEngine.Graphics.Tiradas.Clear();
                if (real) plants.Invoke(view, null);
            }
            Escribe(Path.Combine(args[1], named[0]), view, drawn, at, v[3], v[4], v.Length > 5 ? v[5] : 65f);
        }
        return 0;
    }

    /// <summary>Casco importado con sus detalles sobre un suelo liso: sirve para ver encajes y proporciones, no el paisaje.</summary>
    private static void Mediterraneo(GameSession session, BattlefieldView view, Scenario scenario)
    {
        typeof(GameSession).GetProperty("Sim", All).SetValue(session, scenario.Start());
        World world = session.Sim.World;
        foreach (string step in new[] { "DrawMediterraneanVillage", "DrawMediterraneanDetail" }) typeof(BattlefieldView).GetMethod(step, All).Invoke(view, new object[] { world });
        MethodInfo box = typeof(BattlefieldView).GetMethod("Block", All);
        box.Invoke(view, new object[] { 40.0, 20.0, 176.0, 86.0, -2f, 0f, view.Paint(new Color(0.6f, 0.52f, 0.4f)) });
        box.Invoke(view, new object[] { 40.0, 89.5, 176.0, 118.0, -2f, 0f, view.Paint(new Color(0.48f, 0.46f, 0.3f)) });
        box.Invoke(view, new object[] { 40.0, 86.0, 176.0, 89.5, -2f, -0.45f, view.Paint(new Color(0.2f, 0.32f, 0.34f)) });
        typeof(BattlefieldView).GetMethod("Flush", All).Invoke(view, null);
    }

    private static void Escribe(string file, BattlefieldView view, List<GameObject> drawn, Vector3 eye, float yaw, float pitch, float fov)
    {
        StringBuilder json = new StringBuilder("{\"ojo\":[" + N(eye.x) + "," + N(eye.y) + "," + N(eye.z) + "],\"rumbo\":" + N(yaw) + ",\"cabeceo\":" + N(pitch) + ",\"campo\":" + N(fov));
        Vector3 sun = -(RenderSettings.sun.transform.rotation * Vector3.forward);
        json.Append(",\"sol\":[" + N(sun.x) + "," + N(sun.y) + "," + N(sun.z) + "],\"luz\":" + C(RenderSettings.sun.color * RenderSettings.sun.intensity));
        json.Append(",\"cielo\":" + C(RenderSettings.ambientSkyColor) + ",\"lado\":" + C(RenderSettings.ambientEquatorColor) + ",\"suelo\":" + C(RenderSettings.ambientGroundColor) + ",\"bruma\":" + C(RenderSettings.fogColor));
        json.Append(",\"aren\":" + N((float)view.GetType().GetField("arenTono", All).GetValue(view)));
        json.Append(",\"lejos\":" + N(view.ViewDistance) + ",\"materiales\":{");
        List<Material> materials = new List<Material>();
        StringBuilder parts = new StringBuilder();
        int written = 0;
        long triangles = 0;
        using (BinaryWriter w = new BinaryWriter(new BufferedStream(File.Create(file + ".bin"), 1 << 20)))
        {
            Vector3 look = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            foreach (GameObject g in drawn)
            {
                Mesh m = g.GetComponent<MeshFilter>().sharedMesh;
                float away = Mathf.Sqrt(m.bounds.SqrDistance(eye));
                if (away > (g.layer > 0 ? Prefs.DetailDistance : view.ViewDistance)) continue;
                // Detrás de la cámara solo interesa lo que puede echar sombra.
                if (away > 60f && Vector3.Dot(m.bounds.center - eye, look) + m.bounds.extents.magnitude < 0f) continue;
                MeshRenderer r = g.GetComponent<MeshRenderer>();
                Pieza(w, parts, ref written, m, r.sharedMaterial, materials, null, r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off);
                triangles += m.triangles.Length / 3;
            }
            foreach (UnityEngine.Graphics.Tirada t in UnityEngine.Graphics.Tiradas)
            {
                Pieza(w, parts, ref written, t.Malla, t.Material, materials, t.M, t.Sombra);
                triangles += t.Malla.triangles.Length / 3L * t.M.Length;
            }
        }
        for (int i = 0; i < materials.Count; i++)
        {
            Material m = materials[i];
            json.Append((i > 0 ? "," : "") + "\"" + i + "\":{\"nombre\":\"" + m.name + "\",\"sombreador\":\"" + (m.shader == null ? "" : m.shader.name) + "\",\"_MainTex\":\"" + (m.mainTexture == null || !m.mainTexture.name.Contains(".") ? "" : m.mainTexture.name) + "\"");
            if (m.shader == null) json.Append(",\"_Liso\":1,\"_Mojado\":0");
            foreach (KeyValuePair<string, object> p in m.Valores)
                json.Append(",\"" + p.Key + "\":" + (p.Value is float ? N((float)p.Value) : "\"" + (p.Value is Texture ? ((Texture)p.Value).name : "") + "\""));
            json.Append("}");
        }
        json.Append("},\"piezas\":[" + parts + "]}");
        File.WriteAllText(file + ".json", json.ToString());
        Console.WriteLine(Path.GetFileName(file) + ": " + triangles + " triángulos a la vista, " + UnityEngine.Graphics.Tiradas.Count + " tiradas de plantas");
    }

    private static byte S(float v) { return (byte)(sbyte)Mathf.Clamp(Mathf.RoundToInt(v * 127f), -127, 127); }
    private static byte U(float v) { return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255); }

    private static void Pieza(BinaryWriter w, StringBuilder parts, ref int written, Mesh m, Material material, List<Material> materials, Matrix4x4[] places, bool shadow)
    {
        int id = materials.IndexOf(material);
        if (id < 0) { id = materials.Count; materials.Add(material); }
        int count = m.vertices.Length;
        parts.Append((parts.Length > 0 ? "," : "") + "[" + id + "," + written + "," + count + "," + m.triangles.Length + "," + (places == null ? 0 : places.Length) + "," + (shadow ? 1 : 0) + "]");
        for (int i = 0; i < count; i++)
        {
            Vector3 v = m.vertices[i], n = m.normals[i];
            w.Write(v.x); w.Write(v.y); w.Write(v.z);
            w.Write(S(n.x)); w.Write(S(n.y)); w.Write(S(n.z)); w.Write((byte)0);
            Vector4 t = m.tangents != null ? m.tangents[i] : new Vector4(1f, 0f, 0f, 1f);
            w.Write(S(t.x)); w.Write(S(t.y)); w.Write(S(t.z)); w.Write(S(t.w));
            Vector2 a = m.uv != null ? m.uv[i] : Vector2.zero, b = m.uv2 != null ? m.uv2[i] : Vector2.zero;
            w.Write(a.x); w.Write(a.y); w.Write(b.x); w.Write(b.y);
            // Los materiales lisos no tienen sombreador propio: su color va en los vértices.
            Color c = m.colors != null ? m.colors[i] : material.shader == null ? material.color : Color.white;
            w.Write(U(c.r)); w.Write(U(c.g)); w.Write(U(c.b)); w.Write(U(c.a));
        }
        foreach (int i in m.triangles) w.Write(i);
        written += count * 40 + m.triangles.Length * 4;
        if (places == null) return;
        foreach (Matrix4x4 p in places)
            foreach (Vector3 v in new[] { p.X, p.Y, p.Z, p.P }) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        written += places.Length * 48;
    }
}
