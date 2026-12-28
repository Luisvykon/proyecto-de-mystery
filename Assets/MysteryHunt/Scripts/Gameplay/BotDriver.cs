using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Conecta un BotBrain con su personaje: le cuenta qué tiene a la mano y entrega sus comandos.</summary>
    public sealed class BotDriver : ICommandSource
    {
        private readonly BotBody body = new BotBody();
        private PlayerAvatar avatar;

        public BotBrain Brain { get; private set; }

        public void Bind(PlayerAvatar owner, BotBrain brain)
        {
            avatar = owner;
            Brain = brain;
        }

        public PlayerCommand Next(int tick)
        {
            if (Brain == null) return new PlayerCommand();
            LocomotionState s = avatar.State;
            body.Reachable = avatar.Reachable != null ? avatar.Reachable.Definition.id : "";
            body.Investigating = avatar.Investigation.Active;
            body.Speed = Mathf.Sqrt(s.VelX * s.VelX + s.VelZ * s.VelZ);
            return Brain.Next(tick, body, Time.fixedDeltaTime);
        }
    }
}
