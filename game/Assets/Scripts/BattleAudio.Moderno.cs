using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Sonidos propios de los mapas v2, generados aquí: balas que silban al pasar, lluvia, incendios y obra.</summary>
    public sealed partial class BattleAudio
    {
        private AudioClip whizz;
        private AudioSource rain;
        private float nextWhizz;

        /// <summary>Los sucesos nuevos llevan bando, escuadra o casa en vez de soldado: se atienden antes que el resto.</summary>
        private bool OnModern(GameEvent e, int me)
        {
            Vector3 at = session.ToWorld(e.X, e.Y) + Vector3.up;
            switch (e.Type)
            {
                case GameEvent.HouseOnFire:
                    At(blast, at + Vector3.up * 3f, 0.6f, Bus.Weapons, 3, 0.55f);
                    At(woodCollapse, at, 0.5f, Bus.Weapons, 2, 0.8f);
                    return true;
                case GameEvent.RallyBuilt:
                    At(hammer, at, 0.7f, Bus.Actions, 1);
                    later.Add(new Later { Clip = lid, At = at, When = Time.time + 0.25f, Volume = 0.6f, Bus = Bus.Actions });
                    return true;
                case GameEvent.RallyLost:
                    At(woodHit, at, 0.8f, Bus.Actions, 2);
                    return true;
                case GameEvent.RallyPlaced:
                    At(woodDrag, at, 0.5f, Bus.Actions, 1);
                    return true;
            }
            return false;
        }

        /// <summary>Bala que pasa de largo a menos de 5 m: silba en el punto de la trayectoria más cercano a la cabeza.</summary>
        private void Whizz(Vector3 from, Vector3 to, Vector3 head)
        {
            if (Time.time < nextWhizz) return;
            Vector3 path = to - from;
            float length = path.magnitude;
            if (length < 12f) return;
            float along = Vector3.Dot(head - from, path) / (length * length);
            // Si ni llega a la altura del oído o acaba de salir del cañón, lo que se oye es el tiro.
            if (along * length < 10f || along >= 1f) return;
            Vector3 near = from + path * along;
            float gap = Vector3.Distance(near, head);
            if (gap > 5f) return;
            if (whizz == null) whizz = Synth.Whizz("Bala que silba");
            nextWhizz = Time.time + 0.06f;
            At(whizz, near, 0.9f - gap * 0.12f, Bus.Weapons, 2, Random.Range(0.85f, 1.2f));
        }

        private void UpdateRain()
        {
            bool wet = session.Sim != null && session.Sim.Climate == Weather.Rain && !session.InMenu;
            if (rain == null)
            {
                if (!wet) return;
                rain = LoopVoice("Lluvia", Synth.Rain("Lluvia", 6f));
                rain.spatialBlend = 0f;
            }
            Loop(rain, wet && !session.Paused ? Prefs.Music * (indoors ? 0.35f : 0.85f) : 0f, 0.8f);
        }
    }
}
