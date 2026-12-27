using System;
using UnityEngine;

public class TreeHeart : LightReceiver
{
    public event Action<TreeHeart> FinalLightGiven;

    public override bool CanTakeBack => false;
    public override bool CanReceiveLight => LevelProgress.Current == null || LevelProgress.Current.CanExit;

    protected override void OnWake()
    {
        FinalLightGiven?.Invoke(this);
        if (LevelProgress.Current != null) LevelProgress.Current.ReachExit();
    }

    protected override void OnLightRefused()
    {
        Debug.Log("The tree heart needs all the seeds first.");
    }
}