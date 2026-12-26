using System.Collections.Generic;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using NUnit.Framework;

namespace MysteryHunt.Tests
{
    public sealed class MansionTests
    {
        private const float Dt = 0.02f;

        [Test]
        public void HiddenPlayerCannotMoveOrLeaveInstantly()
        {
            HidingState s = new HidingState();
            HidingRules.Enter(s);
            Assert.IsFalse(HidingRules.Tick(s, true, Dt));
            Assert.IsTrue(s.Hidden);
            for (int i = 0; i < 25; i++) Assert.IsFalse(HidingRules.Tick(s, false, Dt));
            Assert.IsTrue(HidingRules.Tick(s, true, Dt));
            Assert.IsFalse(s.Hidden);

            PlayerCommand limited = HidingRules.Restrict(new PlayerCommand { MoveX = 1f, MoveY = 1f, Run = true, Jump = true, Interact = true, Celebrate = true, LookYaw = 30f, Tick = 9 });
            Assert.AreEqual(0f, limited.MoveX);
            Assert.AreEqual(0f, limited.MoveY);
            Assert.IsFalse(limited.Run || limited.Jump || limited.Interact || limited.Celebrate);
            Assert.AreEqual(30f, limited.LookYaw);
            Assert.AreEqual(9, limited.Tick);
        }

        [Test]
        public void InvestigationNeedsStandingStillAndClose()
        {
            InvestigationState s = new InvestigationState();
            s.Begin(1f);
            for (int i = 0; i < 10; i++) Assert.IsFalse(s.Tick(false, true, Dt));
            Assert.IsTrue(s.Active, "El margen permite soltar la palanca");
            for (int i = 0; i < 10; i++) s.Tick(false, true, Dt);
            Assert.IsFalse(s.Active, "Caminar cancela");

            s.Begin(1f);
            s.Tick(true, false, Dt);
            Assert.IsFalse(s.Active, "Alejarse cancela");

            s.Begin(1f);
            int completed = 0;
            for (int i = 0; i < 80; i++) if (s.Tick(true, true, Dt)) completed++;
            Assert.AreEqual(1, completed);
        }

        [Test]
        public void ZonesSeparateFloorsAndBlockUseThroughWalls()
        {
            ZoneDefinition[] zones =
            {
                new ZoneDefinition { id = "abajo", pos = new[] { 0f, 1.5f, 0f }, size = new[] { 4f, 3.6f, 4f } },
                new ZoneDefinition { id = "arriba", pos = new[] { 0f, 5f, 0f }, size = new[] { 4f, 3.4f, 4f } }
            };
            Assert.AreEqual(0, ZoneRules.Find(zones, 0f, 0f, 0f));
            Assert.AreEqual(1, ZoneRules.Find(zones, 0f, 3.5f, 0f));
            Assert.AreEqual(-1, ZoneRules.Find(zones, 5f, 0f, 0f));
            Assert.AreEqual(-1, ZoneRules.Find(null, 0f, 0f, 0f));
            Assert.IsTrue(ZoneRules.Allows("", null));
            Assert.IsTrue(ZoneRules.Allows("abajo", "abajo"));
            Assert.IsFalse(ZoneRules.Allows("abajo", "arriba"));
        }

        [Test]
        public void ExplorationCountsEachZoneOnce()
        {
            ExplorationGoals goals = new ExplorationGoals();
            goals.Register("biblioteca");
            goals.Register("biblioteca");
            goals.Register("taller");
            Assert.AreEqual(2, goals.ZonesTotal);
            goals.Entered = true;
            Assert.IsTrue(goals.Tick());
            Assert.IsFalse(goals.Tick());
            goals.Investigated("biblioteca");
            Assert.AreEqual(0, goals.ZonesDone);
            goals.Investigated("biblioteca");
            goals.Investigated("biblioteca");
            Assert.AreEqual(1, goals.ZonesDone);
            goals.Investigated("taller");
            Assert.IsFalse(goals.Complete);
            goals.HidOnce = true;
            Assert.IsTrue(goals.Complete);
        }

        [Test]
        public void MansionContentIsConsistent()
        {
            MapDefinition map = GameContent.LoadMap("mansion");
            HashSet<string> materials = new HashSet<string>();
            foreach (MaterialDefinition material in map.materials) materials.Add(material.id);
            foreach (BlockDefinition block in map.blocks) Assert.IsTrue(materials.Contains(block.mat), block.mat);

            HashSet<string> zones = new HashSet<string>();
            foreach (ZoneDefinition zone in map.zones) Assert.IsTrue(zones.Add(zone.id), zone.id);
            HashSet<string> lights = new HashSet<string>();
            foreach (LightDefinition light in map.lights) Assert.IsTrue(lights.Add(light.id), light.id);

            HashSet<string> ids = new HashSet<string>();
            int hides = 0;
            foreach (InteractableDefinition item in map.interactables)
            {
                Assert.IsTrue(ids.Add(item.id), item.id);
                Assert.IsTrue(materials.Contains(item.mat), item.id);
                if (!string.IsNullOrEmpty(item.zone)) Assert.IsTrue(zones.Contains(item.zone), item.id);
                if (item.type == "lamp") Assert.IsTrue(lights.Contains(item.light), item.id);
                if (item.type == "inspect") Assert.IsNotEmpty(item.text, item.id);
                if (item.type == "hide") hides++;
            }
            Assert.GreaterOrEqual(hides, 12);
            Assert.GreaterOrEqual(map.spawns.Length, 12);
        }
    }
}
