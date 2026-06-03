using System.Collections.Generic;
using UnityEngine;

public enum RaceState
{
    PreRace,
    Racing,
    Finished
}

/// <summary>
/// Central game-state hub. Validates checkpoint order so the track can't be cut,
/// counts laps, owns the race state machine, and drives the LapTimer.
/// </summary>
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    [Header("Race Config")]
    [Tooltip("Number of laps required to finish the race.")]
    public int totalLaps = 3;

    [Tooltip("Where the car is teleported to on restart (use an empty GameObject at the grid).")]
    public Transform startPosition;

    [Header("Respawn")]
    [Tooltip("If the car's Y position drops below this, it respawns at the last checkpoint.")]
    public float fallThreshold = -5f;
    [Tooltip("Height above the recorded pose to drop the car when respawning (avoids clipping into the road).")]
    public float respawnUpOffset = 1.5f;

    [Header("Auto Restart")]
    [Tooltip("Automatically restart the race a few seconds after finishing the final lap.")]
    public bool autoRestart = true;
    [Tooltip("Delay (seconds) on the FINISHED screen before auto-restarting.")]
    public float finishRestartDelay = 3f;

    [Header("References")]
    public CarController car;
    public LapTimer lapTimer;

    public RaceState State { get; private set; } = RaceState.PreRace;
    public int CurrentLap { get; private set; }

    // Last safe pose to respawn at (recorded when passing checkpoints / the line).
    private Vector3 respawnPosition;
    private Quaternion respawnRotation;
    private bool hasRespawn;
    private float finishTimer;

    /// <summary>Seconds remaining before auto-restart while Finished (0 if not finishing).</summary>
    public float FinishCountdown => State == RaceState.Finished && autoRestart
        ? Mathf.Max(0f, finishRestartDelay - finishTimer)
        : 0f;

    // Events other systems (e.g. ghost replay) can hook into.
    public event System.Action RaceStarted;
    public event System.Action LapCompleted;
    public event System.Action RaceReset;

    private readonly HashSet<int> registeredCheckpoints = new HashSet<int>();
    private List<int> orderedCheckpoints = new List<int>();
    private int checkpointsPassed;

    public int CheckpointCount => registeredCheckpoints.Count;
    /// <summary>How many checkpoints have been passed (in order) this lap.</summary>
    public int CheckpointsPassed => checkpointsPassed;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
            Restart();

        // Respawn at the last checkpoint if the car falls off the track.
        if (State == RaceState.Racing && car != null && car.transform.position.y < fallThreshold)
            RespawnAtCheckpoint();

        // Auto-restart countdown after finishing.
        if (State == RaceState.Finished && autoRestart)
        {
            finishTimer += Time.deltaTime;
            if (finishTimer >= finishRestartDelay)
                Restart();
        }
    }

    private void RecordRespawn()
    {
        if (car == null)
            return;

        respawnPosition = car.transform.position;
        respawnRotation = car.transform.rotation;
        hasRespawn = true;
    }

    /// <summary>Put the car back on the track at the last passed checkpoint / start line.</summary>
    public void RespawnAtCheckpoint()
    {
        if (car == null)
            return;

        Vector3 pos;
        Quaternion rot;
        if (hasRespawn)
        {
            pos = respawnPosition;
            rot = respawnRotation;
        }
        else if (startPosition != null)
        {
            pos = startPosition.position;
            rot = startPosition.rotation;
        }
        else
        {
            return;
        }

        car.ResetTo(pos + Vector3.up * respawnUpOffset, rot);
    }

    /// <summary>Checkpoints register themselves so we know how many exist and in what order.</summary>
    public void RegisterCheckpoint(int index)
    {
        if (registeredCheckpoints.Add(index))
        {
            // Keep an ascending-by-index list so checkpoint numbering doesn't have
            // to start at 0 or be perfectly contiguous (e.g. 1,2,3 or 0,5,10 all work).
            orderedCheckpoints.Add(index);
            orderedCheckpoints.Sort();
        }
    }

    /// <summary>Called by a Checkpoint when the car drives through it.</summary>
    public void OnCheckpointPassed(int index)
    {
        if (State != RaceState.Racing)
            return;

        // Advance only if this is the next checkpoint in the ordered sequence.
        if (checkpointsPassed < orderedCheckpoints.Count && index == orderedCheckpoints[checkpointsPassed])
        {
            checkpointsPassed++;
            // Remember this spot so a fall respawns us here, facing the right way.
            RecordRespawn();
        }
    }

    /// <summary>Called by the StartFinishLine when the car crosses it.</summary>
    public void OnStartFinishCrossed()
    {
        switch (State)
        {
            case RaceState.PreRace:
                StartRace();
                break;

            case RaceState.Racing:
                // Lap only counts if every checkpoint was hit in order beforehand.
                if (CheckpointCount > 0 && checkpointsPassed >= CheckpointCount)
                    CompleteLap();
                break;
        }
    }

    private void StartRace()
    {
        State = RaceState.Racing;
        CurrentLap = 1;
        checkpointsPassed = 0;
        RecordRespawn();
        if (lapTimer != null)
            lapTimer.StartTiming();
        RaceStarted?.Invoke();
    }

    private void CompleteLap()
    {
        if (lapTimer != null)
            lapTimer.CompleteLap();

        LapCompleted?.Invoke();

        if (CurrentLap >= totalLaps)
        {
            State = RaceState.Finished;
            finishTimer = 0f;
            if (lapTimer != null)
                lapTimer.StopTiming();
        }
        else
        {
            CurrentLap++;
            checkpointsPassed = 0;
            // Crossing the line starts a new lap; respawn here if we fall.
            RecordRespawn();
        }
    }

    /// <summary>Reset everything and place the car back at the start.</summary>
    public void Restart()
    {
        State = RaceState.PreRace;
        CurrentLap = 0;
        checkpointsPassed = 0;
        finishTimer = 0f;
        hasRespawn = false;

        if (lapTimer != null)
            lapTimer.ResetAll();

        if (car != null && startPosition != null)
            car.ResetTo(startPosition.position, startPosition.rotation);

        RaceReset?.Invoke();
    }
}
