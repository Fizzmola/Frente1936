using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Revisión 7: un tramo del mapa principal de la Vega, de la entrada republicana a la
    /// Plaza, el patio suroeste y la Huerta. Solo presentación. Las huellas, puertas y
    /// coberturas se leen del escenario y del núcleo; Arén no usa este archivo.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private bool vegaPalette;
        private Material warmStucco;
        private Material oldTimber;
        private Material blueWood;

        private void VegaMaterials()
        {
            if (warmStucco != null) return;
            // Revoco pétreo aclarado para las fachadas de la Plaza; conserva el antiguo como reserva.
            warmStucco = ImportedSurface("Revoco y piedra de la Plaza", "Vega/plastered_stone_wall_diff_1k", new Color(1.45f, 1.39f, 1.26f))
                ?? ImportedSurface("Cal templada de la Vega", "Belchite/PolyHavenPlaster", new Color(0.96f, 0.94f, 0.88f)) ?? plaster;
            oldTimber = ImportedSurface("Madera oscura envejecida", "PolyHavenTimber", new Color(0.62f, 0.57f, 0.47f)) ?? wood;
            blueWood = Paint(new Color(0.25f, 0.31f, 0.31f));
            // Solo la Vega usa estos acabados: Arén y los demás pueblos conservan los suyos.
            tiles = ImportedSurface("Teja árabe envejecida de la Plaza", "Vega/roof_09_diff_1k", new Color(1.08f, 1.04f, 0.98f)) ?? tiles;
        }

        /// <summary>Campanario y portada de la iglesia hueca; el interior se dibuja con House().</summary>
        private void VegaChurch(House h, Mesh bench)
        {
            VegaMaterials();
            Vector3 center = session.ToWorld((h.X0 + h.X1) / 2.0, (h.Y0 + h.Y1) / 2.0);
            float width = (float)(h.X1 - h.X0), depth = (float)(h.Y1 - h.Y0);
            Material dark = Paint(new Color(0.16f, 0.15f, 0.13f));
            Material iron = Paint(new Color(0.19f, 0.18f, 0.15f));
            // Campanario adosado al muro norte, fuera de la nave accesible.
            Vector3 tower = center + new Vector3(-width / 2f + 2.0f, 0f, depth / 2f + 1.7f);
            Slab(tower.x - 2.0, h.Y0, tower.x + 2.0, h.Y0 + 4.0, 0f, 8.8f, warmStucco);
            Slab(tower.x - 2.1, h.Y0 - 0.1, tower.x + 2.1, h.Y0 + 4.1, 8.55f, 8.8f, stone);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Static(Shapes.Cube, tower + new Vector3(x * 1.7f, 9.7f, z * 1.7f), Quaternion.identity, new Vector3(0.65f, 2.0f, 0.65f), warmStucco);
            Static(Shapes.Hex, tower + Vector3.up * 9.65f, Quaternion.identity, new Vector3(0.7f, 0.8f, 0.7f), iron);
            Static(Shapes.Cube, tower + Vector3.up * 10.72f, Quaternion.identity, new Vector3(4.35f, 0.24f, 4.35f), stone);
            Static(Shapes.Prism, tower + Vector3.up * 10.85f, Quaternion.identity, new Vector3(4.65f, 1.65f, 4.65f), tiles);
            Static(Shapes.Cube, tower + Vector3.up * 12.85f, Quaternion.identity, new Vector3(0.08f, 0.72f, 0.08f), iron);
            Static(Shapes.Cube, tower + Vector3.up * 12.94f, Quaternion.identity, new Vector3(0.42f, 0.07f, 0.07f), iron);

            // Marco de la entrada real (x=106, y=61). Las hojas están abiertas hacia los muros.
            double doorX = h.X0 + 9.0;
            Slab(doorX - 2.05, h.Y1 - 0.05, doorX - 1.5, h.Y1 + 0.13, 0.04f, 2.85f, stone);
            Slab(doorX + 1.5, h.Y1 - 0.05, doorX + 2.05, h.Y1 + 0.13, 0.04f, 2.85f, stone);
            Slab(doorX - 2.05, h.Y1 - 0.05, doorX + 2.05, h.Y1 + 0.13, 2.72f, 2.9f, stone);
            Slab(doorX - 1.5, h.Y1 - 0.28, doorX - 1.34, h.Y1 - 0.10, 0.04f, 2.35f, oldTimber);
            Slab(doorX + 1.34, h.Y1 - 0.28, doorX + 1.5, h.Y1 - 0.10, 0.04f, 2.35f, oldTimber);
            Slab(doorX - 1.9, h.Y1 + 0.03, doorX + 1.9, h.Y1 + 0.72, 0.01f, 0.10f, stone);
            // Dos ventanas altas, sin cerrar la portada.
            for (int side = -1; side <= 1; side += 2)
            {
                double x = doorX + side * 5.6;
                Slab(x - 0.38, h.Y1, x + 0.38, h.Y1 + 0.055, 2.55f, 4.15f, dark);
                Slab(x - 0.5, h.Y1, x + 0.5, h.Y1 + 0.09, 2.45f, 2.58f, stone);
            }

            if (bench == null) return;
            // Bancos de nave a los lados: el pasillo central une las dos puertas.
            for (int row = 0; row < 3; row++)
            {
                double y = h.Y0 + 3.2 + row * 1.9;
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = side < 0 ? h.X0 + 3.0 : h.X1 - 3.0;
                    if (!VegaFurnitureFits(session.Sim.World, x, y, 3.2, 0.5)) continue;
                    Static(bench, session.ToWorld(x, y) + Vector3.up * 0.05f, Quaternion.Euler(0f, 0f, 0f), new Vector3(3.2f, 0.72f, 0.48f), oldTimber);
                }
            }
            // Altar al fondo norte, con espacio para salir por la puerta este.
            Slab(h.X0 + 6.0, h.Y0 + 0.75, h.X0 + 10.0, h.Y0 + 1.55, 0.05f, 0.96f, stone);
            Slab(h.X0 + 5.8, h.Y0 + 0.65, h.X0 + 10.2, h.Y0 + 1.65, 0.96f, 1.06f, warmStucco);
            Static(Shapes.Cube, session.ToWorld(h.X0 + 8.0, h.Y0 + 0.9) + Vector3.up * 1.8f, Quaternion.identity, new Vector3(0.10f, 1.25f, 0.10f), oldTimber);
            Static(Shapes.Cube, session.ToWorld(h.X0 + 8.0, h.Y0 + 0.9) + Vector3.up * 2.05f, Quaternion.identity, new Vector3(0.72f, 0.10f, 0.10f), oldTimber);
        }

        /// <summary>Ayuntamiento: decora las paredes de la casa hueca, nunca sus huecos.</summary>
        private void VegaTownHall(House h)
        {
            VegaMaterials();
            double cx = (h.X0 + h.X1) / 2.0, cy = (h.Y0 + h.Y1) / 2.0;
            Vector3 center = session.ToWorld(cx, cy);
            float sx = (float)(h.X1 - h.X0), sz = (float)(h.Y1 - h.Y0);
            // Cornisa en la parte alta de las cuatro fachadas, por encima de las puertas.
            Slab(h.X0 - 0.035, h.Y0 - 0.035, h.X1 + 0.035, h.Y1 + 0.035, 3.22f, 3.43f, stone);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -1; i <= 1; i++)
                {
                    // Ventanas altas en las caras este/oeste, con contraventanas apagadas.
                    double x = cx + side * (sx / 2.0 + 0.03);
                    Static(Shapes.Cube, session.ToWorld(x, cy + i * 2.7) + Vector3.up * 2.0f, Quaternion.identity, new Vector3(0.06f, 1.15f, 0.88f), blueWood);
                    Static(Shapes.Cube, session.ToWorld(x + side * 0.02, cy + i * 2.7) + Vector3.up * 1.37f, Quaternion.identity, new Vector3(0.10f, 0.10f, 1.08f), stone);
                }
            }
            // Balcón en la cara sur, hacia la Huerta; queda a 3,45 m, fuera del alcance de la cabeza.
            Static(Shapes.Cube, center + new Vector3(0f, 3.48f, -sz / 2f - 0.40f), Quaternion.identity, new Vector3(4.4f, 0.16f, 0.82f), stone);
            Static(Shapes.Cube, center + new Vector3(0f, 4.32f, -sz / 2f - 0.78f), Quaternion.identity, new Vector3(4.4f, 0.08f, 0.08f), oldTimber);
            for (int i = -5; i <= 5; i++)
                Static(Shapes.Cube, center + new Vector3(i * 0.4f, 3.9f, -sz / 2f - 0.78f), Quaternion.identity, new Vector3(0.06f, 0.8f, 0.06f), oldTimber);
            // Frontón vertical en la fachada; no es una segunda planta transitable.
            float gable = 0.72f;
            Static(Shapes.Cube, center + new Vector3(0f, HouseWallHeight + gable / 2f, -sz / 2f - 0.035f), Quaternion.identity, new Vector3(4.8f, gable, 0.16f), warmStucco);
            Static(Shapes.Cube, center + new Vector3(0f, HouseWallHeight + 0.36f, -sz / 2f - 0.13f), Quaternion.identity, new Vector3(0.56f, 0.52f, 0.08f), stone);
        }

        /// <summary>Solo las fachadas que encierran la Plaza: no se retexturiza todo el pueblo.</summary>
        private bool VegaPlazaFacade(House h)
        {
            if (h.X0 == 97 && h.Y0 == 49) return true;  // Portada de la iglesia.
            if (h.X0 == 121 && (h.Y0 == 49 || h.Y0 == 66)) return true;
            if (h.X0 == 118 && h.Y0 == 88) return true; // Ayuntamiento.
            return h.X0 == 95 && h.Y0 == 90;
        }

        /// <summary>El pozo ocupa la cobertura existente, sin duplicarla ni añadir una obstrucción fantasma.</summary>
        private void VegaWell(Obstacle o)
        {
            VegaMaterials();
            Vector3 at = session.ToWorld((o.X0 + o.X1) / 2.0, (o.Y0 + o.Y1) / 2.0);
            float sx = (float)(o.X1 - o.X0), sz = (float)(o.Y1 - o.Y0);
            // Ocho paños en el rectángulo del núcleo; el centro queda oscuro y bajo.
            float radius = Mathf.Min(sx, sz) * 0.42f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Static(Shapes.Cube, at + new Vector3(Mathf.Cos(a) * radius, 0.44f, Mathf.Sin(a) * radius), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), new Vector3(0.58f, 0.88f, 0.30f), stone);
            }
            Static(Shapes.Hex, at + Vector3.up * 0.12f, Quaternion.identity, new Vector3(1.18f, 0.16f, 1.18f), Paint(new Color(0.14f, 0.17f, 0.16f)));
            for (int side = -1; side <= 1; side += 2)
                Static(Shapes.Cube, at + new Vector3(side * 0.72f, 1.38f, 0f), Quaternion.identity, new Vector3(0.12f, 1.9f, 0.12f), oldTimber);
            Static(Shapes.Cube, at + Vector3.up * 1.82f, Quaternion.identity, new Vector3(1.7f, 0.09f, 0.09f), oldTimber);
            Static(Shapes.Prism, at + Vector3.up * 2.28f, Quaternion.identity, new Vector3(2.0f, 0.68f, 1.9f), tiles);
            Static(Shapes.Hex, at + new Vector3(0.14f, 1.18f, 0f), Quaternion.identity, new Vector3(0.24f, 0.35f, 0.24f), oldTimber);
        }

        /// <summary>Dos interiores señalados, sin llenar todas las casas de objetos repetidos.</summary>
        private void VegaInteriorDetails(World world, Mesh table, Mesh bench)
        {
            VegaMaterials();
            foreach (House h in world.Houses)
            {
                bool townHall = LandmarkAt((h.X0 + h.X1) / 2.0, (h.Y0 + h.Y1) / 2.0) == "Ayuntamiento";
                bool church = LandmarkAt((h.X0 + h.X1) / 2.0, (h.Y0 + h.Y1) / 2.0) == "Iglesia";
                bool passage = false;
                foreach (StreetSegment route in world.Streets)
                {
                    if (route.Area != "interior") continue;
                    double xMid = (route.Ax + route.Bx) / 2.0;
                    double yMid = (route.Ay + route.By) / 2.0;
                    if (xMid <= h.X0 || xMid >= h.X1 || yMid <= h.Y0 || yMid >= h.Y1) continue;
                    passage = true;
                    break;
                }
                if (church) VegaChurch(h, bench);
                if (townHall) VegaTownHall(h);
                if (!townHall && !passage) continue;
                double cx = (h.X0 + h.X1) / 2.0, cy = (h.Y0 + h.Y1) / 2.0;
                // Mesa de trabajo a un lado; ambos van desde y hasta x sin cortar sus puertas.
                double x = townHall ? h.X0 + 1.5 : cx - 1.5;
                double y = townHall ? h.Y0 + 2.0 : cy + 1.0;
                if (table != null && VegaFurnitureFits(world, x, y, 1.3, 0.7))
                    Static(table, session.ToWorld(x, y) + Vector3.up * 0.03f, Quaternion.identity, new Vector3(1.8f, 0.78f, 0.7f), oldTimber);
                if (bench != null && VegaFurnitureFits(world, x, y + 0.72, 1.2, 0.35))
                    Static(bench, session.ToWorld(x, y + 0.72) + Vector3.up * 0.03f, Quaternion.Euler(0f, 180f, 0f), new Vector3(1.65f, 0.58f, 0.35f), oldTimber);
                double crateX = h.X0 + 1.0;
                double crateY = townHall ? h.Y1 - 1.2 : h.Y1 - 1.3;
                if (VegaFurnitureFits(world, crateX, crateY, 0.6, 0.6))
                    WoodenCrate(root.transform, session.ToWorld(crateX, crateY) + Vector3.up * 0.03f, new Vector3(0.55f, 0.55f, 0.55f));
                // Una marca de luz cálida muy contenida, no una bombilla amarilla para todo el mapa.
                if (table != null && VegaFurnitureFits(world, x, y, 1.3, 0.7))
                {
                    Mesh lantern = LoadPropMesh("TableLantern");
                    if (lantern != null && FieldPropsMaterial() != null)
                        Static(lantern, session.ToWorld(x, y) + Vector3.up * 0.81f, Quaternion.identity, new Vector3(0.23f, 0.41f, 0.26f), FieldPropsMaterial());
                }
            }
        }

        private static bool VegaFurnitureFits(World world, double x, double y, double sx, double sz)
        {
            double clearance = System.Math.Max(sx, sz) / 2.0 + World.BodyRadius;
            return !world.Touches(x, y, (float)clearance) && !VegaRouteTouches(world, x, y, clearance);
        }

        private static bool VegaRouteTouches(World world, double x, double y, double radius)
        {
            foreach (StreetSegment route in world.Streets)
                if (route.Touches(x - radius, y - radius, x + radius, y + radius)) return true;
            return false;
        }

        /// <summary>Vegetación y referencias del patio sin cerrar su salida al campo.</summary>
        private void VegaLandscape(World world)
        {
            VegaMaterials();
            Material herb = Paint(new Color(0.36f, 0.40f, 0.25f));
            double[,] plants = { { 58, 115 }, { 59, 129 }, { 78, 114 }, { 99, 115 }, { 116, 136 }, { 100, 146 }, { 133, 118 } };
            for (int i = 0; i < plants.GetLength(0); i++)
            {
                double x = plants[i, 0], y = plants[i, 1];
                if (Blocked(world, x, y, 0.7f) || VegaRouteTouches(world, x, y, 0.7)) continue;
                Static(Shapes.Ico, session.ToWorld(x, y) + Vector3.up * 0.30f, Quaternion.Euler(0f, i * 43f, 0f), new Vector3(0.9f, 0.6f, 0.8f), herb);
                Static(Shapes.Ico, session.ToWorld(x + 0.35f, y + 0.25f) + Vector3.up * 0.18f, Quaternion.identity, new Vector3(0.65f, 0.36f, 0.55f), leaves);
            }
            // Tres frutales bajos en el borde del huerto, lejos del eje de la ruta.
            double[,] trees = { { 57, 134 }, { 80, 136 }, { 120, 140 } };
            for (int i = 0; i < trees.GetLength(0); i++)
            {
                double x = trees[i, 0], y = trees[i, 1];
                if (Blocked(world, x, y, 1.2f) || VegaRouteTouches(world, x, y, 1.2)) continue;
                Static(Shapes.Hex, session.ToWorld(x, y) + Vector3.up * 1.0f, Quaternion.identity, new Vector3(0.25f, 2f, 0.25f), oldTimber);
                Static(Shapes.Ico, session.ToWorld(x, y) + Vector3.up * 2.35f, Quaternion.Euler(0f, i * 37f, 0f), new Vector3(2.6f, 1.9f, 2.5f), leaves);
            }
            if (VegaFurnitureFits(world, 78.4, 111, 0.7, 0.7))
                WoodenCrate(root.transform, session.ToWorld(78.4, 111), new Vector3(0.62f, 0.62f, 0.62f));
        }
    }
}
