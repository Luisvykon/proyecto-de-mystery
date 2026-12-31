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
        private HideInteractable hideSpot;
        private InspectInteractable inspecting;
        private Vector3 hideEntry;
        private float stunLeft;
        private GameObject tool;
        private float toolLeft;

        public LocomotionConfig Config { get; private set; }
        public LocomotionState State { get; private set; }
        public CharacterView View { get { return view; } }
        public Interactable Reachable { get; private set; }
        public HidingState Hiding { get; private set; }
        public InvestigationState Investigation { get; private set; }

        public HideInteractable HideSpot { get { return hideSpot; } }
        public float LookYaw { get; private set; }

        /// <summary>No se mueve ni usa nada; solo mira. Presentación de roles y final de ronda.</summary>
        public bool Frozen { get; set; }
        /// <summary>Revisa los escondites en vez de usarlos, y solo finge investigar.</summary>
        public bool Killer { get; set; }
        public float ClueTimeScale { get; set; }

        /// <summary>Lo que dice el botón de usar con el objeto a la mano.</summary>
        public string ReachablePrompt
        {
            get { return Killer && Reachable is HideInteractable ? "Revisar" : Reachable.Prompt; }
        }

        /// <summary>El servidor decide lo que se usa; aquí solo se adelanta el movimiento.</summary>
        public bool Online { get; set; }
        /// <summary>Lo mueve la red, no la física de este teléfono.</summary>
        public bool Puppet { get; private set; }

        /// <summary>Pidió la acción de su rol, con el giro de su cámara.</summary>
        public event Action<float> Acted;
        public event Action<HideInteractable> Searched;
        public event Action Drank;

        /// <summary>Se dispara al terminar cada tick, con su duración.</summary>
        public event Action<float> Ticked;
        public event Action<Interactable> Used;
        /// <summary>Entró (verdadero) o salió (falso) de un escondite.</summary>
        public event Action<HideInteractable, bool> HidingChanged;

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
            avatar.Hiding = new HidingState();
            avatar.Investigation = new InvestigationState();
            avatar.ClueTimeScale = 1f;
            avatar.LookYaw = spawn.yaw;
            avatar.previousPosition = go.transform.position;
            view.transform.SetPositionAndRotation(go.transform.position, Quaternion.Euler(0f, spawn.yaw, 0f));
            return avatar;
        }

        private void FixedUpdate()
        {
            if (Puppet) return;
            float dt = Time.fixedDeltaTime;
            tick++;
            PlayerCommand command = commands.Next(tick);
            previousPosition = transform.position;
            LookYaw = command.LookYaw;
            stunLeft = Mathf.Max(0f, stunLeft - dt);
            if (Frozen || stunLeft > 0f) command = HidingRules.Restrict(command);

            if (Hiding.Hidden) StepHidden(command, dt);
            else StepActive(command, dt);

            if (Ticked != null) Ticked(dt);
        }

        private void StepActive(PlayerCommand command, float dt)
        {
            LocomotionSimulator.Step(State, Config, command, grounded, hitCeiling, dt);
            Move(dt);
            if (State.LandedThisTick) view.NotifyLanded();

            Reachable = map.FindReachable(transform.position, State.FacingYaw, Killer);
            if (Online) return;
            if (command.Interact && Reachable != null)
            {
                Interactable target = Reachable;
                HideInteractable spot = Killer ? target as HideInteractable : null;
                if (spot != null)
                {
                    if (Searched != null) Searched(spot);
                }
                else if (target.Use(transform.position)) OnUsed(target);
            }
            StepInvestigation(dt);
            if (command.Act && Acted != null) Acted(command.LookYaw);
            if (command.Drink && Drank != null) Drank();
        }

        private void OnUsed(Interactable target)
        {
            HideInteractable hide = target as HideInteractable;
            if (hide != null)
            {
                EnterHiding(hide);
                return;
            }

            InspectInteractable inspect = target as InspectInteractable;
            if (inspect != null)
            {
                // El resultado se avisa al terminar de investigar, no al empezar.
                if (Investigation.Active && inspecting == inspect) return;
                inspecting = inspect;
                Investigation.Begin(inspect.SecondsNeeded * ClueTimeScale);
                return;
            }

            if (Used != null) Used(target);
        }

        private void StepInvestigation(float dt)
        {
            if (!Investigation.Active) return;
            bool still = State.Grounded && State.VelX * State.VelX + State.VelZ * State.VelZ < 0.04f;
            if (!Investigation.Tick(still, Reachable == inspecting, dt)) return;
            if (Used != null) Used(inspecting);
            if (!Killer) inspecting.MarkDone();
        }

        private void EnterHiding(HideInteractable spot)
        {
            Investigation.Cancel();
            hideSpot = spot;
            hideEntry = transform.position;
            State.VelX = 0f;
            State.VelY = 0f;
            State.VelZ = 0f;
            HidingRules.Enter(Hiding);
            view.SetConcealed(true);
            // Sin colisión mientras está dentro del mueble; al salir vuelve al punto libre por donde entró.
            Teleport(spot.Inside, false);
            if (HidingChanged != null) HidingChanged(spot, true);
        }

        private void StepHidden(PlayerCommand command, float dt)
        {
            Reachable = hideSpot;
            LocomotionSimulator.Step(State, Config, HidingRules.Restrict(command), true, false, dt);
            if (!Online && HidingRules.Tick(Hiding, command.Interact, dt)) LeaveHiding();
        }

        /// <summary>Sale del escondite, por voluntad propia o porque lo descubrieron.</summary>
        public void LeaveHiding()
        {
            if (hideSpot == null) return;
            Hiding.Hidden = false;
            HideInteractable spot = hideSpot;
            hideSpot = null;
            Teleport(hideEntry, true);
            view.SetConcealed(false);
            spot.Release();
            if (HidingChanged != null) HidingChanged(spot, false);
        }

        // ---------- en línea ----------

        public void BecomePuppet()
        {
            Puppet = true;
            body.enabled = false;
        }

        /// <summary>Coloca a un jugador remoto en un momento recibido de la red.</summary>
        public void Follow(NetSample sample)
        {
            bool hidden = (sample.Flags & NetMessage.FlagHidden) != 0;
            if (hidden != Hiding.Hidden)
            {
                Hiding.Hidden = hidden;
                view.SetConcealed(hidden);
            }
            // El servidor no dice dónde está quien se escondió o se hizo invisible, salvo a los espectadores.
            bool unseen = hidden || (sample.Flags & NetMessage.FlagInvisible) != 0;
            if (unseen && sample.X == 0f && sample.Y == 0f && sample.Z == 0f) return;

            bool landed = !State.Grounded && (sample.Flags & NetMessage.FlagGrounded) != 0;
            transform.position = new Vector3(sample.X, sample.Y, sample.Z);
            previousPosition = transform.position;
            State.FacingYaw = sample.Yaw;
            State.VelX = sample.VelX;
            State.VelZ = sample.VelZ;
            State.VelY = 0f;
            State.Grounded = (sample.Flags & NetMessage.FlagGrounded) != 0;
            State.Running = (sample.Flags & NetMessage.FlagRunning) != 0;
            State.CelebrateLeft = (sample.Flags & NetMessage.FlagCelebrate) != 0 ? 0.1f : 0f;
            State.InteractLeft = (sample.Flags & NetMessage.FlagInteract) != 0 ? 0.1f : 0f;
            LookYaw = sample.Yaw;
            if (landed) view.NotifyLanded();
        }

        /// <summary>Entra al escondite que confirmó el servidor.</summary>
        public void HideIn(HideInteractable spot)
        {
            if (hideSpot == spot) return;
            LeaveHiding();
            EnterHiding(spot);
        }

        /// <summary>Avance que reporta el servidor. total en 0 significa que no investiga nada.</summary>
        public void ShowInvestigation(float elapsed, float total)
        {
            Investigation.Active = total > 0f;
            Investigation.Elapsed = elapsed;
            Investigation.Needed = total;
        }

        /// <summary>Corrige la posición adelantada. Lo pequeño se reparte y respeta las paredes; lo grande se coloca directo.</summary>
        public void Shift(Vector3 delta, bool direct)
        {
            if (direct) Teleport(transform.position + delta, true);
            else if (body.enabled) body.Move(delta);
        }

        public void Stun(float seconds)
        {
            stunLeft = seconds;
        }

        /// <summary>Sale de la ronda: deja de verse, de chocar y de actuar.</summary>
        public void Remove()
        {
            LeaveHiding();
            Investigation.Cancel();
            Reachable = null;
            body.enabled = false;
            view.SetConcealed(true);
            if (tool != null) Destroy(tool);
            enabled = false;
        }

        /// <summary>Muestra la herramienta en la mano unos segundos: al usarla se delata.</summary>
        public void ShowTool(bool key, float seconds)
        {
            if (tool == null) tool = key ? RoundProps.WindingKey(view.Hand) : RoundProps.NetLauncher(view.Hand, 0f);
            toolLeft = seconds;
            State.InteractLeft = Mathf.Max(State.InteractLeft, 0.5f);
        }

        private void Teleport(Vector3 position, bool collides)
        {
            body.enabled = false;
            transform.position = position;
            previousPosition = position;
            body.enabled = collides;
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

            if (tool == null) return;
            toolLeft -= Time.deltaTime;
            if (toolLeft <= 0f) Destroy(tool);
        }
    }
}
