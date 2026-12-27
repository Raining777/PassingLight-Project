using UnityEngine;

namespace PassingLight
{
    public sealed class AmbientParallax : MonoBehaviour
    {
        [SerializeField] private float parallaxFactor = 0.3f;
        [SerializeField] private Vector3 worldAnchor;
        [Tooltip("How far the layer may drift from its anchor on the Y axis (keeps hills grounded).")]
        [SerializeField] private float verticalFollow = 0.25f;

        private Vector3 startLocalPosition;

        private void Awake()
        {
            startLocalPosition = transform.localPosition;
        }

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 camPos = cam.transform.position;
            Vector3 offset = new Vector3(
                (camPos.x - worldAnchor.x) * (1f - parallaxFactor),
                (camPos.y - worldAnchor.y) * (1f - parallaxFactor) * verticalFollow,
                0f);
            transform.position = new Vector3(
                startLocalPosition.x + worldAnchor.x + offset.x,
                startLocalPosition.y + worldAnchor.y + offset.y,
                transform.position.z);
        }
    }
}
