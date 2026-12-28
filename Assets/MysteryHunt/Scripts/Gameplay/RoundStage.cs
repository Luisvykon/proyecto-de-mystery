using System.Collections.Generic;
using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Muestra en el mapa cada suceso de la ronda. Sirve igual para la partida con bots y para la partida en línea.</summary>
    public sealed class RoundStage
    {
        private const float ToolSeconds = 1.4f;
        private const float StunSeconds = 2.5f;

        private readonly IList<PlayerAvatar> avatars;
        private GameObject netOnFloor;

        public RoundStage(IList<PlayerAvatar> players)
        {
            avatars = players;
        }

        private static int WorldMask { get { return ~(1 << PlayerAvatar.CharacterLayer); } }

        /// <summary>e.Actor puede ser -1 cuando este teléfono no debe saber quién fue.</summary>
        public void Apply(RoundEvent e)
        {
            Vector3 at = new Vector3(e.X, e.Y, e.Z);
            switch (e.Type)
            {
                case RoundEventType.Started:
                    foreach (PlayerAvatar avatar in avatars) avatar.Frozen = false;
                    break;
                case RoundEventType.Eliminated:
                    if (e.Actor >= 0) avatars[e.Actor].ShowTool(true, ToolSeconds);
                    avatars[e.Target].Remove();
                    RoundProps.Puff(at + Vector3.up, "D9583F");
                    RoundProps.ChalkMark(at);
                    break;
                case RoundEventType.Captured:
                    ThrowNet(e.Actor, at + Vector3.up);
                    avatars[e.Target].Frozen = true;
                    RoundProps.Cage(at);
                    break;
                case RoundEventType.WrongTarget:
                    ThrowNet(e.Actor, at + Vector3.up);
                    avatars[e.Target].Stun(StunSeconds);
                    Object.Destroy(RoundProps.Cage(at), StunSeconds);
                    break;
                case RoundEventType.Missed:
                    if (e.Actor < 0) break;
                    if (e.Net) ThrowNet(e.Actor, at + Vector3.up + Quaternion.Euler(0f, e.Yaw, 0f) * Vector3.forward * 9f);
                    else avatars[e.Actor].ShowTool(true, ToolSeconds);
                    break;
                case RoundEventType.NetDropped: DropNet(at); break;
                case RoundEventType.NetPicked: if (netOnFloor != null) Object.Destroy(netOnFloor); break;
                case RoundEventType.Ended:
                    foreach (PlayerAvatar avatar in avatars) avatar.Frozen = true;
                    break;
            }
        }

        private void ThrowNet(int actor, Vector3 to)
        {
            if (actor < 0) return;
            PlayerAvatar avatar = avatars[actor];
            avatar.ShowTool(false, ToolSeconds);
            Vector3 from = avatar.transform.position + Vector3.up * 1.2f;
            RaycastHit hit;
            if (Physics.Linecast(from, to, out hit, WorldMask, QueryTriggerInteraction.Ignore)) to = hit.point;
            RoundProps.Flight(from, to);
        }

        public void DropNet(Vector3 floor)
        {
            if (netOnFloor != null) Object.Destroy(netOnFloor);
            netOnFloor = new GameObject("RedEnElPiso");
            netOnFloor.transform.position = floor + Vector3.up * 0.9f;
            RoundProps.NetLauncher(netOnFloor.transform, 1.3f);
            netOnFloor.AddComponent<SlowSpin>();
        }

        public static bool CanSee(PlayerAvatar from, PlayerAvatar to)
        {
            Vector3 a = from.transform.position + Vector3.up * 1.35f;
            Vector3 b = to.transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(a, b, WorldMask, QueryTriggerInteraction.Ignore);
        }
    }
}
