using UnityEngine;
using System.Collections;

public class SpikeTrap : MonoBehaviour
{
    [Header("Configuración del Temporizador")]
    [SerializeField] private float timeActive = 2f;
    [SerializeField] private float timeInactive = 3f;

    [Header("Animación Visual")]
    [Tooltip("Arrastra aquí tu modelo de pinchos que es hijo del prefab")]
    [SerializeField] private Transform pinchosVisual;

    [SerializeField] private float alturaEscondidos = -1.2f;
    [SerializeField] private float alturaAviso = -0.7f;
    [SerializeField] private float alturaAtaque = -0.25f;

    [SerializeField] private float tiempoAviso = 1f;

    [Header("Sonidos")]
    [SerializeField] private AudioClip sonidoAtaque;
    [SerializeField] private float volumenSonido = 0.8f;

    private bool isDangerous = false;
    private DangerMarker marker;
    private bool isWarning = false;
    // Segundos que quedan hasta que salgan los pinchos (0 si ya están fuera)
    public float TiempoLibre => isDangerous ? 0f : Mathf.Max(0f, timeInactive - timer);
    private float timer = 0f;
    private Vector3 escala = Vector3.one;
    private Renderer[] dibujos = new Renderer[0];
    private const float Fondo = -0.98f; // cara de abajo de la baldosa

    void Start()
    {
        if (pinchosVisual != null)
        {
            escala = pinchosVisual.localScale;
            dibujos = pinchosVisual.GetComponentsInChildren<Renderer>(true);
            Colocar(new Vector3(0, alturaEscondidos, 0));
            Mostrar(false);
        }

        // Marca roja en el suelo (opción de accesibilidad "Avisos de peligro")
        marker = DangerMarker.Create(transform, transform.position);

        SetTrapState(false);
    }

    private bool apagada;

    // Derrotado el Presidente, sus pinchos se esconden para siempre: nadie muere camino de la puerta
    public static void ApagarTodas()
    {
        foreach (SpikeTrap t in FindObjectsOfType<SpikeTrap>())
        {
            t.SetTrapState(false);
            t.apagada = true;
        }
    }

    void Update()
    {
        if (apagada) return;
        timer += Time.deltaTime;

        if (isDangerous && timer >= timeActive)
        {
            SetTrapState(false); 
        }
        else if (!isDangerous)
        {
            if (!isWarning && timer >= (timeInactive - tiempoAviso))
            {
                isWarning = true;
                StopAllCoroutines();
                if (marker != null) marker.Set(0.55f, true);

                StartCoroutine(MoverPinchos(alturaAviso, 0.1f));
            }
            else if (timer >= timeInactive)
            {
                SetTrapState(true);
            }
        }

        if (isDangerous)
        {
            CheckPlayerCollision();
        }
    }

    private void SetTrapState(bool dangerous)
    {
        isDangerous = dangerous;
        timer = 0f;
        isWarning = false;

        StopAllCoroutines();
        if (marker != null) marker.Set(dangerous ? 0.6f : 0f, false);

        if (dangerous)
        {
            StartCoroutine(MoverPinchos(alturaAtaque, 0.05f));

            if (sonidoAtaque != null)
            {
                AudioSource.PlayClipAtPoint(sonidoAtaque, Camera.main.transform.position, volumenSonido);
            }
        }
        else
        {
            StartCoroutine(MoverPinchos(alturaEscondidos, 0.5f));
        }
    }

    private IEnumerator MoverPinchos(float alturaDestino, float duracion)
    {
        if (pinchosVisual == null) yield break;

        Mostrar(true);
        Vector3 posicionInicial = new Vector3(pinchosVisual.localPosition.x, altura, pinchosVisual.localPosition.z);
        Vector3 posicionFinal = new Vector3(posicionInicial.x, alturaDestino, posicionInicial.z);
        float tiempoPasado = 0f;

        while (tiempoPasado < duracion)
        {
            tiempoPasado += Time.deltaTime;
            float t = tiempoPasado / duracion; 

            Colocar(Vector3.Lerp(posicionInicial, posicionFinal, t));
            yield return null;
        }

        Colocar(posicionFinal);
        if (alturaDestino <= alturaEscondidos) Mostrar(false);
    }

    // Los pinchos miden 1: si bajan más que la baldosa se encogen, para que no asomen por debajo de la sala
    private float altura;
    private void Colocar(Vector3 p)
    {
        altura = p.y;
        float y = Mathf.Max(p.y, Fondo);
        pinchosVisual.localPosition = new Vector3(p.x, y, p.z);
        pinchosVisual.localScale = new Vector3(escala.x, escala.y * Mathf.Max(0.05f, 1f - (y - p.y)), escala.z);
    }

    // Escondidos del todo no se ven: tampoco se dibujan
    private void Mostrar(bool si)
    {
        foreach (Renderer r in dibujos) if (r != null) r.enabled = si;
    }

    private void CheckPlayerCollision()
    {
        PlayerController player = PlayerController.Instance;

        if (player != null)
        {
            float distanceX = Mathf.Abs(transform.position.x - player.transform.position.x);
            float distanceZ = Mathf.Abs(transform.position.z - player.transform.position.z);

            if (distanceX < 0.1f && distanceZ < 0.1f)
            {
                player.GetComponent<PlayerStats>().TakeDamage("pinchado como una aceituna");
            }
        }
    }
}