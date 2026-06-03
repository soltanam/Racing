using UnityEngine;

/// <summary>
/// A single ordered checkpoint. Place these around the track with ascending
/// index values (0, 1, 2, ...). The car must pass them in order for a lap to count.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Order of this checkpoint in the lap, starting at 0 for the first one after the start line.")]
    public int index = 0;

    [Tooltip("Tag the car GameObject must have to trigger this checkpoint.")]
    public string carTag = "Player";

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        if (RaceManager.Instance != null)
            RaceManager.Instance.RegisterCheckpoint(index);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(carTag))
            return;

        if (RaceManager.Instance != null)
            RaceManager.Instance.OnCheckpointPassed(index);
    }

    // Draw the trigger volume in the Scene view so checkpoints are easy to place.
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 1f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Collider col = GetComponent<Collider>();
        if (col is BoxCollider box)
            Gizmos.DrawCube(box.center, box.size);
    }
}
