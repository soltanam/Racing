using UnityEngine;

/// <summary>
/// Drives a looping engine AudioSource: pitch and volume rise with speed and
/// throttle so the car sounds like it revs up. Put this on the Car with an
/// AudioSource that has a looping engine clip assigned.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class EngineSound : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The car to read speed from. Defaults to one on this GameObject.")]
    public CarController car;

    [Header("Pitch")]
    [Tooltip("Engine pitch when idle / stationary.")]
    public float idlePitch = 0.8f;
    [Tooltip("Engine pitch at top speed.")]
    public float maxPitch = 2.2f;

    [Header("Volume")]
    [Tooltip("Volume when idle.")]
    [Range(0f, 1f)] public float idleVolume = 0.3f;
    [Tooltip("Volume at top speed.")]
    [Range(0f, 1f)] public float maxVolume = 0.8f;

    [Header("Response")]
    [Tooltip("How quickly pitch/volume react to speed changes.")]
    public float responsiveness = 6f;

    private AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = true;
        if (car == null)
            car = GetComponent<CarController>();
    }

    void Start()
    {
        if (!source.isPlaying && source.clip != null)
            source.Play();
    }

    void Update()
    {
        if (car == null)
            return;

        float speed01 = Mathf.Clamp01(car.CurrentSpeed / Mathf.Max(car.maxSpeed, 0.01f));

        float targetPitch = Mathf.Lerp(idlePitch, maxPitch, speed01);
        float targetVolume = Mathf.Lerp(idleVolume, maxVolume, speed01);

        source.pitch = Mathf.Lerp(source.pitch, targetPitch, responsiveness * Time.deltaTime);
        source.volume = Mathf.Lerp(source.volume, targetVolume, responsiveness * Time.deltaTime);
    }
}
