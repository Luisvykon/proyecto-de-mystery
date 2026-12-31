using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace MysteryHunt.Tests
{
    public sealed class OnlineTests
    {
        [Test]
        public void VoiceSurvivesCompression()
        {
            float[] voice = new float[VoiceCodec.FrameSamples];
            float[] back = new float[VoiceCodec.FrameSamples];
            int index = 0;
            double signal = 0;
            double noise = 0;
            for (int n = 0; n < 10; n++)
            {
                for (int i = 0; i < voice.Length; i++)
                {
                    float t = (n * voice.Length + i) / (float)VoiceCodec.SampleRate;
                    voice[i] = 0.4f * Mathx.Sin(t * 2f * Mathx.Pi * 220f) + 0.2f * Mathx.Sin(t * 2f * Mathx.Pi * 930f);
                }
                byte[] packet = VoiceCodec.Encode(voice, ref index);
                Assert.AreEqual(VoiceCodec.FrameBytes, packet.Length);
                byte[] relayed = new byte[packet.Length + 1];
                Array.Copy(packet, 0, relayed, 1, packet.Length);
                Assert.IsTrue(VoiceCodec.Decode(relayed, 1, back));
                if (n == 0) continue;
                for (int i = 0; i < voice.Length; i++)
                {
                    signal += voice[i] * voice[i];
                    noise += (voice[i] - back[i]) * (voice[i] - back[i]);
                }
            }
            Assert.Greater(10.0 * Math.Log10(signal / noise), 20.0, "Se entiende con claridad");
            Assert.IsFalse(VoiceCodec.Decode(new byte[30], 0, back), "Rechaza paquetes incompletos");
        }

        [Test]
        public void RemotePlayersMoveSmoothlyBetweenSnapshots()
        {
            NetTrack track = new NetTrack();
            for (int i = 0; i < 40; i++) track.Add(new NetSample { Time = i * 0.06f, X = i * 0.216f, VelX = 3.6f, Yaw = 350f + i });
            NetSample s;
            float previous = -1f;
            for (float t = 1.6f; t < 2.3f; t += 0.016f)
            {
                Assert.IsTrue(track.Read(t, out s));
                Assert.AreEqual(t * 3.6f, s.X, 0.02f);
                Assert.Greater(s.X, previous);
                previous = s.X;
            }
            track.Read(99f, out s);
            Assert.Less(s.X, 39 * 0.216f + 0.5f, "Sin noticias no se va de largo");
        }

        [Test]
        public void ClockIgnoresLatePackets()
        {
            NetClock clock = new NetClock();
            for (int i = 0; i < 200; i++) clock.Observe(100f + i * 0.06f + (i % 10 == 0 ? 0.25f : 0.05f), i * 0.06f);
            Assert.AreEqual(12f, clock.ServerTime(112.05f), 0.06f);
        }

        /// <summary>Los mismos números que comprueba Servidor/pruebas/iguales.mjs: teléfono y servidor aplican las mismas reglas.</summary>
        [Test]
        public void PhoneAndServerAgree()
        {
            LocomotionConfig c = new LocomotionConfig();
            LocomotionState s = LocomotionSimulator.Create(c, 0f);
            Rng rng = new Rng(2026);
            float x = 0f;
            float z = 0f;
            PlayerCommand cmd = new PlayerCommand();
            for (int i = 0; i < 1500; i++)
            {
                if (i % 25 == 0)
                {
                    cmd.MoveX = rng.Range(-1f, 1f);
                    cmd.MoveY = rng.Range(-1f, 1f);
                    cmd.LookYaw = rng.Range(-180f, 180f);
                    cmd.Run = rng.Chance(0.6f);
                }
                LocomotionSimulator.Step(s, c, cmd, true, false, 0.02f);
                x += s.VelX * 0.02f;
                z += s.VelZ * 0.02f;
            }
            StringBuilder roles = new StringBuilder();
            string[] names = { "a", "b", "c", "d", "e", "f", "g", "h" };
            for (uint seed = 1; seed <= 24; seed++)
            {
                foreach (RoundPlayer p in new Round(new RoundConfig(), names, 11, Role.None, new Rng(seed * 7919u)).Players)
                    if (p.Role != Role.Innocent) roles.Append(p.Role).Append(p.Name);
            }
            Assert.AreEqual(ServerX, x, 0.02f);
            Assert.AreEqual(ServerZ, z, 0.02f);
            Assert.AreEqual(ServerStamina, s.Stamina, 0.01f);
            Assert.AreEqual(ServerRoles, roles.ToString());
        }

        private const float ServerX = 12.1988f;
        private const float ServerZ = -1.3544f;
        private const float ServerStamina = 0.9980f;
        private const string ServerRoles = "2c3d2e3h3d2g2b3h3d2f2f3h3d2h2c3g2b3d2a3h3d2f2c3h2a3d2g3h3d2e3e2f2a3d2c3h3d2f2c3h2b3d2d3h3c2g2e3g";

        /// <summary>Contra el servidor publicado, con la misma conexión y lectura que usa el juego.</summary>
        [Test]
        public void RealServerCreatesRoomAndStartsRound()
        {
            using (NetClient client = new NetClient(OnlineLink.ServerUrl + "?sala=nueva"))
            {
                client.Send("{\"t\":\"hola\",\"v\":1,\"name\":\"Prueba\",\"outfit\":17,\"gear\":\"corona_papel,capa\",\"token\":\"" + Guid.NewGuid().ToString("N") + "\"}");
                NetMessage room = Wait(client, "sala");
                if (room == null) Assert.Inconclusive("Sin internet o sin servidor: " + client.Failure);
                Assert.AreEqual(6, room.code.Length);
                Assert.AreEqual("Prueba", room.names[0]);
                Assert.AreEqual(0, room.host);

                client.Send("{\"t\":\"inicia\",\"minutes\":3}");
                NetMessage start = Wait(client, "inicio");
                Assert.IsNotNull(start);
                Assert.AreEqual(8, start.names.Length);
                Assert.AreEqual(8 * NetMessage.Stride, start.p.Length);
                Assert.AreEqual(17, start.outfits[0], "Sale con el personaje que eligió");
                Assert.AreEqual("corona_papel,capa", OnlineMatch.GearOf(start, 0));
                Assert.AreEqual("", OnlineMatch.GearOf(start, 5));
                Assert.AreEqual(8, OutfitChoice.CountForBots(GameContent.LoadCharacter("cazador")), "Si cambia, ajustar DE_BOTS en Servidor/src/sala.js");
                Assert.AreEqual(18, GameContent.LoadCharacter("cazador").outfits.Length, "Si cambia, ajustar ATUENDOS en Servidor/src/sala.js");
                Assert.AreNotEqual(Role.None, start.role);
                Assert.IsNotNull(Wait(client, "mundo").lamps);
                NetMessage photo = Wait(client, "s");
                Assert.AreEqual(11, photo.me.Length);
                Assert.AreEqual(8 * NetMessage.Stride, photo.p.Length);
                client.Send("{\"t\":\"salir\"}");
                Thread.Sleep(300);
            }
        }

        private static NetMessage Wait(NetClient client, string type)
        {
            for (int i = 0; i < 300; i++)
            {
                string text;
                while (client.Texts.TryDequeue(out text))
                {
                    NetMessage m = JsonUtility.FromJson<NetMessage>(text);
                    if (m.t == type) return m;
                }
                if (client.State == NetClient.LinkState.Closed) return null;
                Thread.Sleep(50);
            }
            return null;
        }
    }
}
