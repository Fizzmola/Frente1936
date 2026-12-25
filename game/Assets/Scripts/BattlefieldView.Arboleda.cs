using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Árboles que caen en los mapas que no son Arén. El núcleo no los conoce: los tumba la vista con cada explosión, y al cargar una
    /// partida los que estaban junto a un hoyo. No paran balas ni vehículos, igual que cuando estaban de pie.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Copas de un cuadro del mapa, dibujadas en una sola malla.</summary>
        private sealed class Mata { public readonly List<Copete> Copas = new List<Copete>(); public GameObject Cosa; }

        private sealed class ArbolSuelto { public Vector3 Pie; public CombineInstance Palo; public Material De; public GameObject Tronco; public readonly List<Copete> Copas = new List<Copete>(); }

        private readonly Dictionary<long, Mata> matas = new Dictionary<long, Mata>();
        private readonly List<ArbolSuelto> sueltosDePie = new List<ArbolSuelto>();
        private readonly List<ArbolSuelto> palos = new List<ArbolSuelto>();

        private static long ClaveMata(Vector3 p) { return (long)Mathf.FloorToInt(p.x / FollajeLado + 500f) * 10000L + Mathf.FloorToInt(p.z / FollajeLado + 500f); }

        /// <summary>Un palo derecho y delgado puede ser el tronco de un árbol: se aparta hasta saber si tiene copa.</summary>
        private bool ApuntaPalo(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            if (!mapaSencillo || SinFollaje || !ReferenceEquals(mesh, Shapes.Hex) || scale.x < 0.1f || scale.x > 0.9f || scale.y < 1f || scale.y < scale.x * 2.4f) return false;
            World world = session.Sim.World;
            if (position.x < 0f || position.z < 0f || position.x > world.Width || position.z > world.Height || (rotation * Vector3.up).y < 0.9f) return false;
            palos.Add(new ArbolSuelto { Pie = position - rotation * Vector3.up * scale.y * 0.5f, De = material, Palo = new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, scale) } });
            return true;
        }

        /// <summary>Donde más árboles sueltos hay juntos, para las capturas de revisión; cero si no hay.</summary>
        internal Vector3 MasArboles()
        {
            Vector3 mejor = Vector3.zero;
            int most = 0;
            foreach (ArbolSuelto a in sueltosDePie)
            {
                int n = 0;
                foreach (ArbolSuelto o in sueltosDePie) if ((o.Pie - a.Pie).sqrMagnitude < 81f) n++;
                if (n > most) { most = n; mejor = a.Pie; }
            }
            return mejor;
        }

        internal int ArbolesSueltos { get { return sueltosDePie.Count; } }

        /// <summary>Junta cada tronco con las copas que tiene encima. Los postes sin copa vuelven a las mallas comunes.</summary>
        private void EmparejaArboles()
        {
            foreach (ArbolSuelto a in palos)
            {
                float alto = a.Palo.transform.lossyScale.y;
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                    {
                        List<Copete> l;
                        if (!copetes.TryGetValue(ClaveMata(a.Pie + new Vector3(i * FollajeLado, 0f, j * FollajeLado)), out l)) continue;
                        foreach (Copete c in l)
                        {
                            float lejos = new Vector2(c.Centro.x - a.Pie.x, c.Centro.z - a.Pie.z).magnitude, sube = c.Centro.y - a.Pie.y;
                            if (!c.Fuera && c.Medida.x > 1.2f && lejos < Mathf.Min(1.7f, c.Medida.x * 0.6f) && sube > alto * 0.5f && sube < alto * 4.5f) a.Copas.Add(c);
                        }
                    }
                if (a.Copas.Count == 0)
                {
                    List<CombineInstance> list;
                    if (!batches.TryGetValue(a.De, out list)) batches[a.De] = list = new List<CombineInstance>();
                    list.Add(a.Palo);
                    continue;
                }
                sueltosDePie.Add(a);
            }
            palos.Clear();
            // Los troncos, agrupados por cuadros: el que cae se quita y se rehace su cuadro.
            Dictionary<long, List<ArbolSuelto>> por = new Dictionary<long, List<ArbolSuelto>>();
            foreach (ArbolSuelto a in sueltosDePie)
            {
                List<ArbolSuelto> l;
                if (!por.TryGetValue(ClaveMata(a.Pie), out l)) por[ClaveMata(a.Pie)] = l = new List<ArbolSuelto>();
                l.Add(a);
            }
            foreach (List<ArbolSuelto> l in por.Values) JuntaTroncos(l);
        }

        private void JuntaTroncos(List<ArbolSuelto> l)
        {
            Dictionary<Material, List<CombineInstance>> de = new Dictionary<Material, List<CombineInstance>>();
            foreach (ArbolSuelto a in l)
            {
                List<CombineInstance> p;
                if (!de.TryGetValue(a.De, out p)) de[a.De] = p = new List<CombineInstance>();
                p.Add(a.Palo);
            }
            GameObject g = new GameObject("Troncos");
            g.transform.SetParent(root.transform, false);
            foreach (KeyValuePair<Material, List<CombineInstance>> p in de)
            {
                Mesh m = new Mesh { name = "Troncos" };
                m.CombineMeshes(p.Value.ToArray(), true, true);
                WorldUv(m, TileOf(p.Key));
                m.RecalculateBounds();
                GameObject t = new GameObject("Troncos");
                t.transform.SetParent(g.transform, false);
                t.AddComponent<MeshFilter>().sharedMesh = m;
                t.AddComponent<MeshRenderer>().sharedMaterial = Obrado(p.Key);
            }
            foreach (ArbolSuelto a in l) a.Tronco = g;
        }

        /// <summary>Todo árbol a esa distancia de la explosión se parte y cae hacia fuera.</summary>
        private void TumbaSueltos(Vector3 en, float alcance, bool ya)
        {
            if (sueltosDePie.Count == 0 || alcance <= 0f) return;
            List<ArbolSuelto> van = null;
            foreach (ArbolSuelto a in sueltosDePie)
                if (new Vector2(a.Pie.x - en.x, a.Pie.z - en.z).sqrMagnitude < alcance * alcance && Mathf.Abs(a.Pie.y - en.y) < 5f) (van = van ?? new List<ArbolSuelto>()).Add(a);
            if (van == null) return;
            HashSet<Mata> rehacer = new HashSet<Mata>();
            HashSet<GameObject> troncos = new HashSet<GameObject>();
            foreach (ArbolSuelto a in van)
            {
                sueltosDePie.Remove(a);
                troncos.Add(a.Tronco);
                Transform eje = Pivot("Árbol caído", root.transform, a.Pie + Vector3.up * 0.35f);
                Lienzo copa = new Lienzo();
                foreach (Copete c in a.Copas)
                {
                    Mata m;
                    if (!matas.TryGetValue(ClaveMata(c.Centro), out m)) continue;
                    int k = m.Copas.FindIndex(o => o.Centro == c.Centro && o.Medida == c.Medida);
                    if (k < 0) continue;
                    Copete suyo = m.Copas[k];
                    m.Copas.RemoveAt(k);
                    rehacer.Add(m);
                    QuitaCopa(suyo.Centro);
                    int semilla = suyo.Semilla;
                    suyo.Centro -= eje.position;
                    Copa3D(copa, suyo, new System.Random(semilla), 0);
                }
                if (copa.V.Count > 0) Hojas(eje, copa);
                // El tronco se parte a dos palmos del suelo: abajo queda el tocón.
                Matrix4x4 t = a.Palo.transform;
                Vector3 talla = t.lossyScale;
                Transform palo = Part(a.Palo.mesh, eje, new Vector3(0f, talla.y * 0.5f, 0f), new Vector3(talla.x, talla.y - 0.35f, talla.z), a.De);
                palo.localRotation = t.rotation;
                Part(a.Palo.mesh, root.transform, a.Pie + Vector3.up * 0.12f, new Vector3(talla.x * 1.1f, 0.5f, talla.z * 1.1f), a.De);
                Vector3 hacia = a.Pie - en;
                hacia.y = 0f;
                hacia = hacia.sqrMagnitude < 0.01f ? Vector3.forward : hacia.normalized;
                TiraArbol(eje, hacia, ya);
                if (!ya && particles != null) particles.Impacto(a.Pie + Vector3.up * 0.5f, -hacia, true);
            }
            foreach (Mata m in rehacer)
            {
                Tira(m.Cosa);
                LevantaMata(m);
            }
            foreach (GameObject g in troncos)
            {
                List<ArbolSuelto> quedan = sueltosDePie.FindAll(a => a.Tronco == g);
                Tira(g);
                if (quedan.Count > 0) JuntaTroncos(quedan);
            }
        }

        private void Tira(GameObject g)
        {
            if (g == null) return;
            foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
            Destroy(g);
        }
    }
}
