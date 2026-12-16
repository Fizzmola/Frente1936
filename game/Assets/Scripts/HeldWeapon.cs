using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Arma en primera persona: posición, apuntado, retroceso y recarga. Provisional.</summary>
    public sealed class HeldWeapon : MonoBehaviour
    {
        private GameSession session;
        private CameraRig rig;
        private GameObject rifle;
        private GameObject support;
        private Transform holder;
        private float kick;
        private float sway;
        private Vector3 offset;

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
            GameObject root = new GameObject("Arma en primera persona");
            holder = root.transform;
            holder.SetParent(rig.CameraTransform, false);
            rifle = Build(false);
            support = Build(true);
            session.Happened += OnEvent;
        }

        private GameObject Build(bool heavy)
        {
            GameObject gun = new GameObject(heavy ? "Arma de apoyo" : "Fusil");
            gun.transform.SetParent(holder, false);
            Color wood = new Color(0.36f, 0.22f, 0.13f);
            Color steel = new Color(0.2f, 0.21f, 0.23f);
            BattlefieldView view = GetComponent<BattlefieldView>();
            // Culata, guardamanos, cañón, cerrojo, punto de mira y alza.
            view.Box(gun.transform, new Vector3(0f, -0.06f, -0.12f), new Vector3(0.05f, 0.12f, 0.3f), wood);
            view.Box(gun.transform, new Vector3(0f, -0.03f, 0.25f), new Vector3(0.045f, 0.05f, 0.55f), wood);
            view.Box(gun.transform, new Vector3(0f, 0.005f, 0.45f), new Vector3(heavy ? 0.035f : 0.02f, heavy ? 0.035f : 0.02f, 0.8f), steel);
            view.Box(gun.transform, new Vector3(0.04f, 0f, 0.02f), new Vector3(0.06f, 0.018f, 0.018f), steel);
            view.Box(gun.transform, new Vector3(0f, 0.03f, 0.83f), new Vector3(0.006f, 0.03f, 0.01f), steel);
            view.Box(gun.transform, new Vector3(-0.012f, 0.028f, 0.1f), new Vector3(0.008f, 0.022f, 0.012f), steel);
            view.Box(gun.transform, new Vector3(0.012f, 0.028f, 0.1f), new Vector3(0.008f, 0.022f, 0.012f), steel);
            if (heavy) view.Box(gun.transform, new Vector3(0f, 0.11f, 0.08f), new Vector3(0.03f, 0.16f, 0.09f), steel);
            foreach (Renderer r in gun.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return gun;
        }

        private void OnEvent(GameEvent e)
        {
            if (e.Type == GameEvent.Shot && e.A == rig.Subject()) kick = 1f;
        }

        private void LateUpdate()
        {
            int subject = session.Sim == null ? -1 : rig.Subject();
            bool show = subject >= 0 && !session.InMenu && !session.AwaitingDeploy && rig.Mode == ViewMode.FirstPerson && session.Sim.Soldiers[subject].Alive;
            if (holder.gameObject.activeSelf != show) holder.gameObject.SetActive(show);
            if (!show) return;
            Soldier me = session.Sim.Soldiers[subject];
            bool heavy = me.Weapon.Automatic();
            rifle.SetActive(!heavy);
            support.SetActive(heavy);

            kick = Mathf.Lerp(kick, 0f, Time.deltaTime * 9f);
            sway += (float)me.Speed * Time.deltaTime * 2.2f;
            bool reloading = me.ReloadUntil > 0;
            bool aiming = me.Intent.Aim && !reloading;
            Vector3 rest = aiming ? new Vector3(0f, -0.065f, 0.22f) : new Vector3(0.17f, -0.17f, 0.32f);
            if (reloading) rest = new Vector3(0.14f, -0.26f, 0.26f);
            offset = Vector3.Lerp(offset, rest, Time.deltaTime * 11f);
            float bob = me.Speed > 0.5 ? Mathf.Sin(sway) * (aiming ? 0.002f : 0.011f) : 0f;
            holder.localPosition = offset + new Vector3(bob, Mathf.Abs(bob), -kick * 0.07f);
            holder.localRotation = Quaternion.Euler(-kick * 5f + (reloading ? 24f : 0f), 0f, reloading ? 18f : 0f);
        }
    }
}
