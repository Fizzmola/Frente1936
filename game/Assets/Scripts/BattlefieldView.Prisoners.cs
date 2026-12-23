using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Rendición a la vista: quien se entrega suelta el arma y levanta los brazos; si nadie lo rescata, se incorpora y
    /// se va andando hacia la retaguardia de quien lo captura. Solo imagen: para el núcleo ya es una baja y volverá
    /// con los refuerzos, así que el prisionero es una figura aparte.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private sealed class Prisoner
        {
            public Figure Body;
            public double X, Y;
            public double AimX, AimY;
            public double Heading;
            public float Born;
        }

        private const int MaxPrisoners = 6;
        private const float PrisonerKneels = 2.2f;
        private const float PrisonerPace = 1.35f;
        private const float PrisonerLeaves = 20f;
        private readonly List<Prisoner> prisoners = new List<Prisoner>();
        private readonly List<GameObject> dropped = new List<GameObject>();
        private int[] lastOrders;

        private void ClearPrisoners()
        {
            // Las figuras cuelgan de la raíz del campo y desaparecen con ella.
            prisoners.Clear();
            dropped.Clear();
            lastOrders = null;
        }

        private void DropWeapon(Soldier s, Transform body)
        {
            GameObject arm = null;
            if (FiguraAnimada.Disponible)
                arm = FiguraAnimada.ArmaEnElSuelo(root.transform, s, session.ToWorld(s.X, s.Y) + body.right * 0.55f + body.forward * 0.35f, body.eulerAngles.y + 60f);
            if (arm == null) return;
            dropped.Add(arm);
            if (dropped.Count <= 12) return;
            Destroy(dropped[0]);
            dropped.RemoveAt(0);
        }

        private void TakePrisoner(GameEvent e)
        {
            if (figures == null || session.Sim == null) return;
            Soldier s = session.Sim.Soldiers[e.A];
            World world = session.Sim.World;
            Prisoner p = new Prisoner { X = e.X, Y = e.Y, Born = Time.time };
            p.Body = CreateFigure(s);
            p.Body.Root.name = "Prisionero " + s.Id;
            p.Body.HandsUp = 1f;
            p.Body.Crouch = 1f;
            Transform from = figures[e.A].Root.transform;
            p.Body.Root.transform.position = session.ToWorld(e.X, e.Y);
            p.Body.Root.transform.rotation = from.rotation;
            p.Body.Weapon.gameObject.SetActive(false);
            int captor = 1 - s.Side;
            p.AimX = world.BaseX[captor];
            p.AimY = world.BaseMiddle(captor);
            p.Heading = System.Math.Atan2(p.AimY - p.Y, p.AimX - p.X);
            prisoners.Add(p);
            if (prisoners.Count <= MaxPrisoners) return;
            Destroy(prisoners[0].Body.Root);
            prisoners.RemoveAt(0);
        }

        private void UpdateSurrenders(float dt)
        {
            foreach (Soldier s in session.Sim.Soldiers)
            {
                Figure f = figures[s.Id];
                if (s.Alive && s.Surrendered)
                {
                    if (!f.Yielded) DropWeapon(s, f.Root.transform);
                    f.Yielded = true;
                }
                else f.Yielded = false;
            }
            float step = session.Paused ? 0f : dt * session.TimeScale;
            for (int i = prisoners.Count - 1; i >= 0; i--)
            {
                Prisoner p = prisoners[i];
                float age = Time.time - p.Born;
                bool walking = age > PrisonerKneels + 0.6f && step > 0f;
                float moved = walking ? Walk(p, step) : 0f;
                Transform t = p.Body.Root.transform;
                t.position = session.ToWorld(p.X, p.Y);
                if (moved > 0f)
                {
                    Quaternion facing = Quaternion.LookRotation(new Vector3((float)System.Math.Cos(p.Heading), 0f, -(float)System.Math.Sin(p.Heading)));
                    t.rotation = Quaternion.Slerp(t.rotation, facing, 1f - Mathf.Exp(-4f * dt));
                }
                if (p.Body.Animated != null) p.Body.Animated.Rendido(age < PrisonerKneels, moved > 0f ? PrisonerPace : 0f);
                else PosePrisoner(p.Body, age < PrisonerKneels, moved);
                // Se retira cuando nadie lo mira; a la vista sigue andando hasta alejarse.
                if (age > PrisonerLeaves && !InSight(t.position + Vector3.up, 70f))
                {
                    Destroy(p.Body.Root);
                    prisoners.RemoveAt(i);
                }
            }
        }

        /// <summary>Un paso hacia la retaguardia rodeando lo que encuentra. Devuelve lo andado.</summary>
        private float Walk(Prisoner p, float dt)
        {
            World world = session.Sim.World;
            double want = System.Math.Atan2(p.AimY - p.Y, p.AimX - p.X);
            if ((p.AimX - p.X) * (p.AimX - p.X) + (p.AimY - p.Y) * (p.AimY - p.Y) < 16.0) return 0f;
            double length = PrisonerPace * System.Math.Min(dt, 0.2f);
            for (int k = 0; k < 9; k++)
            {
                // Abre el ángulo a un lado y a otro, empezando por el lado hacia el que ya iba.
                double turned = System.Math.Atan2(System.Math.Sin(p.Heading - want), System.Math.Cos(p.Heading - want));
                double side = turned >= 0.0 ? 1.0 : -1.0;
                double a = want + (k + 1) / 2 * 0.45 * (k % 2 == 1 ? side : -side);
                double cx = System.Math.Cos(a), cy = System.Math.Sin(a);
                if (world.Collides(p.X + cx * 0.9, p.Y + cy * 0.9) || world.Collides(p.X + cx * length, p.Y + cy * length)) continue;
                p.X += cx * length;
                p.Y += cy * length;
                p.Heading = a;
                return (float)length;
            }
            return 0f;
        }

        private static bool InSight(Vector3 point, float range)
        {
            Camera c = Camera.main;
            if (c == null) return false;
            Vector3 v = Reescalado.EnPantalla(c, point);
            return v.z > 0f && v.z < range && v.x > -40f && v.x < Screen.width + 40f && v.y > -40f && v.y < Screen.height + 40f;
        }

        /// <summary>Brazos en alto de la figura de cubos.</summary>
        private void RaiseArms(Figure f)
        {
            Transform t = f.Torso;
            float scale = f.Root.transform.localScale.y, up = Ease(f.HandsUp);
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? 1f : -1f;
                Vector3 shoulder = t.position + t.rotation * new Vector3(0.21f * x, 0.5f, 0f) * scale;
                Vector3 hand = t.position + t.rotation * Vector3.Lerp(new Vector3(0.3f * x, 0.25f, 0.3f), new Vector3(0.36f * x, 1.03f, 0.06f), up) * scale;
                PoseArm(f, side, shoulder, hand, f.Root.transform.right * x);
            }
        }

        private void PosePrisoner(Figure f, bool kneeling, float moved)
        {
            f.Crouch = Mathf.MoveTowards(f.Crouch, kneeling ? 1f : 0f, Time.deltaTime * 2f);
            f.Stride += moved * 3.2f;
            float amount = moved > 0f ? 0.5f : 0f, swing = Mathf.Sin(f.Stride) * 28f * amount;
            f.ThighL.localRotation = Quaternion.Euler(swing - f.Crouch * 80f, 0f, 0f);
            f.ThighR.localRotation = Quaternion.Euler(-swing - f.Crouch * 15f, 0f, 0f);
            f.ShinL.localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Sin(f.Stride)) * 50f * amount + f.Crouch * 85f, 0f, 0f);
            f.ShinR.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(f.Stride)) * 50f * amount + f.Crouch * 100f, 0f, 0f);
            f.Hips.localPosition = new Vector3(0f, 0.95f - f.Crouch * 0.42f, 0f);
            RaiseArms(f);
        }

        /// <summary>El jefe de escuadra hace un gesto con el brazo cuando su escuadra recibe una orden nueva.</summary>
        private void LeaderGestures()
        {
            Squad[] squads = session.Sim.Squads;
            if (lastOrders == null || lastOrders.Length != squads.Length)
            {
                lastOrders = new int[squads.Length];
                for (int i = 0; i < squads.Length; i++) lastOrders[i] = OrderKey(squads[i]);
                return;
            }
            for (int i = 0; i < squads.Length; i++)
            {
                Squad q = squads[i];
                int key = OrderKey(q);
                if (key == lastOrders[i]) continue;
                lastOrders[i] = key;
                if (q.LeaderId < 0 || q.LeaderId >= figures.Length) continue;
                Soldier s = session.Sim.Soldiers[q.LeaderId];
                Figure f = figures[q.LeaderId];
                if (!s.Alive || s.ControllerId != Soldier.AiController || f.Animated == null) continue;
                f.Animated.Gesto(q.Holding ? "Gesto_Alto" : q.Regrouping || q.Following ? "Gesto_Agruparse" : "Gesto_Avanzar");
            }
        }

        private static int OrderKey(Squad q)
        {
            return q.SectorIndex * 8 + (q.Holding ? 4 : 0) + (q.Regrouping ? 2 : 0) + (q.Following ? 1 : 0);
        }
    }
}
