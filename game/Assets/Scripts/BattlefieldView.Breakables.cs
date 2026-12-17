using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Revisión 5, bloque C: muros y vallas destructibles. Cada pieza tiene tres variantes preparadas (entera, medio
    /// derruida y escombros) y solo se enciende la del estado que dice el núcleo; el daño se ve con grietas y piedras
    /// caídas. Sin física: la colisión y la vista son del núcleo, esto es solo imagen.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private sealed class BreakableView
        {
            public Breakable Source;
            public Transform Whole, Cracks, Partial, Rubble;
            public Vector3 Center;
            public float Length;
            public int Shown = -1;
        }

        private BreakableView[] breakableViews;

        private static bool IsBreakableBody(World world, Obstacle o)
        {
            foreach (Breakable b in world.Breakables) if (ReferenceEquals(b.Body, o)) return true;
            return false;
        }

        private void BuildBreakables(World world)
        {
            breakableViews = new BreakableView[world.Breakables.Length];
            Material dark = Paint(new Color(0.3f, 0.27f, 0.23f));
            for (int i = 0; i < breakableViews.Length; i++)
            {
                Breakable b = world.Breakables[i];
                float sx = (float)(b.Body.X1 - b.Body.X0);
                float sz = (float)(b.Body.Y1 - b.Body.Y0);
                bool along = sx >= sz;
                float length = Mathf.Max(sx, sz);
                float depth = Mathf.Min(sx, sz);
                Vector3 c = session.ToWorld((b.Body.X0 + b.Body.X1) / 2.0, (b.Body.Y0 + b.Body.Y1) / 2.0);
                BreakableView v = new BreakableView { Source = b, Center = new Vector3(c.x, 0f, c.z), Length = length };
                Transform pivot = Pivot((b.Wall ? "Muro destructible " : "Valla destructible ") + (i + 1), root.transform, v.Center);
                pivot.localRotation = Quaternion.Euler(0f, along ? 0f : 90f, 0f);
                System.Random r = new System.Random(6100 + i);
                float half = length / 2f;
                v.Whole = Pivot("Entero", pivot, Vector3.zero);
                v.Cracks = Pivot("Dañado", pivot, Vector3.zero);
                v.Partial = Pivot("Medio derruido", pivot, Vector3.zero);
                v.Rubble = Pivot("Escombros", pivot, Vector3.zero);
                if (b.Wall)
                {
                    // Tapia de mampostería de 2,4 m con albardilla.
                    Part(Shapes.Cube, v.Whole, new Vector3(0f, 1.2f, 0f), new Vector3(length, 2.4f, depth), stone);
                    Part(Shapes.Cube, v.Whole, new Vector3(0f, 2.44f, 0f), new Vector3(length + 0.06f, 0.1f, depth + 0.1f), stone);
                    // Dañada: grietas oscuras y piedras caídas al pie, por las dos caras.
                    for (int k = 0; k < 3; k++)
                    {
                        float x = ((float)r.NextDouble() - 0.5f) * length * 0.8f;
                        for (int face = -1; face <= 1; face += 2)
                            Piece(Shapes.Cube, v.Cracks, new Vector3(x, 1.3f, face * (depth / 2f + 0.005f)), new Vector3(0f, 0f, 20f + (float)r.NextDouble() * 40f), new Vector3(0.06f, 1.1f, 0.01f), dark);
                        Piece(Shapes.Ico, v.Cracks, new Vector3(x, 0.12f, (k % 2 == 0 ? 1f : -1f) * (depth / 2f + 0.3f)), new Vector3(0f, (float)r.NextDouble() * 360f, 0f), new Vector3(0.4f, 0.22f, 0.35f), stone);
                    }
                    // Medio derruida: base de 0,9 m con dientes irregulares; deja ver y saltar.
                    Part(Shapes.Cube, v.Partial, new Vector3(0f, 0.45f, 0f), new Vector3(length, 0.9f, depth), stone);
                    for (float x = -half + 0.35f; x < half - 0.2f; x += 0.7f)
                    {
                        float h = 0.1f + (float)r.NextDouble() * 0.45f;
                        Piece(Shapes.Cube, v.Partial, new Vector3(x, 0.9f + h / 2f, 0f), new Vector3(0f, 0f, (float)r.NextDouble() * 10f - 5f), new Vector3(0.55f, h, depth * 0.9f), stone);
                    }
                    Scatter(v.Partial, r, length, depth, 6, 0.5f);
                    Scatter(v.Rubble, r, length, depth, 12, 0.75f);
                }
                else if (depth >= 0.6f)
                {
                    // Muro bajo de piedra seca (1 m), como las cercas de los corrales.
                    Part(Shapes.Cube, v.Whole, new Vector3(0f, 0.45f, 0f), new Vector3(length, 0.9f, depth * 0.9f), stone);
                    for (float x = -half + 0.4f; x < half; x += 0.9f)
                        Piece(Shapes.Ico, v.Whole, new Vector3(x, 0.95f, 0f), new Vector3(0f, (float)r.NextDouble() * 360f, 0f), new Vector3(0.6f, 0.3f, depth * 0.6f), stone);
                    Scatter(v.Cracks, r, length, depth, 3, 0.4f);
                    Scatter(v.Rubble, r, length, depth, 9, 0.6f);
                }
                else
                {
                    // Valla de madera: postes y dos travesaños, 1,1 m.
                    for (float x = -half + 0.1f; x <= half; x += 1.5f)
                        Part(Shapes.Cube, v.Whole, new Vector3(x, 0.55f, 0f), new Vector3(0.12f, 1.1f, 0.12f), wood);
                    for (int rail = 0; rail < 2; rail++)
                        Part(Shapes.Cube, v.Whole, new Vector3(0f, 0.45f + rail * 0.45f, 0f), new Vector3(length, 0.1f, 0.05f), wood);
                    // Dañada: un travesaño suelto en el suelo.
                    Piece(Shapes.Cube, v.Cracks, new Vector3(0.2f, 0.05f, depth / 2f + 0.35f), new Vector3(0f, 12f, 0f), new Vector3(length * 0.45f, 0.08f, 0.05f), wood);
                    // Destruida: postes partidos y tablas por el suelo.
                    for (float x = -half + 0.1f; x <= half; x += 1.5f)
                        Piece(Shapes.Cube, v.Rubble, new Vector3(x, 0.15f, 0f), new Vector3((float)r.NextDouble() * 20f - 10f, 0f, (float)r.NextDouble() * 20f - 10f), new Vector3(0.12f, 0.3f, 0.12f), wood);
                    for (int k = 0; k < 4; k++)
                        Piece(Shapes.Cube, v.Rubble, new Vector3(((float)r.NextDouble() - 0.5f) * length, 0.04f, ((float)r.NextDouble() - 0.5f) * 1.2f), new Vector3(0f, (float)r.NextDouble() * 180f, 0f), new Vector3(1.2f, 0.06f, 0.1f), wood);
                }
                breakableViews[i] = v;
                Show(v);
            }
        }

        private void Scatter(Transform parent, System.Random r, float length, float depth, int count, float size)
        {
            for (int k = 0; k < count; k++)
            {
                float s = size * (0.5f + (float)r.NextDouble() * 0.6f);
                Vector3 at = new Vector3(((float)r.NextDouble() - 0.5f) * length, s * 0.25f, ((float)r.NextDouble() - 0.5f) * (depth + 1.4f));
                Piece(Shapes.Ico, parent, at, new Vector3((float)r.NextDouble() * 40f, (float)r.NextDouble() * 360f, 0f), new Vector3(s * 1.3f, s * 0.6f, s), stone);
            }
        }

        private static void Show(BreakableView v)
        {
            int state = v.Source.State;
            if (state == v.Shown) return;
            v.Shown = state;
            v.Whole.gameObject.SetActive(state <= Breakable.Damaged);
            v.Cracks.gameObject.SetActive(state == Breakable.Damaged);
            v.Partial.gameObject.SetActive(state == Breakable.Partial);
            v.Rubble.gameObject.SetActive(state == Breakable.Destroyed);
        }

        /// <summary>Lleva cada pieza al estado del núcleo; vale también tras cargar una partida.</summary>
        private void UpdateBreakables()
        {
            if (breakableViews == null) return;
            foreach (BreakableView v in breakableViews) Show(v);
        }

        private void BreakableEvent(GameEvent e)
        {
            if (breakableViews == null || e.B < 0 || e.B >= breakableViews.Length) return;
            BreakableView v = breakableViews[e.B];
            Color dust = new Color(0.66f, 0.58f, 0.45f);
            Color pale = new Color(0.74f, 0.69f, 0.6f);
            int puffs = e.Type == GameEvent.StructureRepaired ? 4 : v.Source.Wall ? 9 : 5;
            float big = e.Type == GameEvent.StructureRepaired ? 0.6f : 1.8f;
            for (int k = 0; k < puffs; k++)
            {
                Vector3 at = v.Center + new Vector3(Rand(-0.45f, 0.45f) * v.Length, Rand(0.4f, 1.8f), Rand(-0.6f, 0.6f));
                Puff(at, k % 2 == 0 ? dust : pale, big * 0.6f, big * 2.4f, 1.8f, new Vector3(Rand(-0.2f, 0.2f), Rand(0.15f, 0.45f), Rand(-0.2f, 0.2f)));
            }
            if (e.Type == GameEvent.StructureChanged) Chips(v.Center + Vector3.up * 1.2f, v.Source.Wall ? 14 : 10, 4.5f, 0.08f, v.Source.Wall ? 0.35f : 0.8f, 5f);
            Show(v);
        }
    }
}
