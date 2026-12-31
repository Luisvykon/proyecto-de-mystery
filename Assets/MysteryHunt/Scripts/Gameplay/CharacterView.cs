using System.Collections.Generic;
using MysteryHunt.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Cuerpo visible del personaje: huesos, piezas de color y animación. No decide nada del juego.
    /// SetOutfit cambia ropa y accesorios en caliente: así funcionan el guardarropa y la tienda.
    /// </summary>
    public sealed class CharacterView : MonoBehaviour
    {
        // Las mallas se comparten entre todos los personajes con el mismo atuendo.
        private static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();

        private readonly CharacterPoser poser = new CharacterPoser();
        private readonly List<Renderer> renderers = new List<Renderer>();
        private CharacterDefinition definition;
        private Transform[] bones;
        private Vector3 hipsRest;
        private float height = 1f;
        private bool visible = true;
        private bool wanted = true;
        private bool concealed;
        private bool castsShadows = true;
        private bool vanished;
        private bool ghost;
        private Material[] ownMaterials;

        /// <summary>Antebrazo derecho: de ahí cuelgan las herramientas.</summary>
        public Transform Hand { get { return bones[BodyJoint.ForearmR]; } }
        public bool FootstepThisFrame { get { return poser.Footstep; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            MeshCache.Clear();
        }

        public static CharacterView Create(string name, CharacterDefinition definition, string outfitId, string gear = "")
        {
            GameObject go = new GameObject(name);
            CharacterView view = go.AddComponent<CharacterView>();
            view.definition = definition;
            view.BuildBones();
            view.SetOutfit(outfitId, gear);
            return view;
        }

        private void BuildBones()
        {
            bones = new Transform[definition.joints.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                JointDefinition joint = definition.joints[i];
                Transform bone = new GameObject(joint.name).transform;
                bone.SetParent(joint.parent < 0 ? transform : bones[joint.parent], false);
                bone.localPosition = GameContent.ToVector(joint.pos);
                bones[i] = bone;
            }
            hipsRest = bones[BodyJoint.Hips].localPosition;
        }

        /// <summary>gear: accesorios de la tienda separados por coma. Lo que no se reconozca se ignora.</summary>
        public void SetOutfit(string outfitId, string gear = "")
        {
            SetGhost(false);
            foreach (Renderer old in renderers) Destroy(old.gameObject);
            renderers.Clear();

            OutfitDefinition outfit = FindOutfit(outfitId);
            height = outfit.escala > 0f ? outfit.escala : 1f;
            bones[BodyJoint.Hips].localScale = Vector3.one * height;
            bones[BodyJoint.Hips].localPosition = hipsRest * height;
            Dictionary<string, List<PieceDefinition>> groups = new Dictionary<string, List<PieceDefinition>>();
            GroupPieces(outfit.colors, definition.pieces, groups);
            string[] worn = (gear ?? "").Split(',');
            HashSet<string> taken = new HashSet<string>();
            string wornKey = "";
            foreach (AccessoryDefinition accessory in definition.accessories)
            {
                if (accessory.precio <= 0 || System.Array.IndexOf(worn, accessory.id) < 0 || !taken.Add(accessory.lugar)) continue;
                GroupPieces(accessory.colors, accessory.pieces, groups);
                wornKey += "|" + accessory.id;
            }
            foreach (AccessoryDefinition accessory in definition.accessories)
            {
                // Una corona ocupa el lugar del sombrero que trae el personaje.
                if (System.Array.IndexOf(outfit.accessories, accessory.id) < 0) continue;
                if (string.IsNullOrEmpty(accessory.lugar) || !taken.Contains(accessory.lugar)) GroupPieces(accessory.precio > 0 ? accessory.colors : outfit.colors, accessory.pieces, groups);
            }

            foreach (KeyValuePair<string, List<PieceDefinition>> group in groups)
            {
                PieceDefinition first = group.Value[0];
                string key = definition.id + "|" + outfit.id + wornKey + "|" + group.Key;
                Mesh mesh;
                if (!MeshCache.TryGetValue(key, out mesh) || mesh == null)
                {
                    MeshBuilder builder = new MeshBuilder();
                    foreach (PieceDefinition piece in group.Value)
                        MeshAssembler.AddPiece(builder, piece.shape, piece.pos, piece.size, piece.rot, piece.radius, 2, 14);
                    mesh = MeshAssembler.ToMesh(builder, key);
                    MeshCache[key] = mesh;
                }

                Material material = MaterialLibrary.Get(group.Key.Substring(group.Key.IndexOf('|') + 1), "liso", 0f);
                Renderer renderer = MeshAssembler.CreateRenderer(first.slot, bones[first.joint], mesh, material);
                renderer.enabled = visible;
                renderer.shadowCastingMode = castsShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderers.Add(renderer);
            }
        }

        // Un hueso y un color forman una sola malla, aunque sean partes distintas.
        private static void GroupPieces(SlotColor[] colors, PieceDefinition[] pieces, Dictionary<string, List<PieceDefinition>> groups)
        {
            foreach (PieceDefinition piece in pieces)
            {
                string color = FindColor(colors, piece.slot);
                if (color.Length == 0) continue; // Sin color: ese atuendo no lleva la parte.
                string key = piece.joint + "|" + color;
                List<PieceDefinition> list;
                if (!groups.TryGetValue(key, out list))
                {
                    list = new List<PieceDefinition>();
                    groups[key] = list;
                }
                list.Add(piece);
            }
        }

        private OutfitDefinition FindOutfit(string id)
        {
            foreach (OutfitDefinition outfit in definition.outfits)
            {
                if (outfit.id == id) return outfit;
            }
            Debug.LogWarning("Atuendo desconocido: " + id + ". Se usa el primero.");
            return definition.outfits[0];
        }

        private static string FindColor(SlotColor[] colors, string slot)
        {
            foreach (SlotColor entry in colors)
            {
                if (entry.slot == slot) return entry.color;
            }
            return "FF00FF";
        }

        public void NotifyLanded()
        {
            poser.NotifyLanded();
        }

        public void Animate(LocomotionState state, LocomotionConfig config, float dt)
        {
            poser.Tick(state, config, dt);
            if (!visible) return;

            float[] a = poser.Angles;
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = Quaternion.Euler(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);
            bones[BodyJoint.Hips].localPosition = (hipsRest + Vector3.up * poser.HipsOffset) * height;
        }

        public void SetShadows(bool value)
        {
            castsShadows = value;
            foreach (Renderer item in renderers) item.shadowCastingMode = value ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        /// <summary>La cámara oculta el cuerpo cuando está demasiado cerca.</summary>
        public void SetVisible(bool value)
        {
            wanted = value;
            RefreshVisible();
        }

        /// <summary>Un jugador dentro de un escondite no se dibuja, sin importar la cámara.</summary>
        public void SetConcealed(bool value)
        {
            concealed = value;
            RefreshVisible();
        }

        /// <summary>Invisible para quien mira esta pantalla.</summary>
        public void SetVanished(bool value)
        {
            if (vanished == value) return;
            vanished = value;
            RefreshVisible();
        }

        /// <summary>Así se ve a sí mismo quien está invisible: de un solo color, como fantasma.</summary>
        public void SetGhost(bool value)
        {
            if (ghost == value) return;
            ghost = value;
            if (value)
            {
                ownMaterials = new Material[renderers.Count];
                Material pale = MaterialLibrary.Get("B9A8F0", "liso", 0.7f);
                for (int i = 0; i < ownMaterials.Length; i++)
                {
                    ownMaterials[i] = renderers[i].sharedMaterial;
                    renderers[i].sharedMaterial = pale;
                }
                return;
            }
            for (int i = 0; i < ownMaterials.Length; i++) renderers[i].sharedMaterial = ownMaterials[i];
        }

        private void RefreshVisible()
        {
            bool value = wanted && !concealed && !vanished;
            if (visible == value) return;
            visible = value;
            foreach (Renderer item in renderers) item.enabled = value;
        }
    }
}
