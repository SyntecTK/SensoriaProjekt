using System;
using UnityEngine;

public static class EventManager 
{
    public static event Action OnCalibrate;
    public static event Action OnCollectibleCollected;
    public static event Action OnRoundStarted;
    public static event Action OnIntroEnded;
    public static event Action OnWallrideStarted;
    public static event Action OnSirenStart;
    public static event Action OnGameEnd;
    public static event Action OnEndStickersFinished;
    public static event Action OnMayhemScoreChanged;
    public static event System.Action<Color> OnSplashCreated;

    public static void Calibrate()
    {
        OnCalibrate?.Invoke();
    }

    public static void CollectibleCollected()
    {
        OnCollectibleCollected?.Invoke();
    }

    public static void RoundStarted()
    {
        OnRoundStarted?.Invoke();
    }
    
    public static void IntroEnded()
    {
        OnIntroEnded?.Invoke();
    }

    public static void WallrideStarted()
    {
        OnWallrideStarted?.Invoke();
    }

    public static void SirenStart()
    {
        OnSirenStart?.Invoke();
    }

    public static void GameEnded()
    {
        OnGameEnd?.Invoke();
    }

    public static void EndStickersFinished()
    {
        OnEndStickersFinished?.Invoke();
    }

    public static void MayhemScoreChanged()
    {
        OnMayhemScoreChanged?.Invoke();
    }

    public static void SplashCreated(Color splashColor)
    {
        OnSplashCreated?.Invoke(splashColor);
    }
}
