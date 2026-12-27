using UnityEngine;

namespace PassingLight
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SeedBeamFx : MonoBehaviour
    {
        public Seed seed;
        public float beamAlpha = 0.18f;

        private SpriteRenderer sprite;
        private Color color;
        private float timeOffset;

        private void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            color = sprite.color;
            timeOffset = Random.value * 10f;
            if (seed == null) seed = GetComponentInParent<Seed>();
        }

        private void Update()
        {
            if (sprite == null) return;

            Collider2D seedCollider = seed != null ? seed.GetComponent<Collider2D>() : null;
            bool collected = seedCollider == null || !seedCollider.enabled;
            if (collected)
            {
                if (sprite.enabled) sprite.enabled = false;
                return;
            }
            sprite.enabled = true;

            float pulse = 1f + Mathf.Sin((Time.time + timeOffset) * 2.2f) * 0.12f;
            sprite.color = new Color(color.r, color.g, color.b, beamAlpha * pulse);
        }
    }
}
