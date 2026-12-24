using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Autoametralladora ligera y puestos de reaparición. Modelo propio, hecho con planchas: una silueta plausible de
    /// coche blindado sobre bastidor de camión, no la copia de un vehículo concreto.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private sealed class ArmorFigure
        {
            public Transform Turret;
            public Transform Muzzle;
            public Renderer[] Skin;
            public Material[] Clean;
            public bool Burnt;
            public float FlashUntil;
            public GameObject Flash;
        }

        private readonly Dictionary<int, ArmorFigure> armors = new Dictionary<int, ArmorFigure>();
        private readonly GameObject[] rallies = new GameObject[2];
        private Material burntPlate;

        private Transform Plate(Transform parent, Vector3 at, Vector3 size, Vector3 turn, Material m)
        {
            Transform t = Part(Shapes.Cube, parent, at, size, m);
            t.localRotation = Quaternion.Euler(turn);
            return t;
        }

        private TruckFigure BuildArmored(Vehicle v)
        {
            TruckFigure t = new TruckFigure();
            GameObject go = new GameObject("Blindado " + v.Id);
            go.transform.SetParent(root.transform, false);
            t.Root = go.transform;
            Color tone = v.Side == 0 ? new Color(0.5f, 0.53f, 0.37f) : new Color(0.66f, 0.59f, 0.44f);
            Material plate = Telas.Chapa(tone) ?? Paint(tone), dark = Telas.Chapa(new Color(0.12f, 0.12f, 0.11f)) ?? Paint(new Color(0.1f, 0.1f, 0.1f));
            Material steel = Telas.Hierro(new Color(0.2f, 0.21f, 0.23f)) ?? dark, tire = Paint(new Color(0.07f, 0.07f, 0.07f)), rim = plate, lamp = Paint(new Color(0.9f, 0.86f, 0.66f));
            Transform r = t.Root;
            // Bastidor y casco: morro en cuña, casamata de planchas inclinadas y cola más baja.
            Plate(r, new Vector3(0f, 0.6f, -0.1f), new Vector3(1.3f, 0.2f, 5.3f), Vector3.zero, dark);
            Plate(r, new Vector3(0f, 1.12f, -0.55f), new Vector3(1.9f, 0.86f, 3.0f), Vector3.zero, plate);
            Plate(r, new Vector3(0f, 1.1f, 1.95f), new Vector3(1.12f, 0.62f, 1.7f), Vector3.zero, plate);
            Plate(r, new Vector3(0f, 1.47f, 1.9f), new Vector3(1.0f, 0.06f, 1.75f), new Vector3(5f, 0f, 0f), plate);
            Plate(r, new Vector3(0f, 1.1f, 2.82f), new Vector3(1.0f, 0.6f, 0.06f), new Vector3(-8f, 0f, 0f), dark);
            for (int k = 0; k < 6; k++) Plate(r, new Vector3(-0.4f + 0.16f * k, 1.1f, 2.87f), new Vector3(0.05f, 0.54f, 0.04f), new Vector3(-8f, 0f, 0f), plate);
            Plate(r, new Vector3(0f, 1.82f, 0.86f), new Vector3(1.72f, 0.72f, 0.07f), new Vector3(-24f, 0f, 0f), plate);
            Plate(r, new Vector3(0f, 1.8f, -1.86f), new Vector3(1.66f, 0.66f, 0.07f), new Vector3(20f, 0f, 0f), plate);
            for (int side = -1; side <= 1; side += 2)
            {
                Plate(r, new Vector3(side * 0.86f, 1.82f, -0.5f), new Vector3(0.07f, 0.66f, 2.55f), new Vector3(0f, 0f, side * 12f), plate);
                // Puerta, bisagras, mirilla y tronera.
                Plate(r, new Vector3(side * 0.965f, 1.2f, 0.25f), new Vector3(0.04f, 0.72f, 0.7f), Vector3.zero, plate);
                for (int k = -1; k <= 1; k += 2) Plate(r, new Vector3(side * 0.99f, 1.2f + k * 0.24f, 0.55f), new Vector3(0.04f, 0.07f, 0.16f), Vector3.zero, steel);
                Plate(r, new Vector3(side * 0.905f, 1.86f, 0.25f), new Vector3(0.05f, 0.05f, 0.3f), new Vector3(0f, 0f, side * 12f), dark);
                Plate(r, new Vector3(side * 0.905f, 1.84f, -1.0f), new Vector3(0.05f, 0.09f, 0.09f), new Vector3(0f, 0f, side * 12f), dark);
                Plate(r, new Vector3(side * 0.42f, 1.86f, 0.9f), new Vector3(0.36f, 0.05f, 0.05f), new Vector3(-24f, 0f, 0f), dark);
                // Guardabarros, estribo, faro y persianas del motor.
                Plate(r, new Vector3(side * 0.88f, 0.98f, 2.0f), new Vector3(0.4f, 0.05f, 1.1f), new Vector3(4f, 0f, 0f), plate);
                Plate(r, new Vector3(side * 0.88f, 0.84f, 1.3f), new Vector3(0.4f, 0.05f, 0.5f), new Vector3(-40f, 0f, 0f), plate);
                Plate(r, new Vector3(side * 0.92f, 0.62f, 0.15f), new Vector3(0.36f, 0.05f, 1.9f), Vector3.zero, dark);
                Plate(r, new Vector3(side * 0.95f, 1.02f, -1.5f), new Vector3(0.36f, 0.05f, 1.25f), Vector3.zero, plate);
                Part(Shapes.Disc, r, new Vector3(side * 0.62f, 1.2f, 2.66f), new Vector3(0.22f, 0.14f, 0.22f), plate).localRotation = Quaternion.Euler(90f, 0f, 0f);
                Part(Shapes.Disc, r, new Vector3(side * 0.62f, 1.2f, 2.74f), new Vector3(0.18f, 0.02f, 0.18f), lamp).localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (int k = 0; k < 4; k++) Plate(r, new Vector3(side * 0.57f, 1.12f, 1.5f + k * 0.24f), new Vector3(0.03f, 0.34f, 0.12f), new Vector3(0f, side * 28f, 0f), dark);
                // Remaches en las juntas: es lo que hace leer la chapa como chapa.
                for (int k = 0; k < 11; k++) Part(Shapes.Ico, r, new Vector3(side * 0.96f, 1.52f, 0.86f - k * 0.28f), Vector3.one * 0.045f, steel);
                for (int k = 0; k < 11; k++) Part(Shapes.Ico, r, new Vector3(side * 0.96f, 0.74f, 0.86f - k * 0.28f), Vector3.one * 0.045f, steel);
            }
            Plate(r, new Vector3(0f, 2.14f, -0.5f), new Vector3(1.6f, 0.06f, 2.5f), Vector3.zero, plate);
            Plate(r, new Vector3(0f, 0.72f, 2.95f), new Vector3(1.7f, 0.12f, 0.08f), Vector3.zero, dark);
            Plate(r, new Vector3(0f, 1.15f, -2.12f), new Vector3(0.5f, 0.42f, 0.2f), Vector3.zero, dark);
            Part(Shapes.Disc, r, new Vector3(0f, 1.2f, -2.28f), new Vector3(0.7f, 0.2f, 0.7f), tire).localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Torreta redonda con la ametralladora en su mantelete.
            Transform turret = Pivot("Torreta", r, new Vector3(0f, 2.17f, -0.55f));
            Part(Shapes.Disc, turret, new Vector3(0f, 0.24f, 0f), new Vector3(1.12f, 0.48f, 1.12f), plate);
            Part(Shapes.Disc, turret, new Vector3(0f, 0.5f, 0f), new Vector3(0.98f, 0.05f, 0.98f), plate);
            Part(Shapes.Disc, turret, new Vector3(-0.12f, 0.54f, -0.1f), new Vector3(0.46f, 0.05f, 0.46f), dark);
            Plate(turret, new Vector3(0f, 0.26f, 0.54f), new Vector3(0.4f, 0.32f, 0.12f), Vector3.zero, plate);
            Part(Shapes.Disc, turret, new Vector3(0f, 0.26f, 0.86f), new Vector3(0.1f, 0.62f, 0.1f), steel).localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(Shapes.Disc, turret, new Vector3(0f, 0.26f, 1.26f), new Vector3(0.05f, 0.28f, 0.05f), steel).localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                Part(Shapes.Ico, turret, new Vector3(Mathf.Sin(a) * 0.565f, 0.08f, Mathf.Cos(a) * 0.565f), Vector3.one * 0.04f, steel);
            }
            List<Transform> spins = new List<Transform>(), steers = new List<Transform>();
            for (int side = -1; side <= 1; side += 2)
            {
                TruckWheel(r, side * 0.88f, 1.95f, 0.26f, tire, rim, true, spins, steers);
                TruckWheel(r, side * 0.94f, -1.5f, 0.24f, tire, rim, false, spins, steers);
                TruckWheel(r, side * 0.68f, -1.5f, 0.24f, tire, rim, false, spins, steers);
            }
            t.Spinning = spins.ToArray();
            t.Steered = steers.ToArray();
            ArmorFigure f = new ArmorFigure { Turret = turret, Muzzle = Pivot("Boca", turret, new Vector3(0f, 0.26f, 1.44f)), Skin = r.GetComponentsInChildren<Renderer>(true) };
            f.Clean = new Material[f.Skin.Length];
            for (int i = 0; i < f.Skin.Length; i++) f.Clean[i] = f.Skin[i].sharedMaterial;
            f.Flash = Part(Shapes.Ico, f.Muzzle, Vector3.zero, new Vector3(0.16f, 0.16f, 0.4f), Glow(new Color(1f, 0.78f, 0.38f))).gameObject;
            f.Flash.SetActive(false);
            armors[v.Id] = f;
            return t;
        }

        private void UpdateArmored(Vehicle v, TruckFigure t, float dt)
        {
            ArmorFigure f;
            if (!armors.TryGetValue(v.Id, out f) || f.Turret == null) return;
            if (f.Burnt != v.Wrecked)
            {
                f.Burnt = v.Wrecked;
                if (burntPlate == null) burntPlate = Telas.Chapa(new Color(0.07f, 0.06f, 0.055f)) ?? Paint(new Color(0.06f, 0.055f, 0.05f));
                for (int i = 0; i < f.Skin.Length; i++) if (f.Skin[i] != null) f.Skin[i].sharedMaterial = v.Wrecked ? burntPlate : f.Clean[i];
            }
            int gunner = v.Seats[Simulation.ArmorGunner];
            if (gunner >= 0)
            {
                Soldier s = session.Sim.Soldiers[gunner];
                Vector3 look = Quaternion.Inverse(t.Root.rotation) * new Vector3((float)s.LookX, 0f, -(float)s.LookY);
                if (look.sqrMagnitude > 0.001f) f.Turret.localRotation = Quaternion.Slerp(f.Turret.localRotation, Quaternion.Euler(0f, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0f), 1f - Mathf.Exp(-14f * dt));
            }
            if (f.Flash.activeSelf != Time.time < f.FlashUntil) f.Flash.SetActive(Time.time < f.FlashUntil);
            // Ardiendo: humo negro; muy dañada, algo de humo del motor.
            if (particles != null && (v.Wrecked || v.Health < 45.0) && Random.value < dt * (v.Wrecked ? 9f : 4f))
                Puff(t.Root.position + Vector3.up * 1.7f + t.Root.forward * (v.Wrecked ? 0f : 1.7f), v.Wrecked ? new Color(0.1f, 0.09f, 0.085f) : new Color(0.4f, 0.39f, 0.37f), Rand(0.7f, 1.3f), v.Wrecked ? 5f : 2.2f, 2.6f, new Vector3(Rand(0.2f, 0.6f), Rand(1.2f, 2f), Rand(-0.2f, 0.2f)));
        }

        /// <summary>Boca de la torreta de quien va de tirador.</summary>
        private bool TurretMuzzle(Soldier s, out Vector3 at)
        {
            ArmorFigure f = null;
            bool found = session.Sim.Gunning(s) && armors.TryGetValue(s.Riding, out f) && f.Muzzle != null;
            at = found ? f.Muzzle.position : Vector3.zero;
            if (found) f.FlashUntil = Time.time + 0.04f;
            return found;
        }

        /// <summary>Cabeceo y balanceo del vehículo sobre el terreno que pisa.</summary>
        private Quaternion OnSlope(Vector3 at, float yaw)
        {
            Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
            Vector3 f = flat * Vector3.forward, r = flat * Vector3.right;
            float pitch = Mathf.Atan2(FloorAt(at + f * 2f) - FloorAt(at - f * 2f), 4f), bank = Mathf.Atan2(FloorAt(at + r) - FloorAt(at - r), 2f);
            return flat * Quaternion.Euler(-pitch * Mathf.Rad2Deg, 0f, bank * Mathf.Rad2Deg);
        }

        private void ArmorEvent(GameEvent e)
        {
            if (e.Type == GameEvent.ArmorHit)
            {
                Vector3 at = session.ToWorld(e.X, e.Y) + Vector3.up * Rand(1f, 1.9f);
                Chips(at, 4, 4f, 0.025f, 0.12f, 0.5f);
                Puff(at, new Color(1f, 0.82f, 0.45f), 0.12f, 0.08f, 1.5f);
                return;
            }
            Vector3 c = session.ToWorld(e.X, e.Y);
            Blast(c + Vector3.up * 0.6f, true);
            for (int k = 0; k < 8; k++) Puff(c + new Vector3(Rand(-1f, 1f), Rand(1f, 2.4f), Rand(-1f, 1f)), new Color(0.12f, 0.1f, 0.09f), Rand(1.2f, 2.2f), Rand(4f, 7f), 2f, new Vector3(Rand(-0.3f, 0.5f), Rand(0.8f, 1.8f), Rand(-0.3f, 0.3f)));
        }

        /// <summary>El puesto del Ingeniero: toldo sobre dos palos, cajas y un banderín del color del bando.</summary>
        private void UpdateRallies()
        {
            for (int side = 0; side < 2; side++)
            {
                RallyPost p = session.Sim.Rallies[side];
                GameObject g = rallies[side];
                if (!p.Up)
                {
                    if (g != null) { Destroy(g); rallies[side] = null; }
                    continue;
                }
                Vector3 at = session.ToWorld(p.X, p.Y);
                if (g == null)
                {
                    g = new GameObject("Puesto de reaparición " + side);
                    g.transform.SetParent(root.transform, false);
                    rallies[side] = g;
                    Transform r = g.transform;
                    Material canvas = Telas.Lona(new Color(0.42f, 0.38f, 0.26f)) ?? Paint(new Color(0.42f, 0.38f, 0.26f)), wood = Paint(new Color(0.36f, 0.26f, 0.16f));
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Part(Shapes.Limb, r, new Vector3(0f, 0f, k * 1.1f), new Vector3(0.07f, 0.07f, 1.75f), wood).localRotation = Quaternion.Euler(-90f, 0f, 0f);
                        Plate(r, new Vector3(k * 0.62f, 1.18f, 0f), new Vector3(1.65f, 0.025f, 2.5f), new Vector3(0f, 0f, -k * 42f), canvas);
                    }
                    Plate(r, new Vector3(0.35f, 0.17f, 0.4f), new Vector3(0.75f, 0.34f, 0.42f), new Vector3(0f, 14f, 0f), wood);
                    Plate(r, new Vector3(0.3f, 0.47f, 0.42f), new Vector3(0.6f, 0.26f, 0.36f), new Vector3(0f, -8f, 0f), wood);
                    Plate(r, new Vector3(-0.35f, 0.16f, -0.45f), new Vector3(0.45f, 0.32f, 0.7f), new Vector3(0f, -20f, 0f), wood);
                    Part(Shapes.Limb, r, new Vector3(0f, 1.7f, 1.1f), new Vector3(0.05f, 0.05f, 1.1f), wood).localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    Plate(r, new Vector3(0.3f, 2.6f, 1.1f), new Vector3(0.6f, 0.34f, 0.02f), Vector3.zero, Paint(Look.Side[side]));
                }
                if ((g.transform.position - at).sqrMagnitude > 0.01f)
                {
                    g.transform.position = at;
                    g.transform.rotation = OnSlope(at, (float)(p.X * 37.0 % 360.0));
                }
            }
        }
    }
}
