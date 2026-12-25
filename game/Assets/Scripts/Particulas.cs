using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Fuego, humo, chispas y tierra: muchas láminas que miran a la cámara, todas en dos mallas (humo y fuego) para que
    /// una explosión no cree cientos de objetos. Aquí solo hay cálculo; quien dibuja es BattlefieldView.Fuego.
    /// Texturas y movimiento son propios y se generan al arrancar: ningún recurso externo.
    /// </summary>
    public sealed class Particulas
    {
        public const int Tope = 3000;
        /// <summary>Atlas de 4 × 2 celdas: arriba cuatro humos; abajo tres llamas y una chispa.</summary>
        public const int Celda = 128;
        public const int Columnas = 4;
        public const int Filas = 2;
        private const int Chispa = 7;

        private struct P
        {
            public Vector3 At, Speed;
            public float Age, Life, Size0, Size1, Turn, Spin, Rise, Drag, Alpha, Stretch, Tone;
            public Color Color;
            public int Cell;
        }

        /// <summary>Una malla: láminas de cuatro vértices. Las que sobran quedan sin área.</summary>
        public sealed class Lote
        {
            public readonly Vector3[] Vertices = new Vector3[Tope * 4];
            public readonly Color[] Colors = new Color[Tope * 4];
            public readonly Vector2[] Uv = new Vector2[Tope * 4];
            public int Quads;
            private int before;

            internal void Trim()
            {
                for (int i = Quads * 4; i < before * 4; i++) Vertices[i] = Vector3.zero;
                before = Quads;
            }
        }

        public readonly Lote Humo = new Lote();
        public readonly Lote Fuego = new Lote();
        public int Vivas { get { return count; } }

        private readonly P[] all = new P[Tope];
        private int count;
        private readonly System.Random random = new System.Random(1936);
        private readonly int[] order = new int[Tope];
        private readonly float[] depth = new float[Tope];

        public void Vaciar() { count = 0; }

        private float R(float a, float b) { return a + (float)random.NextDouble() * (b - a); }

        private Vector3 Ball()
        {
            float y = R(-1f, 1f), a = R(0f, 6.2832f), r = Mathf.Sqrt(1f - y * y);
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        /// <summary>Cuántas nacen en este fotograma para mantener ese ritmo por segundo.</summary>
        private int Rate(float perSecond, float dt) { return (int)(perSecond * dt + (float)random.NextDouble()); }

        private void Add(P p)
        {
            if (count >= Tope) return;
            p.Turn = R(0f, 6.2832f);
            all[count++] = p;
        }

        private void Flame(Vector3 at, Vector3 speed, float life, float size0, float size1, float rise, float drag, float alpha)
        {
            Add(new P { At = at, Speed = speed, Life = life, Size0 = size0, Size1 = size1, Rise = rise, Drag = drag, Alpha = alpha, Spin = R(-2.5f, 2.5f), Cell = 4 + random.Next(3), Tone = R(0.85f, 1.1f), Color = Color.white });
        }

        private void Smoke(Vector3 at, Vector3 speed, float life, float size0, float size1, float rise, float drag, float alpha, Color color)
        {
            float k = R(0.85f, 1.12f);
            Add(new P { At = at, Speed = speed, Life = life, Size0 = size0, Size1 = size1, Rise = rise, Drag = drag, Alpha = alpha, Spin = R(-0.5f, 0.5f), Cell = random.Next(4), Color = new Color(color.r * k, color.g * k, color.b * k, 1f) });
        }

        private static readonly Color Soot = new Color(0.11f, 0.10f, 0.095f, 1f);
        private static readonly Color Dirt = new Color(0.31f, 0.25f, 0.18f, 1f);
        private static readonly Color Dust = new Color(0.60f, 0.53f, 0.42f, 1f);
        private static readonly Color Pale = new Color(0.66f, 0.64f, 0.60f, 1f);

        // ---- recetas ------------------------------------------------------------

        /// <summary>Fogonazo, bola de fuego, chispas, surtidor de tierra, polvo a ras de suelo y humo que se queda.</summary>
        public void Explosion(Vector3 at, float scale)
        {
            Vector3 up = Vector3.up;
            for (int i = 0; i < 2; i++) Flame(at + up * 0.7f * scale, Vector3.zero, 0.09f, 3.4f * scale, 5.2f * scale, 0f, 0f, 1f);
            for (int i = 0; i < 16; i++)
            {
                Vector3 d = Ball();
                d.y = Mathf.Abs(d.y) * 1.1f + 0.15f;
                Flame(at + up * 0.35f * scale + d * 0.4f * scale, d * R(3f, 8f) * scale, R(0.22f, 0.5f), 0.8f * scale, 2.3f * scale, 3f, 5f, 0.95f);
            }
            for (int i = 0; i < 26; i++)
            {
                Vector3 d = Ball();
                d.y = Mathf.Abs(d.y) + 0.25f;
                Add(new P { At = at + up * 0.3f, Speed = d * R(8f, 22f) * Mathf.Sqrt(scale), Life = R(0.35f, 1.0f), Size0 = 0.07f, Size1 = 0.03f, Rise = -14f, Drag = 0.8f, Alpha = 1f, Stretch = 0.035f, Cell = Chispa, Tone = 1f, Color = Color.white });
            }
            // Surtidor de tierra: un cono estrecho que sube deprisa y cae.
            for (int i = 0; i < 46; i++)
            {
                float a = R(0f, 6.2832f), open = R(0f, 0.5f);
                Vector3 d = new Vector3(Mathf.Cos(a) * open, 1f, Mathf.Sin(a) * open);
                Smoke(at + up * 0.1f, d * R(3f, 13f) * scale, R(0.9f, 1.9f), 0.45f * scale, R(1.3f, 2.4f) * scale, -7.5f, 1.1f, 0.9f, Color.Lerp(Dirt, i % 3 == 0 ? Soot : Dust, R(0f, 0.5f)));
            }
            // Anillo de polvo que corre por el suelo.
            for (int i = 0; i < 22; i++)
            {
                float a = i / 22f * 6.2832f + R(-0.1f, 0.1f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0.06f, Mathf.Sin(a));
                Smoke(at + up * 0.35f * scale + d * 0.5f, d * R(6f, 10f) * scale, R(2f, 3.8f), 0.7f * scale, R(2.2f, 3.4f) * scale, 0.25f, 2.6f, 0.6f, Dust);
            }
            // Humo que se queda y se lo lleva el viento.
            for (int i = 0; i < 22; i++)
            {
                Vector3 d = Ball() * R(0.5f, 1.5f) * scale;
                d.y = Mathf.Abs(d.y) * 2.2f + 0.5f * scale;
                Smoke(at + d, new Vector3(R(0.2f, 1.5f), R(0.3f, 2.8f), R(-0.5f, 0.6f)), R(3f, 7f), 1.1f * scale, R(2.4f, 4.4f) * scale, 0.1f, 0.5f, 0.38f, Color.Lerp(Soot, Dust, R(0.25f, 0.85f)));
            }
        }

        /// <summary>Llama corta de la cola de un cohete.</summary>
        public void Cola(Vector3 at, Vector3 back)
        {
            for (int i = 0; i < 3; i++) Flame(at + back * R(0f, 0.3f), back * R(2f, 8f), R(0.05f, 0.11f), 0.34f, 0.1f, 0f, 1f, 1f);
        }

        /// <summary>Rebufo de un lanzacohetes: cono de humo claro y polvo hacia atrás.</summary>
        public void Rebufo(Vector3 at, Vector3 back)
        {
            for (int i = 0; i < 4; i++) Flame(at, back * R(5f, 12f) + Ball(), R(0.07f, 0.14f), 0.35f, 1.1f, 0f, 2f, 0.9f);
            for (int i = 0; i < 26; i++) Smoke(at + back * R(0f, 1f), back * R(3f, 16f) + Ball() * R(0.5f, 2.2f), R(1f, 2.6f), 0.4f, R(1.4f, 2.8f), 0.3f, 2.6f, 0.45f, i % 3 == 0 ? Dust : Pale);
        }

        /// <summary>Bala o metralla contra la chapa.</summary>
        public void Chispas(Vector3 at)
        {
            for (int i = 0; i < 9; i++)
            {
                Vector3 d = Ball();
                d.y = Mathf.Abs(d.y) + 0.1f;
                Add(new P { At = at, Speed = d * R(4f, 12f), Life = R(0.12f, 0.4f), Size0 = 0.05f, Size1 = 0.02f, Rise = -14f, Drag = 0.6f, Alpha = 1f, Stretch = 0.035f, Cell = Chispa, Tone = 1f, Color = Color.white });
            }
        }

        /// <summary>Columna de humo de un vehículo tocado o ardiendo: sube y se la lleva el viento.</summary>
        public void Humareda(Vector3 at, float perSecond, float negro, float size, float dt)
        {
            for (int i = Rate(perSecond, dt); i > 0 && count < Tope * 3 / 4; i--)
                Smoke(at + new Vector3(R(-0.6f, 0.6f), 0f, R(-0.6f, 0.6f)) * size, new Vector3(R(0.5f, 1.4f), R(2.2f, 3.8f), R(-0.3f, 0.5f)), R(4f, 8f), 0.7f * size, R(3f, 5f) * size, 0.15f, 0.12f, 0.3f + 0.35f * negro, Color.Lerp(Pale, Soot, 0.35f + 0.65f * negro));
        }

        /// <summary>Columna de incendio que lleva horas: alta, inclinada por el viento y cada vez más ancha y clara. Con 'formada' nace ya entera.</summary>
        public void Columna(Vector3 at, float perSecond, bool formada, float dt)
        {
            const float Dura = 26f;
            for (int i = formada ? (int)(perSecond * Dura) : Rate(perSecond, dt); i > 0 && count < Tope / 2; i--)
            {
                float edad = formada ? R(0f, Dura * 0.95f) : 0f;
                Vector3 sube = new Vector3(R(1.1f, 1.9f), R(3.6f, 4.8f), R(-0.2f, 0.5f));
                Smoke(at + new Vector3(R(-1.5f, 1.5f), 0f, R(-1.5f, 1.5f)) + sube * edad, sube, R(Dura * 0.85f, Dura * 1.15f), 3f, R(19f, 27f), 0f, 0f, 0.8f, Color.Lerp(Soot, Pale, R(0.02f, 0.2f)));
                all[count - 1].Age = edad;
            }
        }

        /// <summary>Casa que se viene abajo: polvo que rueda hacia fuera por los cuatro lados y nube que tarda en irse.</summary>
        public void Derrumbe(Vector3 at, float half, float deep, float tall)
        {
            for (int i = 0; i < 90; i++)
            {
                Vector3 en = at + new Vector3(R(-half, half), R(0.2f, tall), R(-deep, deep)), fuera = new Vector3(en.x - at.x, 0f, en.z - at.z).normalized;
                Smoke(en, fuera * R(1f, 6f) + Vector3.up * R(-1f, 1.6f), R(2.5f, 6f), R(1f, 2f), R(3.5f, 6.5f), 0.12f, 1.1f, 0.6f, Color.Lerp(Dust, Pale, R(0f, 1f)));
            }
            for (int i = 0; i < 40; i++)
            {
                float a = i / 40f * 6.2832f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a));
                Smoke(at + new Vector3(d.x * half, 0.5f, d.z * deep), d * R(5f, 11f), R(2.5f, 5f), 1.2f, R(3f, 5f), 0.2f, 1.7f, 0.6f, Dust);
            }
        }

        /// <summary>Bola de fuego de combustible: sube, se enrolla y deja humo negro.</summary>
        public void Combustible(Vector3 at, float scale)
        {
            for (int i = 0; i < 34; i++)
            {
                Vector3 d = Ball();
                d.y = Mathf.Abs(d.y) + 0.3f;
                Flame(at + d * 0.6f * scale, d * R(2f, 6f) * scale, R(0.5f, 1.3f), 1f * scale, R(2.2f, 3.6f) * scale, 5f, 2.6f, 0.95f);
            }
            for (int i = 0; i < 30; i++)
            {
                Vector3 d = Ball() * scale;
                d.y = Mathf.Abs(d.y) + scale;
                Smoke(at + d, new Vector3(R(0.3f, 1.6f), R(3f, 7f), R(-0.6f, 0.7f)), R(4f, 9f), 1.3f * scale, R(3.4f, 5.6f) * scale, 0.2f, 0.5f, 0.6f, Soot);
            }
        }

        /// <summary>Chorro del lanzallamas de la boca al final de su alcance: fino y claro al salir, ancho y rojo al llegar.</summary>
        public void Chorro(Vector3 from, Vector3 to, float dt)
        {
            Vector3 d = to - from;
            float reach = Mathf.Max(0.5f, d.magnitude);
            d = d / reach;
            const float speed = 23f;
            int n = Rate(210f, dt);
            for (int i = 0; i < n; i++)
            {
                Vector3 v = d * speed * R(0.9f, 1.08f) + Ball() * R(0f, 1.5f);
                float life = reach / speed * R(0.85f, 1.25f);
                Flame(from + v * R(0f, dt), v, life, 0.16f, R(1.3f, 2.3f) * Mathf.Clamp(reach / 14f, 0.35f, 1f), 1.6f, 0.15f, 0.8f);
            }
            // Gotas de combustible encendido que caen por el camino.
            n = Rate(26f, dt);
            for (int i = 0; i < n; i++)
                Add(new P { At = from + d * R(0.5f, 2f), Speed = d * speed * R(0.6f, 0.95f) + Ball() * 1.3f, Life = R(0.5f, 0.9f), Size0 = 0.1f, Size1 = 0.05f, Rise = -9f, Drag = 0.2f, Alpha = 1f, Stretch = 0.03f, Cell = Chispa, Tone = 1f, Color = Color.white });
            n = Rate(20f, dt);
            for (int i = 0; i < n; i++)
            {
                float t = R(0.45f, 1f);
                Smoke(from + d * reach * t + Vector3.up * R(0.4f, 1.1f), d * 2.5f + Vector3.up * R(1.5f, 3f), R(1.2f, 2.4f), 0.6f, R(2f, 3.2f), 0.6f, 0.8f, 0.42f, Soot);
            }
        }

        /// <summary>Suelo ardiendo. fuerza de 0 a 1: se apaga poco a poco; detalle baja lejos de la cámara.</summary>
        public void Hoguera(Vector3 at, float radius, float fuerza, float detalle, float dt)
        {
            int n = Rate(70f * detalle * (0.35f + 0.65f * fuerza), dt);
            for (int i = 0; i < n; i++)
            {
                float a = R(0f, 6.2832f), r = Mathf.Sqrt(R(0f, 1f)) * radius * 0.8f;
                float mid = 1f - r / radius;
                Flame(at + new Vector3(Mathf.Cos(a) * r, 0.18f, Mathf.Sin(a) * r), new Vector3(R(-0.2f, 0.3f), R(0.7f, 1.6f), R(-0.2f, 0.2f)), R(0.45f, 0.95f) * (0.6f + 0.6f * mid),
                    R(0.75f, 1.35f) * (0.5f + 0.5f * fuerza), 0.2f, 2.6f, 0.6f, 0.62f);
            }
            n = Rate(4.5f * detalle * fuerza, dt);
            for (int i = 0; i < n; i++) Smoke(at + Vector3.up * R(0.7f, 1.2f), new Vector3(R(0.2f, 0.6f), R(1.1f, 1.9f), R(-0.2f, 0.2f)), R(2f, 3.8f), 0.45f, R(1.6f, 2.6f), 0.15f, 0.3f, 0.36f, Soot);
            n = Rate(3f * detalle * fuerza, dt);
            for (int i = 0; i < n; i++)
                Add(new P { At = at + Vector3.up * 0.4f, Speed = new Vector3(R(-0.8f, 1f), R(1.5f, 3.5f), R(-0.8f, 0.8f)), Life = R(0.6f, 1.4f), Size0 = 0.04f, Size1 = 0.02f, Rise = 0.4f, Drag = 0.5f, Alpha = 1f, Stretch = 0.02f, Cell = Chispa, Tone = 1f, Color = Color.white });
        }

        /// <summary>Soldado con la ropa ardiendo.</summary>
        public void Antorcha(Vector3 feet, float height, float dt)
        {
            int n = Rate(75f, dt);
            for (int i = 0; i < n; i++)
                Flame(feet + new Vector3(R(-0.24f, 0.24f), R(0.15f, 1f) * height, R(-0.24f, 0.24f)), new Vector3(R(-0.2f, 0.2f), R(0.8f, 1.7f), R(-0.2f, 0.2f)), R(0.3f, 0.6f), R(0.5f, 0.9f), 0.15f, 2.5f, 0.6f, 0.6f);
            n = Rate(7f, dt);
            for (int i = 0; i < n; i++) Smoke(feet + Vector3.up * height, new Vector3(R(0f, 0.4f), R(1f, 1.8f), R(-0.2f, 0.2f)), R(1.2f, 2.2f), 0.35f, R(1.1f, 1.7f), 0.2f, 0.3f, 0.4f, Soot);
        }

        /// <summary>Humo de la boca del mortero al disparar.</summary>
        public void Bocanada(Vector3 mouth, Vector3 dir)
        {
            for (int i = 0; i < 3; i++) Flame(mouth, dir * R(3f, 7f), R(0.08f, 0.16f), 0.3f, 0.8f, 0f, 2f, 0.9f);
            for (int i = 0; i < 12; i++) Smoke(mouth + dir * R(0f, 0.6f), dir * R(1.5f, 6f) + Ball() * 0.7f, R(1.2f, 2.6f), 0.3f, R(1.1f, 1.9f), 0.25f, 2.4f, 0.4f, Pale);
        }

        /// <summary>Nube suelta de polvo o humo: sustituye a los poliedros opacos de antes.</summary>
        public void Nube(Vector3 at, Vector3 speed, float seconds, float from, float to, Color color, float alpha)
        {
            if (count > Tope * 3 / 4) return;
            Smoke(at, speed, seconds, from, to, 0.05f, 0.9f, alpha, color);
        }

        /// <summary>Bala que pega en tierra: un surtidor bajo y terrones. En un muro: polvo claro hacia fuera, esquirlas y alguna chispa.</summary>
        public void Impacto(Vector3 at, Vector3 back, bool wall)
        {
            if (count > Tope * 3 / 4) return;
            Color dust = wall ? Pale : Dust;
            for (int i = 0; i < 5; i++)
            {
                Vector3 d = wall ? back * R(0.8f, 2.4f) + Ball() * 0.5f : Vector3.up * R(0.8f, 2.8f) + back * 0.4f + Ball() * 0.35f;
                Smoke(at, d, R(0.5f, 1.2f), 0.12f, R(0.5f, 0.95f), wall ? -0.3f : -1.6f, 2.2f, 0.5f, dust);
            }
            for (int i = 0; i < 4; i++)
                Smoke(at, back * R(1f, 3.5f) + Vector3.up * R(1f, 3.5f) + Ball(), R(0.3f, 0.6f), 0.07f, 0.04f, -9.8f, 0.3f, 1f, wall ? Dust : Dirt);
            if (!wall) return;
            for (int i = 0; i < 2; i++)
                Add(new P { At = at, Speed = back * R(3f, 7f) + Ball() * 2.5f, Life = R(0.1f, 0.25f), Size0 = 0.035f, Size1 = 0.02f, Rise = -9f, Drag = 1f, Alpha = 0.9f, Stretch = 0.02f, Cell = Chispa, Tone = 1f, Color = Color.white });
        }

        public const int EnTierra = 0, EnPiedra = 1, EnMuro = 2, EnMadera = 3, EnChapa = 4;

        /// <summary>Impacto según de qué sea lo que toca la bala: terrones, esquirlas de piedra, astillas o chispas. Mojado no hay polvo, salpica.</summary>
        public void Impacto(Vector3 at, Vector3 back, int materia, bool mojado)
        {
            if (count > Tope * 3 / 4) return;
            if (materia == EnMuro) Impacto(at, back, true);
            else if (materia == EnTierra)
            {
                Impacto(at, back, false);
                for (int i = 0; i < 4; i++)
                    Smoke(at, Vector3.up * R(2f, 5f) + back * R(0.2f, 1.2f) + Ball() * 0.7f, R(0.4f, 0.8f), 0.09f, 0.05f, -9.8f, 0.2f, 1f, Dirt);
            }
            else if (materia == EnChapa)
            {
                Chispas(at + Vector3.up * 0.8f);
                Smoke(at + Vector3.up * 0.8f, back * 0.6f, 0.5f, 0.08f, 0.35f, 0.3f, 1.5f, 0.35f, Soot);
                return;
            }
            else if (materia == EnMadera)
            {
                Color astilla = new Color(0.72f, 0.55f, 0.36f);
                for (int i = 0; i < 8; i++)
                    Smoke(at + Vector3.up, back * R(1.5f, 4f) + Vector3.up * R(0f, 2.5f) + Ball() * 1.2f, R(0.4f, 0.8f), 0.06f, 0.03f, -9.8f, 0.3f, 1f, astilla);
                Smoke(at + Vector3.up, back * 0.8f, 0.7f, 0.08f, 0.4f, -0.2f, 2f, 0.35f, astilla);
            }
            else
            {
                // Empedrado: poco polvo, rebote bajo y chispas.
                for (int i = 0; i < 3; i++) Smoke(at, Vector3.up * R(0.5f, 1.6f) + back * 0.6f + Ball() * 0.4f, R(0.4f, 0.9f), 0.08f, R(0.3f, 0.6f), -0.4f, 2.2f, 0.42f, Pale);
                for (int i = 0; i < 4; i++)
                    Add(new P { At = at, Speed = Vector3.up * R(1.5f, 5f) - back * R(1f, 6f) + Ball() * 2f, Life = R(0.1f, 0.3f), Size0 = 0.03f, Size1 = 0.015f, Rise = -9f, Drag = 1f, Alpha = 0.9f, Stretch = 0.02f, Cell = Chispa, Tone = 1f, Color = Color.white });
            }
            if (!mojado) return;
            for (int i = 0; i < 4; i++) Smoke(at, Vector3.up * R(1.5f, 3.2f) + Ball() * 0.8f, R(0.25f, 0.45f), 0.05f, 0.10f, -9.8f, 0.3f, 0.5f, Agua);
        }

        private static readonly Color Agua = new Color(0.72f, 0.77f, 0.82f);

        /// <summary>Gotas alrededor de quien mira, y las que revientan en el suelo cerca. Bajo techo no se ven caer encima.</summary>
        public void Lluvia(Vector3 eye, float dt, bool techo)
        {
            for (int i = Rate((techo ? 400f : 1700f) * share(), dt); i > 0 && count < Tope * 3 / 4; i--)
            {
                float a = R(0f, 6.2832f), r = techo ? R(7f, 20f) : Mathf.Lerp(1.5f, 15f, Mathf.Sqrt(R(0f, 1f)));
                Vector3 en = eye + new Vector3(Mathf.Cos(a) * r, R(0f, 7f), Mathf.Sin(a) * r);
                Smoke(en, new Vector3(1.4f, -17f, 0.6f), 0.42f, 0.028f, 0.028f, 0f, 0f, 0.6f, Agua);
                all[count - 1].Stretch = 0.028f;
            }
        }

        private static float share() { return Prefs.ParticleShare; }

        /// <summary>Polvo que levantan los pies al correr o las ruedas de un camión sobre tierra.</summary>
        public void Polvareda(Vector3 at, Vector3 speed, float perSecond, float size, float dt)
        {
            for (int i = Rate(perSecond, dt); i > 0 && count < Tope / 2; i--)
                Smoke(at + new Vector3(R(-0.3f, 0.3f), 0.08f, R(-0.3f, 0.3f)) * size, speed * 0.2f + new Vector3(R(-0.2f, 0.4f), R(0.2f, 0.6f), R(-0.2f, 0.2f)), R(0.7f, 1.6f) * Mathf.Sqrt(size), 0.25f * size, R(0.7f, 1.2f) * size, 0.1f, 1f, 0.22f, Dust);
        }

        /// <summary>Mecha de granada o estela del proyectil.</summary>
        public void Hilo(Vector3 at, float size)
        {
            Smoke(at, new Vector3(R(0f, 0.2f), R(0.2f, 0.5f), R(-0.1f, 0.1f)), R(0.7f, 1.2f), size, size * 3.5f, 0.1f, 0.4f, 0.35f, Pale);
        }

        // ---- movimiento y malla -------------------------------------------------

        public void Avanzar(float dt)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                P p = all[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    all[i] = all[--count];
                    continue;
                }
                p.Speed = p.Speed * Mathf.Exp(-p.Drag * dt);
                p.Speed.y += p.Rise * dt;
                p.At = p.At + p.Speed * dt;
                p.Turn += p.Spin * dt;
                all[i] = p;
            }
        }

        /// <summary>De blanco amarillento a naranja y a rojo oscuro según se enfría.</summary>
        private static Color Heat(float t, float tone)
        {
            Color hot = new Color(1.25f, 1.0f, 0.62f, 1f), mid = new Color(1.15f, 0.55f, 0.16f, 1f), cold = new Color(0.62f, 0.14f, 0.03f, 1f);
            Color c = t < 0.35f ? Color.Lerp(hot, mid, t / 0.35f) : Color.Lerp(mid, cold, (t - 0.35f) / 0.65f);
            return new Color(c.r * tone, c.g * tone, c.b * tone, 1f);
        }

        /// <summary>Rellena las dos mallas para una cámara. El humo va de lejos a cerca; el fuego solo suma luz y no lo necesita.</summary>
        public void Componer(Vector3 eye, Vector3 right, Vector3 up, Vector3 forward)
        {
            Humo.Quads = 0;
            Fuego.Quads = 0;
            int smokes = 0;
            for (int i = 0; i < count; i++)
            {
                if (all[i].Cell >= 4)
                {
                    Quad(Fuego, all[i], right, up, forward);
                    continue;
                }
                order[smokes] = i;
                depth[smokes++] = -Vector3.Dot(all[i].At - eye, forward);
            }
            System.Array.Sort(depth, order, 0, smokes);
            for (int i = 0; i < smokes; i++) Quad(Humo, all[order[i]], right, up, forward);
            Humo.Trim();
            Fuego.Trim();
        }

        private static void Quad(Lote lote, P p, Vector3 right, Vector3 up, Vector3 forward)
        {
            float t = p.Age / p.Life;
            bool fire = p.Cell >= 4;
            float size = Mathf.Lerp(p.Size0, p.Size1, fire ? t : Mathf.Sqrt(t)) * 0.5f;
            Vector3 u, v;
            if (p.Stretch > 0f)
            {
                // Chispa: alargada en la dirección en que vuela, vista desde la cámara.
                Vector3 along = p.Speed - forward * Vector3.Dot(p.Speed, forward);
                float fast = along.magnitude;
                along = fast > 0.01f ? along / fast : up;
                v = along * (size + fast * p.Stretch);
                u = Vector3.Cross(along, forward) * size;
            }
            else
            {
                float c = Mathf.Cos(p.Turn) * size, s = Mathf.Sin(p.Turn) * size;
                u = right * c + up * s;
                v = up * c - right * s;
            }
            Color color = fire ? Heat(p.Cell == Chispa ? t * 0.7f : t, p.Tone) : p.Color;
            // Aparece en un instante y se apaga al final; el humo tarda más en irse.
            color.a = p.Alpha * Mathf.Clamp01(t * (fire ? 25f : 12f) + (fire ? 0.5f : 0.1f)) * (fire ? 1f - t * t : Mathf.Pow(1f - t, 1.25f));
            int k = lote.Quads++ * 4;
            lote.Vertices[k] = p.At - u - v;
            lote.Vertices[k + 1] = p.At - u + v;
            lote.Vertices[k + 2] = p.At + u + v;
            lote.Vertices[k + 3] = p.At + u - v;
            float x0 = (p.Cell % Columnas) / (float)Columnas, y0 = (p.Cell / Columnas) / (float)Filas;
            float x1 = x0 + 1f / Columnas, y1 = y0 + 1f / Filas;
            lote.Uv[k] = new Vector2(x0, y0);
            lote.Uv[k + 1] = new Vector2(x0, y1);
            lote.Uv[k + 2] = new Vector2(x1, y1);
            lote.Uv[k + 3] = new Vector2(x1, y0);
            for (int i = 0; i < 4; i++) lote.Colors[k + i] = color;
        }

        // ---- textura ------------------------------------------------------------

        /// <summary>Píxeles del atlas, de abajo arriba como los pide Unity.</summary>
        public static Color[] Atlas()
        {
            int w = Celda * Columnas, h = Celda * Filas;
            Color[] px = new Color[w * h];
            for (int cell = 0; cell < Columnas * Filas; cell++)
            {
                int ox = cell % Columnas * Celda, oy = cell / Columnas * Celda;
                for (int j = 0; j < Celda; j++)
                    for (int i = 0; i < Celda; i++)
                    {
                        float x = (i + 0.5f) / Celda * 2f - 1f, y = (j + 0.5f) / Celda * 2f - 1f;
                        px[(oy + j) * w + ox + i] = cell == Chispa ? SparkPixel(x, y) : cell >= 4 ? FlamePixel(x, y, cell) : SmokePixel(x, y, cell);
                    }
            }
            return px;
        }

        private static Color SparkPixel(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(1.5f - r * 1.55f) * Mathf.Clamp01(1.5f - r * 1.55f));
        }

        private static Color SmokePixel(float x, float y, int seed)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float n = Fractal(x * 2.1f + seed * 17f, y * 2.1f + seed * 9f, seed);
            float a = Smooth((1.02f - r + (n - 0.5f) * 0.95f) / 0.8f) * Smooth((1f - r) / 0.2f);
            // Bultos: más claros por donde el ruido sube, más oscuros en los huecos.
            float lit = n - Fractal(x * 2.1f + seed * 17f + 0.16f, y * 2.1f + seed * 9f - 0.2f, seed);
            float g = Mathf.Clamp(0.78f + lit * 1.5f + (n - 0.5f) * 0.35f, 0.35f, 1.15f);
            return new Color(g, g, g, a * 0.92f);
        }

        private static Color FlamePixel(float x, float y, int seed)
        {
            // El ruido retuerce el dibujo: jirones en lugar de una bola borrosa.
            float wx = Fractal(x * 1.7f + seed * 5f, y * 1.7f, seed + 11) - 0.5f, wy = Fractal(x * 1.7f, y * 1.7f + seed * 5f, seed + 23) - 0.5f;
            float r = Mathf.Sqrt(x * x + y * y);
            float n = Fractal(x * 2.4f + wx * 3f + seed * 13f, y * 2.4f + wy * 3f, seed);
            float a = Smooth((0.95f - r + (n - 0.5f) * 1.7f) / 0.85f) * Smooth((1f - r) / 0.25f);
            a = Mathf.Pow(a, 1.35f);
            float hot = Smooth((a - 0.35f) / 0.6f);
            return new Color(1f, Mathf.Lerp(0.62f, 1f, hot), Mathf.Lerp(0.35f, 1f, hot), a);
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Fractal(float x, float y, int seed)
        {
            float sum = 0f, amount = 0.5f, total = 0f;
            for (int o = 0; o < 4; o++)
            {
                sum += Value(x, y, seed + o * 31) * amount;
                total += amount;
                amount *= 0.5f;
                x *= 2.03f;
                y *= 2.03f;
            }
            return sum / total;
        }

        private static float Value(float x, float y, int seed)
        {
            int xi = (int)System.Math.Floor(x), yi = (int)System.Math.Floor(y);
            float fx = Smooth(x - xi), fy = Smooth(y - yi);
            return Mathf.Lerp(Mathf.Lerp(Hash(xi, yi, seed), Hash(xi + 1, yi, seed), fx), Mathf.Lerp(Hash(xi, yi + 1, seed), Hash(xi + 1, yi + 1, seed), fx), fy);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
