using System.Collections.Generic;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Nombre sobre cada jugador cercano y a la vista. Nunca muestra su rol.</summary>
    public sealed class NameTags : MonoBehaviour
    {
        private const float MaxDistance = 10f;
        /// <summary>Con la poción de vista los nombres se ven a través de las paredes.</summary>
        private const float SightDistance = 60f;

        private readonly List<Text> tags = new List<Text>();
        private IRoundHost director;
        private ThirdPersonCamera view;
        private Camera lens;
        private bool[] seen;
        private int nextCheck;

        public static NameTags Create(GameHud hud, IRoundHost director, ThirdPersonCamera view)
        {
            NameTags tags = hud.gameObject.AddComponent<NameTags>();
            tags.director = director;
            tags.view = view;
            tags.lens = view.GetComponent<Camera>();
            tags.seen = new bool[director.Avatars.Count];
            RectTransform layer = UiKit.Rect("Nombres", hud.transform);
            layer.SetAsFirstSibling();
            foreach (RoundPlayer player in director.Round.Players)
            {
                Text text = UiKit.CreateText("Nombre_" + player.Name, layer, 22, UiKit.Cream, TextAnchor.MiddleCenter);
                text.rectTransform.sizeDelta = new Vector2(200f, 30f);
                text.text = player.Name;
                text.enabled = false;
                tags.tags.Add(text);
            }
            return tags;
        }

        private void LateUpdate()
        {
            int watched = director.Avatars.IndexOf(view.Target);
            if (watched < 0) return;

            // Una consulta de vista por cuadro: a 60 FPS cada nombre se actualiza varias veces por segundo.
            nextCheck = (nextCheck + 1) % tags.Count;
            seen[nextCheck] = nextCheck != watched && director.CanSee(watched, nextCheck);

            RoundPlayer viewer = director.Round.Players[watched];
            bool sight = watched == director.Local && viewer.Effect == Potion.Sight && viewer.EffectLeft > 0f;
            float reach = sight ? SightDistance : MaxDistance;
            for (int i = 0; i < tags.Count; i++)
            {
                RoundPlayer player = director.Round.Players[i];
                Vector3 head = director.Avatars[i].View.transform.position + Vector3.up * 2f;
                Vector3 screen = lens.WorldToScreenPoint(head);
                bool show = (seen[i] || sight) && i != watched && player.Alive && !player.Hidden && !player.Invisible && screen.z > 0.5f && screen.z < reach + 4f
                    && Vector3.Distance(head, view.Target.transform.position) < reach;
                tags[i].enabled = show;
                tags[i].color = sight && !seen[i] ? UiKit.Mint : UiKit.Cream;
                if (show) tags[i].rectTransform.position = new Vector3(screen.x, screen.y, 0f);
            }
        }
    }
}
