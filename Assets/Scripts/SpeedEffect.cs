using UnityEngine;

/// <summary>
/// Adds a sense of speed to the camera: widens FOV as the car goes faster
/// (FOV kick) and optionally scales a speed-line particle system's emission.
/// Put this on the Main Camera alongside CameraFollow.
/// </summary>
[RequireComponent(typeof(Camera))]
public class SpeedEffect : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The car whose speed drives the effect.")]
    public CarController car;

    [Header("Speed Reference")]
    [Tooltip("Speed (units/sec) at which the effect is fully maxed. Match the car's Max Speed.")]
    public float speedForMaxEffect = 25f;

    [Header("FOV Kick")]
    [Tooltip("Field of view when stationary.")]
    public float baseFov = 60f;
    [Tooltip("How much the FOV widens at full speed.")]
    public float maxFovIncrease = 25f;
    [Tooltip("How quickly the FOV reacts to speed changes.")]
    public float fovSmooth = 5f;

    [Header("Speed Lines (optional)")]
    [Tooltip("A particle system of streaks. Leave empty to skip.")]
    public ParticleSystem speedLines;
    [Tooltip("Speed (units/sec) at which speed lines start appearing.")]
    public float minSpeedForLines = 8f;
    [Tooltip("Particle emission rate at full speed.")]
    public float maxEmissionRate = 120f;

    private Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.fieldOfView = baseFov;
    }

    void LateUpdate()
    {
        if (car == null)
            return;

        float speed = car.CurrentSpeed;
        float speed01 = Mathf.Clamp01(speed / Mathf.Max(speedForMaxEffect, 0.01f));

        // FOV kick: wider FOV = stronger feeling of speed.
        float targetFov = baseFov + maxFovIncrease * speed01;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, fovSmooth * Time.deltaTime);

        // Speed lines: ramp emission from minSpeedForLines up to speedForMaxEffect.
        if (speedLines != null)
        {
            var emission = speedLines.emission;
            float t = Mathf.Clamp01(Mathf.InverseLerp(minSpeedForLines, speedForMaxEffect, speed));
            emission.rateOverTime = t * maxEmissionRate;
        }
    }
}
