// API mínima y FUNCIONAL de Unity, solo lo que usa Gunsmith.cs. Las cuentas siguen las de Unity:
// Quaternion.Euler gira z, luego x, luego y; q * v rota con la fórmula habitual del cuaternión.
// No dibuja nada: es una herramienta de medida, no una validación en Unity.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-9f ? this / m : zero; } }
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator *(float d, Vector3 a) => a * d;
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-12f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 v && v == this;
        public override int GetHashCode() => 0;
        public override string ToString() => string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0:0.000}, {1:0.000}, {2:0.000})", x, y, z);
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion AngleAxis(float degrees, Vector3 axis)
        {
            Vector3 n = axis.normalized;
            double h = degrees * Math.PI / 360.0;
            float s = (float)Math.Sin(h);
            return new Quaternion(n.x * s, n.y * s, n.z * s, (float)Math.Cos(h));
        }
        public static Quaternion Euler(float x, float y, float z)
        {
            return AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        }
        /// <summary>Ángulo, en grados, entre q y la identidad (solo para la herramienta).</summary>
        public static float Angle(Quaternion q)
        {
            return (float)(2.0 * Math.Acos(Math.Min(1.0, Math.Abs(q.w))) * 180.0 / Math.PI);
        }
        public static Quaternion operator *(Quaternion a, Quaternion b)
        {
            return new Quaternion(
                a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
                a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
                a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w,
                a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        }
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            Vector3 u = new Vector3(q.x, q.y, q.z);
            Vector3 t = 2f * Vector3.Cross(u, v);
            return v + q.w * t + Vector3.Cross(u, t);
        }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1);
    }

    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Abs(float a) => Math.Abs(a);
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        public static float Sqrt(float a) => (float)Math.Sqrt(a);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
    }

    public class Object { public string name; }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
    }

    public sealed class Transform : Component
    {
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public Transform parent;
        public readonly List<Transform> children = new List<Transform>();
        public void SetParent(Transform p, bool keep)
        {
            parent?.children.Remove(this);
            parent = p;
            p?.children.Add(this);
        }
        /// <summary>Punto local a coordenadas del padre más alto (sin escala, como usa Gunsmith).</summary>
        public Vector3 ToRoot(Vector3 local)
        {
            Vector3 p = localPosition + localRotation * local;
            return parent == null ? p : parent.ToRoot(p);
        }
    }

    public sealed class GameObject : Object
    {
        public readonly Transform transform;
        private readonly List<Component> parts = new List<Component>();
        public bool activeSelf = true;
        public GameObject(string name)
        {
            this.name = name;
            transform = new Transform { gameObject = this, name = name };
        }
        public void SetActive(bool on) { activeSelf = on; }
        public T AddComponent<T>() where T : Component, new()
        {
            T c = new T { gameObject = this };
            parts.Add(c);
            return c;
        }
        public T GetComponent<T>() where T : Component
        {
            foreach (Component c in parts) if (c is T t) return t;
            return null;
        }
        public T GetComponentInChildren<T>() where T : Component
        {
            T mine = GetComponent<T>();
            if (mine != null) return mine;
            foreach (Transform child in transform.children)
            {
                T found = child.gameObject.GetComponentInChildren<T>();
                if (found != null) return found;
            }
            return null;
        }
    }

    public sealed class Mesh : Object
    {
        public Vector3[] vertices;
        public Vector2[] uv;
    }

    public sealed class Material : Object { }

    public class Renderer : Component
    {
        public Material sharedMaterial;
        public Rendering.ShadowCastingMode shadowCastingMode;
    }

    public sealed class MeshRenderer : Renderer { }

    public sealed class MeshFilter : Component { public Mesh sharedMesh; }

    public static class Resources
    {
        public static T Load<T>(string path) where T : class => null;
    }

    namespace Rendering
    {
        public enum ShadowCastingMode { Off, On }
    }
}

namespace Frente.Game
{
    using UnityEngine;

    /// <summary>Sustituto de Shapes.Faceted: guarda los vértices tal cual (un vértice por esquina).</summary>
    public static class Shapes
    {
        public static Mesh Faceted(string name, List<Vector3> corners)
        {
            return new Mesh { name = name, vertices = corners.ToArray() };
        }
    }

    /// <summary>Sustituto de la vista: el material solo lleva el índice de la pieza (0 madera, 1 acero, 2 oscuro, 3 latón).</summary>
    public sealed class BattlefieldView
    {
        public Material GunMaterial(int part, int model) => new Material { name = part.ToString() };
        public Material ImportedSurface(string name, string texture, Color tint) => null;
    }
}
