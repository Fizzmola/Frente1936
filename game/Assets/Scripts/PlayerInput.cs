using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Convierte teclado y ratón en la misma intención que usa la IA.</summary>
    public sealed class PlayerInput : MonoBehaviour
    {
        private readonly Intent intent = new Intent();
        private GameSession session;
        private CameraRig rig;
        private bool crouched;

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
        }

        private void Update()
        {
            if (session.Sim == null) return;
            if (Input.GetKeyDown(KeyCode.Escape)) SetCursor(false);
            if (Input.GetMouseButtonDown(0) && !session.Paused && !session.Sim.Finished && GUIUtility.hotControl == 0) SetCursor(true);
            if (session.Paused || session.Sim.Finished) SetCursor(false);
            if (Input.GetKeyDown(KeyCode.P)) session.Paused = !session.Paused;
            if (Input.GetKeyDown(KeyCode.C)) crouched = !crouched;
            if (session.Seat != null && session.Seat.SoldierId >= 0 && Input.GetKeyDown(KeyCode.Tab)) session.Seat.Next(session.Sim);
        }

        private static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>Se llama antes de cada paso de la simulación.</summary>
        public void SubmitIntent()
        {
            if (session.Seat == null || session.Seat.SoldierId < 0) return;
            Quaternion heading = Quaternion.Euler(0f, rig.Yaw, 0f);
            Vector3 look = heading * Vector3.forward;
            Vector3 move = heading * new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            intent.LookX = look.x;
            intent.LookY = -look.z;
            intent.MoveX = move.x;
            intent.MoveY = -move.z;
            intent.Run = Input.GetKey(KeyCode.LeftShift);
            if (intent.Run && move.sqrMagnitude > 0.1f) crouched = false;
            intent.Crouch = crouched;
            intent.Fire = Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButton(0);
            session.Sim.Submit(GameSession.PlayerId, session.Seat.SoldierId, intent);
        }
    }
}
