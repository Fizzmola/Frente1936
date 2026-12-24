using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Avisos del combate cercano: aire, calor del arma, alambrada y aturdimiento.</summary>
    public sealed partial class Hud
    {
        /// <summary>Solo aparece lo que está pasando: con todo en calma no dibuja nada.</summary>
        private void CloseState(Simulation sim, Soldier me, float x, float y)
        {
            if (rig.Aiming && (me.HoldingBreath || me.OutOfBreath || me.Breath < 0.98))
                Look.Bar(new Rect(x - 45f, y + 74f, 90f, 3f), (float)me.Breath, me.OutOfBreath ? Look.Bad : Look.Paper);
            if (me.Slot == 0 && me.Heat > 0.4)
            {
                if (me.Overheated) Look.Text(new Rect(x - 200f, y + 82f, 400f, 22f), "ARMA RECALENTADA", Look.Mid(Look.Label), Look.Bad);
                Look.Bar(new Rect(x - 45f, y + 106f, 90f, 3f), (float)me.Heat, me.Overheated ? Look.Bad : Look.Gold);
            }
            if (sim.World.InWire(me.X, me.Y)) Look.Text(new Rect(x - 200f, y + 112f, 400f, 22f), "ENREDADO EN LA ALAMBRADA", Look.Mid(Look.Label), Look.Gold);
            else if (sim.Shocked(me)) Look.Text(new Rect(x - 200f, y + 112f, 400f, 22f), "ATURDIDO", Look.Mid(Look.Label), Look.Gold);
        }

        /// <summary>Ingeniero junto a una alambrada en pie.</summary>
        private static bool WirePrompt(Simulation sim, Soldier me, float height)
        {
            bool cutting = me.RebuildTarget >= Simulation.WireTarget && me.RebuildProgress > 0;
            if (!cutting && sim.WireSite(me) < 0) return false;
            Rect box = new Rect(24f, height - 130f, 360f, 34f);
            Look.Fill(box, Look.InkSoft);
            Look.Text(new Rect(box.x + 12f, box.y + 4f, 340f, 22f), cutting ? "CORTANDO LA ALAMBRADA…" : "[" + ToolKey(2) + "] Cortar la alambrada (quieto, 4 s)", Look.Small, cutting ? Look.Gold : Look.Paper);
            if (cutting) Look.Bar(new Rect(box.x + 12f, box.y + 25f, 336f, 5f), me.RebuildProgress / (float)Wire.CutTicks, Look.Gold);
            return true;
        }
    }
}
