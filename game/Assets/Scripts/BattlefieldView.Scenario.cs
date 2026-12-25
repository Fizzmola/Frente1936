using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Revisión 6: agua, vías y atrezo declarado en el escenario. Los obstáculos y la altura
    /// pertenecen al núcleo; este archivo solo traduce los datos a geometría low-poly.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private Material waterMaterial;
        private Material metalMaterial;

        private void ScenarioDressing(World world)
        {
            metalMaterial = metalMaterial ?? Paint(new Color(0.16f, 0.17f, 0.15f));
            foreach (Dressing d in session.Scenario.Dresses)
            {
                for (int copy = 0; copy < (session.Scenario.Mirror ? 2 : 1); copy++)
                {
                    Dressing item = copy == 0 ? d : new Dressing(d.Kind, world.Width - d.X1, world.Height - d.Y1, world.Width - d.X0, world.Height - d.Y0, d.Turn + 180.0);
                    DrawDressing(world, item);
                }
            }
        }

        private Material WaterMaterial()
        {
            if (waterMaterial == null)
            {
                waterMaterial = Textured("Agua del río", new Color(0.16f, 0.30f, 0.33f), new Color(0.26f, 0.43f, 0.44f), 2.5f, 0.01f, 113);
                waterMaterial.SetFloat("_Glossiness", 0.65f);
            }
            return waterMaterial;
        }

        private void Water(Obstacle water, bool irrigationChannel)
        {
            WaterMaterial();
            // Los bordes de cada rectángulo bloqueante son también los bordes de la superficie visible.
            Vector3 center = session.ToWorld((water.X0 + water.X1) / 2.0, (water.Y0 + water.Y1) / 2.0);
            center.y += irrigationChannel ? 0.006f : -0.85f;
            Static(Shapes.Cube, center, Quaternion.identity, new Vector3((float)(water.X1 - water.X0), 0.035f, (float)(water.Y1 - water.Y0)), waterMaterial);
            if (!irrigationChannel) return;
            Material bank = De("tierra", new Color(0.52f, 0.47f, 0.34f));
            const double width = 0.28;
            Slab(water.X0, water.Y0, water.X1, water.Y0 + width, -0.025f, 0.085f, bank);
            Slab(water.X0, water.Y1 - width, water.X1, water.Y1, -0.025f, 0.085f, bank);
        }

        private bool DressingAt(double x, double y, string kind)
        {
            foreach (Dressing d in session.Scenario.Dresses)
                if (d.Kind == kind && d.X0 == x && d.Y0 == y) return true;
            return false;
        }

        private bool SolidDressingAt(double x, double y)
        {
            foreach (Dressing d in session.Scenario.Dresses)
                if (System.Array.IndexOf(Scenario.SolidDress, d.Kind) >= 0 && d.X0 == x && d.Y0 == y) return true;
            return false;
        }

        private void DrawDressing(World world, Dressing d)
        {
            double cx = (d.X0 + d.X1) / 2.0, cy = (d.Y0 + d.Y1) / 2.0;
            float sx = (float)(d.X1 - d.X0), sz = (float)(d.Y1 - d.Y0);
            Quaternion turn = Quaternion.Euler(0f, (float)d.Turn, 0f);
            if (Scenario.IsBridge(d.Kind))
            {
                Bridge(world, d);
                return;
            }
            if (IsWaterwork(d.Kind))
            {
                Waterwork(d);
                return;
            }
            // P3: la fuente y la utilería se colocan aquí; las casas, en el bucle de casas (AragoneseHouse).
            if (IsAragoneseKind(d.Kind))
            {
                if (!IsAragoneseBuilding(d.Kind)) PlaceAragonese(d);
                return;
            }
            // La Vega dibuja su pozo y sus bancales junto a las otras piezas de la Plaza y la Huerta.
            if (vegaPalette && (d.Kind == "well" || d.Kind == "beds")) return;
            if (IsFlatRangeKind(d.Kind))
            {
                FlatRangePiece(d);
                return;
            }
            if (d.Kind == "steps")
            {
                // Escalones visuales estrechos para el atajo peatonal. La rejilla del núcleo
                // impide el paso de camiones aquí; el suelo no gana altura de colisión.
                // Un peldaño cada 0,45 m con su mamperlán: desde arriba se lee como escalera, no como rampa.
                int count = Mathf.Max(2, Mathf.RoundToInt(sz / 0.45f));
                for (int step = 0; step < count; step++)
                {
                    double y = d.Y0 + (step + 0.5) * sz / count;
                    Static(Shapes.Footprint(world, d.X0, y - 0.14, d.X1, y + 0.14, 0.02f, 0.14f), Vector3.zero, Quaternion.identity, Vector3.one, stone);
                }
                return;
            }
            if (d.Kind == "rails")
            {
                Rails(world, d);
                return;
            }
            if (d.Kind == "road" || d.Kind == "path" || d.Kind == "plaza")
            {
                Material surface = d.Kind == "plaza" ? square : road;
                Material verge = De("tierra", new Color(0.46f, 0.38f, 0.27f));
                Street(d.X0, cy, d.X1, cy, sz, surface, verge);
                return;
            }
            if (d.Kind == "platform")
            {
                Static(Shapes.Cube, session.ToWorld(cx, cy) + Vector3.up * 0.35f, turn, new Vector3(sx, 0.7f, sz), stone);
                return;
            }
            if (galeriaMap && (d.Kind == "field" || d.Kind == "vines" || d.Kind == "olives" || d.Kind == "orchard"))
            {
                CampoFarmland(world, d);
                return;
            }
            if (galeriaMap && d.Kind == "trees")
            {
                CampoGrove(world, d);
                return;
            }
            if (d.Kind == "field" || d.Kind == "vines" || d.Kind == "beds" || d.Kind == "olives" || d.Kind == "orchard")
            {
                Farmland(world, d);
                return;
            }
            if (d.Kind == "rocks")
            {
                Rocks(world, d);
                return;
            }
            if (d.Kind == "trees")
            {
                Trees(world, d);
                return;
            }
            if (d.Kind == "chapel" || (d.Kind == "ruin" && LandmarkAt(cx, cy) == "Iglesia"))
            {
                Church(session.ToWorld(cx, cy), sx, sz);
                return;
            }
            if (d.Kind == "tall")
            {
                // El muro de la planta ya dibuja la casa: su acabado especial solo añade detalle.
                return;
            }
            SolidDressing(world, d);
        }

        private void Bridge(World world, Dressing d)
        {
            double cx = (d.X0 + d.X1) / 2.0, cy = (d.Y0 + d.Y1) / 2.0;
            float sx = (float)(d.X1 - d.X0), sz = (float)(d.Y1 - d.Y0);
            float deck = d.Kind == "bridge" ? 0.28f : 0.18f;
            // Se toma el nivel máximo de las orillas, no el del centro del río.
            double top = 0.0;
            for (double y = d.Y0; y <= d.Y1 + 0.001; y += (d.Y1 - d.Y0))
                for (double x = d.X0; x <= d.X1 + 0.001; x += (d.X1 - d.X0))
                    top = System.Math.Max(top, world.Ground(x, y));
            Vector3 center = session.ToWorld(cx, cy);
            center.y = (float)top;
            Material surface = d.Kind == "bridge" ? stone : wood;
            Static(Shapes.Cube, center + Vector3.up * (deck / 2f), Quaternion.identity, new Vector3(sx, deck, sz), surface);
            if (d.Kind == "railbridge")
            {
                Rails(world, new Dressing("rails", d.X0, d.Y0, d.X1, d.Y1, 0.0));
            }
            else
            {
                // Barandilla visual de 0,9 m; no es un muro del núcleo ni cambia las rutas.
                for (int side = -1; side <= 1; side += 2)
                {
                    Static(Shapes.Cube, center + new Vector3(side * (sx / 2f - 0.1f), deck + 0.42f, 0f), Quaternion.identity, new Vector3(0.16f, 0.84f, sz), surface);
                    for (float z = -sz / 2f + 0.5f; z < sz / 2f; z += 2.4f)
                        Static(Shapes.Cube, center + new Vector3(side * (sx / 2f - 0.1f), deck + 0.45f, z), Quaternion.identity, new Vector3(0.22f, 0.9f, 0.22f), surface);
                }
            }
            if (d.Kind != "bridge") return;
            // Dos pilares en las orillas, dejando el tablero a nivel del terreno.
            for (int end = -1; end <= 1; end += 2)
                Static(Shapes.Cube, center + new Vector3(0f, -0.4f, end * (sz / 2f - 1.4f)), Quaternion.identity, new Vector3(sx - 1.0f, 1.2f, 1.5f), stone);
        }

        private void Rails(World world, Dressing d)
        {
            double cx = (d.X0 + d.X1) / 2.0, cy = (d.Y0 + d.Y1) / 2.0;
            float sx = (float)(d.X1 - d.X0), sz = (float)(d.Y1 - d.Y0);
            float deck = d.Kind == "railbridge" ? 0.23f : 0.04f;
            for (double y = d.Y0 + 0.5; y < d.Y1; y += 1.4)
            {
                Vector3 c = session.ToWorld(cx, y) + Vector3.up * deck;
                Static(Shapes.Cube, c, Quaternion.identity, new Vector3(sx + 0.8f, 0.12f, 0.22f), wood);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (double y = d.Y0; y < d.Y1 - 0.01; y += 2.0)
                {
                    double y1 = System.Math.Min(d.Y1, y + 2.0);
                    Vector3 c = session.ToWorld(cx + side * 0.76f, (y + y1) / 2.0) + Vector3.up * (deck + 0.11f);
                    Static(Shapes.Cube, c, Quaternion.identity, new Vector3(0.09f, 0.10f, (float)(y1 - y) + 0.04f), metalMaterial);
                }
            }
        }

        private void Farmland(World world, Dressing d)
        {
            double cx = (d.X0 + d.X1) / 2.0, cy = (d.Y0 + d.Y1) / 2.0;
            Material soil = De("tierra", d.Kind == "field" ? new Color(0.48f, 0.35f, 0.18f) : new Color(0.35f, 0.29f, 0.18f));
            Material crop = Paint(d.Kind == "vines" ? new Color(0.28f, 0.37f, 0.17f) : new Color(0.49f, 0.53f, 0.25f));
            if (world.Mesas.Length == 0)
            {
                Static(Shapes.Cube, session.ToWorld(cx, cy) + Vector3.up * 0.025f, Quaternion.identity,
                    new Vector3((float)(d.X1 - d.X0), 0.04f, (float)(d.Y1 - d.Y0)), soil);
            }
            else
            {
                Static(Shapes.Ribbon(world, d.X0, cy, d.X1, cy, (float)(d.Y1 - d.Y0), 0.025f), Vector3.zero, Quaternion.identity, Vector3.one, soil);
            }
            if (d.Kind == "olives" || d.Kind == "orchard")
            {
                for (double x = d.X0 + 3.0; x < d.X1 - 1.0; x += 7.0)
                    for (double y = d.Y0 + 3.0; y < d.Y1 - 1.0; y += 7.0)
                    {
                        if (world.Collides(x, y)) continue;
                        Vector3 at = session.ToWorld(x, y);
                        Static(Shapes.Hex, at + Vector3.up * 0.85f, Quaternion.identity, new Vector3(0.25f, 1.7f, 0.25f), wood);
                        Static(Shapes.Ico, at + Vector3.up * 2.0f, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(2.6f, 1.8f, 2.6f), leaves);
                    }
                return;
            }
            for (double x = d.X0 + 1.0; x < d.X1; x += 2.2)
            {
                for (double y = d.Y0 + 1.0; y < d.Y1; y += 2.2)
                {
                    if (world.Collides(x, y)) continue;
                    Static(Shapes.Cube, session.ToWorld(x, y) + Vector3.up * 0.12f, Quaternion.identity, new Vector3(0.55f, 0.20f, 1.3f), crop);
                }
            }
        }

        private void Rocks(World world, Dressing d)
        {
            for (double x = d.X0; x < d.X1; x += 1.4)
                for (double y = d.Y0; y < d.Y1; y += 1.4)
                {
                    float r = Rand(0.5f, 1.1f);
                    Static(Shapes.Ico, session.ToWorld(x, y) + Vector3.up * (r * 0.3f), Quaternion.Euler(Rand(0f, 40f), Rand(0f, 360f), 0f), new Vector3(r * 1.3f, r * 0.65f, r), stone);
                }
        }

        private void Trees(World world, Dressing d)
        {
            for (double x = d.X0 + 2.0; x < d.X1; x += 5.0)
                for (double y = d.Y0 + 2.0; y < d.Y1; y += 5.0)
                {
                    Vector3 at = session.ToWorld(x, y);
                    Static(Shapes.Hex, at + Vector3.up * 1.6f, Quaternion.identity, new Vector3(0.35f, 3.2f, 0.35f), wood);
                    Static(Shapes.Ico, at + Vector3.up * 3.8f, Quaternion.identity, new Vector3(3.2f, 3.1f, 3.2f), leaves);
                }
        }

        private void SolidDressing(World world, Dressing d)
        {
            double cx = (d.X0 + d.X1) / 2.0, cy = (d.Y0 + d.Y1) / 2.0;
            float sx = (float)(d.X1 - d.X0), sz = (float)(d.Y1 - d.Y0);
            Vector3 at = session.ToWorld(cx, cy);
            if (d.Kind == "wagon" || d.Kind == "locomotive")
            {
                Material paint = Paint(d.Kind == "locomotive" ? new Color(0.16f, 0.19f, 0.17f) : new Color(0.29f, 0.22f, 0.15f));
                Static(Shapes.Cube, at + Vector3.up * 1.1f, Quaternion.identity, new Vector3(sx, 1.6f, sz), paint);
                Static(Shapes.Cube, at + Vector3.up * 1.98f, Quaternion.identity, new Vector3(sx + 0.1f, 0.18f, sz + 0.1f), metalMaterial);
                for (int side = -1; side <= 1; side += 2)
                    for (int end = -1; end <= 1; end += 2)
                        Static(Shapes.Disc, at + new Vector3(end * (sx / 2f - 1.3f), 0.40f, side * (sz / 2f + 0.05f)), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.8f, 0.14f, 0.8f), metalMaterial);
                return;
            }
            if (d.Kind == "crates" || d.Kind == "machinery")
            {
                WoodenCrate(root.transform, at, new Vector3(sx, System.Math.Min(sz, 1.3f), sz));
                return;
            }
            if (d.Kind == "tank")
            {
                Static(Shapes.Hex, at + Vector3.up * 1.6f, Quaternion.identity, new Vector3(sx, 3.2f, sz), metalMaterial);
                return;
            }
            if (d.Kind == "well")
            {
                Static(Shapes.Hex, at + Vector3.up * 0.45f, Quaternion.identity, new Vector3(sx, 0.9f, sz), stone);
                Static(Shapes.Cube, at + Vector3.up * 1.5f, Quaternion.identity, new Vector3(sx * 0.9f, 0.12f, sz * 0.9f), tiles);
                return;
            }
            if (d.Kind == "tower" || d.Kind == "chimney")
            {
                float height = d.Kind == "tower" ? 12f : 9f;
                Static(Shapes.Cube, at + Vector3.up * (height / 2f), Quaternion.identity, new Vector3(sx, height, sz), stone);
                Static(Shapes.Prism, at + Vector3.up * height, Quaternion.identity, new Vector3(sx + 0.5f, 1.5f, sz + 0.5f), tiles);
                return;
            }
            if (d.Kind == "citywall" || d.Kind == "castle")
            {
                Static(Shapes.Cube, at + Vector3.up * 1.8f, Quaternion.identity, new Vector3(sx, 3.6f, sz), stone);
                return;
            }
            if (d.Kind == "tent")
            {
                Static(Shapes.Prism, at, Quaternion.Euler(0f, 90f, 0f), new Vector3(sz, 2.3f, sx), burlap);
                return;
            }
            if (d.Kind == "stable" || d.Kind == "warehouse" || d.Kind == "station" || d.Kind == "factory" || d.Kind == "sawmill" || d.Kind == "watermill" || d.Kind == "workshop")
            {
                float height = d.Kind == "factory" ? 7.0f : d.Kind == "station" ? 4.5f : 4.0f;
                Static(Shapes.Cube, at + Vector3.up * (height / 2f), Quaternion.identity, new Vector3(sx, height, sz), d.Kind == "factory" ? stone : plaster);
                Roof(at + Vector3.up * height, sx, sz);
                if (d.Kind == "factory" || d.Kind == "sawmill")
                    Static(Shapes.Cube, at + new Vector3(-sx * 0.3f, 1.1f, -sz / 2f - 0.03f), Quaternion.identity, new Vector3(2.6f, 2.2f, 0.08f), wood);
                return;
            }
            if (d.Kind == "mill")
            {
                Static(Shapes.Hex, at + Vector3.up * 3.0f, Quaternion.identity, new Vector3(sx, 6.0f, sz), plaster);
                Static(Shapes.Prism, at + Vector3.up * 6.0f, Quaternion.identity, new Vector3(sx + 0.3f, 2.0f, sz + 0.3f), tiles);
                return;
            }
            // hospital y ruin conservan la huella del núcleo, con un acabado propio simple.
            if (d.Kind == "hospital") Building(FindBody(world, d), plaster);
            else if (d.Kind == "ruin") Building(FindBody(world, d), stone);
        }

        private Obstacle FindBody(World world, Dressing d)
        {
            foreach (Obstacle o in world.Obstacles)
                if (o.X0 == d.X0 && o.Y0 == d.Y0 && o.X1 == d.X1 && o.Y1 == d.Y1) return o;
            return new Obstacle(d.X0, d.Y0, d.X1, d.Y1, true);
        }
    }
}
