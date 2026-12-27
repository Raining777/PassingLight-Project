using System;
using UnityEngine;

public class LevelProgress : MonoBehaviour
{
    [SerializeField] private int requiredSeeds = 3;
    [SerializeField] private KeyCode debugRestartKey = KeyCode.Y;

    public static LevelProgress Current { get; private set; }

    public int SeedCount { get; private set; }
    public int RequiredSeeds => requiredSeeds;
    public bool CanExit => SeedCount >= requiredSeeds;

    public event Action<int, int> SeedCountChanged;
    public event Action ExitReached;

    private void Awake()
    {
        Current = this;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void Start()
    {
        SeedCountChanged?.Invoke(SeedCount, requiredSeeds);
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (gameObject.scene.name=="Sandbox_C" && Input.GetKeyDown(debugRestartKey)) RestartProgress();
#endif
    }

    public void CollectSeed()
    {
        SeedCount++;
        SeedCountChanged?.Invoke(SeedCount, requiredSeeds);
    }

    public void ReachExit()
    {
        Debug.Log($"Exit reached. Seeds {SeedCount}/{requiredSeeds}, can exit: {CanExit}");
        ExitReached?.Invoke();
    }

    public void RestartProgress()
    {
        foreach (Seed seed in FindObjectsOfType<Seed>(true))
        {
            seed.ResetSeed();
        }
        SeedCount = 0;
        SeedCountChanged?.Invoke(SeedCount, requiredSeeds);
    }
}
