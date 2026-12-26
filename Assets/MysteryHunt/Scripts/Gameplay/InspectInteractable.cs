using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Lugar que se investiga quedándose quieto. Una marca flotante indica que todavía guarda algo.</summary>
    public sealed class InspectInteractable : Interactable
    {
        private Transform marker;
        private float height;

        public bool Done { get; private set; }
        /// <summary>Lo ya investigado se vuelve a leer al instante.</summary>
        public float SecondsNeeded { get { return Done ? 0f : Definition.seconds; } }
        public override string Prompt { get { return Done ? Definition.promptAlt : Definition.prompt; } }

        public void Bind(Transform floatingMarker, float markerHeight)
        {
            marker = floatingMarker;
            height = markerHeight;
        }

        public override bool Use(Vector3 userPosition)
        {
            return true;
        }

        public void MarkDone()
        {
            Done = true;
            marker.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Done) return;
            float t = Time.time;
            marker.position = transform.position + Vector3.up * (height + Mathf.Sin(t * 2.4f) * 0.05f);
            marker.rotation = Quaternion.Euler(0f, t * 60f, 0f);
        }
    }
}
