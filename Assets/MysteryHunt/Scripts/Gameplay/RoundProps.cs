using MysteryHunt.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace MysteryHunt.Gameplay
{
    /// <summary>Herramientas y efectos de la ronda, hechos con piezas originales y sin sangre.</summary>
    public static class RoundProps
    {
        private static Mesh Build(string name, System.Action<MeshBuilder> pieces)
        {
            MeshBuilder builder = new MeshBuilder();
            builder.SetRotation(0f, 0f, 0f);
            pieces(builder);
            return MeshAssembler.ToMesh(builder, name);
        }

        private static GameObject Spawn(string name, Transform parent, Mesh mesh, string color, float emission)
        {
            MeshRenderer renderer = MeshAssembler.CreateRenderer(name, parent, mesh, MaterialLibrary.Get(color, "liso", emission));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer.gameObject;
        }

        /// <summary>La llave gigante de dar cuerda que usa el asesino. Cuelga de la mano, hacia abajo.</summary>
        public static GameObject WindingKey(Transform hand)
        {
            return Spawn("Llave", hand, Build("llave", delegate (MeshBuilder b)
            {
                b.AddCylinder(0f, -0.6f, 0f, 0.035f, 0.035f, 0.7f, 10);
                b.AddBox(0.09f, -0.88f, 0f, 0.16f, 0.07f, 0.05f, 0.01f, 1);
                b.AddBox(0.07f, -0.76f, 0f, 0.12f, 0.07f, 0.05f, 0.01f, 1);
                b.AddBox(0f, -0.24f, 0f, 0.3f, 0.06f, 0.06f, 0.02f, 1);
                b.AddBox(-0.14f, -0.15f, 0f, 0.06f, 0.2f, 0.06f, 0.02f, 1);
                b.AddBox(0.14f, -0.15f, 0f, 0.06f, 0.2f, 0.06f, 0.02f, 1);
            }), "D9A441", 0f);
        }

        /// <summary>Lanzarredes del sheriff.</summary>
        public static GameObject NetLauncher(Transform parent, float emission)
        {
            return Spawn("Lanzarredes", parent, Build("lanzarredes", delegate (MeshBuilder b)
            {
                b.AddCylinder(0f, -0.45f, 0f, 0.09f, 0.06f, 0.42f, 12);
                b.AddCylinder(0f, -0.68f, 0f, 0.12f, 0.12f, 0.06f, 12);
                b.AddBox(0f, -0.3f, -0.1f, 0.05f, 0.08f, 0.18f, 0.01f, 1);
            }), "5FD3C6", emission);
        }

        public static string PotionColor(int kind)
        {
            if (kind == Potion.Speed) return "F2A52E";
            if (kind == Potion.Invisible) return "A98BF0";
            if (kind == Potion.Shield) return "4FA3F0";
            return "6FD67F";
        }

        /// <summary>Frasco de poción. El color dice qué hace.</summary>
        public static GameObject PotionBottle(int kind, Vector3 floor)
        {
            GameObject root = new GameObject("Pocion");
            root.transform.position = floor + Vector3.up * 0.75f;
            Spawn("Liquido", root.transform, Build("pocion_liquido", delegate (MeshBuilder b)
            {
                b.AddCylinder(0f, -0.06f, 0f, 0.15f, 0.1f, 0.2f, 14);
                b.AddCylinder(0f, 0.09f, 0f, 0.1f, 0.05f, 0.1f, 14);
            }), PotionColor(kind), 1.3f);
            Spawn("Corcho", root.transform, Build("pocion_corcho", delegate (MeshBuilder b)
            {
                b.AddCylinder(0f, 0.2f, 0f, 0.05f, 0.06f, 0.09f, 10);
                b.AddCylinder(0f, 0.145f, 0f, 0.075f, 0.075f, 0.025f, 12);
                b.AddCylinder(0f, -0.17f, 0f, 0.12f, 0.12f, 0.025f, 14);
            }), "C9A06B", 0f);
            root.AddComponent<SlowSpin>();
            return root;
        }

        /// <summary>Marca de gis donde cayó un jugador.</summary>
        public static GameObject ChalkMark(Vector3 floor)
        {
            Mesh mesh = Build("marca_gis", delegate (MeshBuilder b)
            {
                for (int i = 0; i < 3; i++)
                {
                    b.SetRotation(0f, i * 60f, 0f);
                    b.AddBox(0f, 0f, 0f, 1.1f, 0.012f, 0.07f, 0f, 1);
                }
            });
            GameObject go = Spawn("MarcaGis", null, mesh, "F1ECDD", 0.7f);
            go.transform.position = floor + Vector3.up * 0.045f;
            return go;
        }

        /// <summary>Red cerrada alrededor de un cuerpo.</summary>
        public static GameObject Cage(Vector3 floor)
        {
            Mesh mesh = Build("jaula", delegate (MeshBuilder b)
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI / 5f;
                    b.SetRotation(0f, i * 36f, 0f);
                    b.AddBox(Mathf.Sin(a) * 0.5f, 0.95f, Mathf.Cos(a) * 0.5f, 0.03f, 1.9f, 0.03f, 0f, 1);
                    for (int k = 0; k < 4; k++)
                        b.AddBox(Mathf.Sin(a) * 0.5f, 0.25f + k * 0.5f, Mathf.Cos(a) * 0.5f, 0.33f, 0.03f, 0.03f, 0f, 1);
                }
            });
            GameObject go = Spawn("Red", null, mesh, "5FD3C6", 0.8f);
            go.transform.position = floor;
            return go;
        }

        /// <summary>Destello breve que crece y desaparece.</summary>
        public static void Puff(Vector3 position, string color)
        {
            Mesh mesh = Build("destello", delegate (MeshBuilder b)
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    b.AddBox(Mathf.Sin(a) * 0.5f, (i % 3 - 1) * 0.3f, Mathf.Cos(a) * 0.5f, 0.12f, 0.12f, 0.12f, 0.03f, 1);
                }
            });
            GameObject go = Spawn("Destello", null, mesh, color, 1.5f);
            go.transform.position = position;
            go.AddComponent<TimedMotion>().Setup(Vector3.zero, 0.45f, 0.3f, 1.8f, mesh);
        }

        /// <summary>La red en vuelo.</summary>
        public static void Flight(Vector3 from, Vector3 to)
        {
            Mesh mesh = Build("red_en_vuelo", delegate (MeshBuilder b)
            {
                b.AddBox(0f, 0f, 0f, 0.35f, 0.05f, 0.35f, 0.01f, 1);
                b.AddBox(0f, 0f, 0f, 0.05f, 0.35f, 0.35f, 0.01f, 1);
            });
            GameObject go = Spawn("RedEnVuelo", null, mesh, "5FD3C6", 1.6f);
            go.transform.position = from;
            float seconds = Mathf.Max(0.08f, Vector3.Distance(from, to) / 32f);
            go.AddComponent<TimedMotion>().Setup((to - from) / seconds, seconds, 0.6f, 1.6f, mesh);
        }
    }

    /// <summary>Mueve y escala un efecto, y lo borra al terminar junto con su malla.</summary>
    public sealed class TimedMotion : MonoBehaviour
    {
        private Vector3 velocity;
        private float duration;
        private float elapsed;
        private float fromScale;
        private float toScale;
        private Mesh owned;

        public void Setup(Vector3 speed, float seconds, float startScale, float endScale, Mesh mesh)
        {
            velocity = speed;
            duration = seconds;
            fromScale = startScale;
            toScale = endScale;
            owned = mesh;
            transform.localScale = Vector3.one * startScale;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(0f, 500f * Time.deltaTime, 0f);
            transform.localScale = Vector3.one * Mathf.Lerp(fromScale, toScale, t);
            if (t >= 1f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (owned != null) Destroy(owned);
        }
    }
}
