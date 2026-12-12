using UnityEngine;

public class Guiri : MonoBehaviour
{
    [Header("Configuración de Movimiento")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float gridSize = 1f;
    [SerializeField] private float waitTimePerTile = 0.4f;

    [Header("Rastro")]
    [SerializeField] private GameObject brokenBeerPrefab;

    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private bool isMoving = false;
    private float waitTimer = 0f;
    private float selfieTimer = 0f;   // de vez en cuando se para a hacerse un selfie
    
    private Vector3 dirA;        
    private Vector3 dirB;         
    private int currentSteps = 0; 
    private bool alternateDir = false; 

    void Start()
    {
        targetPosition = transform.position;
        targetRotation = transform.rotation;

        ChooseNewDiagonalPath();
    }

    void Update()
    {
        if (selfieTimer <= 0f) selfieTimer = Random.Range(6f, 12f);
        if (!isMoving)
        {
            selfieTimer -= Time.deltaTime;
            if (selfieTimer <= 0f && !MapGenerator.InputLocked)
            {
                Selfie();
                waitTimer += 0.9f;
            }
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                PrepareNextStep();
            }
        }
        else
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 15f * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
            {
                transform.position = targetPosition;
                isMoving = false;
                waitTimer = waitTimePerTile;
                if (brokenBeerPrefab != null)
                {
                    Instantiate(brokenBeerPrefab, transform.position, Quaternion.identity);
                }
            }
        }

        CheckPlayerCollision();
    }

    // ¡Flash! Un selfie con Torrento de fondo
    private void Selfie()
    {
        Vector3 cam = transform.position + Vector3.up * 0.75f + transform.forward * 0.25f;
        FxKit.Impact(cam - Vector3.up * 0.5f, new Color(1f, 1f, 0.95f), 0.55f);
        FxKit.Sparkle(cam, Color.white, 3, 0.15f);
        if (Random.value < 0.4f)
        {
            string[] lines = { "¡Selfie!", "So typical!", "¡Olé, olé!", "#Spain", "¡Paella!" };
            GameFeel.FloatingText(transform.position + Vector3.up * 1.2f, lines[Random.Range(0, lines.Length)], new Color(1f, 0.95f, 0.7f), 3f);
        }
        if (TryGetComponent(out JuiceAnimator ja)) ja.Punch(0.5f);
    }

    private void PrepareNextStep()
    {
        if (currentSteps >= 6)
        {
            ChooseNewDiagonalPath();
        }

        Vector3 chosenStepDir = alternateDir ? dirB : dirA;
        Vector3 proposedPosition = transform.position + (chosenStepDir * gridSize);

        bool hayMuro = false;
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, chosenStepDir, out hit, gridSize))
        {
            if (!hit.collider.isTrigger && hit.collider.GetComponent<PlayerController>() == null)
            {
                hayMuro = true;
            }
        }

        bool haySuelo = Physics.Raycast(proposedPosition + Vector3.up, Vector3.down, 2f);

        if (!hayMuro && haySuelo)
        {
            targetPosition = proposedPosition;
            targetRotation = Quaternion.LookRotation(chosenStepDir);
            isMoving = true;

            alternateDir = !alternateDir;
            currentSteps++;
        }
        else
        {
            ChooseNewDiagonalPath();
            waitTimer = waitTimePerTile;
        }
    }

    private void ChooseNewDiagonalPath()
    {
        currentSteps = 0;
        alternateDir = false;

        int randomDiagonal = Random.Range(0, 4); 

        switch (randomDiagonal)
        {
            case 0: 
                dirA = Vector3.left;
                dirB = Vector3.forward;
                break;
            case 1: 
                dirA = Vector3.left;
                dirB = Vector3.back;
                break;
            case 2: 
                dirA = Vector3.right;
                dirB = Vector3.forward;
                break;
            case 3: 
                dirA = Vector3.right;
                dirB = Vector3.back;
                break;
        }
    }

    private void CheckPlayerCollision()
    {
        PlayerController player = PlayerController.Instance;
        if (player != null)
        {
            PlayerStats ps = player.GetComponent<PlayerStats>();
            if (ps == null || ps.IsInvincible || ps.IsDead) return;
        }
        if (player != null)
        {
            float distanceX = Mathf.Abs(transform.position.x - player.transform.position.x);
            float distanceZ = Mathf.Abs(transform.position.z - player.transform.position.z);

            if (distanceX < 0.3f && distanceZ < 0.3f)
            {
                PlayerStats stats = player.GetComponent<PlayerStats>();
                if (stats != null)
                {
                    stats.TakeDamage("arrollado por un guiri con flotador");
                }
                Shatter.Explode(gameObject, transform.position - player.transform.position, 30, 4f);
                Destroy(gameObject); 
            }
        }
    }
}