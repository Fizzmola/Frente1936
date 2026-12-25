using System.Collections.Generic;
using System.Threading.Tasks;
using Frente.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Frente.Game
{
    /// <summary>
    /// El pueblo por zonas: solo existe el detalle de lo que se tiene cerca y puede verse.
    /// Cada zona de 40 m guarda siempre una versión sencilla de sus casas (paredes, tejado y huecos pintados) y una silueta que
    /// solo da sombra. Las puertas, sillares, tejas, herrajes e interiores se levantan en un hilo aparte al acercarse, se
    /// entregan a la gráfica de pieza en pieza y se borran al alejarse. El núcleo no cambia: chocan y se ven igual.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const float ZonaLado = 40f;
        /// <summary>Tejas una a una: capa propia, porque a pocas decenas de metros la foto ya da el mismo aspecto.</summary>
        public const int CapaTejas = 22, CapaMuebles = 23;
        /// <summary>Más allá, la sombra de un balcón o una contraventana no se distingue.</summary>
        private const float SombraMenuda = 26f;

        private sealed class Zona
        {
            public readonly List<int> Casas = new List<int>();
            public Bounds Caja;
            public readonly List<Pieza> Lejos = new List<Pieza>(), Cerca = new List<Pieza>(), Siluetas = new List<Pieza>();
            /// <summary>0 sencilla, 1 pedida o montándose, 2 con todo el detalle.</summary>
            public int Estado;
            public Queue<Lista> Entrega;
            /// <summary>Las piezas que dan sombra propia, y las tejas con la altura desde la que asoma alguna.</summary>
            public readonly List<Pieza> Sombras = new List<Pieza>(), Tejas = new List<Pieza>();
            public bool ConSombra, ConTejas = true;
        }

        /// <summary>Malla ya calculada, a falta de subirla a la gráfica.</summary>
        private sealed class Lista
        {
            public int Material;
            public bool Fina, Teja, Mueble, Sombra;
            public Sitio3[] Sitios;
            public Aspecto[] Aspectos;
            public int[] Caras;
            public Bounds Caja;
        }

        private readonly List<Zona> zonas = new List<Zona>();
        private Task<Queue<Lista>> taller;
        private Zona enTaller;
        private Obra siluetas;
        /// <summary>Se está levantando la versión sencilla de una casa.</summary>
        private bool sencillo;
        private float mirarZonas;

        /// <summary>Zonas con detalle ahora mismo, y total: para el banco de medidas.</summary>
        public int ZonasCerca { get { int n = 0; foreach (Zona z in zonas) if (z.Estado == 2) n++; return n; } }
        /// <summary>Milisegundos de hilo aparte gastados en levantar zonas, y cuántas.</summary>
        public double ZonaMs;
        public int ZonasHechas;
        public int ZonasTotal { get { return zonas.Count; } }

        /// <summary>Qué mallas hay en pantalla y en las sombras ahora mismo, de más a menos caras: para el banco de medidas.</summary>
        public string Desglose()
        {
            Dictionary<string, long[]> sums = new Dictionary<string, long[]>();
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>())
            {
                MeshRenderer r = f.GetComponent<MeshRenderer>();
                if (r == null || f.sharedMesh == null || !r.enabled || !r.isVisible) continue;
                string key = f.gameObject.name + " / " + (r.sharedMaterial != null ? r.sharedMaterial.name : "-") + " / " + r.shadowCastingMode + " / capa " + f.gameObject.layer;
                long[] sum;
                if (!sums.TryGetValue(key, out sum)) sums[key] = sum = new long[2];
                for (int i = 0; i < f.sharedMesh.subMeshCount; i++) sum[0] += f.sharedMesh.GetIndexCount(i) / 3;
                sum[1]++;
            }
            List<KeyValuePair<string, long[]>> order = new List<KeyValuePair<string, long[]>>(sums);
            order.Sort((a, b) => b.Value[0].CompareTo(a.Value[0]));
            System.Text.StringBuilder o = new System.Text.StringBuilder();
            for (int i = 0; i < order.Count && i < 28; i++) o.AppendLine(order[i].Value[0].ToString().PadLeft(9) + order[i].Value[1].ToString().PadLeft(5) + "  " + order[i].Key);
            return o.ToString();
        }

        /// <summary>Hasta dónde se levanta el detalle, según la calidad.</summary>
        private static float ZonaAlcance { get { return Prefs.Quality <= 0 ? 45f : Prefs.Quality == 1 ? 70f : Prefs.Quality == 2 ? 100f : 150f; } }

        /// <summary>El trabajo en marcha usa los datos del mapa: antes de cambiarlo hay que esperar a que acabe la zona.</summary>
        private void CierraZonas()
        {
            if (taller != null)
            {
                try { taller.Wait(); }
                catch (System.AggregateException e) { Debug.LogException(e); }
            }
            taller = null;
            enTaller = null;
            zonas.Clear();
        }

        private void OnDestroy() { CierraZonas(); }

        private Obra ObraDeZona(World world, bool aren)
        {
            Obra o = new Obra((float)world.Height, 100000f) { Tiles = aren ? ArenTiles : PuebloTiles };
            o.Suelo = (x, y) => Cota(world, x, y);
            return o;
        }

        /// <summary>Reparte las casas por zonas y levanta de todas la versión sencilla y la silueta de sombra.</summary>
        private void PreparaZonas(World world, bool aren)
        {
            zonas.Clear();
            Dictionary<long, Zona> sitio = new Dictionary<long, Zona>();
            for (int i = 0; i < world.Plantas.Length; i++)
            {
                Planta p = world.Plantas[i];
                long key = (long)Mathf.FloorToInt((float)(p.X0 + p.X1) / 2f / ZonaLado) * 100000L + Mathf.FloorToInt((float)(p.Y0 + p.Y1) / 2f / ZonaLado);
                Zona z;
                if (!sitio.TryGetValue(key, out z)) { sitio[key] = z = new Zona(); zonas.Add(z); }
                z.Casas.Add(i);
            }
            Obra general = obra;
            arenDeZonas = aren;
            foreach (Zona z in zonas) LevantaLejos(z, world, aren);
            siluetas = null;
            obra = general;
        }

        private void LevantaLejos(Zona z, World world, bool aren)
        {
            obra = ObraDeZona(world, aren);
            siluetas = ObraDeZona(world, aren);
            sencillo = obra.Sencilla = true;
            foreach (int i in z.Casas) Casa(world, i);
            sencillo = false;
            foreach (Lista l in Termina(obra, true)) z.Lejos.Add(Sube(l, "Pueblo: sencillo"));
            foreach (Lista l in Termina(siluetas, false))
            {
                Pieza sombra = Sube(l, "Pueblo: silueta");
                sombra.Dibujo.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                // La silueta no se ve nunca: que la tape una casa no le quita la sombra.
                piezas.Remove(sombra);
                z.Siluetas.Add(sombra);
            }
            bool any = false;
            foreach (Pieza p in z.Lejos)
            {
                if (!any) z.Caja = p.Caja;
                any = true;
                z.Caja.Encapsulate(p.Caja);
            }
            z.Caja.Expand(1.2f);
        }

        /// <summary>Suelda y empaqueta: puro cálculo, vale en cualquier hilo.</summary>
        private Queue<Lista> Termina(Obra hecha, bool sombraPropia)
        {
            Queue<Lista> r = new Queue<Lista>();
            foreach (KeyValuePair<long, Trozo> pair in hecha.Trozos)
            {
                if (pair.Value.T.Count == 0) continue;
                Trozo t = Suelda(pair.Value);
                int code = (int)(pair.Key / 1000000L), index = code % 100;
                Lista l = new Lista { Material = index, Fina = code / 100 == 1, Teja = code / 100 == 2, Mueble = code / 100 == 3, Caras = t.T.ToArray() };
                Vector3 min = t.V[0], max = t.V[0];
                foreach (Vector3 v in t.V) { min = Vector3.Min(min, v); max = Vector3.Max(max, v); }
                l.Caja = new Bounds((min + max) / 2f, max - min);
                Compacta(t.V, t.N, t.G, t.C, 0.8f, t.Uv, t.M, out l.Sitios, out l.Aspectos);
                // Muros y tejados dan sombra con la silueta; balcones, contraventanas y sillares, con la suya, solo de cerca.
                l.Sombra = !sombraPropia && !l.Teja && !l.Mueble && (index == 0 || index == 8 || index == 3 || index == Forja || index == Tabla);
                r.Enqueue(l);
            }
            return r;
        }

        private Pieza Sube(Lista l, string name)
        {
            Mesh mesh = new Mesh { name = "Zona", indexFormat = l.Sitios.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertexBufferParams(l.Sitios.Length, Reparto);
            mesh.SetVertexBufferData(l.Sitios, 0, 0, l.Sitios.Length, 0);
            mesh.SetVertexBufferData(l.Aspectos, 0, 0, l.Aspectos.Length, 1);
            mesh.triangles = l.Caras;
            mesh.bounds = l.Caja;
            mesh.UploadMeshData(true);
            GameObject g = new GameObject(name);
            g.transform.SetParent(root.transform, false);
            if (l.Teja) g.layer = CapaTejas;
            else if (l.Mueble) g.layer = CapaMuebles;
            else if (l.Fina) g.layer = CapaDetalle;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer drawn = g.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = PuebloMaterial(l.Material);
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            Pieza p = Apunta(drawn);
            p.Sombra = false;
            return p;
        }

        /// <summary>Una vez por fotograma: entrega una pieza, pide la zona más cercana que falte y suelta las que quedan lejos.</summary>
        private void MueveZonas(Vector3 eye)
        {
            if (zonas.Count == 0 || sinPueblo) return;
            if (taller != null && taller.IsCompleted)
            {
                if (taller.IsFaulted)
                {
                    Debug.LogException(taller.Exception);
                    enTaller.Estado = 3;
                }
                else enTaller.Entrega = taller.Result;
                taller = null;
            }
            if (enTaller != null && enTaller.Entrega != null)
            {
                // Hasta 1,5 ms por fotograma: aparecer no debe notarse.
                long started = System.Diagnostics.Stopwatch.GetTimestamp(), budget = System.Diagnostics.Stopwatch.Frequency * 3L / 2000L;
                do
                {
                    if (enTaller.Entrega.Count == 0) break;
                    Lista l = enTaller.Entrega.Dequeue();
                    Pieza p = Sube(l, "Pueblo: detalle");
                    if (l.Sombra) enTaller.Sombras.Add(p);
                    if (l.Teja) enTaller.Tejas.Add(p);
                    p.Dibujo.enabled = false;
                    enTaller.Cerca.Add(p);
                }
                while (System.Diagnostics.Stopwatch.GetTimestamp() - started < budget);
                if (enTaller.Entrega.Count > 0) return;
                // Con todo listo, el cambio es de golpe: nunca se ve media casa.
                foreach (Pieza p in enTaller.Cerca) p.Dibujo.enabled = true;
                foreach (Pieza p in enTaller.Lejos) p.Dibujo.enabled = false;
                enTaller.Entrega = null;
                enTaller.Estado = 2;
                enTaller.ConSombra = false;
                enTaller.ConTejas = true;
                mirarZonas = 0f;
                enTaller = null;
            }
            if (enTaller != null && enTaller.Estado == 3) enTaller = null;
            RehazCaidas();
            RehazSueltos();
            mirarZonas -= Time.unscaledDeltaTime;
            if (mirarZonas > 0f) return;
            mirarZonas = 0.05f;
            float reach = ZonaAlcance, best = float.MaxValue;
            Zona wanted = null;
            foreach (Zona z in zonas)
            {
                float d = Mathf.Sqrt(z.Caja.SqrDistance(eye));
                if (z.Estado == 2)
                {
                    if (d > reach * 1.3f + 10f) SueltaZona(z);
                    else Afina(z, d, eye.y);
                    continue;
                }
                if (z.Estado != 0 || d > reach) continue;
                // Antes lo que se está mirando que lo que queda a la espalda.
                if (d > 12f && !GeometryUtility.TestPlanesAABB(mirada, z.Caja)) d *= 2.5f;
                if (d >= best) continue;
                // Lo que tapan otras casas espera: solo se adelanta lo que está a la vuelta de la esquina.
                if (d > 32f && Tapar && !horizonte.Vacio && horizonte.Tapa(z.Caja)) continue;
                best = d;
                wanted = z;
            }
            if (wanted == null || enTaller != null) return;
            wanted.Estado = 1;
            enTaller = wanted;
            World world = session.Sim.World;
            bool aren = arenTono > 0f;
            taller = Task.Run(() =>
            {
                long began = System.Diagnostics.Stopwatch.GetTimestamp();
                obra = ObraDeZona(world, aren);
                foreach (int i in wanted.Casas) Casa(world, i);
                Queue<Lista> done = Termina(obra, false);
                ZonaMs += (System.Diagnostics.Stopwatch.GetTimestamp() - began) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                ZonasHechas++;
                return done;
            });
        }

        /// <summary>Lo que no se nota no se dibuja: sombras menudas de lejos y tejas miradas desde abajo.</summary>
        private static void Afina(Zona z, float d, float eye)
        {
            bool shadow = d < (z.ConSombra ? SombraMenuda + 3f : SombraMenuda);
            if (shadow != z.ConSombra)
            {
                z.ConSombra = shadow;
                foreach (Pieza p in z.Sombras) p.Dibujo.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            foreach (Pieza p in z.Tejas)
            {
                bool above = eye > p.Caja.min.y - 0.4f;
                if (p.Dibujo.enabled != above) p.Dibujo.enabled = above;
            }
        }

        private void SueltaZona(Zona z)
        {
            z.Sombras.Clear();
            z.Tejas.Clear();
            foreach (Pieza p in z.Lejos) p.Dibujo.enabled = true;
            foreach (Pieza p in z.Cerca)
            {
                piezas.Remove(p);
                Destroy(p.Dibujo.GetComponent<MeshFilter>().sharedMesh);
                Destroy(p.Dibujo.gameObject);
            }
            z.Cerca.Clear();
            z.Estado = 0;
        }

        /// <summary>
        /// Cuerpo macizo de la casa, 25 cm más estrecho por cada lado, con su tejado: da la misma sombra que la casa entera con
        /// una centésima de las caras, y al ir hundido no oscurece los huecos de la fachada.
        /// </summary>
        private void Silueta(Planta p, Vector2[] ring, System.Func<Vector2, float> top, float from)
        {
            Vector2[] inner = Offset(ring, 0.25f);
            for (int i = 0; i < inner.Length; i++)
            {
                Vector2 a = inner[i], b = inner[(i + 1) % inner.Length], m = (a + b) / 2f;
                Vector3 outward = new Vector3(b.y - a.y, 0f, b.x - a.x);
                siluetas.Quad(0, obra.P(a.x, a.y, from), obra.P(m.x, m.y, from), obra.P(m.x, m.y, top(m)), obra.P(a.x, a.y, top(a)), outward, Color.white);
                siluetas.Quad(0, obra.P(m.x, m.y, from), obra.P(b.x, b.y, from), obra.P(b.x, b.y, top(b)), obra.P(m.x, m.y, top(m)), outward, Color.white);
            }
            // El forjado sobre un soportal o un pasadizo: sin él se colaba el sol por arriba.
            if (p.Arcade || p.Kind == "pasadizo")
                foreach (int[] t in Triangulate(ring))
                    foreach (float e in new[] { 1f, -1f })
                        siluetas.Tri(0, obra.P(ring[t[0]].x, ring[t[0]].y, from), obra.P(ring[t[1]].x, ring[t[1]].y, from), obra.P(ring[t[2]].x, ring[t[2]].y, from), Vector3.up * e, Color.white);
            if (!p.Arcade) return;
            // Bajo el soportal, el muro del fondo.
            double[] s = p.Side(p.DoorEdge);
            Vector3 u = new Vector3((float)s[2], 0f, -(float)s[3]), outside = new Vector3((float)s[3], 0f, (float)s[2]), at = obra.P(s[0], s[1], 0f) - outside * ((float)p.Depth + 0.25f);
            foreach (float e in new[] { 1f, -1f })
                siluetas.Quad(0, at + Vector3.up * (from - 5f), at + u * (float)s[4] + Vector3.up * (from - 5f), at + u * (float)s[4] + Vector3.up * from, at + Vector3.up * from, outside * e, Color.white);
        }
    }
}
