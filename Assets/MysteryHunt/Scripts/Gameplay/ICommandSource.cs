using MysteryHunt.Core;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Quién maneja a un personaje. Fase 1: pantalla táctil. Fase 3: bots. Fase 4: jugadores remotos.
    /// PlayerAvatar no necesita saber cuál de ellos es.
    /// </summary>
    public interface ICommandSource
    {
        PlayerCommand Next(int tick);
    }
}
