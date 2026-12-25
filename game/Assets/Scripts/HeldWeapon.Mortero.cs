using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// El mortero en primera persona: en brazos mientras se lleva (tubo con el bípode plegado) y en el suelo, delante
    /// del soldado, cuando está montado. Los demás lo ven con las piezas de su muñeco.
    /// </summary>
    public sealed partial class HeldWeapon
    {
        // Medidas de la malla (tools/blender/armas.py): pie y boca del tubo, y collar del bípode.
        private static readonly Vector3 TuboPie = new Vector3(0f, 0.062f, -0.03f);
        private static readonly Vector3 TuboBoca = new Vector3(0f, 0.565f, 0.325f);
        /// <summary>Metros entre el soldado arrodillado y la placa.</summary>
        private const float MorteroDelante = 0.95f;

        private GameObject morteroSuelo;

        /// <summary>Tubo y bípode plegado contra él, cruzados delante del pecho y cogidos con las dos manos.</summary>
        private Util MorteroEnBrazos()
        {
            GameObject tubo = Resources.Load<GameObject>("Galeria/Piezas/03_Mortero"), patas = Resources.Load<GameObject>("Galeria/Piezas/03_Mortero_bipode");
            if (tubo == null) return null;
            if (utilMount == null)
            {
                utilMount = new GameObject("Equipo en la mano").transform;
                utilMount.SetParent(holder, false);
            }
            Vector3 eje = TuboBoca - TuboPie, medio = TuboPie + eje * 0.5f;
            Util u = new Util { Rest = new Vector3(0.05f, -0.3f, 0.7f) };
            u.Root = new GameObject("Mortero").transform;
            u.Root.SetParent(utilMount, false);
            // Boca adelante, arriba y a la izquierda.
            Quaternion giro = Quaternion.LookRotation(new Vector3(-0.62f, 0.34f, 0.7f), Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(eje, Vector3.up));
            Transform pose = new GameObject("Pose").transform;
            pose.SetParent(u.Root, false);
            pose.localRotation = giro;
            pose.localPosition = -(giro * medio);
            GaleriaMuneco.Colgar(tubo, Turned(pose, Vector3.zero));
            if (patas != null)
            {
                // Las patas giran sobre su collar hasta quedar a lo largo del tubo, hacia el pie.
                Vector3 collar = TuboPie + eje.normalized * 0.375f;
                Vector3 abiertas = new Vector3(0f, 0.014f, 0.425f) - (collar + new Vector3(0f, -0.03f, 0.03f));
                Transform charnela = new GameObject("Bípode plegado").transform;
                charnela.SetParent(pose, false);
                charnela.localPosition = collar;
                charnela.localRotation = Quaternion.FromToRotation(abiertas, -eje);
                GaleriaMuneco.Colgar(patas, Turned(charnela, -collar));
            }
            foreach (Renderer r in u.Root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            u.Right = giro * (eje * -0.36f) + new Vector3(0.02f, -0.045f, 0f);
            u.Left = giro * (eje * 0.3f) + new Vector3(-0.01f, -0.05f, 0f);
            u.Root.gameObject.SetActive(false);
            return u;
        }

        /// <summary>Montado (o montándose), el mortero está en el suelo mirando hacia donde se plantó.</summary>
        private void MorteroEnSuelo(Soldier me)
        {
            bool ver = me != null && me.Alive && me.Riding < 0 && me.Primary != null && me.Primary.Mortar && Simulation.Planted(me)
                && rig.Mode == ViewMode.FirstPerson && !session.InMenu && !session.AwaitingDeploy;
            if (ver && morteroSuelo == null)
            {
                GameObject malla = Resources.Load<GameObject>("Galeria/Armas/mortero_ligero");
                if (malla == null) return;
                morteroSuelo = new GameObject("Mortero montado");
                GaleriaMuneco.Colgar(malla, Turned(morteroSuelo.transform, Vector3.zero));
            }
            if (morteroSuelo == null) return;
            if (morteroSuelo.activeSelf != ver) morteroSuelo.SetActive(ver);
            if (!ver) return;
            Vector3 frente = new Vector3((float)me.ArcX, 0f, -(float)me.ArcY);
            if (frente.sqrMagnitude < 0.0001f) frente = Vector3.forward;
            frente = frente.normalized;
            double x = me.X + frente.x * MorteroDelante, y = me.Y - frente.z * MorteroDelante;
            Vector3 sitio = session.ToWorld(x, y), pies = session.ToWorld(me.X, me.Y);
            // En un escalón o un talud no se hunde ni flota lejos de los pies.
            sitio.y = Mathf.Clamp(sitio.y, pies.y - 0.3f, pies.y + 0.3f);
            morteroSuelo.transform.SetPositionAndRotation(sitio, Quaternion.LookRotation(frente, Vector3.up));
        }
    }
}
