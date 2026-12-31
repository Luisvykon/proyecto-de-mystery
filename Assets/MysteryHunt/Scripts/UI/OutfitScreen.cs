using System;
using System.Collections.Generic;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>
    /// Guardarropa y tienda, con el modelo real en 3D a la izquierda. El guardarropa enseña lo que ya se tiene;
    /// la tienda, lo que falta, con su precio. En la tienda todo se puede probar antes de comprar.
    /// </summary>
    public sealed class OutfitScreen : MonoBehaviour
    {
        private const int Clothes = 0;
        private const int Head = 1;
        private const int Back = 2;
        private const int Columns = 3;
        private static readonly string[] TabNames = { "Personaje", "Cabeza", "Espalda" };
        private static readonly string[] Places = { "", "cabeza", "espalda" };

        private sealed class Article
        {
            public string Id;
            public string Name;
            public int Price;
            public bool Family;
        }

        private readonly PanelButton[] tabs = new PanelButton[3];
        private readonly List<PanelButton> buttons = new List<PanelButton>();
        private CharacterDefinition character;
        private CharacterStage stage;
        private RectTransform safe;
        private RectTransform grid;
        private PanelButton main;
        private Text chosenName;
        private Text coins;
        private Text hint;
        private bool shop;
        private int tab;
        private List<Article> articles;
        private Article trying;
        private int outfit;
        private string head;
        private string back;

        /// <summary>done recibe el lugar del personaje elegido, ya guardado.</summary>
        public static OutfitScreen Create(CharacterDefinition character, bool shop, Action<int> done)
        {
            Transform canvas = UiScreen.CreateCanvas(shop ? "Tienda" : "Guardarropa");
            OutfitScreen screen = canvas.gameObject.AddComponent<OutfitScreen>();
            screen.character = character;
            screen.shop = shop;
            screen.outfit = OutfitChoice.Index(character);
            screen.head = ProfileStore.Current.head;
            screen.back = ProfileStore.Current.back;
            screen.stage = CharacterStage.Create(character, character.outfits[screen.outfit].id, ProfileStore.Gear);
            screen.safe = UiScreen.CreateSafeArea(canvas);
            screen.BuildPanel(done);
            screen.ShowTab(Clothes);
            return screen;
        }

        private void BuildPanel(Action<int> done)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i] = PanelButton.Create(TabNames[i], safe, 26, UiKit.Ink, UiKit.Cream);
                UiKit.Place(tabs[i].Rect, Vector2.one, new Vector2(-40f - (2 - i) * 184f, -24f), new Vector2(176f, 64f));
                tabs[i].Clicked += delegate { ShowTab(index); };
            }

            hint = UiKit.CreateText("Aviso", safe, 22, UiKit.Mustard, TextAnchor.MiddleCenter);
            UiKit.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-40f, 116f), new Vector2(544f, 34f));

            PanelButton exit = PanelButton.Create(shop ? "Regresar" : "Listo", safe, 28, shop ? UiKit.WithAlpha(UiKit.Cream, 0.16f) : UiKit.Mint, shop ? UiKit.Cream : UiKit.Ink);
            UiKit.Place(exit.Rect, new Vector2(1f, 0f), new Vector2(-40f, 24f), new Vector2(shop ? 190f : 544f, 84f));
            exit.Clicked += delegate
            {
                Close();
                done(outfit);
            };
            if (shop)
            {
                main = PanelButton.Create("", safe, 28, UiKit.Mint, UiKit.Ink);
                UiKit.Place(main.Rect, new Vector2(1f, 0f), new Vector2(-240f, 24f), new Vector2(344f, 84f));
                main.Clicked += Buy;
            }

            chosenName = UiKit.CreateText("Elegido", safe, 34, UiKit.Mustard, TextAnchor.MiddleLeft);
            UiKit.Place(chosenName.rectTransform, new Vector2(0f, 1f), new Vector2(44f, -28f), new Vector2(420f, 46f));
            coins = UiKit.CreateText("Monedas", safe, 26, UiKit.Cream, TextAnchor.MiddleLeft);
            UiKit.Place(coins.rectTransform, new Vector2(0f, 1f), new Vector2(44f, -76f), new Vector2(420f, 36f));
        }

        private List<Article> Collect()
        {
            ProfileData profile = ProfileStore.Current;
            List<Article> found = new List<Article>();
            if (tab == Clothes)
            {
                foreach (OutfitDefinition o in character.outfits)
                {
                    if (Progress.Owns(profile, o.id, o.precio) != shop) found.Add(new Article { Id = o.id, Name = o.nombre, Price = o.precio, Family = o.familia });
                }
                return found;
            }
            if (!shop) found.Add(new Article { Id = "", Name = "Nada" });
            foreach (AccessoryDefinition a in character.accessories)
            {
                if (a.precio > 0 && a.lugar == Places[tab] && Progress.Owns(profile, a.id, a.precio) != shop) found.Add(new Article { Id = a.id, Name = a.nombre, Price = a.precio });
            }
            return found;
        }

        private void ShowTab(int index)
        {
            tab = index;
            trying = null;
            stage.ShowBack(tab == Back);
            articles = Collect();
            for (int i = 0; i < tabs.Length; i++) tabs[i].SetColor(i == tab ? UiKit.Brick : UiKit.WithAlpha(UiKit.Cream, 0.16f));

            if (grid != null) Destroy(grid.gameObject);
            grid = UiKit.Rect("Articulos", safe);
            UiKit.Stretch(grid);
            buttons.Clear();
            float height = shop ? 92f : 68f;
            for (int i = 0; i < articles.Count; i++)
            {
                Article article = articles[i];
                string label = shop ? article.Name + "\n" + article.Price + " monedas" : article.Name;
                PanelButton button = PanelButton.Create(label, grid, 21, UiKit.Ink, article.Family ? UiKit.Mustard : UiKit.Cream);
                UiKit.Place(button.Rect, Vector2.one, new Vector2(-40f - (Columns - 1 - i % Columns) * 184f, -104f - i / Columns * (height + 8f)), new Vector2(176f, height));
                button.Clicked += delegate { Choose(article); };
                buttons.Add(button);
            }
            hint.text = articles.Count == 0 ? "Ya tienes todo lo de esta sección"
                : (shop ? "Tócalo para probártelo. Nada de esto da ventaja." : (tab != Clothes && articles.Count == 1 ? "Consigue más en la tienda" : ""));
            Dress();
        }

        private void Choose(Article article)
        {
            if (shop) trying = article;
            else
            {
                if (tab == Clothes) outfit = IndexOf(article.Id);
                else if (tab == Head) head = article.Id;
                else back = article.Id;
                // Se guarda al tocar: si una partida en línea empieza en ese momento, no se pierde.
                Save();
            }
            Dress();
        }

        private int IndexOf(string id)
        {
            return Array.FindIndex(character.outfits, delegate (OutfitDefinition o) { return o.id == id; });
        }

        private void Save()
        {
            OutfitChoice.Save(character, outfit);
            ProfileStore.Current.head = head;
            ProfileStore.Current.back = back;
            ProfileStore.Save();
        }

        private void Buy()
        {
            if (trying == null) return;
            Article bought = trying;
            RewardReport report = ProfileStore.Buy(bought.Id, bought.Price);
            if (report == null) return;
            // Lo recién comprado se queda puesto.
            if (tab == Clothes) outfit = IndexOf(bought.Id);
            else if (tab == Head) head = bought.Id;
            else back = bought.Id;
            Save();
            ShowTab(tab);
            hint.text = report.Notes.Count > 0 ? report.Notes[0] : "Ya es tuyo: " + bought.Name;
        }

        /// <summary>Viste al personaje con lo elegido, o con lo que se está probando, y actualiza los botones.</summary>
        private void Dress()
        {
            string shownOutfit = character.outfits[outfit].id;
            string shownHead = head;
            string shownBack = back;
            if (trying != null)
            {
                if (tab == Clothes) shownOutfit = trying.Id;
                else if (tab == Head) shownHead = trying.Id;
                else shownBack = trying.Id;
            }
            stage.Wear(shownOutfit, shownHead + "," + shownBack);

            ProfileData profile = ProfileStore.Current;
            chosenName.text = trying != null ? trying.Name : character.outfits[outfit].nombre;
            coins.text = profile.coins + " monedas";
            string selected = shop ? (trying != null ? trying.Id : null) : (tab == Clothes ? shownOutfit : (tab == Head ? head : back));
            for (int i = 0; i < buttons.Count; i++)
                buttons[i].SetColor(articles[i].Id == selected ? UiKit.Brick : UiKit.WithAlpha(UiKit.Cream, 0.16f));

            if (!shop) return;
            bool enough = trying != null && profile.coins >= trying.Price;
            main.SetText(trying == null ? "Elige un artículo" : (enough ? "Comprar por " + trying.Price : "Te faltan " + (trying.Price - profile.coins)));
            main.SetColor(enough ? UiKit.Mint : UiKit.WithAlpha(UiKit.Mint, 0.35f));
        }

        private void Close()
        {
            stage.Close();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
