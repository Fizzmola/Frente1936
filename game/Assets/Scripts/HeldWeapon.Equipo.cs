using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Equipo de clase en la mano, en primera persona: vendas, jeringuilla, caja de curas, caja de munición, martillo y
    /// prismáticos (Resources/Galeria/EnMano, de tools/blender/equipo_mano.py). Con un útil en la mano el arma se guarda,
    /// el útil sube desde abajo y cada uno tiene su gesto mientras se usa: vendar en círculos, pinchar y empujar el
    /// émbolo, martillear. Las cajas se llevan con las dos manos.
    /// </summary>
    public sealed partial class HeldWeapon
    {
        private sealed class Util
        {
            public Transform Root;
            /// <summary>Puntos de la mano derecha y la izquierda, en los ejes del útil (x derecha, y arriba, z adelante).</summary>
            public Vector3 Right;
            public Vector3? Left;
            /// <summary>Sitio del útil respecto al ojo, en reposo.</summary>
            public Vector3 Rest;
            public Vector3 Turn;
        }

        private readonly Dictionary<string, Util> utiles = new Dictionary<string, Util>();
        private Transform utilMount;
        private PlayerInput playerInput;
        private string utilShown;
        private float utilSince;
        private float utilUse;
        private Vector3 utilOffset;

        /// <summary>Para las capturas: el útil se ve en uso aunque no haya a quién curar (-equipo N -usar).</summary>
        public static bool PruebaUso;

        // Giro que deja cada malla en los ejes del útil, y puntos de agarre medidos sobre la malla de Blender.
        private static readonly Dictionary<string, Util> Plantilla = new Dictionary<string, Util>
        {
            // El rollo, de pie en el puño; la izquierda sujeta la punta de la venda.
            { "Vendas", new Util { Turn = new Vector3(0f, 0f, 90f), Right = new Vector3(0f, 0f, 0.068f), Left = new Vector3(-0.08f, -0.04f, 0f), Rest = new Vector3(0.1f, -0.24f, 0.5f) } },
            // Cogida como un punzón: aguja abajo y adelante, pulgar sobre el émbolo.
            { "Jeringuilla", new Util { Turn = new Vector3(70f, 0f, 0f), Right = new Vector3(0f, 0.015f, -0.005f), Left = null, Rest = new Vector3(0.14f, -0.14f, 0.45f) } },
            { "CajaCuras", new Util { Turn = Vector3.zero, Right = new Vector3(0.14f, 0f, 0f), Left = new Vector3(-0.14f, 0f, 0f), Rest = new Vector3(0f, -0.36f, 0.6f) } },
            { "CajaMunicion", new Util { Turn = Vector3.zero, Right = new Vector3(0.2f, 0.02f, 0f), Left = new Vector3(-0.2f, 0.02f, 0f), Rest = new Vector3(0f, -0.4f, 0.64f) } },
            // El martillo llega tumbado con la cabeza hacia -x (Unity refleja la x de Blender): de pie, cabeza arriba y algo adelantada.
            { "Martillo", new Util { Turn = new Vector3(35f, 0f, -90f), Right = new Vector3(0f, -0.082f, -0.057f), Left = null, Rest = new Vector3(0.18f, -0.18f, 0.5f) } },
            { "Prismaticos", new Util { Turn = Vector3.zero, Right = new Vector3(0.07f, -0.01f, -0.01f), Left = new Vector3(-0.07f, -0.01f, -0.01f), Rest = new Vector3(0f, -0.2f, 0.42f) } },
        };

        /// <summary>Lo que se coge con el puño cerrado; las cajas y los prismáticos, con las palmas.</summary>
        private static bool Empuna(string clave) { return clave == "Vendas" || clave == "Jeringuilla" || clave == "Martillo"; }

        /// <summary>Malla de la ranura que el jugador tiene en la mano, o null si lleva el arma.</summary>
        private static string UtilDe(Soldier me, int gadget)
        {
            // Con el arma en la mano, la tecla de vendar o de rehacer también saca lo que se está usando.
            if (gadget == 0)
            {
                if (me.BandageProgress > 0 && me.BandageTarget >= 0) return me.IsMedic && me.Intent.Revive ? "Jeringuilla" : "Vendas";
                if (me.RebuildTarget >= 0 && me.RebuildProgress > 0) return "Martillo";
                // Sin montar, el mortero se lleva en brazos.
                return me.Slot == 0 && me.Primary != null && me.Primary.Mortar && !Simulation.Planted(me) ? "Mortero" : null;
            }
            switch (gadget)
            {
                case 1: return "Vendas";
                case 2:
                    if (me.IsMedic) return "Jeringuilla";
                    if (me.Kind == Barricade.BuilderKind) return "CajaMunicion";
                    if (me.Kind == Arsenal.Officer || me.Kind == Arsenal.Sniper) return "Prismaticos";
                    return "Martillo";
                case 3: return me.IsMedic ? "CajaCuras" : me.Kind == Arsenal.Engineer && me.Mines > 0 ? "Mina" : null;
                default: return null;
            }
        }

        /// <summary>La misma mina que queda en el suelo, cogida por los lados.</summary>
        private Util MinaEnMano()
        {
            if (utilMount == null)
            {
                utilMount = new GameObject("Equipo en la mano").transform;
                utilMount.SetParent(holder, false);
            }
            Util u = new Util { Right = new Vector3(0.165f, 0.03f, 0f), Left = new Vector3(-0.165f, 0.03f, 0f), Rest = new Vector3(0f, -0.3f, 0.55f) };
            u.Root = new GameObject("Mina").transform;
            u.Root.SetParent(utilMount, false);
            Transform m = view.MinaSuelta(u.Root);
            m.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            foreach (Renderer r in u.Root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            u.Root.gameObject.SetActive(false);
            return u;
        }

        private Util UtilModel(string clave)
        {
            Util u;
            if (utiles.TryGetValue(clave, out u)) return u;
            if (clave == "Mortero") return utiles[clave] = MorteroEnBrazos();
            if (clave == "Mina") return utiles[clave] = MinaEnMano();
            u = null;
            Util p;
            GameObject prefab = Resources.Load<GameObject>("Galeria/EnMano/" + clave);
            if (prefab != null && Plantilla.TryGetValue(clave, out p))
            {
                if (utilMount == null)
                {
                    utilMount = new GameObject("Equipo en la mano").transform;
                    utilMount.SetParent(holder, false);
                }
                u = new Util { Right = p.Right, Left = p.Left, Rest = p.Rest, Turn = p.Turn };
                u.Root = new GameObject(clave).transform;
                u.Root.SetParent(utilMount, false);
                GameObject g = Instantiate(prefab, u.Root);
                g.transform.localPosition = Vector3.zero;
                g.transform.localRotation = Quaternion.Euler(p.Turn);
                g.transform.localScale = Vector3.one;
                foreach (Collider c in g.GetComponentsInChildren<Collider>(true)) Destroy(c);
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                u.Root.gameObject.SetActive(false);
            }
            utiles[clave] = u;
            return u;
        }

        /// <summary>
        /// Con un útil en la mano lo coloca, mueve los brazos y devuelve true; sin útil deja el arma como estaba.
        /// </summary>
        private bool UtilEnMano(Soldier me)
        {
            if (playerInput == null) playerInput = GetComponent<PlayerInput>();
            bool propio = session.Seat != null && session.Seat.SoldierId == me.Id;
            string clave = propio && playerInput != null ? UtilDe(me, playerInput.Gadget) : null;
            Util u = clave != null ? UtilModel(clave) : null;
            if (u == null) clave = null;
            if (clave != utilShown)
            {
                if (utilShown != null && utiles[utilShown] != null) utiles[utilShown].Root.gameObject.SetActive(false);
                if (clave != null)
                {
                    u.Root.gameObject.SetActive(true);
                    utilSince = Time.time;
                    utilOffset = u.Rest + new Vector3(0.05f, -0.4f, 0f);
                    bool fist = Empuna(clave);
                    right.Flat.SetActive(!fist);
                    right.Fist.gameObject.SetActive(fist);
                    left.Flat.SetActive(true);
                    left.Fist.gameObject.SetActive(false);
                    if (left.Palm != null) left.Palm.gameObject.SetActive(false);
                    left.Pinch.gameObject.SetActive(false);
                    right.Pinch.gameObject.SetActive(false);
                }
                else
                {
                    // De vuelta al arma: vuelve a elegir las manos del arma y la saca desde abajo.
                    skinGun = -1;
                    skinKey = null;
                    offset = new Vector3(0.1f, -0.45f, 0.1f);
                }
                gunMount.gameObject.SetActive(clave == null);
                utilShown = clave;
            }
            if (clave == null) return false;

            float dt = Time.deltaTime, t = Time.time;
            Soldier target = me.BandageTarget >= 0 && me.BandageTarget < session.Sim.Soldiers.Length ? session.Sim.Soldiers[me.BandageTarget] : null;
            bool working;
            switch (clave)
            {
                case "Vendas": working = target != null && me.BandageProgress > 0 && target.Alive; break;
                case "Jeringuilla": working = target != null && me.BandageProgress > 0 && !target.Alive; break;
                case "Martillo": working = me.RebuildTarget >= 0 && me.RebuildProgress > 0; break;
                default: working = false; break;
            }
            working |= PruebaUso;
            utilUse = Mathf.MoveTowards(utilUse, working ? 1f : 0f, dt * 4f);

            // Gesto de cada útil: desplazamiento (ojo) y giro (alrededor del agarre).
            Vector3 move = Vector3.zero, spin = Vector3.zero;
            float w = Ease(utilUse);
            switch (clave)
            {
                case "Vendas":
                {
                    // Vueltas de venda: las dos manos giran juntas delante del pecho y el rollo rueda.
                    float a = t * 7.5f;
                    move = new Vector3(Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.035f, 0.04f) * w + new Vector3(-0.04f, -0.03f, 0.04f) * w;
                    spin = new Vector3(-a * Mathf.Rad2Deg * 0.25f * w, 0f, 0f);
                    break;
                }
                case "Jeringuilla":
                {
                    // Pinchar: se adelanta y baja, se clava, el pulgar empuja (pequeño giro) y vuelve.
                    float c = Mathf.Repeat(t / 1.5f, 1f);
                    float stab = c < 0.25f ? Ease(c / 0.25f) : c < 0.75f ? 1f : 1f - Ease((c - 0.75f) / 0.25f);
                    float press = c > 0.3f && c < 0.7f ? Mathf.Sin((c - 0.3f) / 0.4f * Mathf.PI) : 0f;
                    move = new Vector3(-0.06f, -0.1f, 0.12f) * stab * w + new Vector3(0f, 0f, 0.012f) * press * w;
                    spin = new Vector3(35f * stab * w, -15f * stab * w, 0f);
                    break;
                }
                case "Martillo":
                {
                    // Martillazo: sube despacio y baja de golpe, dos por segundo.
                    float c = Mathf.Repeat(t / 0.5f, 1f);
                    float swing = c < 0.65f ? Ease(c / 0.65f) : 1f - (c - 0.65f) / 0.35f;
                    spin = new Vector3((-55f * swing + 25f) * w, 0f, 0f);
                    move = new Vector3(-0.04f, -0.06f + 0.05f * swing, 0.06f) * w;
                    break;
                }
            }

            // Sube al sacarlo, y se mece al andar y respirar como el arma.
            float since = (t - utilSince) / 0.3f;
            float rise = since < 1f ? 1f - Ease(since) : 0f;
            sway += (float)me.Speed * dt * 3.1f;
            float step = me.Speed > 0.5 ? 1f : 0f;
            Vector3 bob = new Vector3(Mathf.Sin(sway) * 0.012f, -Mathf.Abs(Mathf.Cos(sway)) * 0.01f, 0f) * step * (1f - w * 0.6f);
            float breath = Mathf.Sin(t * 1.6f) * 0.004f;
            utilOffset = Vector3.Lerp(utilOffset, u.Rest + move, dt * 14f);
            holder.localPosition = Vector3.zero;
            holder.localRotation = Quaternion.identity;
            utilMount.localPosition = utilOffset + bob + new Vector3(0f, breath - 0.4f * rise, 0f);
            utilMount.localRotation = Quaternion.Euler(spin + new Vector3(20f * rise, -6f, 0f));
            foreach (KeyValuePair<string, Util> kv in utiles)
                if (kv.Value != null) kv.Value.Root.localPosition = Vector3.zero;

            // Brazos: el puño derecho cierra sobre el agarre; la izquierda sujeta o queda fuera de la vista.
            Transform cam = rig.CameraTransform;
            Vector3 shoulderR = cam.position + cam.rotation * new Vector3(0.2f, -0.3f, -0.06f);
            Vector3 shoulderL = cam.position + cam.rotation * new Vector3(-0.18f, -0.29f, 0.05f);
            Quaternion facing = utilMount.rotation;
            Vector3 handR = utilMount.TransformPoint(u.Right);
            if (Empuna(clave)) Hold(right, shoulderR, handR, facing, ManoAgarre.MunecaPuno, cam.rotation * new Vector3(0.7f, -1f, -0.2f), cam);
            else
            {
                Pose(right, shoulderR, handR, cam.rotation * new Vector3(0.7f, -1f, -0.2f), cam);
                right.Hand.rotation = facing * Quaternion.Euler(0f, 0f, -75f);
            }
            Vector3 handL = u.Left.HasValue ? utilMount.TransformPoint(u.Left.Value) : cam.position + cam.rotation * new Vector3(-0.3f, -0.62f, 0.12f);
            Pose(left, shoulderL, handL, cam.rotation * new Vector3(-0.5f, -1f, -0.1f), cam);
            if (u.Left.HasValue) left.Hand.rotation = facing * Quaternion.Euler(0f, 0f, 75f);
            flash.gameObject.SetActive(false);
            return true;
        }
    }
}
