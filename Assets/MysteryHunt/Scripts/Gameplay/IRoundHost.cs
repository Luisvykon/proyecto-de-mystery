using System;
using System.Collections.Generic;
using MysteryHunt.Core;

namespace MysteryHunt.Gameplay
{
    /// <summary>Quien lleva la ronda: este teléfono (partida con bots) o el servidor (en línea). La pantalla no nota la diferencia.</summary>
    public interface IRoundHost
    {
        Round Round { get; }
        /// <summary>Lugar del jugador de este teléfono.</summary>
        int Local { get; }
        IList<PlayerAvatar> Avatars { get; }
        /// <summary>Aviso de conexión, o vacío si todo va bien.</summary>
        string Status { get; }
        bool CanSee(int from, int to);
        string ZoneName(float x, float y, float z);
        event Action<RoundEvent> Happened;
        event Action<int> Discovered;
    }
}
