using UnityEngine;

public class ShockEffect : MonoBehaviour
{
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private float pulseSpeed = 25f;
    [SerializeField] private float pulseAmount = 0.15f;

    private Transform player;
    private float timer;
    private Vector3 baseScale;

    private void Awake()
    {
        if (glow != null)
        {
            baseScale = glow.transform.localScale;
            glow.enabled = false;
        }
    }

    private void Start()
    {
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found != null) player = found.transform;
        else Debug.LogWarning("ShockEffect could not find an object tagged Player.", this);
    }

    private void OnEnable()
    {
        HazardEvents.PlayerStunned += OnStunned;
    }

    private void OnDisable()
    {
        HazardEvents.PlayerStunned -= OnStunned;
    }

    private void OnStunned(Vector2 sourcePosition, float duration, float strength)
    {
        timer = duration;
        if (glow != null) glow.enabled = true;
        if (sparks != null) sparks.Play();
    }

    private void LateUpdate()
    {
        if (player != null) transform.position = player.position;
        if (timer <= 0f) return;

        timer -= Time.deltaTime;

        if (glow != null)
        {
            Color c = glow.color;
            c.a = Random.Range(0.3f, 0.9f);
            glow.color = c;
            glow.transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount);
            glow.transform.Rotate(0f, 0f, Random.Range(-30f, 30f));
        }

        if (timer <= 0f)
        {
            if (glow != null) glow.enabled = false;
            if (sparks != null) sparks.Stop();
        }
    }
}