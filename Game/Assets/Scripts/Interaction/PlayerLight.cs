using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLight : MonoBehaviour
{
    [SerializeField] private int maxLight = 1;
    [SerializeField] private float interactRange = 1.5f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private KeyCode debugResetKey = KeyCode.T;

    [Header("Light orb (leave empty for instant give / take)")]
    [SerializeField] private LightOrb orbPrefab;
    [SerializeField] private float orbFlightTime = 0.35f;

    public int LightCount { get; private set; }
    public int MaxLight => maxLight;

    public bool IsLightTravelling => blockingFlights > 0;

    public event Action<int, int> LightCountChanged;

    private readonly List<LightOrb> activeOrbs = new List<LightOrb>();
    private int blockingFlights;
    private Collider2D playerCollider;

    private void Awake()
    {
        playerCollider = GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        LightReceiver.LightAutoReturned += OnLightAutoReturned;
    }

    private void OnDisable()
    {
        LightReceiver.LightAutoReturned -= OnLightAutoReturned;
    }

    private void OnLightAutoReturned(LightReceiver receiver)
    {
        SendOrb(receiver, true, false, () => SetLightCount(LightCount + 1));
    }

    private void Start()
    {
        SetLightCount(maxLight);
    }

    private void Update()
    {
        if (Input.GetKeyDown(interactKey)) TryInteract();
#if UNITY_EDITOR
        if (gameObject.scene.name == "Sandbox_C" && Input.GetKeyDown(debugResetKey)) ResetAllLight();
#endif
    }

    private void TryInteract()
    {
        if (blockingFlights > 0) return;

        LightReceiver target = FindNearestReceiver();
        if (target == null) return;

        if (target.IsAwake)
        {
            if (!target.CanTakeBack) return;

            target.Sleep();
            SendOrb(target, true, true, () => SetLightCount(LightCount + 1));
        }
        else if (LightCount > 0)
        {
            if (!target.CanReceiveLight)
            {
                target.RefuseLight();
                return;
            }

            SetLightCount(LightCount - 1);
            SendOrb(target, false, true, () => { if (target != null) target.Wake(); });
        }
    }

    private void SendOrb(LightReceiver receiver, bool toPlayer, bool blocking, Action onArrive)
    {
        if (orbPrefab == null || receiver == null)
        {
            onArrive();
            return;
        }

        Vector3 lastReceiverPoint = receiver.LightPoint;
        Func<Vector3> receiverPoint = () =>
        {
            if (receiver != null) lastReceiverPoint = receiver.LightPoint;
            return lastReceiverPoint;
        };
        Func<Vector3> playerPoint = () => playerCollider != null ? playerCollider.bounds.center : transform.position;

        Func<Vector3> start = toPlayer ? receiverPoint : playerPoint;
        Func<Vector3> end = toPlayer ? playerPoint : receiverPoint;

        LightOrb orb = Instantiate(orbPrefab, start(), Quaternion.identity);
        activeOrbs.Add(orb);
        if (blocking) blockingFlights++;

        orb.Launch(start, end, orbFlightTime * receiver.OrbTimeScale, () =>
        {
            activeOrbs.Remove(orb);
            if (blocking) blockingFlights = Mathf.Max(0, blockingFlights - 1);
            onArrive();
        });
    }

    private void SetLightCount(int value)
    {
        LightCount = Mathf.Clamp(value, 0, maxLight);
        LightCountChanged?.Invoke(LightCount, maxLight);
    }

    readonly List<Collider2D> nearby = new List<Collider2D>(16);
    public LightReceiver FindNearestReceiver()
    {
        Vector2 origin = transform.position;
        Physics2D.OverlapCircle(origin, interactRange, new ContactFilter2D().NoFilter(), nearby);

        LightReceiver nearest = null;
        float bestDistance = float.MaxValue;

        foreach (Collider2D hit in nearby)
        {
            LightReceiver receiver = hit.GetComponentInParent<LightReceiver>();
            if (receiver == null || !receiver.UsesPlayerLight) continue;

            float distance = Vector2.Distance(origin, hit.ClosestPoint(origin));
            if (distance < bestDistance)
            {
                bestDistance = distance;
                nearest = receiver;
            }
        }
        return nearest;
    }

    public void ResetAllLight()
    {
        foreach (LightOrb orb in activeOrbs.ToArray())
        {
            if (orb != null) orb.Cancel();
        }
        activeOrbs.Clear();
        blockingFlights = 0;

        foreach (LightReceiver receiver in FindObjectsOfType<LightReceiver>())
        {
            receiver.ResetToSleep();
        }
        SetLightCount(maxLight);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}
