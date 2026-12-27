using UnityEngine;

public class AmbientFloat : MonoBehaviour
{
    [SerializeField] private float bobAmount = 0.2f;
    [SerializeField] private float bobSpeed = 1.2f;
    [SerializeField] private float driftAmount = 0.3f;
    [SerializeField] private float driftSpeed = 0.5f;

    private Vector3 startPosition;
    private float timeOffset;

    private void Awake()
    {
        startPosition = transform.localPosition;
        timeOffset = Random.value * 10f;
    }

    private void Update()
    {
        float t = Time.time + timeOffset;
        transform.localPosition = startPosition + new Vector3(
            Mathf.Sin(t * driftSpeed) * driftAmount,
            Mathf.Sin(t * bobSpeed) * bobAmount,
            0f);
    }
}