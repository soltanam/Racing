using UnityEngine;

/// <summary>
/// The start/finish trigger. The first crossing starts the race; subsequent
/// crossings complete a lap (only if all checkpoints were passed in order).
/// </summary>
[RequireComponent(typeof(Collider))]
public class StartFinishLine : MonoBehaviour
{
    [Tooltip("Tag the car GameObject must have to trigger the line.")]
    public string carTag = "Player";

    void Start()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(carTag))
            return;

        if (RaceManager.Instance != null)
            RaceManager.Instance.OnStartFinishCrossed();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 1f, 0f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Collider col = GetComponent<Collider>();
        if (col is BoxCollider box)
            Gizmos.DrawCube(box.center, box.size);
    }
}
