using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Sonidos sintetizados al arrancar: ningún archivo externo. Provisional.</summary>
    public sealed class BattleAudio : MonoBehaviour
    {
        private const int Rate = 44100;
        private const int Voices = 28;

        private GameSession session;
        private CameraRig rig;
        private AudioSource[] pool;
        private AudioSource own;
        private int next;
        private AudioClip rifle;
        private AudioClip heavy;
        private AudioClip bolt;
        private AudioClip confirm;
        private AudioClip pain;
        private AudioClip signal;
        private AudioClip step;
        private float stride;

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
            rifle = Noise("Fusil", 0.55f, 14f, 0.2f, 70f);
            heavy = Noise("Apoyo", 0.28f, 22f, 0.28f, 95f);
            bolt = Noise("Cerrojo", 0.09f, 60f, 0.7f, 900f);
            step = Noise("Paso", 0.1f, 45f, 0.07f, 60f);
            pain = Noise("Impacto", 0.2f, 24f, 0.06f, 55f);
            confirm = Tone("Acierto", 0.07f, 1250f, 1250f);
            signal = Tone("Aviso", 0.7f, 440f, 660f);
            pool = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                GameObject holder = new GameObject("Voz " + i);
                holder.transform.SetParent(transform, false);
                pool[i] = holder.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 1f;
                pool[i].rolloffMode = AudioRolloffMode.Logarithmic;
                pool[i].minDistance = 5f;
                pool[i].maxDistance = 350f;
                pool[i].dopplerLevel = 0f;
            }
            own = gameObject.AddComponent<AudioSource>();
            own.playOnAwake = false;
            own.spatialBlend = 0f;
            session.Happened += OnEvent;
        }

        /// <summary>Ruido filtrado que se apaga, con un golpe grave al principio.</summary>
        private static AudioClip Noise(string label, float seconds, float decay, float brightness, float thump)
        {
            float[] data = new float[(int)(seconds * Rate)];
            System.Random random = new System.Random(label.Length * 31 + data.Length);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += ((float)random.NextDouble() * 2f - 1f - low) * brightness;
                float body = Mathf.Sin(t * thump * Mathf.PI * 2f) * Mathf.Exp(-t * decay * 1.6f) * 0.5f;
                data[i] = Mathf.Clamp((low * 1.4f + body) * Mathf.Exp(-t * decay), -1f, 1f);
            }
            return Clip(label, data);
        }

        private static AudioClip Tone(string label, float seconds, float from, float to)
        {
            float[] data = new float[(int)(seconds * Rate)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)data.Length;
                phase += (t < 0.5f ? from : to) / Rate * Mathf.PI * 2f;
                data[i] = Mathf.Sin(phase) * (1f - t) * 0.35f;
            }
            return Clip(label, data);
        }

        private static AudioClip Clip(string label, float[] data)
        {
            AudioClip clip = AudioClip.Create(label, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void At(AudioClip clip, Vector3 position, float volume)
        {
            AudioSource voice = pool[next];
            next = (next + 1) % pool.Length;
            voice.transform.position = position;
            voice.pitch = 0.93f + (next % 5) * 0.035f;
            voice.clip = clip;
            voice.volume = volume;
            voice.Play();
        }

        private void OnEvent(GameEvent e)
        {
            int me = rig.Subject();
            if (e.Type == GameEvent.SectorChange || e.Type == GameEvent.PhaseChange || e.Type == GameEvent.Secured)
            {
                own.PlayOneShot(signal, 0.6f);
                return;
            }
            Soldier who = session.Sim.Soldiers[e.A];
            if (e.Type == GameEvent.Shot)
            {
                AudioClip clip = who.Weapon.Automatic() ? heavy : rifle;
                if (e.A == me) own.PlayOneShot(clip, 0.8f);
                else At(clip, session.ToWorld(who.X, who.Y) + Vector3.up, 1f);
            }
            else if (e.Type == GameEvent.Reload)
            {
                if (e.A == me) own.PlayOneShot(bolt, 0.7f);
                else At(bolt, session.ToWorld(who.X, who.Y) + Vector3.up, 0.35f);
            }
            else if (e.Type == GameEvent.Hit)
            {
                if (e.B == me) own.PlayOneShot(confirm, 0.7f);
                if (e.A == me) own.PlayOneShot(pain, 1f);
            }
        }

        private void Update()
        {
            if (session.Sim == null || session.Paused) return;
            int me = rig.Subject();
            if (me < 0 || rig.Mode == ViewMode.Free) return;
            stride += (float)session.Sim.Soldiers[me].Speed * Time.deltaTime;
            if (stride < 1.7f) return;
            stride = 0f;
            own.PlayOneShot(step, 0.35f);
        }
    }
}
