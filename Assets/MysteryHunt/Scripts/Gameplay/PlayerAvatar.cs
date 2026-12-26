using System;
using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Personaje jugable. Avanza en ticks fijos: comando → reglas (Core) → CharacterController.
    /// En la Fase 4 el servidor ejecutará este mismo tick, así que un cliente alterado no podrá inventar posiciones.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerAvatar : MonoBehaviour
    {
        // Capa "Ignore Raycast" de Unity: la cámara no choca con los personajes.
        public const int CharacterLayer = 2;

        private const float Radius = 0.33f;
        private const float StepHeight = 0.35f;

        private CharacterController body;
        private ICommandSource commands;
        private MapView map;
        private CharacterView view;
        private Vector3 previousPosition;
        private bool grounded = true;
        private bool hitCeiling;
        private int tick;

        public LocomotionConfig Config { get; private set; }
        public LocomotionState State { get; private set; }
        public CharacterView View { get { return view; } }
        public Interactable Reachable { get; private set; }

        /// <summary>Se dispara al terminar cada tick, con su duración.</summary>
        public event Action<float> Ticked;
        public event Action<Interactable> Used;

        public static PlayerAvatar Create(string name, CharacterView view, MapView map, SpawnDefinition spawn, ICommandSource commands)
        {
            GameObject go = new GameObject(name);
            go.layer = CharacterLayer;
            go.transform.position = GameContent.ToVector(spawn.pos);

            CharacterController controller = go.AddComponent<CharacterController>();
            controller.radius = Radius;
            controller.height = 1.75f;
            controller.center = new Vector3(0f, 0.905f, 0f);
            controller.skinWidth = 0.03f;
            controller.stepOffset = StepHeight;
            controller.slopeLimit = 50f;
            controller.minMoveDistance = 0f;

            PlayerAvatar avatar = go.AddComponent<PlayerAvatar>();
            avatar.body = controller;
            avatar.commands = commands;
            avatar.map = map;
            avatar.view = view;
            avatar.Config = new LocomotionConfig();
            avatar.State = LocomotionSimulator.Create(avatar.Config, spawn.yaw);
            avatar.previousPosition = go.transform.position;
            view.transform.SetPositionAndRotation(go.transform.position, Quaternion.Euler(0f, spawn.yaw, 0f));
            return avatar;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            tick++;
            PlayerCommand command = commands.Next(tick);
            previousPosition = transform.position;

            LocomotionSimulator.Step(State, Config, command, grounded, hitCeiling, dt);
            Move(dt);
            if (State.LandedThisTick) view.NotifyLanded();

            Reachable = map.FindReachable(transform.position, State.FacingYaw);
            if (command.Interact && Reachable != null)
            {
                Interactable target = Reachable;
                if (target.Use(transform.position) && Used != null) Used(target);
            }

            if (Ticked != null) Ticked(dt);
        }

        private void Move(float dt)
        {
            bool wasGrounded = grounded;
            CollisionFlags flags = body.Move(new Vector3(State.VelX, State.VelY, State.VelZ) * dt);
            hitCeiling = (flags & CollisionFlags.Above) != 0;
            grounded = body.isGrounded;

            // Al bajar escalones el cuerpo se pega al suelo en vez de dar saltitos.
            if (wasGrounded && !grounded && State.VelY <= 0f)
            {
                Vector3 origin = transform.position + Vector3.up * (Radius + 0.1f);
                RaycastHit hit;
                int mask = ~(1 << CharacterLayer);
                if (Physics.SphereCast(origin, Radius * 0.9f, Vector3.down, out hit, StepHeight + 0.15f, mask, QueryTriggerInteraction.Ignore))
                {
                    body.Move(Vector3.down * hit.distance);
                    grounded = true;
                }
            }
        }

        private void Update()
        {
            // El dibujo va entre dos ticks: movimiento fluido aunque los FPS no coincidan con la física.
            float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            view.transform.SetPositionAndRotation(
                Vector3.Lerp(previousPosition, transform.position, alpha),
                Quaternion.Slerp(view.transform.rotation, Quaternion.Euler(0f, State.FacingYaw, 0f), Mathx.Damp(30f, Time.deltaTime)));
            view.Animate(State, Config, Time.deltaTime);
        }
    }
}
