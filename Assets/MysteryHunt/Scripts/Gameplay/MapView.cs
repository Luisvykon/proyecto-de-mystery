using System.Collections.Generic;
using MysteryHunt.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Construye un mapa completo a partir de su JSON: geometría agrupada, colisiones, luces y objetos.
    /// Los seis mapas del juego usarán esta misma clase con archivos distintos.
    /// </summary>
    public sealed class MapView : MonoBehaviour
    {
        // La geometría se junta por material y por zona: pocas llamadas de dibujo y no se dibuja lo que no se ve.
        private const float DefaultChunkSize = 15f;

        private readonly Dictionary<string, MaterialDefinition> materials = new Dictionary<string, MaterialDefinition>();
        private readonly Dictionary<string, Light> lights = new Dictionary<string, Light>();
        private readonly List<Interactable> interactables = new List<Interactable>();

        public MapDefinition Definition { get; private set; }
        public Light Moon { get; private set; }
        public int ClueCount { get; private set; }
        public IEnumerable<Interactable> Interactables { get { return interactables; } }

        public static MapView Create(MapDefinition definition)
        {
            MapView map = new GameObject("Mapa_" + definition.id).AddComponent<MapView>();
            map.Definition = definition;
            foreach (MaterialDefinition material in definition.materials) map.materials[material.id] = material;
            map.BuildAmbience();
            map.BuildBlocks();
            map.BuildLights();
            map.BuildInteractables();
            Physics.SyncTransforms();
            return map;
        }

        private Material FindMaterial(string id)
        {
            MaterialDefinition definition;
            if (!materials.TryGetValue(id, out definition))
                throw new System.InvalidOperationException("El mapa usa un material sin definir: " + id);
            return MaterialLibrary.Get(definition);
        }

        private void BuildAmbience()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = GameContent.ToColor(Definition.ambient);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Definition.fogDensity;
            RenderSettings.fogColor = GameContent.ToColor(Definition.sky);

            Moon = new GameObject("Luna").AddComponent<Light>();
            Moon.transform.SetParent(transform, false);
            Moon.type = LightType.Directional;
            Moon.color = GameContent.ToColor(Definition.moonColor);
            Moon.intensity = Definition.moonIntensity;
            Moon.shadows = LightShadows.Hard;
            Moon.shadowStrength = 0.85f;
            Moon.transform.rotation = Quaternion.Euler(GameContent.ToVector(Definition.moonAngles));
            RenderSettings.sun = Moon;
        }

        private void BuildBlocks()
        {
            Dictionary<string, MeshBuilder> chunks = new Dictionary<string, MeshBuilder>();
            Dictionary<string, string> chunkMaterial = new Dictionary<string, string>();
            GameObject colliders = new GameObject("Colisiones");
            colliders.transform.SetParent(transform, false);

            float chunk = Definition.chunkSize > 0f ? Definition.chunkSize : DefaultChunkSize;
            foreach (BlockDefinition block in Definition.blocks)
            {
                if (block.solid) AddCollider(colliders.transform, block);
                if (block.hidden) continue;
                int cx = Mathf.FloorToInt(block.pos[0] / chunk);
                int cz = Mathf.FloorToInt(block.pos[2] / chunk);
                int floor = Definition.floorHeight > 0f ? Mathf.FloorToInt(block.pos[1] / Definition.floorHeight) : 0;
                string key = block.mat + "_" + cx + "_" + cz + "_" + floor;
                MeshBuilder builder;
                if (!chunks.TryGetValue(key, out builder))
                {
                    builder = new MeshBuilder();
                    chunks[key] = builder;
                    chunkMaterial[key] = block.mat;
                }
                MeshAssembler.AddPiece(builder, block.shape, block.pos, block.size, block.rot, block.radius, 1, 16);
            }

            foreach (KeyValuePair<string, MeshBuilder> group in chunks)
            {
                Mesh mesh = MeshAssembler.ToMesh(group.Value, group.Key);
                MeshAssembler.CreateRenderer(group.Key, transform, mesh, FindMaterial(chunkMaterial[group.Key]));
            }
        }

        private static void AddCollider(Transform parent, BlockDefinition block)
        {
            GameObject go = new GameObject(block.mat);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = GameContent.ToVector(block.pos);
            go.transform.localRotation = Quaternion.Euler(GameContent.ToVector(block.rot));
            Vector3 size = GameContent.ToVector(block.size);
            if (block.shape == "cyl") size = new Vector3(size.x * 2f, size.y, size.x * 2f);
            go.AddComponent<BoxCollider>().size = size;
        }

        private void BuildLights()
        {
            foreach (LightDefinition definition in Definition.lights)
            {
                Light lamp = new GameObject("Luz_" + definition.id).AddComponent<Light>();
                lamp.transform.SetParent(transform, false);
                lamp.transform.localPosition = GameContent.ToVector(definition.pos);
                lamp.type = LightType.Point;
                lamp.color = GameContent.ToColor(definition.color);
                lamp.range = definition.range;
                lamp.intensity = definition.intensity;
                lamp.shadows = LightShadows.None;
                lamp.enabled = definition.on;
                if (definition.flicker) lamp.gameObject.AddComponent<LightFlicker>();
                lights[definition.id] = lamp;
            }
        }

        private void BuildInteractables()
        {
            foreach (InteractableDefinition definition in Definition.interactables)
            {
                GameObject go = new GameObject("Objeto_" + definition.id);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = GameContent.ToVector(definition.pos);
                if (definition.type != "hide") go.transform.localRotation = Quaternion.Euler(0f, definition.yaw, 0f);
                Vector3 size = GameContent.ToVector(definition.size);

                Interactable item;
                switch (definition.type)
                {
                    case "door": item = BuildDoor(go, size); break;
                    case "lamp": item = BuildLamp(go, definition); break;
                    case "clue": item = go.AddComponent<ClueInteractable>(); ClueCount++; break;
                    case "hide": item = go.AddComponent<HideInteractable>(); break;
                    case "inspect": item = BuildInspect(go, size); break;
                    default: throw new System.InvalidOperationException("Tipo de objeto desconocido: " + definition.type);
                }
                item.Setup(definition);

                MeshBuilder builder = new MeshBuilder();
                builder.SetRotation(0f, 0f, 0f);
                float offset = definition.type == "door" ? size.x * 0.5f : 0f;
                builder.AddBox(offset, 0f, 0f, size.x, size.y, size.z, definition.type == "clue" ? 0.05f : 0.02f, 1);
                MeshAssembler.CreateRenderer("Malla", go.transform, MeshAssembler.ToMesh(builder, definition.id), FindMaterial(definition.mat));
                interactables.Add(item);
            }
        }

        private Interactable BuildDoor(GameObject go, Vector3 size)
        {
            BoxCollider leaf = go.AddComponent<BoxCollider>();
            leaf.center = new Vector3(size.x * 0.5f, 0f, 0f);
            leaf.size = size;

            MeshBuilder knobs = new MeshBuilder();
            knobs.SetRotation(0f, 0f, 0f);
            knobs.AddBox(size.x - 0.16f, -0.1f, -0.1f, 0.1f, 0.1f, 0.1f, 0.05f, 2);
            knobs.AddBox(size.x - 0.16f, -0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.05f, 2);
            MeshAssembler.CreateRenderer("Perillas", go.transform, MeshAssembler.ToMesh(knobs, "perillas"), FindMaterial("laton"));

            DoorInteractable door = go.AddComponent<DoorInteractable>();
            door.Bind(leaf, size.x);
            return door;
        }

        private Interactable BuildInspect(GameObject go, Vector3 size)
        {
            MeshBuilder gem = new MeshBuilder();
            gem.SetRotation(45f, 0f, 45f);
            gem.AddBox(0f, 0f, 0f, 0.16f, 0.16f, 0.16f, 0.03f, 1);
            Material material = FindMaterial("pista");
            MeshRenderer marker = MeshAssembler.CreateRenderer("Marca", go.transform, MeshAssembler.ToMesh(gem, "marca"), material);
            marker.shadowCastingMode = ShadowCastingMode.Off;

            InspectInteractable inspect = go.AddComponent<InspectInteractable>();
            inspect.Bind(marker.transform, size.y * 0.5f + 0.35f);
            return inspect;
        }

        private Interactable BuildLamp(GameObject go, InteractableDefinition definition)
        {
            LampInteractable lamp = go.AddComponent<LampInteractable>();
            Light target;
            if (lights.TryGetValue(definition.light, out target)) lamp.Bind(target);
            return lamp;
        }

        /// <summary>Zona que contiene un punto, o null si está fuera de todas.</summary>
        public ZoneDefinition FindZone(Vector3 feet)
        {
            int index = ZoneRules.Find(Definition.zones, feet.x, feet.y, feet.z);
            return index < 0 ? null : Definition.zones[index];
        }

        public string ZoneName(float x, float y, float z)
        {
            ZoneDefinition zone = FindZone(new Vector3(x, y, z));
            return zone != null ? zone.nombre : "la mansión";
        }

        /// <summary>El mejor objeto a la mano según posición y dirección, o null. Con searching también cuentan los escondites ocupados.</summary>
        public Interactable FindReachable(Vector3 feet, float facingYaw, bool searching = false)
        {
            Interactable best = null;
            float bestScore = float.MaxValue;
            ZoneDefinition zone = FindZone(feet);
            string zoneId = zone != null ? zone.id : null;
            foreach (Interactable item in interactables)
            {
                bool usable = item.Available || (searching && item is HideInteractable);
                if (!usable || !ZoneRules.Allows(item.Definition.zone, zoneId)) continue;
                Vector3 to = item.Center - feet;
                float score = InteractionRules.Score(to.x, to.y - 0.9f, to.z, facingYaw);
                if (score < 0f || score >= bestScore) continue;
                best = item;
                bestScore = score;
            }
            return best;
        }
    }
}
