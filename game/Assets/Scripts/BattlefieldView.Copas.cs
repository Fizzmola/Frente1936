using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Copas de los árboles, para que la cámara en tercera persona no acabe dentro de una. Los árboles se dibujan en
    /// una sola malla por material y no se pueden desvanecer uno a uno: la cámara se acerca al soldado.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private struct Copa { public Vector3 Centro, Radio; }

        private const float CopaCelda = 8f;
        private readonly Dictionary<long, List<Copa>> copas = new Dictionary<long, List<Copa>>();

        private static long CopaClave(float x, float z)
        {
            return (long)Mathf.FloorToInt(x / CopaCelda) * 100000L + Mathf.FloorToInt(z / CopaCelda);
        }

        /// <summary>Apunta una copa de ese tamaño (diámetros) si cae en el campo de batalla.</summary>
        private void ApuntaCopa(Vector3 centro, Vector3 medida)
        {
            if (session.Sim == null) return;
            World world = session.Sim.World;
            if (centro.x < -4f || centro.z < -4f || centro.x > world.Width + 4.0 || centro.z > world.Height + 4.0) return;
            Copa c = new Copa { Centro = centro, Radio = medida * 0.5f };
            float r = Mathf.Max(c.Radio.x, c.Radio.z);
            for (int i = Mathf.FloorToInt((centro.x - r) / CopaCelda); i <= Mathf.FloorToInt((centro.x + r) / CopaCelda); i++)
                for (int j = Mathf.FloorToInt((centro.z - r) / CopaCelda); j <= Mathf.FloorToInt((centro.z + r) / CopaCelda); j++)
                {
                    long k = (long)i * 100000L + j;
                    List<Copa> l;
                    if (!copas.TryGetValue(k, out l)) copas[k] = l = new List<Copa>();
                    l.Add(c);
                }
        }

        /// <summary>
        /// Recorta la distancia de la cámara para que no quede dentro ni detrás de una copa. Una copa que ya envuelve
        /// al soldado no cuenta: desde dentro de un olivo no hay sitio mejor.
        /// </summary>
        public Vector3 FueraDeCopas(Vector3 cabeza, Vector3 camara)
        {
            float libre = 1f, largo = Vector3.Distance(cabeza, camara);
            if (largo < 0.6f || copas.Count == 0) return camara;
            long a = CopaClave(cabeza.x, cabeza.z), b = CopaClave(camara.x, camara.z);
            libre = Mathf.Min(libre, EntradaEnCopa(a, cabeza, camara));
            if (b != a)
            {
                libre = Mathf.Min(libre, EntradaEnCopa(b, cabeza, camara));
                // En diagonal el tramo puede cruzar por una tercera celda.
                long c = CopaClave(cabeza.x, camara.z), d = CopaClave(camara.x, cabeza.z);
                if (c != a && c != b)
                {
                    libre = Mathf.Min(libre, EntradaEnCopa(c, cabeza, camara));
                    libre = Mathf.Min(libre, EntradaEnCopa(d, cabeza, camara));
                }
            }
            // Bajo las ramas de un olivo la cámara se pega al soldado: más lejos solo se verían hojas.
            if (EnCopa(a, cabeza) && EnCopa(b, camara)) libre = Mathf.Min(libre, 1.1f / largo);
            if (libre >= 1f) return camara;
            return Vector3.Lerp(cabeza, camara, Mathf.Max(0.7f / largo, libre - 0.2f / largo));
        }

        private bool EnCopa(long celda, Vector3 punto)
        {
            List<Copa> l;
            if (!copas.TryGetValue(celda, out l)) return false;
            foreach (Copa c in l)
            {
                Vector3 p = punto - c.Centro;
                if (new Vector3(p.x / c.Radio.x, p.y / c.Radio.y, p.z / c.Radio.z).sqrMagnitude < 1f) return true;
            }
            return false;
        }

        private float EntradaEnCopa(long celda, Vector3 desde, Vector3 hasta)
        {
            List<Copa> l;
            float primera = 1f;
            if (!copas.TryGetValue(celda, out l)) return primera;
            foreach (Copa c in l)
            {
                Vector3 r = c.Radio, p = desde - c.Centro, d = hasta - desde;
                p = new Vector3(p.x / r.x, p.y / r.y, p.z / r.z);
                d = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z);
                float dentro = p.sqrMagnitude - 1f;
                if (dentro <= 0f) continue;
                float m = d.sqrMagnitude, n = Vector3.Dot(p, d), q = n * n - m * dentro;
                if (q <= 0f || n >= 0f || m < 0.0001f) continue;
                primera = Mathf.Min(primera, (-n - Mathf.Sqrt(q)) / m);
            }
            return primera;
        }
    }
}
