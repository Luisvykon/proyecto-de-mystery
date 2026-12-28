using System.Collections.Generic;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace MysteryHunt.Tests
{
    public sealed class CoreTests
    {
        private const float Dt = 0.02f;

        private static float Speed(LocomotionState s)
        {
            return Mathf.Sqrt(s.VelX * s.VelX + s.VelZ * s.VelZ);
        }

        private static void Run(LocomotionState s, LocomotionConfig c, PlayerCommand command, bool grounded, int ticks)
        {
            for (int i = 0; i < ticks; i++) LocomotionSimulator.Step(s, c, command, grounded, false, Dt);
        }

        [Test]
        public void ManipulatedStickIsNotFaster()
        {
            LocomotionConfig c = new LocomotionConfig();
            LocomotionState s = LocomotionSimulator.Create(c, 0f);
            Run(s, c, new PlayerCommand { MoveX = 50f, MoveY = 50f }, true, 60);
            Assert.AreEqual(c.WalkSpeed, Speed(s), 0.01f);
        }

        [Test]
        public void RunningDrainsAndRecovers()
        {
            LocomotionConfig c = new LocomotionConfig();
            LocomotionState s = LocomotionSimulator.Create(c, 0f);
            Run(s, c, new PlayerCommand { MoveY = 1f, Run = true }, true, 260);
            Assert.IsTrue(s.Exhausted);
            Assert.IsFalse(s.Running);
            Run(s, c, new PlayerCommand(), true, 150);
            Assert.IsFalse(s.Exhausted);
            Assert.AreEqual(0f, Speed(s), 0.001f);
        }

        [Test]
        public void NoDoubleJumpButBufferedJumpWorks()
        {
            LocomotionConfig c = new LocomotionConfig();
            LocomotionState s = LocomotionSimulator.Create(c, 0f);
            Run(s, c, new PlayerCommand { Jump = true }, true, 1);
            Assert.IsTrue(s.JumpedThisTick);
            Run(s, c, new PlayerCommand(), false, 40);
            Run(s, c, new PlayerCommand { Jump = true }, false, 1);
            Assert.IsFalse(s.JumpedThisTick);
            Run(s, c, new PlayerCommand(), true, 1);
            Assert.IsTrue(s.JumpedThisTick);
        }

        [Test]
        public void GeneratedTrianglesFaceOutwards()
        {
            MeshBuilder b = new MeshBuilder();
            b.SetRotation(20f, 40f, 60f);
            b.AddBox(1f, 2f, 3f, 2f, 1f, 3f, 0.3f, 2);
            b.AddCylinder(0f, 0f, 0f, 1f, 0.5f, 2f, 12);
            for (int i = 0; i < b.Triangles.Count; i += 3)
            {
                Vector3 p0 = At(b.Positions, b.Triangles[i]);
                Vector3 p1 = At(b.Positions, b.Triangles[i + 1]);
                Vector3 p2 = At(b.Positions, b.Triangles[i + 2]);
                Vector3 face = Vector3.Cross(p1 - p0, p2 - p0);
                if (face.sqrMagnitude < 1e-10f) continue;
                Assert.Greater(Vector3.Dot(face, At(b.Normals, b.Triangles[i])), 0f);
            }
        }

        private static Vector3 At(List<float> list, int index)
        {
            return new Vector3(list[index * 3], list[index * 3 + 1], list[index * 3 + 2]);
        }

        [Test]
        public void ContentLoadsAndIsConsistent()
        {
            MapDefinition map = GameContent.LoadMap("patio");
            HashSet<string> ids = new HashSet<string>();
            foreach (MaterialDefinition material in map.materials) ids.Add(material.id);
            Assert.Greater(map.blocks.Length, 100);
            foreach (BlockDefinition block in map.blocks) Assert.IsTrue(ids.Contains(block.mat), block.mat);
            Assert.Greater(map.spawns.Length, 0);

            CharacterDefinition character = GameContent.LoadCharacter("cazador");
            Assert.AreEqual(BodyJoint.Count, character.joints.Length);
            foreach (PieceDefinition piece in character.pieces) Assert.Less(piece.joint, BodyJoint.Count);

            // Cada parte visible debe tener color; si falta, saldría en magenta.
            foreach (OutfitDefinition outfit in character.outfits)
            {
                HashSet<string> painted = new HashSet<string>();
                foreach (SlotColor entry in outfit.colors) painted.Add(entry.slot);
                foreach (PieceDefinition piece in character.pieces) Assert.IsTrue(painted.Contains(piece.slot), outfit.id + ": " + piece.slot);
                foreach (string id in outfit.accessories)
                {
                    AccessoryDefinition accessory = System.Array.Find(character.accessories, a => a.id == id);
                    Assert.IsNotNull(accessory, outfit.id + ": " + id);
                    foreach (PieceDefinition piece in accessory.pieces) Assert.IsTrue(painted.Contains(piece.slot), outfit.id + ": " + piece.slot);
                }
            }
        }

        [Test]
        public void StepsAreIncluded()
        {
            foreach (string kind in StepChoice.Folders)
            {
                if (kind.Length == 0) continue;
                for (int i = 0; i < 4; i++) Assert.IsNotNull(Resources.Load<AudioClip>("Pasos/" + kind + i), kind + i);
                Assert.IsNotNull(Resources.Load<AudioClip>("Pasos/" + kind + "_caida"), kind);
            }
        }

        [Test]
        public void MusicIsIncluded()
        {
            foreach (string track in new[] { MusicPlayer.Menu, MusicPlayer.Round, MusicPlayer.Final })
            {
                AudioClip clip = Resources.Load<AudioClip>("Musica/" + track);
                Assert.IsNotNull(clip, track);
                Assert.Greater(clip.length, 20f, track);
                Assert.AreEqual(AudioClipLoadType.CompressedInMemory, clip.loadType, track);
            }
        }
    }
}
