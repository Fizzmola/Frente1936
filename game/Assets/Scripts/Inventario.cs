using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Reparto de la memoria de C# por campo que la guarda, para el banco de medidas (-memoria). Solo cuenta matrices, que es
    /// donde está casi todo. Recorre los objetos vivos: tarda unos segundos y no se usa jugando.
    /// </summary>
    internal static class Inventario
    {
        private sealed class Misma : IEqualityComparer<object>
        {
            bool IEqualityComparer<object>.Equals(object a, object b) { return ReferenceEquals(a, b); }
            int IEqualityComparer<object>.GetHashCode(object o) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o); }
        }

        public static string Texto()
        {
            long antes = GC.GetTotalMemory(false), vivo = GC.GetTotalMemory(true);
            Dictionary<string, long> suma = new Dictionary<string, long>();
            HashSet<object> visto = new HashSet<object>(new Misma());
            Stack<KeyValuePair<object, string>> cola = new Stack<KeyValuePair<object, string>>();
            foreach (Assembly a in new[] { typeof(Inventario).Assembly, typeof(Frente.Core.World).Assembly })
                foreach (Type t in a.GetTypes())
                {
                    if (t.ContainsGenericParameters) continue;
                    foreach (FieldInfo f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                        if (!f.IsLiteral) Mete(cola, f, null, t.Name + "." + f.Name);
                }
            foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) cola.Push(new KeyValuePair<object, string>(m, m.GetType().Name));
            Dictionary<Type, FieldInfo[]> campos = new Dictionary<Type, FieldInfo[]>();
            while (cola.Count > 0)
            {
                KeyValuePair<object, string> n = cola.Pop();
                object o = n.Key;
                if (o == null || o is string || o is Type || o is MemberInfo || o is Delegate) continue;
                Type t = o.GetType();
                if (t.IsPrimitive || t.IsEnum || t.IsPointer) continue;
                if (!t.IsValueType && !visto.Add(o)) continue;
                Array a = o as Array;
                if (a != null)
                {
                    Type e = t.GetElementType();
                    long bytes = a.LongLength * Tamano(e);
                    long old;
                    suma.TryGetValue(n.Value, out old);
                    suma[n.Value] = old + bytes;
                    if (!Plano(e)) foreach (object x in a) if (x != null) cola.Push(new KeyValuePair<object, string>(x, n.Value));
                    continue;
                }
                bool propio = t.Namespace != null && t.Namespace.StartsWith("Frente");
                if (!propio && t.Namespace != null && t.Namespace.StartsWith("UnityEngine")) continue;
                for (Type b = t; b != null && b != typeof(object) && b != typeof(MonoBehaviour); b = b.BaseType)
                {
                    FieldInfo[] list;
                    if (!campos.TryGetValue(b, out list)) campos[b] = list = b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    foreach (FieldInfo f in list) Mete(cola, f, o, propio ? t.Name + "." + f.Name : n.Value);
                }
            }
            List<KeyValuePair<string, long>> orden = new List<KeyValuePair<string, long>>(suma);
            orden.Sort((x, y) => y.Value.CompareTo(x.Value));
            long total = 0;
            foreach (KeyValuePair<string, long> k in orden) total += k.Value;
            StringBuilder s = new StringBuilder();
            s.AppendLine("C#: " + (antes >> 20) + " MB, vivos " + (vivo >> 20) + " MB, en matrices " + (total >> 20) + " MB");
            for (int i = 0; i < orden.Count && i < 60; i++) s.AppendLine((orden[i].Value / 1048576.0).ToString("0.0").PadLeft(8) + " MB  " + orden[i].Key);
            return s.ToString();
        }

        private static void Mete(Stack<KeyValuePair<object, string>> cola, FieldInfo f, object o, string nombre)
        {
            Type t = f.FieldType;
            if (t.IsPrimitive || t.IsEnum || t.IsPointer || t == typeof(string) || t.IsValueType && Plano(t)) return;
            object v;
            try { v = f.GetValue(o); }
            catch (Exception) { return; }
            if (v != null) cola.Push(new KeyValuePair<object, string>(v, nombre));
        }

        private static readonly Dictionary<Type, bool> planos = new Dictionary<Type, bool>();

        /// <summary>Tipo sin referencias dentro: no hay nada más que recorrer.</summary>
        private static bool Plano(Type t)
        {
            if (t.IsPrimitive || t.IsEnum || t.IsPointer) return true;
            if (!t.IsValueType) return false;
            bool plano;
            if (planos.TryGetValue(t, out plano)) return plano;
            plano = true;
            foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) plano &= Plano(f.FieldType);
            return planos[t] = plano;
        }

        private static long Tamano(Type t)
        {
            if (!t.IsValueType) return IntPtr.Size;
            if (t.IsEnum) t = Enum.GetUnderlyingType(t);
            if (t == typeof(bool) || t == typeof(byte) || t == typeof(sbyte)) return 1;
            if (t == typeof(char) || t == typeof(short) || t == typeof(ushort)) return 2;
            if (t == typeof(int) || t == typeof(uint) || t == typeof(float)) return 4;
            if (t.IsPrimitive) return 8;
            long n = 0;
            foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) n += Tamano(f.FieldType);
            return n;
        }
    }
}
