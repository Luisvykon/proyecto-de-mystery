using System;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Jugar en línea: nombre, crear sala, entrar con código y sala de espera.</summary>
    public sealed class OnlineScreen : MonoBehaviour
    {
        private const int CodeLength = 6;
        private const string NameKey = "mh_nombre";

        private RectTransform safe;
        private RectTransform page;
        private Action back;
        private CharacterDefinition character;
        private Action started;
        private OnlineLink link;
        private VoicePanel voice;
        private InputField nameField;
        private Text codeText;
        private PanelButton enter;
        private string typed = "";
        private int minutes = 4;
        private string message = "";

        /// <summary>started se llama cuando el servidor da inicio a la partida.</summary>
        public static OnlineScreen Create(CharacterDefinition character, Action started, Action back)
        {
            Transform canvas = UiScreen.CreateCanvas("EnLinea");
            OnlineScreen screen = canvas.gameObject.AddComponent<OnlineScreen>();
            screen.safe = UiScreen.CreateSafeArea(canvas);
            screen.back = back;
            screen.character = character;
            screen.started = started;
            if (OnlineLink.Current != null)
            {
                screen.Attach(OnlineLink.Current);
                screen.OnRoomChanged();
            }
            else screen.ShowHome();
            return screen;
        }

        private void Attach(OnlineLink current)
        {
            Detach();
            link = current;
            link.RoomChanged += OnRoomChanged;
            voice = VoicePanel.Create(link, new Vector2(16f, 330f));
        }

        private void Detach()
        {
            if (link != null) link.RoomChanged -= OnRoomChanged;
            link = null;
            if (voice != null) Destroy(voice.gameObject);
        }

        private void OnDestroy()
        {
            if (link != null) link.RoomChanged -= OnRoomChanged;
        }

        private void OnRoomChanged()
        {
            if (link.Error != null)
            {
                message = link.Error;
                OnlineLink failed = link;
                Detach();
                failed.Leave();
                ShowHome();
            }
            else if (link.PendingStart != null) started();
            else if (link.Room != null) ShowRoom();
            else ShowConnecting();
        }

        // ---------- piezas ----------

        private void NewPage()
        {
            if (page != null) Destroy(page.gameObject);
            page = UiKit.Rect("Pagina", safe);
            UiKit.Stretch(page);
        }

        private Text Line(string text, int size, Color color, float y, float height)
        {
            Text line = UiKit.CreateText("Texto", page, size, color, TextAnchor.MiddleCenter);
            UiKit.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(980f, height));
            line.text = text;
            return line;
        }

        private PanelButton Button(string text, float x, float y, float width, float height, int size, bool main, Action clicked)
        {
            PanelButton button = PanelButton.Create(text, page, size, main ? UiKit.Mint : UiKit.WithAlpha(UiKit.Cream, 0.16f), main ? UiKit.Ink : UiKit.Cream);
            UiKit.Place(button.Rect, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(width, height));
            button.Clicked += clicked;
            return button;
        }

        // ---------- páginas ----------

        private void ShowHome()
        {
            NewPage();
            Line("Jugar en familia", 52, UiKit.Cream, -40f, 66f);
            Line(message.Length > 0 ? message : "Uno crea la sala y los demás entran con el código", 25, message.Length > 0 ? UiKit.Brick : UiKit.Mustard, -112f, 66f);
            message = "";

            Line("Tu nombre", 24, UiKit.Cream, -184f, 32f);
            Image box = UiKit.CreateImage("Nombre", page, UiKit.Panel, UiKit.Cream);
            box.raycastTarget = true;
            UiKit.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(460f, 80f));
            Text typedName = FieldText(box.transform, UiKit.Ink);
            typedName.supportRichText = false;
            Text empty = FieldText(box.transform, UiKit.WithAlpha(UiKit.Ink, 0.45f));
            empty.text = "Escríbelo aquí";
            nameField = box.gameObject.AddComponent<InputField>();
            nameField.textComponent = typedName;
            nameField.placeholder = empty;
            nameField.characterLimit = 12;
            nameField.text = PlayerPrefs.GetString(NameKey, "");

            Button("Crear sala", 0f, -336f, 460f, 92f, 32, true, delegate { Connect("nueva"); });
            Button("Entrar con código", 0f, -444f, 460f, 92f, 32, true, delegate { if (SaveName()) ShowCode(); });
            Button("Regresar", 0f, -572f, 260f, 70f, 26, false, back);
        }

        private static Text FieldText(Transform parent, Color color)
        {
            Text text = UiKit.CreateText("Texto", parent, 32, color, TextAnchor.MiddleCenter);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(20f, 8f);
            text.rectTransform.offsetMax = new Vector2(-20f, -8f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        private bool SaveName()
        {
            string value = nameField.text.Trim();
            if (value.Length == 0)
            {
                message = "Escribe tu nombre para que te reconozcan";
                ShowHome();
                return false;
            }
            PlayerPrefs.SetString(NameKey, value);
            PlayerPrefs.Save();
            return true;
        }

        private void ShowCode()
        {
            typed = "";
            NewPage();
            Line("Código de la sala", 40, UiKit.Cream, -26f, 54f);
            codeText = Line("", 58, UiKit.Mustard, -84f, 76f);
            for (int i = 0; i < 12; i++)
            {
                string key = i < 9 ? (i + 1).ToString() : (i == 9 ? "Borrar" : (i == 10 ? "0" : ""));
                if (key.Length == 0) continue;
                PanelButton button = Button(key, (i % 3 - 1) * 176f, -178f - i / 3 * 92f, 164f, 82f, i == 9 ? 25 : 36, false, null);
                button.Clicked += delegate { Type(key); };
            }
            enter = Button("Entrar", 176f, -178f - 3 * 92f, 164f, 82f, 28, true, delegate { if (typed.Length == CodeLength) Connect(typed); });
            Button("Regresar", 0f, -580f, 260f, 70f, 26, false, ShowHome);
            Type("");
        }

        private void Type(string key)
        {
            if (key == "Borrar") typed = typed.Length > 0 ? typed.Substring(0, typed.Length - 1) : "";
            else if (typed.Length < CodeLength) typed += key;
            string shown = "";
            for (int i = 0; i < CodeLength; i++) shown += (i == 3 ? "   " : (i > 0 ? " " : "")) + (i < typed.Length ? typed[i].ToString() : "_");
            codeText.text = shown;
            enter.SetColor(typed.Length == CodeLength ? UiKit.Mint : UiKit.WithAlpha(UiKit.Mint, 0.35f));
        }

        private void Connect(string room)
        {
            if (room == "nueva" && !SaveName()) return;
            Attach(OnlineLink.Open(room, PlayerPrefs.GetString(NameKey, "Jugador"), OutfitChoice.Index(character)));
            ShowConnecting();
        }

        private void ShowConnecting()
        {
            NewPage();
            Line("Conectando...", 44, UiKit.Cream, -270f, 60f);
            Button("Cancelar", 0f, -400f, 280f, 76f, 28, false, LeaveRoom);
        }

        private void LeaveRoom()
        {
            OnlineLink leaving = link;
            Detach();
            if (leaving != null) leaving.Leave();
            ShowHome();
        }

        private void ShowRoom()
        {
            NewPage();
            NetMessage room = link.Room;
            Line("Código de la sala", 25, UiKit.Mustard, -18f, 32f);
            Line(room.code.Substring(0, 3) + "  " + room.code.Substring(3), 64, UiKit.Cream, -48f, 78f);

            for (int i = 0; i < room.names.Length; i++)
            {
                Image row = UiKit.CreateImage("Persona" + i, page, UiKit.Panel, UiKit.WithAlpha(UiKit.Cream, i == room.you ? 0.24f : 0.1f));
                UiKit.Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(i % 2 == 0 ? -218f : 218f, -140f - i / 2 * 66f), new Vector2(420f, 58f));
                Text label = UiKit.CreateText("Nombre", row.transform, 26, room.on[i] ? UiKit.Cream : UiKit.WithAlpha(UiKit.Cream, 0.45f), TextAnchor.MiddleCenter);
                UiKit.Stretch(label.rectTransform);
                label.text = room.names[i] + (room.on[i] ? "" : " (sin conexión)") + (i == room.host ? " · anfitrión" : "");
            }

            if (room.playing) Line("Hay una partida en curso. Entras en la siguiente.", 26, UiKit.Mustard, -438f, 40f);
            else if (link.IsHost)
            {
                for (int i = 0; i < 3; i++)
                {
                    int value = 3 + i;
                    PanelButton option = Button(value + " min", -258f + i * 120f, -416f, 112f, 70f, 26, false, null);
                    option.SetColor(value == minutes ? UiKit.Brick : UiKit.WithAlpha(UiKit.Cream, 0.16f));
                    option.Clicked += delegate
                    {
                        minutes = value;
                        ShowRoom();
                    };
                }
                PanelButton level = Button("Nivel: " + LevelChoice.Name, 184f, -416f, 260f, 70f, 26, false, null);
                level.SetColor(UiKit.Brick);
                level.Clicked += delegate
                {
                    LevelChoice.Level = LevelChoice.Level % RoundConfig.Hard + 1;
                    level.SetText("Nivel: " + LevelChoice.Name);
                };
                Button("Comenzar", 0f, -500f, 420f, 90f, 34, true, delegate { link.StartRound(minutes, LevelChoice.Level); });
            }
            else Line("Esperando a que " + room.names[Mathf.Max(0, room.host)] + " comience", 28, UiKit.Mint, -438f, 40f);

            Line("Los bots completan los lugares que falten, hasta 8", 21, UiKit.WithAlpha(UiKit.Cream, 0.7f), -596f, 28f);
            Button("Personaje", -122f, -632f, 230f, 62f, 25, false, ChooseOutfit);
            Button("Salir", 122f, -632f, 230f, 62f, 25, false, LeaveRoom);
        }

        // La sala sigue conectada mientras se elige; si empieza la partida, se entra con lo último guardado.
        private void ChooseOutfit()
        {
            safe.gameObject.SetActive(false);
            OutfitScreen.Create(character, delegate (int index)
            {
                safe.gameObject.SetActive(true);
                if (link != null) link.SetOutfit(index);
            });
        }
    }
}
