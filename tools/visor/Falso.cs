// Lo mínimo de UnityEngine que hace falta para levantar un pueblo fuera de Unity: matemáticas y contenedores.
using System;
using System.Collections.Generic;
using System.IO;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(0f, 0f); } }
        public static Vector2 right { get { return new Vector2(1f, 0f); } }
        public float sqrMagnitude { get { return x * x + y * y; } }
        public float magnitude { get { return MathF.Sqrt(sqrMagnitude); } }
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static float Dot(Vector2 a, Vector2 b) { return a.x * b.x + a.y * b.y; }
        public static float Distance(Vector2 a, Vector2 b) { return (a - b).magnitude; }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { return a + (b - a) * Mathf.Clamp01(t); }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return new Vector2(a.x + b.x, a.y + b.y); }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return new Vector2(a.x - b.x, a.y - b.y); }
        public static Vector2 operator *(Vector2 a, float d) { return new Vector2(a.x * d, a.y * d); }
        public static Vector2 operator /(Vector2 a, float d) { return new Vector2(a.x / d, a.y / d); }
        public static bool operator ==(Vector2 a, Vector2 b) { return (a - b).sqrMagnitude < 1e-10f; }
        public static bool operator !=(Vector2 a, Vector2 b) { return !(a == b); }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public float this[int i] { get { return i == 0 ? x : i == 1 ? y : z; } set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public static Vector3 zero { get { return new Vector3(0f, 0f, 0f); } }
        public static Vector3 one { get { return new Vector3(1f, 1f, 1f); } }
        public static Vector3 up { get { return new Vector3(0f, 1f, 0f); } }
        public static Vector3 down { get { return new Vector3(0f, -1f, 0f); } }
        public static Vector3 right { get { return new Vector3(1f, 0f, 0f); } }
        public static Vector3 forward { get { return new Vector3(0f, 0f, 1f); } }
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public float magnitude { get { return MathF.Sqrt(sqrMagnitude); } }
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector3 Min(Vector3 a, Vector3 b) { return new Vector3(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y), MathF.Min(a.z, b.z)); }
        public static Vector3 Max(Vector3 a, Vector3 b) { return new Vector3(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y), MathF.Max(a.z, b.z)); }
        public static float Distance(Vector3 a, Vector3 b) { return (a - b).magnitude; }
        public static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
        public static Vector3 Scale(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a + (b - a) * Mathf.Clamp01(t); }
        public static Vector3 Normalize(Vector3 v) { return v.normalized; }
        public static Vector3 Reflect(Vector3 d, Vector3 n) { return d - n * (2f * Dot(d, n)); }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator -(Vector3 a) { return new Vector3(-a.x, -a.y, -a.z); }
        public static Vector3 operator *(Vector3 a, float d) { return new Vector3(a.x * d, a.y * d, a.z * d); }
        public static Vector3 operator *(float d, Vector3 a) { return a * d; }
        public static Vector3 operator /(Vector3 a, float d) { return new Vector3(a.x / d, a.y / d, a.z / d); }
        public static bool operator ==(Vector3 a, Vector3 b) { return (a - b).sqrMagnitude < 1e-10f; }
        public static bool operator !=(Vector3 a, Vector3 b) { return !(a == b); }
    }
    public struct Vector3Int : IEquatable<Vector3Int>
    {
        private readonly int x, y, z;
        public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
        public bool Equals(Vector3Int o) { return x == o.x && y == o.y && z == o.z; }
        public override int GetHashCode() { return x * 73856093 ^ y * 19349663 ^ z * 83492791; }
    }
    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity { get { return new Quaternion(0f, 0f, 0f, 1f); } }
        public Vector3 eulerAngles { get { return Vector3.zero; } }
        public static Quaternion AngleAxis(float angle, Vector3 axis)
        {
            float a = angle * Mathf.Deg2Rad / 2f, s = MathF.Sin(a);
            axis = axis.normalized;
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(a));
        }
        public static Quaternion Euler(float x, float y, float z) { return AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward); }
        public static Quaternion Euler(Vector3 e) { return Euler(e.x, e.y, e.z); }
        public static float Angle(Quaternion a, Quaternion b) { return 0f; }
        public static Quaternion LookRotation(Vector3 f) { return identity; }
        public static Quaternion LookRotation(Vector3 f, Vector3 up) { return identity; }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            Vector3 c = Vector3.Cross(a.normalized, b.normalized);
            float s = c.magnitude;
            return s < 1e-5f ? identity : AngleAxis(MathF.Atan2(s, Vector3.Dot(a.normalized, b.normalized)) * Mathf.Rad2Deg, c);
        }
        public static Quaternion Inverse(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return a; }
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            Vector3 u = new Vector3(q.x, q.y, q.z), t = Vector3.Cross(u, v) * 2f;
            return v + t * q.w + Vector3.Cross(u, t);
        }
        public static Quaternion operator *(Quaternion a, Quaternion b)
        {
            return new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x, a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        }
    }
    public struct Matrix4x4
    {
        /// <summary>Columnas: ejes ya escalados y posición.</summary>
        public Vector3 X, Y, Z, P;
        public static Matrix4x4 identity { get { return TRS(Vector3.zero, Quaternion.identity, Vector3.one); } }
        public static Matrix4x4 Scale(Vector3 v) { return TRS(Vector3.zero, Quaternion.identity, v); }
        public static Matrix4x4 TRS(Vector3 pos, Quaternion q, Vector3 s) { return new Matrix4x4 { X = q * Vector3.right * s.x, Y = q * Vector3.up * s.y, Z = q * Vector3.forward * s.z, P = pos }; }
        public Vector3 MultiplyPoint3x4(Vector3 p) { return X * p.x + Y * p.y + Z * p.z + P; }
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) { return new Matrix4x4 { X = a.MultiplyPoint3x4(b.X) - a.P, Y = a.MultiplyPoint3x4(b.Y) - a.P, Z = a.MultiplyPoint3x4(b.Z) - a.P, P = a.MultiplyPoint3x4(b.P) }; }
        public Matrix4x4 inverse { get { throw new NotSupportedException(); } }
        public Quaternion rotation { get { return Quaternion.identity; } }
    }
    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1f; }
        public float grayscale { get { return 0.299f * r + 0.587f * g + 0.114f * b; } }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return new Color(1f, 1f, 1f); } }
        public static Color black { get { return new Color(0f, 0f, 0f); } }
        public static Color clear { get { return new Color(0f, 0f, 0f, 0f); } }
        public static Color yellow { get { return new Color(1f, 0.92f, 0.016f); } }
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return a * (1f - t) + b * t; }
        public static Color operator *(Color c, float d) { return new Color(c.r * d, c.g * d, c.b * d, c.a * d); }
        public static Color operator *(Color a, Color b) { return new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a); }
        public static Color operator +(Color a, Color b) { return new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a); }
        public bool Equals(Color o) { return r == o.r && g == o.g && b == o.b && a == o.a; }
    }
    public struct Bounds
    {
        public Bounds(Vector3 center, Vector3 size) { min = center - size / 2f; max = center + size / 2f; }
        public Vector3 min { get; private set; }
        public Vector3 max { get; private set; }
        public Vector3 center { get { return (min + max) / 2f; } }
        public Vector3 size { get { return max - min; } }
        public Vector3 extents { get { return size / 2f; } }
        public void Encapsulate(Vector3 p) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
        public void Encapsulate(Bounds b) { Encapsulate(b.min); Encapsulate(b.max); }
        public void SetMinMax(Vector3 a, Vector3 b) { min = a; max = b; }
        public void Expand(float k) { }
        public bool Contains(Vector3 p) { return false; }
        public bool Intersects(Bounds b) { return false; }
        public float SqrDistance(Vector3 p) { return (Vector3.Max(min, Vector3.Min(max, p)) - p).sqrMagnitude; }
    }
    public static class Mathf
    {
        public const float PI = 3.14159274f, Deg2Rad = 0.0174532924f, Rad2Deg = 57.29578f;
        public static bool Approximately(float a, float b) { return MathF.Abs(a - b) < 1e-6f; }
        public static float Max(params float[] v) { float m = v[0]; foreach (float q in v) m = MathF.Max(m, q); return m; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static int Min(int a, int b) { return a < b ? a : b; }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static int Max(int a, int b) { return a > b ? a : b; }
        public static float Tan(float f) { return MathF.Tan(f); }
        public static ushort FloatToHalf(float f) { return (ushort)BitConverter.HalfToInt16Bits((Half)f); }
        public static float Sin(float f) { return MathF.Sin(f); }
        public static float Cos(float f) { return MathF.Cos(f); }
        public static float Exp(float f) { return MathF.Exp(f); }
        public static float Abs(float f) { return MathF.Abs(f); }
        public static int Abs(int f) { return Math.Abs(f); }
        public static float Sign(float f) { return f >= 0f ? 1f : -1f; }
        public static float Sqrt(float f) { return MathF.Sqrt(f); }
        public static float Pow(float f, float p) { return MathF.Pow(f, p); }
        public static float Round(float f) { return MathF.Round(f); }
        public static int RoundToInt(float f) { return (int)MathF.Round(f); }
        public static float Floor(float f) { return MathF.Floor(f); }
        public static int FloorToInt(float f) { return (int)MathF.Floor(f); }
        public static int CeilToInt(float f) { return (int)MathF.Ceiling(f); }
        public static float Repeat(float t, float l) { return t - MathF.Floor(t / l) * l; }
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2f); return l - MathF.Abs(t - l); }
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return Lerp(a, b, t * t * (3f - 2f * t)); }
        public static float DeltaAngle(float a, float b) { return b - a; }
        public static float LerpAngle(float a, float b, float t) { return Lerp(a, b, t); }
        public static float Atan2(float y, float x) { return MathF.Atan2(y, x); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float InverseLerp(float a, float b, float v) { return a == b ? 0f : Clamp01((v - a) / (b - a)); }
        public static float MoveTowards(float c, float t, float d) { return MathF.Abs(t - c) <= d ? t : c + Sign(t - c) * d; }
        public static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        public static int Clamp(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }

        private static readonly int[] table = Shuffle();
        private static int[] Shuffle()
        {
            System.Random r = new System.Random(5);
            int[] p = new int[512];
            for (int i = 0; i < 256; i++) p[i] = i;
            for (int i = 255; i > 0; i--) { int k = r.Next(i + 1), s = p[i]; p[i] = p[k]; p[k] = s; }
            for (int i = 0; i < 256; i++) p[256 + i] = p[i];
            return p;
        }
        private static float Grad(int h, float x, float y) { float a = (h & 7) * PI / 4f; return x * MathF.Cos(a) + y * MathF.Sin(a); }
        /// <summary>Ruido de Perlin propio: mismo carácter que el de Unity, no los mismos valores.</summary>
        public static float PerlinNoise(float x, float y)
        {
            int i = FloorToInt(x) & 255, j = FloorToInt(y) & 255;
            x -= MathF.Floor(x);
            y -= MathF.Floor(y);
            float u = x * x * x * (x * (x * 6f - 15f) + 10f), v = y * y * y * (y * (y * 6f - 15f) + 10f);
            int a = table[i] + j, b = table[i + 1] + j;
            return Clamp01(0.5f + 0.75f * Lerp(Lerp(Grad(table[a], x, y), Grad(table[b], x - 1f, y), u), Lerp(Grad(table[a + 1], x, y - 1f), Grad(table[b + 1], x - 1f, y - 1f), u), v));
        }
    }
    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
        public static void DestroyImmediate(Object o) { }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object { return new T[0]; }
        public static T Instantiate<T>(T original) where T : Object { return original; }
        public static T Instantiate<T>(T original, Transform parent) where T : Object { return original; }
        public static implicit operator bool(Object o) { return !ReferenceEquals(o, null); }
    }
    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform { get { return gameObject.transform; } }
        public T GetComponent<T>() { return gameObject.GetComponent<T>(); }
        public T[] GetComponentsInChildren<T>(bool includeInactive) { return new T[0]; }
    }
    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Quaternion rotation { get; set; }
        public Vector3 localPosition { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 eulerAngles { get; set; }
        public Vector3 localEulerAngles { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 lossyScale { get { return Vector3.one; } }
        public Vector3 up { get { return Vector3.up; } }
        public Vector3 right { get { return Vector3.right; } }
        public Vector3 forward { get { return Vector3.forward; } }
        public Transform parent { get; set; }
        public int childCount { get { return 0; } }
        public Transform GetChild(int i) { return null; }
        public void SetParent(Transform p) { }
        public void SetParent(Transform p, bool s) { }
        public Vector3 TransformPoint(Vector3 p) { return p; }
        public Vector3 InverseTransformPoint(Vector3 p) { return p; }
        public void LookAt(Vector3 p) { }
        public bool IsChildOf(Transform p) { return false; }
        public Matrix4x4 localToWorldMatrix { get { return Matrix4x4.identity; } }
        public Matrix4x4 worldToLocalMatrix { get { return Matrix4x4.identity; } }
    }
    public sealed class GameObject : Object
    {
        public static readonly List<GameObject> Todos = new List<GameObject>();
        private readonly List<object> parts = new List<object>();
        private readonly Transform place;
        public GameObject() : this("") { }
        public GameObject(string name) { this.name = name; place = new Transform { gameObject = this }; Todos.Add(this); }
        public Transform transform { get { return place; } }
        public string tag { get; set; }
        public int layer { get; set; }
        public bool activeSelf { get { return true; } }
        public bool activeInHierarchy { get { return true; } }
        public void SetActive(bool v) { }
        public T AddComponent<T>() where T : Component { T c = (T)Activator.CreateInstance(typeof(T), true); c.gameObject = this; parts.Add(c); return c; }
        public T GetComponent<T>() { foreach (object o in parts) if (o is T) return (T)o; return default(T); }
        public T GetComponentInChildren<T>() { return GetComponent<T>(); }
        public T GetComponentInChildren<T>(bool i) { return GetComponent<T>(); }
        public T[] GetComponentsInChildren<T>(bool i) { return new T[0]; }
        public T[] GetComponentsInChildren<T>() { return new T[0]; }
        public static GameObject CreatePrimitive(PrimitiveType type)
        {
            GameObject g = new GameObject("primitiva");
            g.AddComponent<MeshRenderer>().sharedMaterial = new Material((Shader)null) { name = "Base" };
            Todos.Remove(g);
            return g;
        }
    }
    public static class Resources
    {
        public static string Carpeta;
        private static readonly Dictionary<string, Object> known = new Dictionary<string, Object>();
        public static T Load<T>(string path) where T : Object
        {
            Object o;
            string key = typeof(T).Name + path;
            if (known.TryGetValue(key, out o)) return (T)o;
            string file = null;
            foreach (string ext in typeof(T) == typeof(Shader) ? new[] { ".shader" } : typeof(T) == typeof(TextAsset) ? new[] { ".txt", ".bytes" } : new[] { ".jpg", ".png" })
                if (File.Exists(Path.Combine(Carpeta, path + ext))) file = path + ext;
            if (file == null) o = null;
            else if (typeof(T) == typeof(TextAsset)) o = new TextAsset(File.ReadAllText(Path.Combine(Carpeta, file))) { bytes = File.ReadAllBytes(Path.Combine(Carpeta, file)) };
            else if (typeof(T) == typeof(Shader)) o = new Shader { name = path };
            else o = new Texture2D(4, 4) { name = file };
            known[key] = o;
            return (T)o;
        }
        public static T[] LoadAll<T>(string path) where T : Object { return new T[0]; }
    }
    public sealed class TextAsset : Object
    {
        public TextAsset(string t) { text = t; }
        public string text { get; }
        public byte[] bytes { get; set; }
    }
    public class Material : Object
    {
        public readonly Dictionary<string, object> Valores = new Dictionary<string, object>();
        public bool HasProperty(string name) { return Valores.ContainsKey(name); }
        public Shader shader { get; set; }
        public Material(Material source) { shader = source.shader; mainTexture = source.mainTexture; name = source.name; foreach (KeyValuePair<string, object> p in source.Valores) Valores[p.Key] = p.Value; }
        public Material(Shader shader) { this.shader = shader; }
        public Color color { get; set; }
        public Texture mainTexture { get; set; }
        public bool enableInstancing { get; set; }
        public int renderQueue { get; set; }
        public void SetFloat(string n, float v) { Valores[n] = v; }
        public void SetColor(string n, Color v) { Valores[n] = v; }
        public void SetTexture(string n, Texture v) { Valores[n] = v; }
        public void SetVector(string n, Vector4 v) { }
        public void EnableKeyword(string k) { }
    }
    public sealed class Mesh : Object
    {
        public Vector3[] vertices { get; set; }
        public Vector3[] normals { get; set; }
        public Vector4[] tangents { get; set; }
        public Color[] colors { get; set; }
        public Vector2[] uv { get; set; }
        public Vector2[] uv2 { get; set; }
        public int[] triangles { get; set; }
        public Bounds bounds { get; set; }
        public Rendering.IndexFormat indexFormat { get; set; }
        public void UploadMeshData(bool b) { }
        public Color32[] colors32 { set { colors = Array.ConvertAll(value, c => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f)); } }
        public void SetVertices(List<Vector3> v) { vertices = v.ToArray(); }
        public void SetNormals(List<Vector3> v) { normals = v.ToArray(); }
        public void SetUVs(int channel, List<Vector2> v) { if (channel == 0) uv = v.ToArray(); else if (channel == 1) uv2 = v.ToArray(); }
        public void RecalculateTangents() { }
        public void SetVertexBufferParams(int count, params Rendering.VertexAttributeDescriptor[] a) { }
        /// <summary>Deshace el reparto de BattlefieldView.Empaqueta: posición y normal en el 0; tangente, color y texturas en el 1.</summary>
        public void SetVertexBufferData<T>(T[] data, int from, int at, int count, int stream) where T : struct
        {
            ReadOnlySpan<byte> raw = System.Runtime.InteropServices.MemoryMarshal.AsBytes(new ReadOnlySpan<T>(data));
            if (raw.Length != count * 20) throw new InvalidOperationException("el juego reparte los vértices de otra forma: " + raw.Length / Math.Max(1, count) + " octetos");
            if (stream == 0) { vertices = new Vector3[count]; normals = new Vector3[count]; }
            else { tangents = new Vector4[count]; colors = new Color[count]; uv = new Vector2[count]; uv2 = new Vector2[count]; }
            for (int i = 0; i < count; i++)
            {
                ReadOnlySpan<byte> v = raw.Slice(i * 20, 20);
                if (stream == 0)
                {
                    vertices[i] = new Vector3(BitConverter.ToSingle(v), BitConverter.ToSingle(v.Slice(4)), BitConverter.ToSingle(v.Slice(8)));
                    normals[i] = new Vector3(BitConverter.ToInt16(v.Slice(12)) / 32767f, BitConverter.ToInt16(v.Slice(14)) / 32767f, BitConverter.ToInt16(v.Slice(16)) / 32767f);
                    continue;
                }
                tangents[i] = new Vector4((sbyte)v[0] / 127f, (sbyte)v[1] / 127f, (sbyte)v[2] / 127f, (sbyte)v[3] / 127f);
                colors[i] = new Color(v[4] / 255f, v[5] / 255f, v[6] / 255f, v[7] / 255f);
                uv[i] = new Vector2(BitConverter.ToSingle(v.Slice(8)), BitConverter.ToSingle(v.Slice(12)));
                uv2[i] = new Vector2((float)BitConverter.ToHalf(v.Slice(16)), (float)BitConverter.ToHalf(v.Slice(18)));
            }
        }
        public void RecalculateNormals()
        {
            Vector3[] n = new Vector3[vertices.Length];
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 c = Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]);
                for (int k = 0; k < 3; k++) n[triangles[i + k]] += c;
            }
            for (int i = 0; i < n.Length; i++) n[i] = n[i].normalized;
            normals = n;
        }
        public void RecalculateBounds()
        {
            Bounds b = new Bounds(vertices[0], Vector3.zero);
            foreach (Vector3 v in vertices) b.Encapsulate(v);
            bounds = b;
        }
        public void CombineMeshes(CombineInstance[] c, bool a, bool b)
        {
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            List<Vector2> t = new List<Vector2>();
            List<int> f = new List<int>();
            foreach (CombineInstance p in c)
            {
                Matrix4x4 m = p.transform;
                int start = v.Count;
                for (int i = 0; i < p.mesh.vertices.Length; i++)
                {
                    Vector3 q = p.mesh.vertices[i], w = p.mesh.normals[i];
                    v.Add(m.X * q.x + m.Y * q.y + m.Z * q.z + m.P);
                    n.Add((m.X * (w.x / m.X.sqrMagnitude) + m.Y * (w.y / m.Y.sqrMagnitude) + m.Z * (w.z / m.Z.sqrMagnitude)).normalized);
                    t.Add(p.mesh.uv != null ? p.mesh.uv[i] : Vector2.zero);
                }
                foreach (int i in p.mesh.triangles) f.Add(start + i);
            }
            vertices = v.ToArray(); normals = n.ToArray(); uv = t.ToArray(); triangles = f.ToArray();
        }
        public bool isReadable { get { return true; } }
        public int subMeshCount { get; set; }
        public int[] GetTriangles(int s) { return triangles; }
        public void SetTriangles(List<int> t, int s) { }
    }
    public sealed class Camera : Behaviour
    {
        public static Camera main { get; set; }
        public static Camera[] allCameras { get { return main == null ? new Camera[0] : new[] { main }; } }
        public int cullingMask { get; set; }
        public float depth { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public float fieldOfView { get; set; }
        public Vector3 WorldToScreenPoint(Vector3 p) { return p; }
        public Vector3 WorldToViewportPoint(Vector3 p) { return p; }
        public delegate void CameraCallback(Camera cam);
        public static CameraCallback onPreCull, onPreRender, onPostRender;
        public int pixelWidth { get { return 1280; } }
        public int pixelHeight { get { return 720; } }
        public bool allowMSAA { get; set; }
        public RenderTexture targetTexture { get; set; }
        public void Render() { }
        public CameraClearFlags clearFlags { get; set; }
        public bool allowHDR { get; set; }
        public float[] layerCullDistances { get; set; }
        public bool layerCullSpherical { get; set; }
        public DepthTextureMode depthTextureMode { get; set; }
        public Color backgroundColor { get; set; }
    }
    public static class Graphics
    {
        public sealed class Tirada { public Mesh Malla; public Material Material; public Matrix4x4[] M; public bool Sombra; }
        public static readonly List<Tirada> Tiradas = new List<Tirada>();
        public static void DrawMeshInstanced(Mesh mesh, int sub, Material material, Matrix4x4[] m, int count, MaterialPropertyBlock p, Rendering.ShadowCastingMode cast, bool receive, int layer, Camera camera)
        {
            Matrix4x4[] copy = new Matrix4x4[count];
            Array.Copy(m, copy, count);
            Tiradas.Add(new Tirada { Malla = mesh, Material = material, M = copy, Sombra = cast != Rendering.ShadowCastingMode.Off });
        }
        public static void Blit(Texture s, RenderTexture d) { }
        public static void Blit(Texture s, RenderTexture d, Material m, int pass) { }
        public static void Blit(Texture s, RenderTexture d, Material m) { }
    }
    public static class RenderSettings
    {
        public static Material skybox { get; set; }
        public static Light sun { get; set; }
        public static bool fog { get; set; }
        public static Color fogColor { get; set; }
        public static FogMode fogMode { get; set; }
        public static float fogStartDistance { get; set; }
        public static float fogEndDistance { get; set; }
        public static Rendering.AmbientMode ambientMode { get; set; }
        public static Color ambientLight { get; set; }
        public static Color ambientSkyColor { get; set; }
        public static Color ambientEquatorColor { get; set; }
        public static Color ambientGroundColor { get; set; }
        public static float ambientIntensity { get; set; }
    }
}
