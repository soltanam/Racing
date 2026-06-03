using UnityEngine;

/// <summary>
/// Tracks current lap time, last lap time, best lap time and total race time.
/// Driven by RaceManager (Start/Complete/Stop), advanced every frame while running.
/// </summary>
public class LapTimer : MonoBehaviour
{
    public bool IsRunning { get; private set; }
    public float CurrentLapTime { get; private set; }
    public float LastLapTime { get; private set; }
    public float BestLapTime { get; private set; }
    public float TotalTime { get; private set; }

    void Update()
    {
        if (!IsRunning)
            return;

        CurrentLapTime += Time.deltaTime;
        TotalTime += Time.deltaTime;
    }

    /// <summary>Begin timing the first lap.</summary>
    public void StartTiming()
    {
        IsRunning = true;
        CurrentLapTime = 0f;
        TotalTime = 0f;
    }

    /// <summary>Record the just-finished lap and reset the current lap clock.</summary>
    public void CompleteLap()
    {
        LastLapTime = CurrentLapTime;
        if (BestLapTime <= 0f || CurrentLapTime < BestLapTime)
            BestLapTime = CurrentLapTime;
        CurrentLapTime = 0f;
    }

    public void StopTiming()
    {
        IsRunning = false;
    }

    /// <summary>Clear lap/total clocks. Best lap is intentionally kept across restarts.</summary>
    public void ResetAll()
    {
        IsRunning = false;
        CurrentLapTime = 0f;
        LastLapTime = 0f;
        TotalTime = 0f;
    }

    /// <summary>Format seconds as mm:ss.fff (e.g. 01:23.456).</summary>
    public static string Format(float seconds)
    {
        if (seconds <= 0f)
            return "--:--.---";

        int minutes = (int)(seconds / 60f);
        float remainder = seconds % 60f;
        return string.Format("{0:00}:{1:00.000}", minutes, remainder);
    }
}
