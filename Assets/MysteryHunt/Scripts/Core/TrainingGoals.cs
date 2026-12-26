namespace MysteryHunt.Core
{
    /// <summary>Recorrido guiado del patio: una meta a la vez, en orden.</summary>
    public sealed class TrainingGoals
    {
        public const int Walk = 0;
        public const int Run = 1;
        public const int Jump = 2;
        public const int Door = 3;
        public const int Clues = 4;
        public const int Celebrate = 5;
        public const int Done = 6;

        public int Current = 0;
        public int CluesFound = 0;
        public int CluesTotal = 0;
        public bool DoorOpened = false;
        private float walked = 0f;
        private float ran = 0f;

        /// <summary>Devuelve verdadero cuando se acaba de cumplir una meta.</summary>
        public bool Tick(LocomotionState s, float dt)
        {
            if (this.Current == TrainingGoals.Done) return false;

            float moved = Mathx.Sqrt(s.VelX * s.VelX + s.VelZ * s.VelZ) * dt;
            this.walked += moved;
            if (s.Running) this.ran += moved;

            bool done = false;
            if (this.Current == TrainingGoals.Walk) done = this.walked > 3f;
            else if (this.Current == TrainingGoals.Run) done = this.ran > 6f;
            else if (this.Current == TrainingGoals.Jump) done = s.JumpedThisTick;
            else if (this.Current == TrainingGoals.Door) done = this.DoorOpened;
            else if (this.Current == TrainingGoals.Clues) done = this.CluesFound >= this.CluesTotal;
            else if (this.Current == TrainingGoals.Celebrate) done = s.CelebrateLeft > 0f;

            if (done) this.Current = this.Current + 1;
            return done;
        }

        public string Text()
        {
            if (this.Current == TrainingGoals.Walk) return "Usa la palanca izquierda para caminar";
            if (this.Current == TrainingGoals.Run) return "Activa Correr y recorre el patio";
            if (this.Current == TrainingGoals.Jump) return "Salta";
            if (this.Current == TrainingGoals.Door) return "Abre la puerta de la caseta";
            if (this.Current == TrainingGoals.Clues) return "Encuentra las pistas: " + this.CluesFound + " de " + this.CluesTotal;
            if (this.Current == TrainingGoals.Celebrate) return "Celebra: detente y toca Celebrar";
            return "Entrenamiento completo. Explora libremente";
        }
    }
}
