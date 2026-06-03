using UnityEngine;
using TMPro;

/// <summary>
/// Reads state from the RaceManager / LapTimer / CarController each frame and
/// pushes it into TextMeshPro HUD elements. Any field left unassigned is skipped.
/// </summary>
public class RaceUI : MonoBehaviour
{
    [Header("References")]
    public RaceManager raceManager;
    public LapTimer lapTimer;
    public CarController car;

    [Header("HUD Text Elements")]
    public TMP_Text currentTimeText;
    public TMP_Text lastLapText;
    public TMP_Text bestLapText;
    public TMP_Text lapCounterText;
    public TMP_Text speedText;
    public TMP_Text checkpointText;
    public TMP_Text messageText;

    void Update()
    {
        if (lapTimer != null)
        {
            if (currentTimeText != null)
                currentTimeText.text = "TIME  " + LapTimer.Format(lapTimer.CurrentLapTime);
            if (lastLapText != null)
                lastLapText.text = "LAST  " + LapTimer.Format(lapTimer.LastLapTime);
            if (bestLapText != null)
                bestLapText.text = "BEST  " + LapTimer.Format(lapTimer.BestLapTime);
        }

        if (raceManager != null)
        {
            if (lapCounterText != null)
                lapCounterText.text = "LAP  " + Mathf.Max(raceManager.CurrentLap, 0) + " / " + raceManager.totalLaps;
            if (checkpointText != null)
                checkpointText.text = "CP  " + raceManager.CheckpointsPassed + " / " + raceManager.CheckpointCount;
            if (messageText != null)
                messageText.text = MessageFor(raceManager);
        }

        if (car != null && speedText != null)
            speedText.text = Mathf.RoundToInt(car.CurrentSpeed * 3.6f) + " km/h";
    }

    private static string MessageFor(RaceManager rm)
    {
        switch (rm.State)
        {
            case RaceState.PreRace:
                return "Cross the line to start!";
            case RaceState.Finished:
                if (rm.autoRestart)
                    return "FINISHED!  Restarting in " + Mathf.CeilToInt(rm.FinishCountdown) + "...";
                return "FINISHED!  Press R to restart";
            default:
                return string.Empty;
        }
    }
}
