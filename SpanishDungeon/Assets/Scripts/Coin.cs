using UnityEngine;

public class Coin : MonoBehaviour
{
    [Header("Sonidos")]
    [SerializeField] private AudioClip SonidoAgarrarMoneda;

    private float baseY;
    private float phase;
    private bool collected;
    private float popT;
    private float glint = 2f;
    // Racha: monedas cogidas seguidas suenan cada vez más agudas
    private static float lastPickup = -10f;
    private static int streak;

    void Awake() => Escultura.Vestir(gameObject);

    void Start()
    {
        baseY = transform.position.y;
        phase = transform.position.x * 0.7f + transform.position.z * 1.3f;
    }

    void Update()
    {
        // Recogida: salta hacia arriba girando a toda pastilla y revienta en chispitas
        if (collected)
        {
            popT += Time.deltaTime;
            float k = popT / 0.32f;
            transform.Rotate(0, 1400 * Time.deltaTime, 0);
            Vector3 q = transform.position;
            q.y = baseY + Mathf.Sin(Mathf.Min(k, 1f) * Mathf.PI * 0.5f) * 0.9f;
            transform.position = q;
            if (k >= 1f)
            {
                FxKit.Sparkle(transform.position, new Color(1f, 0.88f, 0.3f), 4, 0.15f);
                Destroy(gameObject);
            }
            return;
        }
        // De vez en cuando un destello para que se vean
        if (GameSettings.AmbientEffects)
        {
            glint -= Time.deltaTime;
            if (glint <= 0f)
            {
                glint = Random.Range(2.5f, 6f);
                FxKit.Sparkle(transform.position + new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0f, 0.2f), 0f), new Color(1f, 0.95f, 0.7f), 1, 0f);
            }
        }
        // Gira sobre sí misma y flota para destacar
        transform.Rotate(0, 120 * Time.deltaTime, 0);
        // Si el suelo se derrumba la moneda cae con él: entonces ya no flota
        bool falling = TryGetComponent<Rigidbody>(out _);
        // Estampita del imán: las monedas cercanas vuelan hacia Torrento
        PlayerController pc = PlayerController.Instance;
        if (!falling && pc != null && Estampitas.Has(Estampitas.Id.Iman))
        {
            Vector3 to = pc.transform.position - transform.position;
            to.y = 0f;
            if (to.magnitude < Estampitas.MagnetRadius && to.magnitude > 0.01f)
            {
                transform.position += to.normalized * Mathf.Min(to.magnitude, (3f + 6f * (1f - to.magnitude / Estampitas.MagnetRadius)) * Time.deltaTime);
            }
        }
        if (!falling)
        {
            Vector3 p = transform.position;
            p.y = baseY + Mathf.Sin(Time.time * 3f + phase) * 0.08f;
            transform.position = p;
        }
        CheckPlayerCollision();
    }

    private void CheckPlayerCollision()
    {
        PlayerController player = PlayerController.Instance;

        if (player != null)
        {
            float distanceX = Mathf.Abs(transform.position.x - player.transform.position.x);
            float distanceZ = Mathf.Abs(transform.position.z - player.transform.position.z);

            if (distanceX < 0.3f && distanceZ < 0.3f)
            {
                player.GetComponent<PlayerStats>().AddCoin();
                GameFeel.FloatingText(transform.position, "+1", new Color(1f, 0.85f, 0.2f), 3f);
                streak = Time.time - lastPickup < 0.9f ? streak + 1 : 0;
                lastPickup = Time.time;
                Sfx.Play(SfxType.Pickup, 0.35f, 1f + Mathf.Min(streak, 12) * 0.06f);
                collected = true;
                baseY = transform.position.y;
                if (TryGetComponent(out Rigidbody rb)) Destroy(rb);
                foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

                if (SonidoAgarrarMoneda != null)
                {
                    AudioSource.PlayClipAtPoint(SonidoAgarrarMoneda, Camera.main.transform.position, 1f);
                }
            }
        }
    }
}