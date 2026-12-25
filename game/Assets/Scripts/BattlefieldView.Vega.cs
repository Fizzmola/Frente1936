using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Pueblo de la Vega: Plaza, bajada a la Huerta e interiores con paso. Solo presentación: huellas, puertas,
    /// coberturas y recorridos se leen del escenario y del núcleo; Arén no usa este archivo.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private bool vegaPalette;
        private Material warmStucco;
        private Material oldTimber;
        private Material blueWood;

        /// <summary>La nave y la planta alta del ayuntamiento rompen la línea de 3,6 m de las casas.</summary>
        private const float VegaNaveHeight = 6.6f;
        private const float VegaHallHeight = 6.2f;

        private void VegaMaterials()
        {
            if (warmStucco != null) return;
            // Revoco pétreo aclarado para las fachadas de la Plaza; conserva el antiguo como reserva.
            warmStucco = ImportedSurface("Revoco y piedra de la Plaza", "Vega/plastered_stone_wall_diff_1k", new Color(1.45f, 1.39f, 1.26f))
                ?? ImportedSurface("Cal templada de la Vega", "Belchite/PolyHavenPlaster", new Color(0.96f, 0.94f, 0.88f)) ?? plaster;
            oldTimber = ImportedSurface("Madera oscura envejecida", "PolyHavenTimber", new Color(0.62f, 0.57f, 0.47f)) ?? wood;
            blueWood = Paint(new Color(0.25f, 0.31f, 0.31f));
            // Solo la Vega usa estos acabados: Arén y los demás pueblos conservan los suyos.
            vegaTiles = ImportedSurface("Teja árabe envejecida", "Vega/roof_09_diff_1k", new Color(1.08f, 1.04f, 0.98f)) ?? tiles;
            vegaLime = ImportedSurface("Cal clara de la Vega", "Belchite/PolyHavenPlaster", new Color(1.04f, 1.01f, 0.95f)) ?? plaster;
            vegaAdobe = ImportedSurface("Revoco ocre de los corrales", "Vega/plastered_stone_wall_diff_1k", new Color(1.12f, 0.95f, 0.74f)) ?? warmStucco;
        }

        private string VegaLandmark(House h)
        {
            return LandmarkAt((h.X0 + h.X1) / 2.0, (h.Y0 + h.Y1) / 2.0);
        }

        /// <summary>Centro del hueco en la cara exterior, normal hacia fuera y dirección del muro, en ejes de Unity.</summary>
        private static void DoorFace(House h, Door d, out double x, out double y, out Vector3 normal, out Vector3 along)
        {
            // La y del núcleo crece hacia -z en Unity (ToWorld usa Height - y).
            if (d.Edge == 0) { x = h.X0; y = h.Y0 + d.Offset; normal = -Vector3.right; along = Vector3.forward; }
            else if (d.Edge == 1) { x = h.X1; y = h.Y0 + d.Offset; normal = Vector3.right; along = Vector3.forward; }
            else if (d.Edge == 2) { x = h.X0 + d.Offset; y = h.Y0; normal = Vector3.forward; along = Vector3.right; }
            else { x = h.X0 + d.Offset; y = h.Y1; normal = -Vector3.forward; along = Vector3.right; }
        }

        /// <summary>Fachada principal: la puerta más cercana al sector indicado.</summary>
        private Door FrontDoor(House h, string sector)
        {
            Sector target = System.Array.Find(session.Sim.World.Sectors, s => s.Name == sector);
            Door best = null;
            double nearest = double.MaxValue;
            foreach (Door d in h.Doors)
            {
                DoorFace(h, d, out double x, out double y, out Vector3 normal, out Vector3 along);
                double distance = target == null ? 0.0 : (x - target.X) * (x - target.X) + (y - target.Y) * (y - target.Y);
                if (distance >= nearest) continue;
                nearest = distance;
                best = d;
            }
            return best;
        }

        /// <summary>Recrecido de muros por encima de la altura de casa: no cambia la huella ni las puertas.</summary>
        private void VegaUpperWalls(House h, float from, float to, Material m)
        {
            double t = House.WallThickness;
            Slab(h.X0, h.Y0, h.X0 + t, h.Y1, from, to, m);
            Slab(h.X1 - t, h.Y0, h.X1, h.Y1, from, to, m);
            Slab(h.X0 + t, h.Y0, h.X1 - t, h.Y0 + t, from, to, m);
            Slab(h.X0 + t, h.Y1 - t, h.X1 - t, h.Y1, from, to, m);
        }

        private void VegaRoof(House h, float eaves, float pitch)
        {
            float width = (float)(h.X1 - h.X0), depth = (float)(h.Y1 - h.Y0);
            bool alongX = width >= depth;
            float span = (alongX ? depth : width) + 0.6f, length = (alongX ? width : depth) + 0.6f;
            Slab(h.X0 - 0.3, h.Y0 - 0.3, h.X1 + 0.3, h.Y1 + 0.3, eaves - 0.16f, eaves, vegaTiles);
            Vector3 center = AtLevel((h.X0 + h.X1) / 2.0, (h.Y0 + h.Y1) / 2.0);
            Static(Shapes.Prism, center + Vector3.up * eaves, Quaternion.Euler(0f, alongX ? 90f : 0f, 0f), new Vector3(span, span * pitch, length), vegaTiles);
        }

        /// <summary>
        /// Iglesia de sillería con nave alta, campanario macizo fuera de la nave y portada a la Plaza.
        /// Los bancos dejan libres el pasillo central y el cruce hacia la puerta del Callejón.
        /// </summary>
        private void VegaChurch(House h, Mesh bench)
        {
            VegaMaterials();
            World world = session.Sim.World;
            Material dark = Paint(new Color(0.16f, 0.15f, 0.13f));
            Material iron = Paint(new Color(0.19f, 0.18f, 0.15f));
            VegaUpperWalls(h, HouseWallHeight, VegaNaveHeight, stone);
            // Techo de madera alto: desde dentro la nave se lee más amplia que una casa.
            Slab(h.X0 + 0.4, h.Y0 + 0.4, h.X1 - 0.4, h.Y1 - 0.4, VegaNaveHeight - 0.18f, VegaNaveHeight - 0.1f, oldTimber);
            Slab(h.X0 - 0.12, h.Y0 - 0.12, h.X1 + 0.12, h.Y1 + 0.12, VegaNaveHeight - 0.2f, VegaNaveHeight, warmStucco);
            VegaRoof(h, VegaNaveHeight + 0.16f, 0.22f);

            // Campanario: el cuerpo es el 'wall' declarado en el escenario, adosado al muro norte.
            foreach (Dressing d in session.Scenario.Dresses)
                if (d.Kind == "tall" && d.Y1 == h.Y0 && d.X0 >= h.X0 && d.X1 <= h.X1) VegaBelfry(d, iron);

            // Portada a la Plaza: marco de piedra, hojas abiertas hacia los muros y óculo encima.
            Door front = FrontDoor(h, "Plaza");
            if (front != null && front.Edge == 3)
            {
                double doorX = h.X0 + front.Offset;
                Slab(doorX - 2.05, h.Y1 - 0.05, doorX - 1.5, h.Y1 + 0.16, 0.04f, 3.0f, warmStucco);
                Slab(doorX + 1.5, h.Y1 - 0.05, doorX + 2.05, h.Y1 + 0.16, 0.04f, 3.0f, warmStucco);
                Slab(doorX - 2.05, h.Y1 - 0.05, doorX + 2.05, h.Y1 + 0.16, 2.72f, 3.05f, warmStucco);
                Slab(doorX - 2.4, h.Y1 - 0.05, doorX + 2.4, h.Y1 + 0.22, 3.05f, 3.2f, warmStucco);
                Slab(doorX - 1.5, h.Y1 - 0.28, doorX - 1.34, h.Y1 - 0.10, 0.04f, 2.35f, oldTimber);
                Slab(doorX + 1.34, h.Y1 - 0.28, doorX + 1.5, h.Y1 - 0.10, 0.04f, 2.35f, oldTimber);
                Slab(doorX - 1.9, h.Y1 + 0.03, doorX + 1.9, h.Y1 + 0.72, 0.01f, 0.10f, stone);
                Vector3 oculus = AtLevel(doorX, h.Y1 + 0.04) + Vector3.up * 4.7f;
                Static(Shapes.Hex, oculus, Quaternion.Euler(90f, 0f, 0f), new Vector3(1.5f, 0.08f, 1.5f), warmStucco);
                Static(Shapes.Hex, oculus - Vector3.forward * 0.03f, Quaternion.Euler(90f, 0f, 0f), new Vector3(1.0f, 0.06f, 1.0f), dark);
                // Dos ventanas altas, sin cerrar la portada.
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = doorX + side * 5.6;
                    Slab(x - 0.38, h.Y1, x + 0.38, h.Y1 + 0.055, 2.9f, 5.0f, dark);
                    Slab(x - 0.5, h.Y1, x + 0.5, h.Y1 + 0.09, 2.8f, 2.92f, warmStucco);
                }
            }

            if (bench != null)
            {
                // Bancos a ambos lados del pasillo; al este solo donde no cortan el cruce hacia el Callejón.
                double[][] pews =
                {
                    new[] { h.X0 + 4.5, h.Y0 + 3.0 }, new[] { h.X0 + 4.5, h.Y0 + 5.0 }, new[] { h.X0 + 4.5, h.Y0 + 7.0 }, new[] { h.X0 + 4.5, h.Y0 + 9.0 },
                    new[] { h.X1 - 4.5, h.Y0 + 2.4 }, new[] { h.X1 - 4.5, h.Y0 + 7.6 }, new[] { h.X1 - 4.5, h.Y0 + 9.4 },
                };
                foreach (double[] p in pews)
                {
                    if (!VegaFurnitureFits(world, p[0], p[1], 3.2, 0.48)) continue;
                    Static(bench, session.ToWorld(p[0], p[1]) + Vector3.up * 0.05f, Quaternion.identity, new Vector3(3.2f, 0.72f, 0.48f), oldTimber);
                }
            }
            // Altar al fondo norte, sobre una grada; el pasillo llega hasta él sin tocarlo.
            Slab(h.X0 + 5.6, h.Y0 + 0.5, h.X0 + 10.4, h.Y0 + 2.0, 0.05f, 0.2f, stone);
            Slab(h.X0 + 6.0, h.Y0 + 0.75, h.X0 + 10.0, h.Y0 + 1.55, 0.2f, 1.06f, stone);
            Slab(h.X0 + 5.8, h.Y0 + 0.65, h.X0 + 10.2, h.Y0 + 1.65, 1.06f, 1.16f, warmStucco);
            Static(Shapes.Cube, session.ToWorld(h.X0 + 8.0, h.Y0 + 0.9) + Vector3.up * 1.9f, Quaternion.identity, new Vector3(0.10f, 1.25f, 0.10f), oldTimber);
            Static(Shapes.Cube, session.ToWorld(h.X0 + 8.0, h.Y0 + 0.9) + Vector3.up * 2.15f, Quaternion.identity, new Vector3(0.72f, 0.10f, 0.10f), oldTimber);
        }

        /// <summary>Campanario sobre el cuerpo macizo del núcleo; la espadaña queda por encima del caballete de la nave.</summary>
        private void VegaBelfry(Dressing d, Material iron)
        {
            const float shaft = 10.0f;
            Slab(d.X0, d.Y0, d.X1, d.Y1, 0f, shaft, stone);
            Slab(d.X0 - 0.1, d.Y0 - 0.1, d.X1 + 0.1, d.Y1 + 0.1, shaft - 0.25f, shaft, warmStucco);
            Vector3 tower = session.ToWorld((d.X0 + d.X1) / 2.0, (d.Y0 + d.Y1) / 2.0);
            float half = (float)System.Math.Min(d.X1 - d.X0, d.Y1 - d.Y0) / 2f - 0.3f;
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Static(Shapes.Cube, tower + new Vector3(x * half, shaft + 1.0f, z * half), Quaternion.identity, new Vector3(0.65f, 2.0f, 0.65f), stone);
            Static(Shapes.Hex, tower + Vector3.up * (shaft + 0.85f), Quaternion.identity, new Vector3(0.7f, 0.8f, 0.7f), iron);
            Static(Shapes.Cube, tower + Vector3.up * (shaft + 2.07f), Quaternion.identity, new Vector3(half * 2f + 0.95f, 0.24f, half * 2f + 0.95f), stone);
            Static(Shapes.Prism, tower + Vector3.up * (shaft + 2.19f), Quaternion.identity, new Vector3(half * 2f + 1.25f, 1.65f, half * 2f + 1.25f), vegaTiles);
            Static(Shapes.Cube, tower + Vector3.up * (shaft + 4.2f), Quaternion.identity, new Vector3(0.08f, 0.72f, 0.08f), iron);
            Static(Shapes.Cube, tower + Vector3.up * (shaft + 4.29f), Quaternion.identity, new Vector3(0.42f, 0.07f, 0.07f), iron);
        }

        /// <summary>
        /// Ayuntamiento de dos plantas: letrero, balcón y frontón con reloj sobre la puerta que da a la Plaza.
        /// La puerta lateral se queda limpia hacia la Ronda.
        /// </summary>
        private void VegaTownHall(House h)
        {
            VegaMaterials();
            Material dark = Paint(new Color(0.12f, 0.11f, 0.10f));
            Material iron = Paint(new Color(0.1f, 0.1f, 0.11f));
            VegaUpperWalls(h, HouseWallHeight, VegaHallHeight, warmStucco);
            // Forjado de la planta baja, imposta entre plantas, cornisa y tejado a cuatro vertientes simplificado.
            Slab(h.X0 + 0.4, h.Y0 + 0.4, h.X1 - 0.4, h.Y1 - 0.4, HouseWallHeight - 0.12f, HouseWallHeight - 0.04f, oldTimber);
            Slab(h.X0 - 0.06, h.Y0 - 0.06, h.X1 + 0.06, h.Y1 + 0.06, HouseWallHeight - 0.1f, HouseWallHeight + 0.02f, stone);
            Slab(h.X0 - 0.14, h.Y0 - 0.14, h.X1 + 0.14, h.Y1 + 0.14, VegaHallHeight - 0.22f, VegaHallHeight, stone);
            VegaRoof(h, VegaHallHeight + 0.16f, 0.2f);

            Door front = FrontDoor(h, "Plaza");
            // Ventanas de la planta alta con contraventanas, fuera del eje de la puerta principal.
            for (int edge = 0; edge < 4; edge++)
            {
                double start = edge < 2 ? h.Y0 : h.X0;
                double length = h.EdgeLength(edge);
                int count = Mathf.Max(1, (int)(length / 3.4));
                for (int k = 0; k < count; k++)
                {
                    double at = start + (k + 0.5) * length / count;
                    if (front != null && front.Edge == edge && System.Math.Abs(at - (start + front.Offset)) < 1.6) continue;
                    VegaUpperWindow(h, edge, at, dark);
                }
            }
            if (front == null) return;
            DoorFace(h, front, out double fx, out double fy, out Vector3 n, out Vector3 along);
            Vector3 door = AtLevel(fx, fy);
            Quaternion face = Quaternion.LookRotation(n);
            // Letrero sobre la puerta de la Plaza, bajo el balcón; mira hacia fuera.
            PlaceSign("TownHallSign", door + n * 0.03f + Vector3.up * 2.79f, Quaternion.LookRotation(-n));
            // Balcón de la planta alta: losa, barandilla de hierro y puerta-ventana.
            Static(Shapes.Cube, door + n * 0.42f + Vector3.up * (HouseWallHeight + 0.02f), face, new Vector3(4.4f, 0.14f, 0.84f), stone);
            Static(Shapes.Cube, door + n * 0.8f + Vector3.up * (HouseWallHeight + 1.0f), face, new Vector3(4.4f, 0.06f, 0.06f), iron);
            for (int i = -5; i <= 5; i++)
                Static(Shapes.Cube, door + n * 0.8f + along * (i * 0.4f) + Vector3.up * (HouseWallHeight + 0.55f), Quaternion.identity, new Vector3(0.045f, 0.9f, 0.045f), iron);
            Static(Shapes.Cube, door + n * 0.03f + Vector3.up * (HouseWallHeight + 1.15f), face, new Vector3(1.3f, 2.1f, 0.06f), dark);
            Static(Shapes.Cube, door + n * 0.05f + Vector3.up * (HouseWallHeight + 2.28f), face, new Vector3(1.7f, 0.14f, 0.1f), stone);
            // Frontón con reloj por encima de la cornisa: la silueta civil se ve desde toda la Plaza.
            Static(Shapes.Cube, door + n * 0.05f + Vector3.up * (VegaHallHeight + 0.5f), face, new Vector3(5.0f, 1.0f, 0.2f), warmStucco);
            Static(Shapes.Cube, door + n * 0.08f + Vector3.up * (VegaHallHeight + 1.06f), face, new Vector3(5.3f, 0.14f, 0.3f), stone);
            Quaternion dial = face * Quaternion.Euler(90f, 0f, 0f);
            Static(Shapes.Hex, door + n * 0.17f + Vector3.up * (VegaHallHeight + 0.5f), dial, new Vector3(0.78f, 0.04f, 0.78f), Paint(new Color(0.88f, 0.85f, 0.76f)));
            Static(Shapes.Cube, door + n * 0.2f + Vector3.up * (VegaHallHeight + 0.6f), face, new Vector3(0.04f, 0.24f, 0.02f), iron);
            Static(Shapes.Cube, door + n * 0.2f + along * 0.08f + Vector3.up * (VegaHallHeight + 0.5f), face, new Vector3(0.18f, 0.04f, 0.02f), iron);
        }

        private void VegaUpperWindow(House h, int edge, double at, Material dark)
        {
            const float bottom = 4.15f, top = 5.35f;
            double p = 0.03, w = 0.45, flap = 0.36;
            if (edge == 0)
            {
                Slab(h.X0 - p, at - w, h.X0, at + w, bottom, top, dark);
                Slab(h.X0 - 0.06, at - w - flap, h.X0, at - w, bottom, top, blueWood);
                Slab(h.X0 - 0.06, at + w, h.X0, at + w + flap, bottom, top, blueWood);
            }
            else if (edge == 1)
            {
                Slab(h.X1, at - w, h.X1 + p, at + w, bottom, top, dark);
                Slab(h.X1, at - w - flap, h.X1 + 0.06, at - w, bottom, top, blueWood);
                Slab(h.X1, at + w, h.X1 + 0.06, at + w + flap, bottom, top, blueWood);
            }
            else if (edge == 2)
            {
                Slab(at - w, h.Y0 - p, at + w, h.Y0, bottom, top, dark);
                Slab(at - w - flap, h.Y0 - 0.06, at - w, h.Y0, bottom, top, blueWood);
                Slab(at + w, h.Y0 - 0.06, at + w + flap, h.Y0, bottom, top, blueWood);
            }
            else
            {
                Slab(at - w, h.Y1, at + w, h.Y1 + p, bottom, top, dark);
                Slab(at - w - flap, h.Y1, at - w, h.Y1 + 0.06, bottom, top, blueWood);
                Slab(at + w, h.Y1, at + w + flap, h.Y1 + 0.06, bottom, top, blueWood);
            }
        }

        /// <summary>Solo las fachadas que encierran la Plaza llevan revoco pétreo; el resto del pueblo, cal.</summary>
        private bool VegaPlazaFacade(House h)
        {
            if (h.X0 == 121 && (h.Y0 == 49 || h.Y0 == 66)) return true;
            if (h.X0 == 118 && h.Y0 == 88) return true; // Ayuntamiento.
            return h.X0 == 82 && h.Y0 == 59;            // Fachada oeste de la Plaza.
        }

        /// <summary>Cuerpo del núcleo con un ropaje concreto declarado con su mismo rectángulo.</summary>
        private bool VegaBody(Obstacle o, string kind)
        {
            foreach (Dressing d in session.Scenario.Dresses)
                if (d.Kind == kind && d.X0 == o.X0 && d.Y0 == o.Y0 && d.X1 == o.X1 && d.Y1 == o.Y1) return true;
            return false;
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
            Static(Shapes.Prism, at + Vector3.up * 2.28f, Quaternion.identity, new Vector3(2.0f, 0.68f, 1.9f), vegaTiles);
            Static(Shapes.Hex, at + new Vector3(0.14f, 1.18f, 0f), Quaternion.identity, new Vector3(0.24f, 0.35f, 0.24f), oldTimber);
        }

        /// <summary>
        /// Coberturas bajas con forma reconocible: mostrador del ayuntamiento, sacos de la casa de labor y abrevadero.
        /// Ocupan exactamente el rectángulo del núcleo. Devuelve false si la cobertura no es una de ellas.
        /// </summary>
        /// <summary>F03-044: sector a menos de su radio más 5 m; "" fuera de todos.</summary>
        private static string VegaZoneAt(World world, double x, double y)
        {
            foreach (Sector s in world.Sectors)
            {
                double dx = x - s.X, dy = y - s.Y;
                if (dx * dx + dy * dy <= (s.Radius + 5.0) * (s.Radius + 5.0)) return s.Name;
            }
            return "";
        }

        private bool VegaCoverProp(World world, Obstacle o)
        {
            VegaMaterials();
            double cx = (o.X0 + o.X1) / 2.0, cy = (o.Y0 + o.Y1) / 2.0;
            float sx = (float)(o.X1 - o.X0), sz = (float)(o.Y1 - o.Y0);
            Vector3 at = session.ToWorld(cx, cy);
            House home = null;
            foreach (House h in world.Houses)
                if (h.Inside(cx, cy)) home = h;
            if (home == null)
            {
                // F03-044: almiares junto a la era y bancales de piedra seca en la Huerta, con la huella exacta del núcleo.
                string zone = VegaZoneAt(world, cx, cy);
                if (zone == "Era")
                {
                    Material hay = Paint(new Color(0.80f, 0.68f, 0.40f));
                    Material hayDark = Paint(new Color(0.62f, 0.52f, 0.30f));
                    Static(Shapes.Hex, at + Vector3.up * 0.55f, Quaternion.Euler(0f, (float)(cx % 30.0) * 3f, 0f), new Vector3(sx, 1.1f, sz), hay);
                    Static(Shapes.Prism, at + Vector3.up * 1.1f, Quaternion.Euler(0f, (float)(cy % 30.0) * 3f, 0f), new Vector3(sx * 0.9f, 0.55f, sz * 0.9f), hayDark);
                    Static(Shapes.Cube, at + Vector3.up * 1.0f, Quaternion.identity, new Vector3(0.06f, 2.0f, 0.06f), oldTimber);
                    return true;
                }
                if (zone == "Huerta")
                {
                    // Muro bajo de piedra seca de 0,8 m con albardilla; se lee como borde de bancal.
                    Static(Shapes.Cube, at + Vector3.up * 0.4f, Quaternion.identity, new Vector3(sx, 0.8f, sz), stone);
                    for (float d = -sx / 2f + 0.35f; d < sx / 2f; d += 0.8f)
                        Static(Shapes.Ico, at + new Vector3(d, 0.86f, 0f), Quaternion.Euler(0f, d * 57f, 0f), new Vector3(0.55f, 0.22f, sz * 0.9f), stone);
                    return true;
                }
                // Abrevadero de la entrada nordeste: la pila de agua es la cobertura que ya existía.
                if (o.X0 != 117 || o.Y0 != 64 || sx < sz) return false;
                Mesh trough = LoadPropMesh("WaterTrough");
                Material m = FieldPropsMaterial();
                if (trough == null || m == null) return false;
                Part(trough, root.transform, at, new Vector3(sx, 0.75f, sz), m);
                return true;
            }
            string landmark = VegaLandmark(home);
            if (landmark == "Cortijo")
            {
                Static(Shapes.Cube, at + Vector3.up * 0.39f, Quaternion.identity, new Vector3(sx, 0.78f, sz), stone);
                Static(Shapes.Cube, at + Vector3.up * 0.76f, Quaternion.identity, new Vector3(sx, 0.15f, sz), oldTimber);
                for (int i = -1; i <= 1; i++)
                    Static(Shapes.Ico, at + new Vector3(i * sx / 3.2f, 0.93f, 0f), Quaternion.identity,
                        new Vector3(sx / 3.2f, 0.32f, sz * 0.74f), burlap);
                return true;
            }
            if (landmark == "Taller")
            {
                Static(Shapes.Cube, at + Vector3.up * 0.40f, Quaternion.identity, new Vector3(sx, 0.8f, sz), blueWood);
                Static(Shapes.Cube, at + Vector3.up * 0.87f, Quaternion.identity, new Vector3(sx, 0.16f, sz), oldTimber);
                Static(Shapes.Cube, at + new Vector3(sx * 0.24f, 1.01f, 0f), Quaternion.identity,
                    new Vector3(0.32f, 0.24f, 0.29f), Paint(new Color(0.26f, 0.26f, 0.24f)));
                return true;
            }
            if (landmark == "Almazara")
            {
                Static(Shapes.Cube, at + Vector3.up * 0.31f, Quaternion.identity, new Vector3(sx, 0.62f, sz), stone);
                Static(Shapes.Hex, at + Vector3.up * 0.76f, Quaternion.identity, new Vector3(sx * 0.69f, 0.31f, sz * 0.84f), stone);
                float post = sx * 0.41f;
                Static(Shapes.Cube, at + new Vector3(-post, 0.9f, 0f), Quaternion.identity, new Vector3(0.16f, 1.8f, 0.22f), oldTimber);
                Static(Shapes.Cube, at + new Vector3(post, 0.9f, 0f), Quaternion.identity, new Vector3(0.16f, 1.8f, 0.22f), oldTimber);
                Static(Shapes.Cube, at + Vector3.up * 1.77f, Quaternion.identity, new Vector3(sx, 0.19f, 0.28f), oldTimber);
                Static(Shapes.Hex, at + Vector3.up * 1.29f, Quaternion.identity, new Vector3(0.16f, 0.94f, 0.16f), oldTimber);
                return true;
            }
            if (landmark == "Ayuntamiento")
            {
                Static(Shapes.Cube, at + Vector3.up * 0.5f, Quaternion.identity, new Vector3(sx, 1.0f, sz), oldTimber);
                Static(Shapes.Cube, at + Vector3.up * 1.06f, Quaternion.identity, new Vector3(sx + 0.2f, 0.12f, sz + 0.16f), wood);
                Static(Shapes.Cube, at + new Vector3(-sx * 0.25f, 1.17f, 0f), Quaternion.Euler(0f, 8f, 0f), new Vector3(0.42f, 0.1f, 0.3f), Paint(new Color(0.86f, 0.83f, 0.72f)));
                return true;
            }
            // Casa de labor: sacos de grano y cajas a la altura de una cobertura baja.
            Material sack = Paint(new Color(0.62f, 0.55f, 0.40f));
            bool alongX = sx >= sz;
            float big = alongX ? sx : sz, small = alongX ? sz : sx;
            int n = Mathf.Max(2, Mathf.RoundToInt(big / 0.85f));
            for (int i = 0; i < n; i++)
            {
                float d = -big / 2f + (i + 0.5f) * big / n;
                Vector3 p = at + (alongX ? Vector3.right * d : Vector3.forward * d);
                if (i % 3 == 1)
                {
                    WoodenCrate(root.transform, p, new Vector3(0.8f, 0.85f, Mathf.Min(0.8f, small)));
                    continue;
                }
                Static(Shapes.Ico, p + Vector3.up * 0.28f, Quaternion.Euler(0f, i * 31f, 0f), new Vector3(0.8f, 0.56f, Mathf.Min(0.7f, small)), sack);
                Static(Shapes.Ico, p + Vector3.up * 0.74f, Quaternion.Euler(0f, i * 57f, 0f), new Vector3(0.7f, 0.46f, Mathf.Min(0.62f, small)), sack);
            }
            return true;
        }

        /// <summary>Mesa, banco, caja y farol en las casas con paso; siempre fuera de puertas, recorridos y coberturas.</summary>
        private void VegaInteriorDetails(World world, Mesh table, Mesh bench)
        {
            VegaMaterials();
            foreach (House h in world.Houses)
            {
                string landmark = VegaLandmark(h);
                bool townHall = landmark == "Ayuntamiento";
                // Revisión 10: los recrecidos, aleros y piezas de fachada van a la cota de la casa.
                houseLevel = HouseLevel(h);
                if (landmark == "Iglesia") VegaChurch(h, bench);
                if (townHall) VegaTownHall(h);
                houseLevel = float.NaN;
                if (landmark == "Cortijo" || landmark == "Taller" || landmark == "Almazara")
                {
                    VegaWorkshopEntry(h, landmark);
                    continue;
                }
                if (!townHall && !VegaHasPassage(world, h)) continue;
                // Mesa de trabajo en la primera esquina libre.
                double[][] corners =
                {
                    new[] { h.X0 + 1.6, h.Y0 + 1.6 }, new[] { h.X1 - 1.6, h.Y0 + 1.6 },
                    new[] { h.X0 + 1.6, h.Y1 - 2.3 }, new[] { h.X1 - 1.6, h.Y1 - 2.3 },
                };
                foreach (double[] c in corners)
                {
                    if (!VegaFurnitureFits(world, c[0], c[1], 1.8, 0.7) || !VegaFurnitureFits(world, c[0], c[1] + 0.72, 1.65, 0.35)) continue;
                    if (table != null)
                        Static(table, session.ToWorld(c[0], c[1]) + Vector3.up * 0.03f, Quaternion.identity, new Vector3(1.8f, 0.78f, 0.7f), oldTimber);
                    if (bench != null)
                        Static(bench, session.ToWorld(c[0], c[1] + 0.72) + Vector3.up * 0.03f, Quaternion.Euler(0f, 180f, 0f), new Vector3(1.65f, 0.58f, 0.35f), oldTimber);
                    // Una marca de luz cálida muy contenida, no una bombilla amarilla para todo el mapa.
                    Mesh lantern = table != null ? LoadPropMesh("TableLantern") : null;
                    if (lantern != null && FieldPropsMaterial() != null)
                        Static(lantern, session.ToWorld(c[0], c[1]) + Vector3.up * 0.81f, Quaternion.identity, new Vector3(0.23f, 0.41f, 0.26f), FieldPropsMaterial());
                    break;
                }
                double crateX = h.X0 + 1.0;
                double crateY = townHall ? h.Y1 - 1.2 : h.Y1 - 1.3;
                if (VegaFurnitureFits(world, crateX, crateY, 0.6, 0.6))
                    WoodenCrate(root.transform, session.ToWorld(crateX, crateY) + Vector3.up * 0.03f, new Vector3(0.55f, 0.55f, 0.55f));
            }
        }

        private static bool VegaHasPassage(World world, House h)
        {
            foreach (StreetSegment route in world.Streets)
                if (route.Area == "interior" && h.Inside((route.Ax + route.Bx) / 2.0, (route.Ay + route.By) / 2.0)) return true;
            return false;
        }

        /// <summary>
        /// Rectángulo real del mueble: no pisa ningún obstáculo y deja un cuerpo de holgura hasta cualquier recorrido.
        /// Puede apoyarse en una pared, pero nunca invadir una puerta declarada como recorrido.
        /// </summary>
        private static bool VegaFurnitureFits(World world, double x, double y, double sx, double sz)
        {
            double hx = sx / 2.0, hy = sz / 2.0, r = World.BodyRadius;
            foreach (StreetSegment route in world.Streets)
                if (route.Touches(x - hx - r, y - hy - r, x + hx + r, y + hy + r)) return false;
            foreach (Obstacle o in world.Obstacles)
            {
                if (o.Open || o.Water) continue;
                if (o.X0 < x + hx && o.X1 > x - hx && o.Y0 < y + hy && o.Y1 > y - hy) return false;
            }
            foreach (Breakable b in world.Breakables)
                if (b.DistanceTo(x, y) < System.Math.Max(hx, hy)) return false;
            return true;
        }

        private static bool VegaRouteTouches(World world, double x, double y, double radius)
        {
            foreach (StreetSegment route in world.Streets)
                if (route.Touches(x - radius, y - radius, x + radius, y + radius)) return true;
            return false;
        }

        /// <summary>
        /// Bajada a la Huerta: rodadas en las calzadas de camiones, pasillos de suelo en los interiores
        /// y portillo de madera sobre los escalones peatonales.
        /// </summary>
        private void VegaRouteMarks(World world)
        {
            Material rut = De("tierra", new Color(0.30f, 0.25f, 0.18f));
            Material earth = De("tierra", new Color(0.50f, 0.42f, 0.30f));
            foreach (StreetSegment s in world.Streets)
            {
                if (s.Area == "interior")
                {
                    // Pasillo marcado en el suelo de la casa: losas en la iglesia y el ayuntamiento, tierra en la labor.
                    House home = null;
                    foreach (House h in world.Houses)
                        if (h.Inside((s.Ax + s.Bx) / 2.0, (s.Ay + s.By) / 2.0)) home = h;
                    string use = home == null ? "" : VegaLandmark(home);
                    Material passage = use == "Iglesia" || use == "Ayuntamiento" ? stone : earth;
                    if (use == "Cortijo" || use == "Taller" || use == "Almazara")
                        passage = VegaInteriorFloor(use);
                    Static(Shapes.Ribbon(world, s.Ax, s.Ay, s.Bx, s.By, (float)s.Width * 0.75f, 0.065f), Vector3.zero, Quaternion.identity, Vector3.one, passage);
                    continue;
                }
                if (s.Kind != "road" || s.Length < 0.5) continue;
                // Dos rodadas a 1,7 m: solo las calzadas de camión las tienen.
                double nx = -(s.By - s.Ay) / s.Length, ny = (s.Bx - s.Ax) / s.Length;
                for (int side = -1; side <= 1; side += 2)
                {
                    double ox = nx * 0.85 * side, oy = ny * 0.85 * side;
                    Static(Shapes.Ribbon(world, s.Ax + ox, s.Ay + oy, s.Bx + ox, s.By + oy, 0.38f, 0.03f), Vector3.zero, Quaternion.identity, Vector3.one, rut);
                }
            }
            foreach (Dressing d in session.Scenario.Dresses)
            {
                if (d.Kind != "steps") continue;
                // Portillo en lo alto de la escalera: postes fuera de la cinta y dintel a 2,4 m.
                double top = d.Y0 - 0.15;
                foreach (double x in new[] { d.X0 - 0.14, d.X1 + 0.14 })
                    Static(Shapes.Cube, session.ToWorld(x, top) + Vector3.up * 1.25f, Quaternion.identity, new Vector3(0.18f, 2.5f, 0.18f), oldTimber);
                Static(Shapes.Cube, session.ToWorld((d.X0 + d.X1) / 2.0, top) + Vector3.up * 2.45f, Quaternion.identity, new Vector3((float)(d.X1 - d.X0) + 0.6f, 0.16f, 0.2f), oldTimber);
                // Encintado bajo de piedra a ambos lados de los peldaños.
                Slab(d.X0 - 0.22, d.Y0, d.X0 - 0.02, d.Y1, 0f, 0.3f, stone);
                Slab(d.X1 + 0.02, d.Y0, d.X1 + 0.22, d.Y1, 0f, 0.3f, stone);
            }
        }


        // Parcelas de secano, olivar y huerta. Las coordenadas usan los ejes del escenario.
        private static readonly float[,] VegaParcels =
        {
            { 18, 19, 57, 48, 0 },
            { 21, 93, 52, 124, 1 },
            { 150, 6, 199, 31, 1 },
            { 172, 49, 205, 72, 1 },
            { 174, 99, 209, 137, 0 },
            { 53, 128, 77, 146, 0 },
            { 82, 121, 104, 140, 2 },
            { 121, 116, 127, 139, 2 }
        };

        private const float VegaTerrainMargin = 96f;
        private Material vegaGround;
        private Material vegaTiles;
        private Material vegaLime;
        private Material vegaAdobe;

        /// <summary>Color de suelo a escala del mapa, con aristas suaves entre parcelas y monte bajo.</summary>
        private Material VegaGround(Mesh terrain, World world)
        {
            float spanX = (float)world.Width + VegaTerrainMargin * 2f;
            float spanY = (float)world.Height + VegaTerrainMargin * 2f;
            Vector3[] vertices = terrain.vertices;
            Vector2[] uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i];
                uv[i] = new Vector2((p.x + VegaTerrainMargin) / spanX,
                    ((float)world.Height - p.z + VegaTerrainMargin) / spanY);
            }
            terrain.uv = uv;
            if (vegaGround != null) return vegaGround;

            const int size = 1024;
            Color[] pixels = new Color[size * size];
            Color grass = new Color(0.52f, 0.49f, 0.32f);
            Color marl = new Color(0.71f, 0.61f, 0.45f);
            Color hillside = new Color(0.48f, 0.51f, 0.36f);
            Color[] farm =
            {
                new Color(0.52f, 0.52f, 0.35f),
                new Color(0.67f, 0.54f, 0.32f),
                new Color(0.47f, 0.38f, 0.26f)
            };
            for (int row = 0; row < size; row++)
            {
                float y = (row + 0.5f) * spanY / size - VegaTerrainMargin;
                for (int col = 0; col < size; col++)
                {
                    float x = (col + 0.5f) * spanX / size - VegaTerrainMargin;
                    float undulation = Mathf.PerlinNoise(31f + x * 0.046f, 57f + y * 0.052f);
                    float fleck = Mathf.PerlinNoise(73f + x * 1.15f, 81f + y * 1.15f);
                    float nearTown = Mathf.Clamp01(1f - (Mathf.Abs(x - 106f) / 82f + Mathf.Abs(y - 76f) / 148f));
                    Color tone = Color.Lerp(grass, marl, Mathf.Clamp01(undulation * 0.7f + nearTown * 0.55f));
                    float outside = Mathf.Max(Mathf.Max(-x, x - (float)world.Width), Mathf.Max(-y, y - (float)world.Height));
                    tone = Color.Lerp(tone, hillside, Mathf.Clamp01(outside / 53f));
                    for (int i = 0; i < VegaParcels.GetLength(0); i++)
                    {
                        float edge = Mathf.Min(Mathf.Min(x - VegaParcels[i, 0], VegaParcels[i, 2] - x),
                            Mathf.Min(y - VegaParcels[i, 1], VegaParcels[i, 3] - y));
                        if (edge < -1f) continue;
                        int kind = (int)VegaParcels[i, 4];
                        float groove = 0.94f + 0.06f * Mathf.Cos((kind == 1 ? y : x) * Mathf.PI * 2f / (kind == 2 ? 1.55f : 2.8f));
                        tone = Color.Lerp(tone, farm[kind] * groove, Mathf.Clamp01((edge + undulation - 0.5f) / 1.7f));
                    }
                    tone *= 0.89f + 0.21f * fleck;
                    tone.a = 1f;
                    pixels[row * size + col] = tone;
                }
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = "Vega · Suelo y parcelas";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels(pixels);
            texture.Apply(true);
            vegaGround = new Material(Base());
            vegaGround.name = texture.name;
            vegaGround.mainTexture = texture;
            vegaGround.color = Color.white;
            return vegaGround;
        }

        private void VegaCivicSign(House house, string resource, string sector)
        {
            Door door = FrontDoor(house, sector);
            if (door == null) return;
            DoorFace(house, door, out double x, out double y, out Vector3 normal, out _);
            Vector3 at = session.ToWorld(x, y) + normal * 0.035f + Vector3.up * 2.84f;
            PlaceSign(resource, at, Quaternion.LookRotation(-normal));
        }

        private void VegaWorkshopEntry(House house, string landmark)
        {
            Door door = FrontDoor(house, landmark == "Almazara" ? "Huerta" : "Plaza");
            if (door == null) return;
            DoorFace(house, door, out double x, out double y, out Vector3 normal, out Vector3 along);
            Vector3 at = session.ToWorld(x, y);
            Quaternion face = Quaternion.LookRotation(normal);
            Material trim = landmark == "Taller" ? blueWood : oldTimber;
            float clear = (float)House.DoorWidth * 0.5f;
            Static(Shapes.Cube, at + normal * 0.06f + Vector3.up * 2.67f, face,
                new Vector3(clear * 2f + 0.44f, 0.21f, 0.28f), trim);
            if (landmark == "Cortijo")
            {
                Static(Shapes.Prism, at + normal * 0.35f + Vector3.up * 2.78f, face,
                    new Vector3(clear * 2f + 0.58f, 0.25f, 0.91f), vegaTiles);
                return;
            }
            float panelWidth = landmark == "Taller" ? 0.46f : 0.31f;
            for (int side = -1; side <= 1; side += 2)
                Static(Shapes.Cube, at + normal * 0.04f + along * (clear + panelWidth * 0.5f) * side + Vector3.up * 1.2f, face,
                    new Vector3(panelWidth, 2.4f, 0.09f), trim);
        }

        private Material VegaInteriorFloor(string landmark)
        {
            if (landmark == "Cortijo") return ground;
            if (landmark == "Taller") return oldTimber;
            if (landmark == "Almazara") return belchitePaving ?? stone;
            return tileFloor;
        }

        private Material VegaFacade(House house, string landmark)
        {
            if (landmark == "Iglesia") return stone;
            if (VegaPlazaFacade(house)) return warmStucco;
            if (landmark == "Escuela" || landmark == "Puesto de Socorro" || landmark == "Taller") return vegaLime;
            if (landmark == "Cortijo") return vegaAdobe;
            if (landmark == "Almazara") return warmStucco;
            // Cada parte del pueblo tiene su paleta: la era, adobes y ocres; el casco alto, cales; la Huerta, cal azulada.
            Sector near = null;
            double best = double.MaxValue, x = (house.X0 + house.X1) / 2.0, y = (house.Y0 + house.Y1) / 2.0;
            foreach (Sector s in session.Sim.World.Sectors)
            {
                double d = (s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y);
                if (d >= best) continue;
                best = d;
                near = s;
            }
            int tone = Mathf.Abs((int)(house.X0 * 7 + house.Y0 * 3)) % 3;
            if (near == null || tone == 0) return tone == 0 ? vegaLime : vegaAdobe;
            string key = near.Name + tone;
            Material m;
            if (vegaTones.TryGetValue(key, out m)) return m;
            Color c = near.Name == "Era" ? (tone == 1 ? new Color(1.10f, 0.88f, 0.62f) : new Color(1.02f, 0.80f, 0.62f))
                : near.Name == "Huerta" ? (tone == 1 ? new Color(0.94f, 1.00f, 1.05f) : new Color(1.08f, 1.00f, 0.84f))
                : tone == 1 ? new Color(1.10f, 0.98f, 0.78f) : new Color(1.02f, 0.86f, 0.74f);
            m = ImportedSurface("Revoco de " + near.Name + " " + tone, "Belchite/PolyHavenPlaster", c) ?? vegaAdobe;
            return vegaTones[key] = m;
        }

        private readonly Dictionary<string, Material> vegaTones = new Dictionary<string, Material>();

        /// <summary>Tejados y chimeneas de las casas, escuela, corrales y puesto de socorro.</summary>
        private void VegaHouseDetails(House house, string landmark)
        {
            if (landmark == "Iglesia" || landmark == "Ayuntamiento") return;
            double x = (house.X0 + house.X1) / 2.0;
            double y = (house.Y0 + house.Y1) / 2.0;
            double width = house.X1 - house.X0, depth = house.Y1 - house.Y0;
            int seed = (int)(house.X0 * 31.0 + house.Y0 * 17.0);
            bool closed = house.Doors.Length == 0;
            Material facade = VegaFacade(house, landmark);
            Material dark = Paint(new Color(0.12f, 0.11f, 0.10f));
            // Revisión 10: no todas las casas son la misma caja. Las de la Plaza, la escuela, el puesto de socorro y
            // muchas casas grandes con puerta tienen planta alta; corrales y fachadas cerradas, una sola.
            bool twoStoreys = !closed && (VegaPlazaFacade(house) || landmark == "Escuela" || landmark == "Puesto de Socorro"
                || (width * depth >= 110.0 && seed % 3 != 0));
            float wallTop = twoStoreys ? 6.0f : HouseWallHeight;
            if (twoStoreys)
            {
                VegaUpperWalls(house, HouseWallHeight, wallTop, facade);
                // Imposta de piedra que marca el forjado; ventanas altas con contraventanas fuera de las puertas.
                Slab(house.X0 - 0.05, house.Y0 - 0.05, house.X1 + 0.05, house.Y1 + 0.05, HouseWallHeight - 0.08f, HouseWallHeight + 0.04f, stone);
                for (int edge = 0; edge < 4; edge++)
                {
                    double start = edge < 2 ? house.Y0 : house.X0;
                    double length = house.EdgeLength(edge);
                    int count = Mathf.Max(1, (int)(length / 3.6));
                    for (int k = 0; k < count; k++) VegaUpperWindow(house, edge, start + (k + 0.5) * length / count, dark);
                }
            }
            // Techo de vigas por dentro: el tejado es un prisma cerrado y desde dentro no debe verse el cielo.
            if (!closed) Slab(house.X0 + 0.4, house.Y0 + 0.4, house.X1 - 0.4, house.Y1 - 0.4, HouseWallHeight - 0.12f, HouseWallHeight - 0.04f, oldTimber);
            // Cornisa bajo el alero: madera en las casas de labor, piedra en las de la Plaza y las de dos plantas.
            Material cornice = twoStoreys || VegaPlazaFacade(house) ? stone : oldTimber;
            Slab(house.X0 - 0.1, house.Y0 - 0.1, house.X1 + 0.1, house.Y1 + 0.1, wallTop - 0.2f, wallTop, cornice);
            // Sillares en las esquinas de las casas de cal y de adobe: aristas limpias y verticales.
            if (facade == vegaLime || facade == vegaAdobe || vegaTones.ContainsValue(facade))
            {
                foreach (double[] c in new[] { new[] { house.X0, house.Y0 }, new[] { house.X1, house.Y0 }, new[] { house.X1, house.Y1 }, new[] { house.X0, house.Y1 } })
                {
                    double ix = c[0] == house.X0 ? 1.0 : -1.0, iy = c[1] == house.Y0 ? 1.0 : -1.0;
                    double ax = System.Math.Min(c[0] - ix * 0.05, c[0] + ix * 0.34), bx = System.Math.Max(c[0] - ix * 0.05, c[0] + ix * 0.34);
                    double ay = System.Math.Min(c[1] - iy * 0.05, c[1] + iy * 0.34), by = System.Math.Max(c[1] - iy * 0.05, c[1] + iy * 0.34);
                    Slab(ax, ay, bx, by, 0.9f, wallTop - 0.2f, stone);
                }
            }
            float pitch = closed ? 0.17f : 0.2f + (seed % 3) * 0.03f;
            if (landmark == "Escuela" || landmark == "Cortijo") pitch = 0.21f;
            if (landmark == "Taller") pitch = 0.16f;
            if (landmark == "Almazara") pitch = 0.29f;
            VegaRoof(house, wallTop + 0.12f, pitch);
            float peak = (float)(System.Math.Min(width, depth) + 0.6) * pitch;
            if (!closed)
            {
                // Chimenea sobre la cumbrera, desplazada hacia un hastial según la casa.
                bool alongX = width >= depth;
                double shift = (seed % 2 == 0 ? 0.25 : -0.25) * (alongX ? width : depth);
                double chimneyX = alongX ? x + shift : x, chimneyY = alongX ? y : y + shift;
                Vector3 cap = AtLevel(chimneyX, chimneyY) + Vector3.up * (wallTop + 0.12f + peak + 0.2f);
                Static(Shapes.Cube, cap - Vector3.up * 0.5f, Quaternion.identity, new Vector3(0.53f, 1.0f, 0.52f), warmStucco);
                Static(Shapes.Cube, cap, Quaternion.identity, new Vector3(0.68f, 0.11f, 0.67f), stone);
            }
        }

        private void VegaSectorSurfaces(World world)
        {
            Material paving = belchitePaving ?? square;
            // Rectángulo irregular por tramos, entre la portada, el pozo y el borde de la Ronda.
            Static(Shapes.Ribbon(world, 96, 66, 118, 66, 9.5f, 0.036f), Vector3.zero, Quaternion.identity, Vector3.one, paving);
            Static(Shapes.Ribbon(world, 98, 73.2, 118, 73.2, 5.2f, 0.037f), Vector3.zero, Quaternion.identity, Vector3.one, paving);
            Static(Shapes.Ribbon(world, 117, 81.5, 129, 81.5, 5.5f, 0.036f), Vector3.zero, Quaternion.identity, Vector3.one, paving);

            foreach (Sector sector in world.Sectors)
            {
                Material marker = Paint(new Color(0.82f, 0.78f, 0.67f));
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6f;
                    double x = sector.X + Mathf.Cos(angle) * (sector.Radius - 0.24);
                    double y = sector.Y + Mathf.Sin(angle) * (sector.Radius - 0.24);
                    if (Blocked(world, x, y, 0.26) || VegaRouteTouches(world, x, y, 0.26)) continue;
                    Static(Shapes.Cube, session.ToWorld(x, y) + Vector3.up * 0.025f,
                        Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f), new Vector3(0.28f, 0.05f, 0.52f), marker);
                }
                if (sector.Name != "Era") continue;
                float r = (float)sector.Radius * 0.44f;
                Vector3 center = session.ToWorld(sector.X, sector.Y - 5.3);
                Static(Shapes.Disc, center + Vector3.up * 0.023f, Quaternion.identity,
                    new Vector3(r * 2f, 0.034f, r * 2f), paving);
                Material straw = Paint(new Color(0.78f, 0.65f, 0.42f));
                for (int i = 0; i < 13; i++)
                {
                    double x = sector.X - 5.4 + (i % 5) * 2.4;
                    double y = sector.Y - 7.2 + (i / 5) * 1.6;
                    if (Blocked(world, x, y, 0.7) || VegaRouteTouches(world, x, y, 0.7)) continue;
                    Static(Shapes.Disc, session.ToWorld(x, y) + Vector3.up * 0.055f, Quaternion.Euler(0f, i * 29f, 0f),
                        new Vector3(1.34f, 0.012f, 0.53f), straw);
                }
            }
        }

        /// <summary>Los olivos se agrupan en parcelas y las hortalizas quedan por debajo de la rodilla.</summary>
        private void VegaLandscape(World world)
        {
            Material oliveLight = Paint(new Color(0.43f, 0.49f, 0.34f));
            Material crop = Paint(new Color(0.31f, 0.42f, 0.24f));
            Material cropLight = Paint(new Color(0.46f, 0.49f, 0.27f));
            Material dryStalk = Paint(new Color(0.65f, 0.53f, 0.29f));

            for (int i = 0; i < VegaParcels.GetLength(0); i++)
            {
                int kind = (int)VegaParcels[i, 4];
                double stepX = kind == 0 ? 7.7 : kind == 1 ? 4.5 : 1.55;
                double stepY = kind == 0 ? 7.8 : kind == 1 ? 2.8 : 1.25;
                int row = 0;
                for (double y = VegaParcels[i, 1] + stepY / 2; y < VegaParcels[i, 3] - 0.7; y += stepY, row++)
                {
                    int col = 0;
                    for (double x = VegaParcels[i, 0] + stepX / 2; x < VegaParcels[i, 2] - 0.7; x += stepX, col++)
                    {
                        double clear = kind == 0 ? 1.7 : 0.55;
                        double px = x + (kind == 0 ? row % 2 * 1.1 : 0);
                        if (Blocked(world, px, y, clear) || VegaRouteTouches(world, px, y, clear)) continue;
                        Vector3 at = session.ToWorld(px, y);
                        float yaw = (row * 53 + col * 37 + i * 23) % 360;
                        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                        if (kind == 0)
                        {
                            float scale = 0.84f + (row + col * 3) % 5 * 0.05f;
                            Static(Shapes.Hex, at + Vector3.up * (0.95f * scale), turn, new Vector3(0.29f, 1.9f, 0.29f) * scale, oldTimber);
                            Static(Shapes.Ico, at + Vector3.up * (2.47f * scale), turn, new Vector3(2.8f, 1.45f, 2.4f) * scale, leaves);
                            Static(Shapes.Ico, at + turn * new Vector3(0.43f, 2.85f, 0.18f) * scale, turn, new Vector3(1.8f, 1.2f, 1.85f) * scale, oliveLight);
                        }
                        else if (kind == 2)
                        {
                            Static(Shapes.Ico, at + Vector3.up * 0.13f, turn, new Vector3(0.54f, 0.28f, 0.53f),
                                col % 3 == 0 ? cropLight : crop);
                        }
                        else if ((row + col * 2) % 3 != 0)
                        {
                            Static(Shapes.Wedge, at, turn, new Vector3(0.33f, 0.27f, 0.48f), dryStalk);
                        }
                    }
                }
            }

            if (VegaFurnitureFits(world, 78.4, 111, 0.7, 0.7))
                WoodenCrate(root.transform, session.ToWorld(78.4, 111), new Vector3(0.62f, 0.62f, 0.62f));
        }
    }
}
