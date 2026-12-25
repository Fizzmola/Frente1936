using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Campo y pueblo de los mapas de la galería: suelo pintado (tierra pisada en el casco, pasto con manchas fuera,
    /// parcelas con surcos), árboles de varias especies sin rejilla, matas, setos, hierba con flores y aperos junto a
    /// las casas. Todo es imagen: el núcleo no lo ve y nadie se cubre tras ello.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const float CampoEdge = 110f;
        private bool galeriaMap;
        private int campoW, campoH;
        private float[] campoTown;   // 0 campo, 1 casco: tierra pisada, sin hierba
        private bool[] campoStreet;  // firme de calle (con medio metro de orilla)
        private Material campoGround;

        /// <summary>Máscaras de 1 m del casco y de las calles, a partir de edificios, calles y sectores.</summary>
        private void CampoMasks(World world)
        {
            campoW = Mathf.CeilToInt((float)world.Width) + 1;
            campoH = Mathf.CeilToInt((float)world.Height) + 1;
            float[] raw = new float[campoW * campoH];
            campoStreet = new bool[campoW * campoH];
            System.Action<double, double, double, float> disk = (cx, cy, r, v) =>
            {
                int x0 = Mathf.Max(0, (int)(cx - r)), x1 = Mathf.Min(campoW - 1, (int)(cx + r) + 1);
                int y0 = Mathf.Max(0, (int)(cy - r)), y1 = Mathf.Min(campoH - 1, (int)(cy + r) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) raw[y * campoW + x] = Mathf.Max(raw[y * campoW + x], v);
            };
            foreach (Dressing d in session.Scenario.Dresses)
            {
                if (!d.Kind.StartsWith(GaleriaPrefix)) continue;
                for (int y = Mathf.Max(0, (int)d.Y0 - 3); y <= Mathf.Min(campoH - 1, (int)d.Y1 + 3); y++)
                    for (int x = Mathf.Max(0, (int)d.X0 - 3); x <= Mathf.Min(campoW - 1, (int)d.X1 + 3); x++)
                        raw[y * campoW + x] = 1f;
            }
            foreach (StreetSegment s in world.Streets)
            {
                double len = System.Math.Max(0.01, s.Length);
                int steps = Mathf.CeilToInt((float)(len / 0.5));
                for (int i = 0; i <= steps; i++)
                {
                    double t = i / (double)steps;
                    double x = s.Ax + (s.Bx - s.Ax) * t, y = s.Ay + (s.By - s.Ay) * t;
                    // Solo las calles con casas cerca hacen casco; los caminos de fuera siguen siendo campo.
                    disk(x, y, s.Width / 2.0 + 1.5, s.Kind == "path" ? 0.55f : 0.8f);
                    double r = s.Width / 2.0 + 0.5;
                    for (int yy = Mathf.Max(0, (int)(y - r)); yy <= Mathf.Min(campoH - 1, (int)(y + r) + 1); yy++)
                        for (int xx = Mathf.Max(0, (int)(x - r)); xx <= Mathf.Min(campoW - 1, (int)(x + r) + 1); xx++)
                            if ((xx - x) * (xx - x) + (yy - y) * (yy - y) <= r * r) campoStreet[yy * campoW + xx] = true;
                }
            }
            foreach (Sector q in world.Sectors) disk(q.X, q.Y, q.Radius + 2.0, 0.9f);
            // Difuminado en dos pasadas de caja (radio 4 m): el casco se funde con el campo.
            campoTown = Blur(Blur(raw, 4), 4);
        }

        private float[] Blur(float[] src, int r)
        {
            float[] tmp = new float[src.Length], dst = new float[src.Length];
            for (int y = 0; y < campoH; y++)
                for (int x = 0; x < campoW; x++)
                {
                    float sum = 0f; int n = 0;
                    for (int k = -r; k <= r; k++) { int xx = x + k; if (xx < 0 || xx >= campoW) continue; sum += src[y * campoW + xx]; n++; }
                    tmp[y * campoW + x] = sum / n;
                }
            for (int y = 0; y < campoH; y++)
                for (int x = 0; x < campoW; x++)
                {
                    float sum = 0f; int n = 0;
                    for (int k = -r; k <= r; k++) { int yy = y + k; if (yy < 0 || yy >= campoH) continue; sum += tmp[yy * campoW + x]; n++; }
                    dst[y * campoW + x] = sum / n;
                }
            return dst;
        }

        private float TownAt(double x, double y)
        {
            if (campoTown == null) return 0f;
            int ix = (int)x, iy = (int)y;
            if (ix < 0 || iy < 0 || ix >= campoW || iy >= campoH) return 0f;
            return campoTown[iy * campoW + ix];
        }

        private bool StreetAt(double x, double y)
        {
            if (campoStreet == null) return false;
            int ix = (int)x, iy = (int)y;
            if (ix < 0 || iy < 0 || ix >= campoW || iy >= campoH) return false;
            return campoStreet[iy * campoW + ix];
        }

        /// <summary>Suelo pintado en una textura que cubre el mapa y 110 m alrededor, con las uv de la malla del terreno.</summary>
        private Material CampoGround(Mesh terrain, World world)
        {
            CampoMasks(world);
            float spanX = (float)world.Width + CampoEdge * 2f, spanY = (float)world.Height + CampoEdge * 2f;
            Vector3[] vertices = terrain.vertices;
            Vector2[] uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                uv[i] = new Vector2((vertices[i].x + CampoEdge) / spanX, ((float)world.Height - vertices[i].z + CampoEdge) / spanY);
            terrain.uv = uv;
            if (campoGround != null) return campoGround;

            const int sizeX = 1024;
            int sizeY = Mathf.RoundToInt(sizeX * spanY / spanX);
            Color[] pixels = new Color[sizeX * sizeY];
            Color grassA = new Color(0.33f, 0.44f, 0.19f), grassB = new Color(0.46f, 0.52f, 0.25f);
            Color dry = new Color(0.60f, 0.56f, 0.34f), earth = new Color(0.53f, 0.44f, 0.31f), dust = new Color(0.63f, 0.56f, 0.43f);
            Color hillside = new Color(0.40f, 0.48f, 0.23f);
            List<Dressing> plots = session.Scenario.Dresses.FindAll(d =>
                d.Kind == "field" || d.Kind == "vines" || d.Kind == "olives" || d.Kind == "orchard" || d.Kind == "trees");
            for (int row = 0; row < sizeY; row++)
            {
                float y = (row + 0.5f) * spanY / sizeY - CampoEdge;
                for (int col = 0; col < sizeX; col++)
                {
                    float x = (col + 0.5f) * spanX / sizeX - CampoEdge;
                    float big = Mathf.PerlinNoise(13f + x * 0.018f, 71f + y * 0.018f);
                    float mid = Mathf.PerlinNoise(41f + x * 0.07f, 9f + y * 0.07f);
                    float fleck = Mathf.PerlinNoise(87f + x * 0.9f, 33f + y * 0.9f);
                    Color tone = Color.Lerp(grassA, grassB, big);
                    tone = Color.Lerp(tone, dry, Mathf.Clamp01((mid - 0.58f) * 2.2f) * 0.55f);
                    float outside = Mathf.Max(Mathf.Max(-x, x - (float)world.Width), Mathf.Max(-y, y - (float)world.Height));
                    if (outside > 0f)
                    {
                        tone = Color.Lerp(tone, hillside, Mathf.Clamp01(outside / 90f));
                        fleck = Mathf.Lerp(fleck, 0.5f, Mathf.Clamp01(outside / 100f));
                    }
                    else
                    {
                        float town = TownAt(x, y);
                        Color soil = Color.Lerp(earth, dust, mid);
                        tone = Color.Lerp(tone, soil, Mathf.Clamp01(town * 1.25f - 0.1f + (mid - 0.5f) * 0.3f));
                        foreach (Dressing d in plots)
                        {
                            float e = Mathf.Min(Mathf.Min(x - (float)d.X0, (float)d.X1 - x), Mathf.Min(y - (float)d.Y0, (float)d.Y1 - y));
                            if (e < -0.6f) continue;
                            float k = Mathf.Clamp01((e + 0.6f) / 1.2f);
                            Color c;
                            if (d.Kind == "field")
                            {
                                // Tres cereales según la parcela: verde, espigado y rastrojo, con surcos.
                                int v = Mathf.Abs((int)(d.X0 * 7 + d.Y0 * 13)) % 3;
                                c = v == 0 ? new Color(0.38f, 0.50f, 0.18f) : v == 1 ? new Color(0.72f, 0.63f, 0.32f) : new Color(0.62f, 0.52f, 0.33f);
                                c *= 0.92f + 0.08f * Mathf.Cos(y * Mathf.PI * 2f / 0.9f);
                            }
                            else if (d.Kind == "vines") c = new Color(0.50f, 0.40f, 0.27f) * (0.93f + 0.07f * Mathf.Cos(y * Mathf.PI * 2f / 2.2f));
                            else if (d.Kind == "trees") c = Color.Lerp(tone, new Color(0.27f, 0.36f, 0.16f), 0.6f);
                            else c = new Color(0.52f, 0.45f, 0.30f);
                            tone = Color.Lerp(tone, c, k);
                            break;
                        }
                    }
                    tone *= 0.9f + fleck * 0.2f;
                    tone.a = 1f;
                    pixels[row * sizeX + col] = tone;
                }
            }
            Texture2D texture = new Texture2D(sizeX, sizeY, TextureFormat.RGBA32, true);
            texture.name = "Comarca · casco, pasto y parcelas";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels(pixels);
            texture.Apply(true);
            campoGround = new Material(Base());
            campoGround.name = "Suelo de la comarca";
            campoGround.mainTexture = texture;
            return campoGround;
        }

        // ---- Árboles ----------------------------------------------------------------------------------------------
        private Material[] campoCrowns, campoOlive, campoPoplar;
        private Material campoTrunk, campoCypress, campoPine;

        private void CampoTreeMaterials()
        {
            if (campoTrunk != null) return;
            campoTrunk = De("corteza", new Color(0.31f, 0.24f, 0.17f));
            campoCypress = Paint(new Color(0.14f, 0.24f, 0.13f));
            campoPine = Paint(new Color(0.20f, 0.30f, 0.15f));
            campoCrowns = new[] { Paint(new Color(0.21f, 0.33f, 0.14f)), Paint(new Color(0.27f, 0.39f, 0.17f)), Paint(new Color(0.33f, 0.43f, 0.19f)) };
            campoOlive = new[] { Paint(new Color(0.42f, 0.48f, 0.33f)), Paint(new Color(0.37f, 0.44f, 0.30f)) };
            campoPoplar = new[] { Paint(new Color(0.36f, 0.48f, 0.20f)), Paint(new Color(0.42f, 0.52f, 0.22f)) };
        }

        /// <summary>
        /// Árbol de una especie: 0 encina o carrasca, 1 chopo, 2 ciprés, 3 pino piñonero, 4 olivo, 5 frutal.
        /// Cada uno con copa de varias piezas, tamaño, giro e inclinación al azar.
        /// </summary>
        private void CampoTree(Vector3 at, int kind, float s)
        {
            CampoTreeMaterials();
            Quaternion spin = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
            Quaternion lean = Quaternion.Euler(Rand(-5f, 5f), 0f, Rand(-5f, 5f));
            at.y -= 0.08f;
            switch (kind)
            {
                case 1:
                    Static(Shapes.Hex, at + Vector3.up * 1.5f * s, lean, new Vector3(0.3f, 3f, 0.3f) * s, campoTrunk);
                    Static(Shapes.Ico, at + Vector3.up * 5.2f * s, spin, new Vector3(2.2f, 7.5f, 2.2f) * s, campoPoplar[random.Next(campoPoplar.Length)]);
                    break;
                case 2:
                    // La copa acaba en punta por abajo: sin tronco parecía apoyado en ella.
                    Static(Shapes.Hex, at + Vector3.up * 0.8f * s, lean, new Vector3(0.34f, 1.6f, 0.34f) * s, campoTrunk);
                    Static(Shapes.Ico, at + Vector3.up * 4.2f * s, spin, new Vector3(1.5f, 7.8f, 1.5f) * s, campoCypress);
                    break;
                case 3:
                    Static(Shapes.Hex, at + Vector3.up * 2.8f * s, lean, new Vector3(0.38f, 5.6f, 0.38f) * s, campoTrunk);
                    Static(Shapes.Ico, at + Vector3.up * 6.2f * s, spin, new Vector3(5.6f, 1.9f, 5.2f) * s, campoPine);
                    Static(Shapes.Ico, at + spin * new Vector3(1.2f, 6.6f, 0.4f) * s, spin, new Vector3(3.2f, 1.4f, 3f) * s, campoPine);
                    break;
                case 4:
                    Static(Shapes.Hex, at + Vector3.up * 0.7f * s, Quaternion.Euler(Rand(-14f, 14f), 0f, Rand(-14f, 14f)), new Vector3(0.42f, 1.4f, 0.42f) * s, campoTrunk);
                    Material o = campoOlive[random.Next(campoOlive.Length)];
                    Static(Shapes.Ico, at + Vector3.up * 1.9f * s, spin, new Vector3(3.0f, 1.5f, 2.7f) * s, o);
                    Static(Shapes.Ico, at + spin * new Vector3(0.7f, 2.3f, -0.4f) * s, spin, new Vector3(1.9f, 1.1f, 1.8f) * s, o);
                    break;
                case 5:
                    Static(Shapes.Hex, at + Vector3.up * 0.8f * s, lean, new Vector3(0.24f, 1.6f, 0.24f) * s, campoTrunk);
                    Static(Shapes.Ico, at + Vector3.up * 2.2f * s, spin, new Vector3(2.4f, 1.9f, 2.4f) * s, campoCrowns[2]);
                    break;
                default:
                    Material c = campoCrowns[random.Next(campoCrowns.Length)];
                    Static(Shapes.Hex, at + Vector3.up * 1.1f * s, lean, new Vector3(0.45f, 2.2f, 0.45f) * s, campoTrunk);
                    Static(Shapes.Ico, at + Vector3.up * 3.0f * s, spin, new Vector3(4.0f, 2.8f, 3.7f) * s, c);
                    Static(Shapes.Ico, at + spin * new Vector3(1.1f, 3.5f, 0.5f) * s, spin, new Vector3(2.4f, 2.0f, 2.3f) * s, c);
                    Static(Shapes.Ico, at + spin * new Vector3(-0.9f, 3.7f, -0.6f) * s, spin, new Vector3(2.2f, 1.8f, 2.1f) * s, c);
                    break;
            }
        }

        /// <summary>Arboleda sin rejilla: copas repartidas al azar, sobre todo encinas, con algún ciprés o pino.</summary>
        private void CampoGrove(World world, Dressing d)
        {
            float area = (float)((d.X1 - d.X0) * (d.Y1 - d.Y0));
            int n = Mathf.Max(1, Mathf.RoundToInt(area / Rand(14f, 22f)));
            for (int i = 0; i < n; i++)
            {
                double x = d.X0 + random.NextDouble() * (d.X1 - d.X0), y = d.Y0 + random.NextDouble() * (d.Y1 - d.Y0);
                if (world.Collides(x, y) || StreetAt(x, y)) continue;
                float r = (float)random.NextDouble();
                CampoTree(session.ToWorld(x, y), r < 0.7f ? 0 : r < 0.82f ? 2 : r < 0.92f ? 3 : 1, Rand(0.75f, 1.3f));
            }
        }

        /// <summary>Olivar, frutal o viña en hileras con algo de desorden; el cereal, en surcos verdes o dorados.</summary>
        private void CampoFarmland(World world, Dressing d)
        {
            if (d.Kind == "olives" || d.Kind == "orchard")
            {
                for (double x = d.X0 + 3.0; x < d.X1 - 1.0; x += 6.5)
                    for (double y = d.Y0 + 3.0; y < d.Y1 - 1.0; y += 6.5)
                    {
                        if (random.NextDouble() < 0.12) continue;
                        double px = x + Rand(-0.8f, 0.8f), py = y + Rand(-0.8f, 0.8f);
                        if (world.Collides(px, py) || StreetAt(px, py)) continue;
                        CampoTree(session.ToWorld(px, py), d.Kind == "olives" ? 4 : 5, Rand(0.75f, 1.15f));
                    }
                return;
            }
            if (d.Kind == "vines")
            {
                Material vine = Paint(new Color(0.28f, 0.38f, 0.15f));
                for (double y = d.Y0 + 1.1; y < d.Y1; y += 2.2)
                    for (double x = d.X0 + 0.8; x < d.X1; x += 1.6)
                    {
                        if (world.Collides(x, y) || StreetAt(x, y)) continue;
                        Static(Shapes.Ico, session.ToWorld(x, y) + Vector3.up * 0.35f, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(Rand(0.8f, 1.1f), Rand(0.6f, 0.8f), Rand(0.7f, 1f)), vine);
                    }
                return;
            }
            // Cereal: hileras de 4 m que siguen el suelo; en el rastrojo, solo algún haz suelto.
            int v = Mathf.Abs((int)(d.X0 * 7 + d.Y0 * 13)) % 3;
            Material crop = Paint(v == 0 ? new Color(0.34f, 0.47f, 0.16f) : v == 1 ? new Color(0.78f, 0.67f, 0.33f) : new Color(0.70f, 0.60f, 0.36f));
            if (v == 2)
            {
                for (int i = 0; i < (int)((d.X1 - d.X0) * (d.Y1 - d.Y0) / 30); i++)
                {
                    double x = d.X0 + random.NextDouble() * (d.X1 - d.X0), y = d.Y0 + random.NextDouble() * (d.Y1 - d.Y0);
                    Static(Shapes.Cube, session.ToWorld(x, y) + Vector3.up * 0.3f, Quaternion.Euler(0f, Rand(0f, 180f), 0f), new Vector3(1.1f, 0.6f, 0.7f), crop);
                }
                return;
            }
            for (double y = d.Y0 + 0.45; y < d.Y1; y += 0.9)
                for (double x = d.X0; x < d.X1 - 0.5; x += 4.0)
                {
                    double x1 = System.Math.Min(d.X1, x + 4.0);
                    Vector3 c = session.ToWorld((x + x1) / 2.0, y);
                    Static(Shapes.Cube, c + Vector3.up * 0.22f, Quaternion.identity, new Vector3((float)(x1 - x), 0.44f, 0.5f), crop);
                }
        }

        // ---- Matas, hierba, setos y aperos --------------------------------------------------------------------------
        /// <summary>
        /// Hierba verde con flores en el campo, matas al pie de las fachadas y en las lindes de las parcelas, árboles en
        /// los caminos de fuera del casco y aperos de labranza junto a las casas.
        /// </summary>
        private void CampoGreenery(World world)
        {
            CampoTreeMaterials();
            Material[] blades = { Paint(new Color(0.30f, 0.42f, 0.16f)), Paint(new Color(0.40f, 0.50f, 0.20f)), Paint(new Color(0.55f, 0.55f, 0.27f)) };
            Material[] flowers = { Paint(new Color(0.92f, 0.82f, 0.22f)), Paint(new Color(0.93f, 0.92f, 0.86f)), Paint(new Color(0.78f, 0.17f, 0.12f)), Paint(new Color(0.62f, 0.45f, 0.78f)) };
            Material[] bushes = { Paint(new Color(0.25f, 0.36f, 0.15f)), Paint(new Color(0.32f, 0.42f, 0.18f)), Paint(new Color(0.42f, 0.45f, 0.24f)) };
            // Hierba: más tupida lejos del casco.
            for (int i = 0; i < 14000; i++)
            {
                double x = random.NextDouble() * world.Width, y = random.NextDouble() * world.Height;
                float town = TownAt(x, y);
                if (random.NextDouble() < town * 0.9 || world.Collides(x, y) || StreetAt(x, y)) continue;
                Vector3 at = session.ToWorld(x, y);
                Material m = blades[random.Next(blades.Length)];
                for (int k = 0; k < 4; k++)
                    Static(Shapes.Cube, at + new Vector3(Rand(-0.12f, 0.12f), 0.16f, Rand(-0.12f, 0.12f)), Quaternion.Euler(Rand(-25f, 25f), Rand(0f, 180f), Rand(-25f, 25f)), new Vector3(0.04f, Rand(0.25f, 0.45f), 0.01f), m);
                if (town < 0.3f && random.NextDouble() < 0.18)
                    Static(Shapes.Cube, at + new Vector3(0f, 0.36f, 0f), Quaternion.Euler(0f, Rand(0f, 90f), 0f), new Vector3(0.09f, 0.05f, 0.09f), flowers[random.Next(flowers.Length)]);
            }
            // Matas sueltas por el campo.
            for (int i = 0; i < 1600; i++)
            {
                double x = random.NextDouble() * world.Width, y = random.NextDouble() * world.Height;
                if (TownAt(x, y) > 0.6f || world.Collides(x, y) || StreetAt(x, y)) continue;
                Bush(session.ToWorld(x, y), bushes[random.Next(bushes.Length)], Rand(0.6f, 1.4f));
            }
            // Setos en las lindes de las parcelas, con huecos.
            foreach (Dressing d in session.Scenario.Dresses)
            {
                if (d.Kind != "field" && d.Kind != "vines" && d.Kind != "olives" && d.Kind != "orchard") continue;
                for (int side = 0; side < 4; side++)
                {
                    if (random.NextDouble() < 0.45) continue;
                    bool alongX = side < 2;
                    double fixedC = side == 0 ? d.Y0 - 0.8 : side == 1 ? d.Y1 + 0.8 : side == 2 ? d.X0 - 0.8 : d.X1 + 0.8;
                    double from = alongX ? d.X0 : d.Y0, to = alongX ? d.X1 : d.Y1;
                    for (double t = from; t < to; t += Rand(1.2f, 2.2f))
                    {
                        if (random.NextDouble() < 0.15) continue;
                        double x = alongX ? t : fixedC, y = alongX ? fixedC : t;
                        if (world.Collides(x, y) || StreetAt(x, y)) continue;
                        if (random.NextDouble() < 0.07) CampoTree(session.ToWorld(x, y), random.NextDouble() < 0.5 ? 0 : 1, Rand(0.8f, 1.2f));
                        else Bush(session.ToWorld(x, y), bushes[random.Next(bushes.Length)], Rand(0.9f, 1.5f));
                    }
                }
            }
            // Árboles a los lados de los caminos de fuera del casco.
            foreach (StreetSegment s in world.Streets)
            {
                double len = s.Length;
                if (len < 4) continue;
                double dx = (s.Bx - s.Ax) / len, dy = (s.By - s.Ay) / len;
                for (double t = 3.0; t < len - 2.0; t += Rand(7f, 12f))
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double off = s.Width / 2.0 + Rand(2.2f, 3.5f);
                        double x = s.Ax + dx * t - dy * off * side, y = s.Ay + dy * t + dx * off * side;
                        if (TownAt(x, y) > 0.45f || random.NextDouble() < 0.35 || world.Collides(x, y) || StreetAt(x, y)) continue;
                        CampoTree(session.ToWorld(x, y), s.Kind == "road" ? 1 : random.NextDouble() < 0.6 ? 0 : 4, Rand(0.85f, 1.2f));
                    }
            }
            CampoPorches(world, bushes);
        }

        private void Bush(Vector3 at, Material m, float s)
        {
            Quaternion spin = Quaternion.Euler(0f, Rand(0f, 360f), 0f);
            Static(Shapes.Ico, at + Vector3.up * 0.35f * s, spin, new Vector3(1.3f, 0.9f, 1.1f) * s, m);
            Static(Shapes.Ico, at + spin * new Vector3(0.5f, 0.3f, 0.2f) * s, spin, new Vector3(0.8f, 0.6f, 0.8f) * s, m);
        }

        /// <summary>
        /// Al pie de las casas: macetas y matas contra la fachada, leña apilada, toneles, balas de paja y algún carro.
        /// Se coloca a 0,9 m del modelo y nunca sobre una calle.
        /// </summary>
        private void CampoPorches(World world, Material[] bushes)
        {
            Material wood = Paint(new Color(0.42f, 0.30f, 0.19f)), log = Paint(new Color(0.48f, 0.36f, 0.24f)), bark = Paint(new Color(0.33f, 0.25f, 0.17f));
            Material hoop = Paint(new Color(0.22f, 0.21f, 0.2f)), straw = Paint(new Color(0.80f, 0.70f, 0.38f)), pot = Paint(new Color(0.62f, 0.33f, 0.19f));
            Material geranium = Paint(new Color(0.80f, 0.16f, 0.14f));
            foreach (Dressing d in session.Scenario.Dresses)
            {
                if (!d.Kind.StartsWith(GaleriaPrefix)) continue;
                int count = random.Next(2, 7);
                for (int i = 0; i < count; i++)
                {
                    int side = random.Next(4);
                    bool alongX = side < 2;
                    double t = alongX ? d.X0 + 0.8 + random.NextDouble() * System.Math.Max(0.1, d.X1 - d.X0 - 1.6)
                                      : d.Y0 + 0.8 + random.NextDouble() * System.Math.Max(0.1, d.Y1 - d.Y0 - 1.6);
                    double x = alongX ? t : (side == 2 ? d.X0 - 0.9 : d.X1 + 0.9);
                    double y = alongX ? (side == 0 ? d.Y0 - 0.9 : d.Y1 + 0.9) : t;
                    if (world.Collides(x, y) || StreetAt(x, y) || StreetAt(x + 0.6, y) || StreetAt(x - 0.6, y) || StreetAt(x, y + 0.6) || StreetAt(x, y - 0.6)) continue;
                    Vector3 at = session.ToWorld(x, y);
                    Quaternion face = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
                    float r = (float)random.NextDouble();
                    if (r < 0.3f)
                    {
                        Bush(at, bushes[random.Next(bushes.Length)], Rand(0.6f, 1.0f));
                    }
                    else if (r < 0.48f)
                    {
                        for (int k = -1; k <= 1; k++)
                        {
                            Vector3 p = at + face * new Vector3(k * 0.45f, 0f, 0f);
                            Static(Shapes.Hex, p + Vector3.up * 0.17f, Quaternion.identity, new Vector3(0.3f, 0.34f, 0.3f), pot);
                            Static(Shapes.Ico, p + Vector3.up * 0.42f, Quaternion.identity, new Vector3(0.36f, 0.26f, 0.36f), k == 0 ? geranium : bushes[0]);
                        }
                    }
                    else if (r < 0.66f)
                    {
                        // Leña: troncos tumbados en tres hileras.
                        for (int row = 0; row < 3; row++)
                            for (int k = 0; k < 4 - row; k++)
                                Static(Shapes.Hex, at + face * new Vector3(-0.6f + k * 0.34f + row * 0.17f, 0.15f + row * 0.27f, 0f), face * Quaternion.Euler(90f, 0f, 0f), new Vector3(0.28f, 1.1f, 0.28f), k % 2 == 0 ? log : bark);
                    }
                    else if (r < 0.8f)
                    {
                        for (int k = 0; k < 2; k++)
                        {
                            Vector3 p = at + face * new Vector3(k * 0.7f - 0.35f, 0f, 0f);
                            Static(Shapes.Hex, p + Vector3.up * 0.45f, Quaternion.identity, new Vector3(0.6f, 0.9f, 0.6f), wood);
                            Static(Shapes.Hex, p + Vector3.up * 0.2f, Quaternion.identity, new Vector3(0.63f, 0.05f, 0.63f), hoop);
                            Static(Shapes.Hex, p + Vector3.up * 0.7f, Quaternion.identity, new Vector3(0.63f, 0.05f, 0.63f), hoop);
                        }
                    }
                    else if (r < 0.93f)
                    {
                        Static(Shapes.Cube, at + Vector3.up * 0.3f, face * Quaternion.Euler(0f, Rand(-10f, 10f), 0f), new Vector3(1.1f, 0.6f, 0.6f), straw);
                        if (random.NextDouble() < 0.5) Static(Shapes.Cube, at + Vector3.up * 0.9f, face * Quaternion.Euler(0f, Rand(-20f, 20f), 0f), new Vector3(1.1f, 0.6f, 0.6f), straw);
                    }
                    else
                    {
                        // Carro de varas sin mulas, con las varas apoyadas en el suelo.
                        Static(Shapes.Cube, at + Vector3.up * 0.75f, face, new Vector3(2.0f, 0.12f, 1.2f), wood);
                        Static(Shapes.Cube, at + face * new Vector3(0f, 0.95f, 0.58f), face, new Vector3(2.0f, 0.35f, 0.06f), wood);
                        Static(Shapes.Cube, at + face * new Vector3(0f, 0.95f, -0.58f), face, new Vector3(2.0f, 0.35f, 0.06f), wood);
                        for (int k = -1; k <= 1; k += 2)
                            Static(Shapes.Disc, at + face * new Vector3(0f, 0.55f, k * 0.68f), face * Quaternion.Euler(90f, 0f, 0f), new Vector3(1.1f, 0.08f, 1.1f), bark);
                        Static(Shapes.Cube, at + face * new Vector3(1.8f, 0.4f, 0.4f), face * Quaternion.Euler(0f, 0f, 22f), new Vector3(1.8f, 0.07f, 0.07f), wood);
                        Static(Shapes.Cube, at + face * new Vector3(1.8f, 0.4f, -0.4f), face * Quaternion.Euler(0f, 0f, 22f), new Vector3(1.8f, 0.07f, 0.07f), wood);
                    }
                }
            }
        }

        /// <summary>Tapia de corral: zócalo de piedra, tapial de tierra y albardilla de teja. Para los muros finos del mapa.</summary>
        private void CampoTapia(Obstacle o)
        {
            if (campoTapiaBody == null)
            {
                campoTapiaBody = Paint(new Color(0.66f, 0.55f, 0.40f));
                campoTapiaCap = Paint(new Color(0.62f, 0.34f, 0.22f));
            }
            float h = (float)(o.Tall ? 2.0 : FlatRange.LowCoverHeight);
            Static(Shapes.Footprint(session.Sim.World, o.X0, o.Y0, o.X1, o.Y1, -0.3f, 0.45f), Vector3.zero, Quaternion.identity, Vector3.one, stone);
            Static(Shapes.Footprint(session.Sim.World, o.X0, o.Y0, o.X1, o.Y1, 0.45f, h), Vector3.zero, Quaternion.identity, Vector3.one, campoTapiaBody);
            Static(Shapes.Footprint(session.Sim.World, o.X0 - 0.07, o.Y0 - 0.07, o.X1 + 0.07, o.Y1 + 0.07, h, h + 0.12f), Vector3.zero, Quaternion.identity, Vector3.one, campoTapiaCap);
        }

        private Material campoTapiaBody, campoTapiaCap;
    }
}
