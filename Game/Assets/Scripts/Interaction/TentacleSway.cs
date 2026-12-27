using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class TentacleSway : MonoBehaviour
{
    [SerializeField] private float swayAngle = 12f;
    [SerializeField] private float swaySpeed = 2f;

    private float startAngle;
    private float halfLength;
    private Vector3 basePoint;
    private float timeOffset;

    private void Awake()
    {
        startAngle = transform.localEulerAngles.z;

        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        halfLength = sprite.sprite.bounds.extents.y * transform.localScale.y;

        Vector3 startDirection = Quaternion.Euler(0f, 0f, startAngle) * Vector3.up;
        basePoint = transform.localPosition - startDirection * halfLength;

        timeOffset = Random.value * 10f;
    }

    private void Update()
    {
        float angle = startAngle + Mathf.Sin((Time.time + timeOffset) * swaySpeed) * swayAngle;
        Vector3 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.up;

        transform.localPosition = basePoint + direction * halfLength;
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}