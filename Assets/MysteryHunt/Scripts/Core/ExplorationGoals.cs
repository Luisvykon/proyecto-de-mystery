using System.Collections.Generic;

namespace MysteryHunt.Core
{
    /// <summary>Metas de un mapa de misterio: entrar, investigar todas las zonas y usar un escondite.</summary>
    public sealed class ExplorationGoals
    {
        public bool Entered = false;
        public bool HidOnce = false;
        public int ZonesDone = 0;
        private int announced = 0;
        private readonly Dictionary<string, int> pending = new Dictionary<string, int>();

        public int ZonesTotal { get { return this.pending.Count; } }

        /// <summary>Se llama una vez por cada lugar que se puede investigar.</summary>
        public void Register(string zone)
        {
            int count;
            this.pending.TryGetValue(zone, out count);
            this.pending[zone] = count + 1;
        }

        /// <summary>Lugares que faltan en una zona; 0 si está completa o no se investiga.</summary>
        public int PendingIn(string zone)
        {
            int count;
            if (zone == null || !this.pending.TryGetValue(zone, out count)) return 0;
            return count;
        }

        public void Investigated(string zone)
        {
            int count;
            if (!this.pending.TryGetValue(zone, out count) || count <= 0) return;
            this.pending[zone] = count - 1;
            if (count == 1) this.ZonesDone = this.ZonesDone + 1;
        }

        public bool Complete
        {
            get { return this.Entered && this.HidOnce && this.ZonesDone >= this.ZonesTotal; }
        }

        /// <summary>Devuelve verdadero cuando se acaba de cumplir una meta.</summary>
        public bool Tick()
        {
            int now = this.ZonesDone + (this.Entered ? 1 : 0) + (this.HidOnce ? 1 : 0);
            bool changed = now > this.announced;
            this.announced = now;
            return changed;
        }

        public string Text()
        {
            if (!this.Entered) return "Entra a la mansión";
            if (this.ZonesDone < this.ZonesTotal) return "Investiga las zonas: " + this.ZonesDone + " de " + this.ZonesTotal;
            if (!this.HidOnce) return "Usa un escondite";
            return "Mansión explorada. Recórrela libremente";
        }
    }
}
