using System.Collections.Generic;

namespace MysteryHunt.Core
{
    /// <summary>Decide qué accesorios se ven: lo que se lleva puesto y lo que trae el personaje.</summary>
    public static class Wardrobe
    {
        /// <summary>gear: ids separados por coma. Uno por lugar; lo desconocido se ignora. Una corona quita el sombrero del personaje.</summary>
        public static List<AccessoryDefinition> Visible(CharacterDefinition character, OutfitDefinition outfit, string gear)
        {
            string[] worn = (gear ?? "").Split(',');
            HashSet<string> taken = new HashSet<string>();
            List<AccessoryDefinition> visible = new List<AccessoryDefinition>();
            foreach (AccessoryDefinition item in character.accessories)
            {
                if (item.precio > 0 && System.Array.IndexOf(worn, item.id) >= 0 && taken.Add(item.lugar)) visible.Add(item);
            }
            foreach (AccessoryDefinition item in character.accessories)
            {
                if (System.Array.IndexOf(outfit.accessories, item.id) < 0) continue;
                if (string.IsNullOrEmpty(item.lugar) || !taken.Contains(item.lugar)) visible.Add(item);
            }
            return visible;
        }
    }
}
