using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Personaje de exhibición: muestra los atuendos y celebra de vez en cuando.</summary>
    public sealed class Mannequin : MonoBehaviour
    {
        private CharacterView view;
        private LocomotionConfig config;
        private LocomotionState state;
        private float nextCelebration;

        public static void Create(CharacterDefinition character, SpawnDefinition spawn, float firstCelebration)
        {
            CharacterView view = CharacterView.Create("Maniqui_" + spawn.outfit, character, spawn.outfit);
            view.transform.SetPositionAndRotation(GameContent.ToVector(spawn.pos), Quaternion.Euler(0f, spawn.yaw, 0f));
            Mannequin mannequin = view.gameObject.AddComponent<Mannequin>();
            mannequin.view = view;
            mannequin.config = new LocomotionConfig();
            mannequin.state = LocomotionSimulator.Create(mannequin.config, spawn.yaw);
            mannequin.nextCelebration = firstCelebration;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            nextCelebration -= dt;
            if (nextCelebration <= 0f)
            {
                state.CelebrateLeft = config.CelebrateSeconds;
                nextCelebration = 9f;
            }
            state.CelebrateLeft = Mathf.Max(0f, state.CelebrateLeft - dt);
            view.Animate(state, config, dt);
        }
    }
}
