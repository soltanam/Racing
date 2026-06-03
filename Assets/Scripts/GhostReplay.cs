using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Optional extension: records the car's path each lap and replays the best lap
/// on a translucent "ghost" object so the player can race their own best time.
/// Records the current lap, and when a lap finishes faster than the stored best,
/// that lap becomes the new ghost.
/// </summary>
public class GhostReplay : MonoBehaviour
{
    [Header("References")]
    public RaceManager raceManager;
    public LapTimer lapTimer;

    [Tooltip("The live car transform to record.")]
    public Transform car;

    [Tooltip("The ghost object that plays back the best lap (e.g. a translucent cube).")]
    public Transform ghost;

    [Header("Recording")]
    [Tooltip("Seconds between recorded samples. Smaller = smoother but more memory.")]
    public float sampleInterval = 0.05f;

    private struct Sample
    {
        public float time;
        public Vector3 position;
        public Quaternion rotation;
    }

    private readonly List<Sample> currentLap = new List<Sample>();
    private List<Sample> bestLap;
    private float bestLapTime = -1f;
    private float sampleAccumulator;

    void OnEnable()
    {
        if (raceManager != null)
        {
            raceManager.RaceStarted += OnRaceStarted;
            raceManager.LapCompleted += OnLapCompleted;
            raceManager.RaceReset += OnRaceReset;
        }
    }

    void OnDisable()
    {
        if (raceManager != null)
        {
            raceManager.RaceStarted -= OnRaceStarted;
            raceManager.LapCompleted -= OnLapCompleted;
            raceManager.RaceReset -= OnRaceReset;
        }
    }

    void Start()
    {
        if (ghost != null)
            ghost.gameObject.SetActive(false);
    }

    void Update()
    {
        RecordCurrentLap();
        PlaybackGhost();
    }

    private void RecordCurrentLap()
    {
        if (lapTimer == null || car == null || !lapTimer.IsRunning)
            return;

        sampleAccumulator += Time.deltaTime;
        if (sampleAccumulator < sampleInterval)
            return;

        sampleAccumulator = 0f;
        currentLap.Add(new Sample
        {
            time = lapTimer.CurrentLapTime,
            position = car.position,
            rotation = car.rotation
        });
    }

    private void PlaybackGhost()
    {
        if (ghost == null || bestLap == null || bestLap.Count == 0 || lapTimer == null)
            return;

        bool shouldShow = raceManager != null && raceManager.State == RaceState.Racing;
        if (!shouldShow)
        {
            if (ghost.gameObject.activeSelf)
                ghost.gameObject.SetActive(false);
            return;
        }

        if (!ghost.gameObject.activeSelf)
            ghost.gameObject.SetActive(true);

        float t = lapTimer.CurrentLapTime;
        SampleAt(t, out Vector3 pos, out Quaternion rot);
        ghost.SetPositionAndRotation(pos, rot);
    }

    private void SampleAt(float time, out Vector3 position, out Quaternion rotation)
    {
        // Clamp to the recorded range.
        if (time <= bestLap[0].time)
        {
            position = bestLap[0].position;
            rotation = bestLap[0].rotation;
            return;
        }
        int last = bestLap.Count - 1;
        if (time >= bestLap[last].time)
        {
            position = bestLap[last].position;
            rotation = bestLap[last].rotation;
            return;
        }

        // Find the surrounding samples and interpolate.
        for (int i = 0; i < last; i++)
        {
            Sample a = bestLap[i];
            Sample b = bestLap[i + 1];
            if (time >= a.time && time <= b.time)
            {
                float span = Mathf.Max(b.time - a.time, 0.0001f);
                float f = (time - a.time) / span;
                position = Vector3.Lerp(a.position, b.position, f);
                rotation = Quaternion.Slerp(a.rotation, b.rotation, f);
                return;
            }
        }

        position = bestLap[last].position;
        rotation = bestLap[last].rotation;
    }

    private void OnRaceStarted()
    {
        currentLap.Clear();
        sampleAccumulator = 0f;
    }

    private void OnLapCompleted()
    {
        // lapTimer.LastLapTime holds the time of the lap that just finished.
        float justFinished = lapTimer != null ? lapTimer.LastLapTime : -1f;
        if (justFinished > 0f && (bestLapTime < 0f || justFinished < bestLapTime))
        {
            bestLapTime = justFinished;
            bestLap = new List<Sample>(currentLap);
        }

        currentLap.Clear();
        sampleAccumulator = 0f;
    }

    private void OnRaceReset()
    {
        currentLap.Clear();
        sampleAccumulator = 0f;
        if (ghost != null)
            ghost.gameObject.SetActive(false);
    }
}
