using UnityEngine;

public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }

    [SerializeField] private Transform target;

    [SerializeField] private float smoothSpeed = 0.125f;

    private Vector3 offset;

    // Posición "limpia" sin temblor, para que el shake no se acumule con el suavizado
    private Vector3 basePosition;
    private float shakeIntensity;
    private float shakeTimer;
    private float shakeDuration;
    // Empujón hacia delante al golpear y mirada adelantada hacia donde va Torrento
    private float punch;
    private Vector3 lead, lastTarget;
    private Camera cam;
    private float baseSize;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        basePosition = transform.position;
        if (target != null)
        {
            offset = transform.position - target.position;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Punch(float amount) => punch = Mathf.Max(punch, amount);

    public void AddShake(float intensity, float duration)
    {
        // Nos quedamos con el temblor más fuerte si se solapan
        if (intensity >= shakeIntensity * (shakeTimer / Mathf.Max(shakeDuration, 0.0001f)))
        {
            shakeIntensity = intensity;
            shakeDuration = duration;
            shakeTimer = duration;
        }
    }

    void LateUpdate()
    {
        if (target != null)
        {
            // Se adelanta un poco en la dirección del último paso, como las cámaras de plataformas
            Vector3 mv = target.position - lastTarget; mv.y = 0f;
            lastTarget = target.position;
            if (mv.sqrMagnitude > 0.000001f && mv.sqrMagnitude < 0.81f && !GameSettings.ReduceMotion)
                lead = Vector3.Lerp(lead, mv.normalized * 0.55f, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
            Vector3 desiredPosition = target.position + offset + lead;
            // Suavizado independiente del framerate (equivale al 0.125 original a 60 fps)
            float t = 1f - Mathf.Pow(1f - smoothSpeed, Time.unscaledDeltaTime * 60f);
            basePosition = Vector3.Lerp(basePosition, desiredPosition, t);
        }

        Vector3 shakeOffset = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float strength = shakeIntensity * Mathf.Clamp01(shakeTimer / shakeDuration);
            shakeOffset = (transform.right * Random.Range(-1f, 1f) + transform.up * Random.Range(-1f, 1f)) * strength;
        }

        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 2.5f);
        transform.position = basePosition + shakeOffset;
        // Cámara ortográfica: el empujón es un zoom breve
        if (cam == null) { cam = GetComponent<Camera>(); if (cam != null) baseSize = cam.orthographicSize; }
        if (cam != null && cam.orthographic && baseSize > 0f) cam.orthographicSize = baseSize * (1f - punch * 0.12f);
        else if (cam != null) transform.position += transform.forward * punch;
    }
}
