using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Lo que hace equipo: apoyos del oficial, voces escritas de los compañeros cercanos y puntos por ayudar. Los
    /// puntos solo se enseñan: no desbloquean nada ni cambian la partida.
    /// </summary>
    public sealed partial class Hud
    {
        /// <summary>Apoyo elegido por el oficial (1 a 4).</summary>
        public int CallChosen = 1;

        private sealed class Merit { public string Text; public int Points; public float At; }

        private readonly List<Merit> merits = new List<Merit>();
        private int meritTotal;
        private Simulation meritOf;
        private readonly float[] voiceAfter = new float[8];
        private int[] reloadSeen;
        private static readonly Color VoiceColor = new Color(1f, 0.85f, 0.55f);

        private void Earn(string what, int points)
        {
            meritTotal += points;
            merits.Add(new Merit { Text = what, Points = points, At = Time.unscaledTime });
            if (merits.Count > 4) merits.RemoveAt(0);
        }

        /// <summary>Una frase de un compañero, con espera por tipo para que no sea un parloteo.</summary>
        private void Voice(int topic, string text, float wait)
        {
            if (Time.time < voiceAfter[topic]) return;
            voiceAfter[topic] = Time.time + wait;
            Tell("«" + text + "»", VoiceColor);
        }

        private bool Hears(Soldier ear, Soldier voice, double reach)
        {
            double dx = ear.X - voice.X, dy = ear.Y - voice.Y;
            return voice.Id != ear.Id && voice.Side == ear.Side && ear.Alive && dx * dx + dy * dy < reach * reach;
        }

        private void TeamEvent(GameEvent e, int me)
        {
            Simulation sim = session.Sim;
            if (meritOf != sim) ForgetTeam(sim);
            if (me < 0) return;
            Soldier self = sim.Soldiers[me];
            if (e.Type == GameEvent.SupportCalled)
            {
                Soldier who = sim.Soldiers[e.A];
                if (e.A == me) { Tell(Simulation.CallNames[e.B] + " en camino", Look.Gold); return; }
                if (who.Side == self.Side) Tell("Oficial: " + Simulation.CallNames[e.B].ToLower() + " en camino", Look.Gold);
                else if (e.B == Simulation.CallPlane && self.Alive) Tell("¡AVIÓN! ¡A CUBIERTO!", Look.Bad);
                return;
            }
            bool player = self.ControllerId == GameSession.PlayerId;
            if (player)
            {
                if (e.Type == GameEvent.Death && e.B == me && sim.Soldiers[e.A].Side != self.Side) Earn("Enemigo abatido", 100);
                else if (e.Type == GameEvent.Revived && e.B == me) Earn("Compañero reanimado", 120);
                else if (e.Type == GameEvent.Bandaged && e.B == me && e.A != me) Earn("Compañero vendado", 50);
                else if (e.Type == GameEvent.Resupplied && e.B == me && e.A != me) Earn("Munición repartida", 40);
                else if (e.Type == GameEvent.Spotted && e.B == me) Earn("Enemigo señalado", 20);
                else if (e.Type == GameEvent.SandbagsBuilt && e.A == me) Earn("Sacos levantados", 30);
                else if (e.Type == GameEvent.RallyBuilt && e.A == me) Earn("Puesto montado", 80);
                else if (e.Type == GameEvent.RallyLost && e.A == me && e.B != self.Side) Earn("Puesto enemigo deshecho", 100);
                else if (e.Type == GameEvent.ArmorDestroyed && e.A == me) Earn("Blindado destruido", 300);
                else if (e.Type == GameEvent.StructureRepaired && e.A == me) Earn("Muro rehecho", 30);
                else if (e.Type == GameEvent.SectorChange && self.Alive)
                {
                    foreach (Sector s in sim.World.Sectors)
                    {
                        double dx = s.X - self.X, dy = s.Y - self.Y;
                        if (s.Owner == self.Side && System.Math.Abs(s.X - e.X) + System.Math.Abs(s.Y - e.Y) < 1.0 && dx * dx + dy * dy < s.Radius * s.Radius) Earn("Objetivo tomado", 200);
                    }
                }
            }
            if (e.A < 0 || e.A >= sim.Soldiers.Length) return;
            Soldier near = sim.Soldiers[e.A];
            if (e.Type == GameEvent.GrenadeThrown && Hears(self, near, 25.0)) Voice(1, "¡Granada va!", 9f);
            else if (e.Type == GameEvent.Death && Hears(self, near, 30.0)) Voice(2, "¡Ha caído el " + ClassName[near.Kind].ToLower() + "!", 14f);
            else if (e.Type == GameEvent.Spotted && e.B >= 0 && e.B != me && Hears(self, sim.Soldiers[e.B], 40.0))
                Voice(3, sim.World.Covered(near.X, near.Y) ? "¡En la casa! ¡Está dentro!" : "¡Ahí, al " + Bearing(self, near) + "!", 10f);
        }

        private static string Bearing(Soldier from, Soldier to)
        {
            float a = Mathf.Atan2((float)(to.X - from.X), (float)(from.Y - to.Y)) * Mathf.Rad2Deg;
            string[] names = { "norte", "nordeste", "este", "sudeste", "sur", "sudoeste", "oeste", "noroeste" };
            return names[((Mathf.RoundToInt(a / 45f) % 8) + 8) % 8];
        }

        private void ForgetTeam(Simulation sim)
        {
            meritOf = sim;
            meritTotal = 0;
            merits.Clear();
            reloadSeen = null;
            for (int i = 0; i < voiceAfter.Length; i++) voiceAfter[i] = 0f;
        }

        /// <summary>Voces que no son un suceso del núcleo: quien recarga con el enemigo encima avisa a los de al lado.</summary>
        private void TeamVoices()
        {
            Simulation sim = session.Sim;
            int me = rig.Subject();
            if (me < 0 || session.InMenu) return;
            if (reloadSeen == null || reloadSeen.Length != sim.Soldiers.Length) reloadSeen = new int[sim.Soldiers.Length];
            Soldier self = sim.Soldiers[me];
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.ReloadUntil > 0 && reloadSeen[s.Id] == 0 && s.SquadIndex == self.SquadIndex && s.Suppression > 0.1 && Hears(self, s, 18.0)) Voice(0, "¡Recargo, cubridme!", 16f);
                reloadSeen[s.Id] = s.ReloadUntil;
            }
        }

        private void DrawMerits()
        {
            for (int i = merits.Count - 1, row = 0; i >= 0; i--, row++)
            {
                float age = Time.unscaledTime - merits[i].At;
                if (age > 3.2f) { merits.RemoveAt(i); continue; }
                float a = Mathf.Clamp01((3.2f - age) * 1.6f) * Mathf.Clamp01(age * 8f);
                Color c = Look.Gold;
                c.a = a;
                Look.Text(new Rect(width / 2f + 60f, height / 2f + 40f + row * 22f, 360f, 22f), "+" + merits[i].Points + "  " + merits[i].Text, Look.Small, c);
            }
        }

        /// <summary>Apoyos del oficial: los cuatro, cuál está elegido y cuánto falta para cada uno.</summary>
        private void CallsPanel(Simulation sim, Soldier me)
        {
            if (!sim.CallsEnabled || !Simulation.CanCall(me) || me.Riding >= 0) return;
            Rect r = new Rect(24f, height - 306f, 250f, 128f);
            Look.Round(r, Look.InkSoft, 8f);
            Look.Text(new Rect(r.x + 12f, r.y + 6f, 230f, 18f), "APOYOS · [" + Keys.Name(Act.CallPick) + "] elegir · [" + Keys.Name(Act.CallGo) + "] pedir", Look.Tiny, Look.Gold);
            for (int i = 1; i <= 4; i++)
            {
                int left = sim.CallLeft(me.Side, i);
                float y = r.y + 28f + (i - 1) * 24f;
                if (i == CallChosen) Look.Fill(new Rect(r.x + 6f, y, r.width - 12f, 22f), new Color(1f, 1f, 1f, 0.1f));
                Look.Text(new Rect(r.x + 14f, y + 1f, 150f, 20f), Simulation.CallNames[i], Look.Small, left > 0 ? Look.PaperDim : Look.Paper);
                Look.Text(new Rect(r.x + 168f, y + 1f, 76f, 20f), left > 0 ? left + " s" : "listo", Look.Small, left > 0 ? Look.PaperDim : Look.Good);
            }
        }
    }
}
