using UnityEngine;

/// <summary>
/// Smooth chase camera that trails a target (the car) and looks at it.
/// Runs in LateUpdate so it follows after the car has moved this frame.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Tooltip("The car (or any object) to follow.")]
    public Transform target;

    [Tooltip("Offset from the target, in the target's local space (behind + above).")]
    public Vector3 offset = new Vector3(0f, 5f, -8f);

    [Tooltip("How quickly the camera catches up to the target position.")]
    public float followSmooth = 8f;

    [Tooltip("How quickly the camera rotates to look at the target.")]
    public float lookSmooth = 10f;

    [Tooltip("If true, the offset rotates with the car (chase). If false, it stays world-aligned.")]
    public bool rotateWithTarget = true;

    void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition = rotateWithTarget
            ? target.position + target.rotation * offset
            : target.position + offset;

        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSmooth * Time.deltaTime);

        Quaternion desiredRotation = Quaternion.LookRotation(target.position + Vector3.up * 1.5f - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, lookSmooth * Time.deltaTime);
    }
}
