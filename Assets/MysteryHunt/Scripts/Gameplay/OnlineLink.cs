using System;
using System.Collections.Generic;
using System.Globalization;
using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// La sala en línea vista desde este teléfono. Sobrevive al cambio de escena entre la sala y la partida,
    /// y vuelve a conectarse sola si se corta la red.
    /// </summary>
    public sealed class OnlineLink : MonoBehaviour
    {
        public const string ServerUrl = "wss://mystery-hunt.luisalvarado279.workers.dev/ws";

        private const float RetrySeconds = 2f;
        private const float GiveUpSeconds = 80f;
        private const float HeartbeatSeconds = 5f;

        private NetClient client;
        private string token;
        private string playerName;
        private int outfit;
        private string gear;
        private string wanted;
        private bool greeted;
        private bool leaving;
        private float lostFor;
        private float retryIn;
        private float heartbeatIn;

        public static OnlineLink Current { get; private set; }

        public NetMessage Room { get; private set; }
        /// <summary>Inicio de partida que todavía no se ha mostrado.</summary>
        public NetMessage PendingStart { get; private set; }
        public string Error { get; private set; }
        public bool Reconnecting { get { return Room != null && !greeted; } }
        /// <summary>Con la escena lista para recibir la partida. Mientras no, los mensajes esperan en orden.</summary>
        public bool Ready { get; set; }
        public VoiceChat Voice { get; private set; }

        public event Action RoomChanged;
        public event Action<NetMessage> Received;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCurrent()
        {
            Current = null;
        }

        /// <summary>room es el código de 6 números, o "nueva" para crear una sala.</summary>
        public static OnlineLink Open(string room, string name, int outfitIndex, string gear)
        {
            if (Current != null) Current.Leave();
            OnlineLink link = new GameObject("Conexion").AddComponent<OnlineLink>();
            DontDestroyOnLoad(link.gameObject);
            Current = link;
            link.token = LoadToken();
            link.playerName = name;
            link.outfit = outfitIndex;
            link.gear = gear;
            link.wanted = room;
            link.Voice = link.gameObject.AddComponent<VoiceChat>();
            link.Voice.Bind(link);
            link.Connect();
            return link;
        }

        // Identifica a este teléfono para recuperar su lugar. No es una cuenta ni contiene datos personales.
        private static string LoadToken()
        {
            string saved = PlayerPrefs.GetString("mh_token", "");
            if (saved.Length > 0) return saved;
            saved = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString("mh_token", saved);
            PlayerPrefs.Save();
            return saved;
        }

        private void Connect()
        {
            if (client != null) client.Dispose();
            greeted = false;
            client = new NetClient(ServerUrl + "?sala=" + wanted);
            client.Send(JsonUtility.ToJson(new Hello { t = "hola", v = NetMessage.Version, name = playerName, token = token, outfit = outfit, gear = gear }));
        }

        [Serializable]
        private sealed class Hello
        {
            public string t;
            public int v;
            public string name;
            public string token;
            public int outfit;
            public string gear;
        }

        private void Update()
        {
            if (client == null) return;
            string text;
            while (client != null && !Paused && client.Texts.TryDequeue(out text)) Handle(JsonUtility.FromJson<NetMessage>(text));
            if (client == null) return;

            byte[] packet;
            while (client.Packets.TryDequeue(out packet)) Voice.Receive(packet);

            if (client.State == NetClient.LinkState.Closed) TickLost();
            else if (greeted)
            {
                lostFor = 0f;
                heartbeatIn -= Time.unscaledDeltaTime;
                if (heartbeatIn <= 0f)
                {
                    heartbeatIn = HeartbeatSeconds;
                    client.Send("{\"t\":\"p\"}");
                }
            }
        }

        // Entre el inicio y tener el mapa listo, lo que llega se queda en la fila.
        private bool Paused { get { return PendingStart != null && !Ready; } }

        private void Handle(NetMessage m)
        {
            switch (m.t)
            {
                case "sala":
                    greeted = true;
                    Room = m;
                    wanted = m.code;
                    if (RoomChanged != null) RoomChanged();
                    return;
                case "error":
                    Fail(m.text);
                    return;
                case "inicio":
                    // Con la partida abierta es una reconexión: la recibe la partida misma.
                    if (Ready && Received != null) break;
                    Ready = false;
                    PendingStart = m;
                    if (RoomChanged != null) RoomChanged();
                    return;
            }
            if (Received != null) Received(m);
        }

        /// <summary>La escena de la partida toma el inicio y desde ahora recibe los mensajes.</summary>
        public NetMessage TakeStart()
        {
            NetMessage start = PendingStart;
            PendingStart = null;
            Ready = true;
            return start;
        }

        private void TickLost()
        {
            greeted = false;
            lostFor += Time.unscaledDeltaTime;
            retryIn -= Time.unscaledDeltaTime;
            if (Room == null)
            {
                Debug.LogWarning("Sin conexión: " + client.Failure);
                Fail("No se pudo conectar. Revisa tu internet e intenta otra vez.");
                return;
            }
            if (lostFor > GiveUpSeconds)
            {
                Fail("Se perdió la conexión con la sala.");
                return;
            }
            if (retryIn > 0f) return;
            retryIn = RetrySeconds;
            Connect();
        }

        private void Fail(string reason)
        {
            Error = reason;
            Voice.End();
            if (client != null) client.Dispose();
            client = null;
            if (RoomChanged != null) RoomChanged();
        }

        /// <summary>Cambia de personaje estando en la sala. Se ve desde la siguiente partida.</summary>
        public void SetOutfit(int index, string worn)
        {
            outfit = index;
            gear = worn;
            if (client != null && greeted) client.Send("{\"t\":\"ropa\",\"outfit\":" + index + ",\"gear\":\"" + worn + "\"}");
        }

        public bool IsHost { get { return Room != null && Room.you == Room.host; } }

        public void StartRound(int minutes, int level)
        {
            if (client != null) client.Send("{\"t\":\"inicia\",\"minutes\":" + minutes + ",\"level\":" + level + "}");
        }

        public void SendCommand(int sequence, int ticks, PlayerCommand c)
        {
            if (client == null || !greeted) return;
            int buttons = (c.Run ? 1 : 0) | (c.Jump ? 2 : 0) | (c.Interact ? 4 : 0) | (c.Celebrate ? 8 : 0) | (c.Act ? 16 : 0) | (c.Drink ? 32 : 0);
            client.Send(string.Format(CultureInfo.InvariantCulture, "{{\"t\":\"c\",\"sec\":{0},\"n\":{1},\"x\":{2:0.###},\"y\":{3:0.###},\"l\":{4:0.#},\"b\":{5}}}",
                sequence, ticks, c.MoveX, c.MoveY, c.LookYaw, buttons));
        }

        public void SendVoice(byte[] frame)
        {
            if (client != null && greeted) client.Send(frame);
        }

        public string PlayerName(int index)
        {
            IList<string> names = Room != null ? Room.names : null;
            return names != null && index >= 0 && index < names.Count ? names[index] : "Alguien";
        }

        /// <summary>Sale de la sala y olvida la conexión.</summary>
        public void Leave()
        {
            if (leaving) return;
            leaving = true;
            if (Current == this) Current = null;
            if (client != null)
            {
                client.Send("{\"t\":\"salir\"}");
                NetClient closing = client;
                client = null;
                // Un momento para que alcance a salir el aviso.
                System.Threading.Tasks.Task.Delay(700).ContinueWith(delegate { closing.Dispose(); });
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (client != null) client.Dispose();
            if (Current == this) Current = null;
        }
    }
}
