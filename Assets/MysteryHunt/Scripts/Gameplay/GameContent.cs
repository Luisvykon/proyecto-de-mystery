using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Carga el contenido (mapas y personajes) desde Resources y convierte sus datos a tipos de Unity.</summary>
    public static class GameContent
    {
        public static MapDefinition LoadMap(string id)
        {
            return JsonUtility.FromJson<MapDefinition>(ReadText("Mapas/" + id));
        }

        public static CharacterDefinition LoadCharacter(string id)
        {
            return JsonUtility.FromJson<CharacterDefinition>(ReadText("Personajes/" + id));
        }

        public static RouteDefinition LoadRoutes(string mapId)
        {
            return JsonUtility.FromJson<RouteDefinition>(ReadText("Rutas/" + mapId));
        }

        private static string ReadText(string path)
        {
            TextAsset asset = Resources.Load<TextAsset>(path);
            if (asset == null) throw new System.InvalidOperationException("Falta el contenido Resources/" + path + ".json");
            return asset.text;
        }

        public static Vector3 ToVector(float[] v)
        {
            return v == null || v.Length < 3 ? Vector3.zero : new Vector3(v[0], v[1], v[2]);
        }

        public static Color ToColor(string hex)
        {
            Color color;
            return ColorUtility.TryParseHtmlString("#" + hex, out color) ? color : Color.magenta;
        }
    }
}
