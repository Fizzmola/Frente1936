using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Sonido del frente, sintetizado al arrancar: ningún archivo externo. Provisional.
    /// Disparos en 3D, pasos, impactos, viento de fondo y un cañoneo lejano que no representa nada de la batalla.
    /// </summary>
    public sealed class BattleAudio : MonoBehaviour
    {
        private const int Voices = 32;

        private GameSession session;
        private CameraRig rig;
        private AudioSource[] pool;
        private AudioSource own;
        private AudioSource wind;
        private AudioSource far;
        private int next;
        private AudioClip rifle;
        private AudioClip heavy;
        private AudioClip smg;
        private AudioClip bolt;
        private AudioClip confirm;
        private AudioClip pain;
        private AudioClip signal;
        private AudioClip step;
        private AudioClip snap;
        private AudioClip rumble;
        private float stride;
        private float nextRumble;

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
            rifle = Synth.Noise("Fusil", 0.6f, 12f, 0.22f, 70f, 1);
            heavy = Synth.Noise("Fusil ametrallador", 0.3f, 20f, 0.28f, 95f, 2);
            smg = Synth.Noise("Subfusil", 0.2f, 26f, 0.32f, 120f, 3);
            bolt = Synth.Noise("Cerrojo", 0.09f, 60f, 0.7f, 900f, 4);
            step = Synth.Noise("Paso", 0.1f, 45f, 0.07f, 60f, 5);
            pain = Synth.Noise("Impacto", 0.2f, 24f, 0.06f, 55f, 6);
            snap = Synth.Noise("Chasquido", 0.05f, 90f, 0.9f, 2500f, 7);
            rumble = Synth.Noise("Cañoneo lejano", 2.5f, 1.6f, 0.01f, 32f, 8);
            confirm = Synth.Tone("Acierto", 0.07f, 1250f, 1250f, 0.35f);
            signal = Synth.Tone("Aviso", 0.7f, 440f, 660f, 0.35f);
            pool = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                GameObject holder = new GameObject("Voz " + i);
                holder.transform.SetParent(transform, false);
                pool[i] = holder.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 1f;
                pool[i].rolloffMode = AudioRolloffMode.Logarithmic;
                pool[i].minDistance = 6f;
                pool[i].maxDistance = 400f;
                pool[i].dopplerLevel = 0f;
            }
            own = gameObject.AddComponent<AudioSource>();
            own.playOnAwake = false;
            own.spatialBlend = 0f;
            wind = gameObject.AddComponent<AudioSource>();
            wind.clip = Synth.Wind("Viento", 8f);
            wind.loop = true;
            wind.spatialBlend = 0f;
            wind.Play();
            far = gameObject.AddComponent<AudioSource>();
            far.spatialBlend = 0f;
            far.playOnAwake = false;
            session.Happened += OnEvent;
        }

        private void At(AudioClip clip, Vector3 position, float volume)
        {
            AudioSource voice = pool[next];
            next = (next + 1) % pool.Length;
            voice.transform.position = position;
            voice.pitch = 0.93f + (next % 5) * 0.035f;
            voice.clip = clip;
            voice.volume = volume * Prefs.Effects;
            voice.Play();
        }

        private void Own(AudioClip clip, float volume)
        {
            own.PlayOneShot(clip, volume * Prefs.Effects);
        }

        private void OnEvent(GameEvent e)
        {
            int me = rig.Subject();
            bool quiet = session.InMenu;
            if (e.Type == GameEvent.SectorChange || e.Type == GameEvent.PhaseChange || e.Type == GameEvent.Secured)
            {
                if (!quiet) Own(signal, 0.6f);
                return;
            }
            Soldier who = session.Sim.Soldiers[e.A];
            float scale = quiet ? 0.45f : 1f;
            if (e.Type == GameEvent.Shot)
            {
                AudioClip clip = who.Kind == 2 ? smg : who.Weapon.Automatic() ? heavy : rifle;
                if (e.A == me && !quiet) Own(clip, 0.8f);
                else At(clip, session.ToWorld(who.X, who.Y) + Vector3.up, scale);
                // La bala que pasa cerca chasca.
                if (me >= 0 && e.A != me && session.Sim.Soldiers[me].Side != who.Side)
                {
                    Vector3 end = session.ToWorld(e.X, e.Y);
                    if (Vector3.Distance(end, session.PositionOf(me)) < 4f) Own(snap, 0.5f);
                }
            }
            else if (e.Type == GameEvent.Reload)
            {
                if (e.A == me && !quiet) Own(bolt, 0.7f);
                else At(bolt, session.ToWorld(who.X, who.Y) + Vector3.up, 0.35f * scale);
            }
            else if (e.Type == GameEvent.Hit && !quiet)
            {
                if (e.B == me) Own(confirm, 0.7f);
                if (e.A == me) Own(pain, 1f);
            }
        }

        private void Update()
        {
            wind.volume = Prefs.Music * (session.InMenu ? 0.55f : 0.35f);
            far.volume = Prefs.Music * 0.5f;
            if (Time.unscaledTime > nextRumble)
            {
                // Cañoneo lejano de ambiente, sin relación con la batalla.
                nextRumble = Time.unscaledTime + Random.Range(9f, 26f);
                far.pitch = Random.Range(0.7f, 1.1f);
                far.PlayOneShot(rumble, Random.Range(0.4f, 1f));
            }
            if (session.Sim == null || session.Paused || session.InMenu) return;
            int me = rig.Subject();
            if (me < 0 || rig.Mode == ViewMode.Free) return;
            Soldier s = session.Sim.Soldiers[me];
            stride += (float)s.Speed * Time.deltaTime;
            if (stride < (s.Prone ? 0.8f : 1.7f)) return;
            stride = 0f;
            Own(step, s.Speed > 4.0 ? 0.45f : 0.3f);
        }
    }
}
