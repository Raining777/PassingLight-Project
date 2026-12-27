using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
public sealed class CrabVisualFacing : MonoBehaviour
{
    SpriteRenderer sprite;
    Animator animator;
    Crab crab;
    float lastX;

    void OnEnable()
    {
        sprite = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        crab = GetComponentInParent<Crab>();
        if (!crab) return;
        lastX = crab.transform.position.x;
        crab.Woke += OnLightChanged;
        crab.Slept += OnLightChanged;
    }

    void OnDisable()
    {
        if (!crab) return;
        crab.Woke -= OnLightChanged;
        crab.Slept -= OnLightChanged;
    }

    void LateUpdate()
    {
        if (!crab) return;
        float x = crab.transform.position.x;
        if (crab.IsAwake && Mathf.Abs(x - lastX) > .0001f)
            sprite.flipX = x < lastX;
        lastX = x;
    }

    void OnLightChanged(LightReceiver source)
    {
        if (!animator.isInitialized) return;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName(source.IsAwake ? "Retract" : "Emerge")) return;
        animator.Play(source.IsAwake ? "Base Layer.Emerge" : "Base Layer.Retract",
            0, Mathf.Clamp01(1f - state.normalizedTime));
    }
}
