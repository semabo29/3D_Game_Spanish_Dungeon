using UnityEngine;
using System.Collections.Generic;

// Animación procedural para cualquier personaje que se mueva por casillas:
// saltito al avanzar, estirar y encoger (squash & stretch), respiración en reposo,
// contoneo, embestida al atacar y polvo al aterrizar.
// Solo toca a los hijos visuales: la raíz (con su lógica y colisión) no se altera.
public class JuiceAnimator : MonoBehaviour
{
    public float hopHeight = 0.22f;
    public float squashAmount = 0.18f;
    public float breathe = 0.025f;
    public float waddle = 7f;
    public bool dustOnLand;
    public Color dustColor = new Color(0.75f, 0.72f, 0.65f);
    public float gridSize = 1f;

    private struct Visual
    {
        public Transform t;
        public Vector3 pos;
        public Vector3 scale;
        public Quaternion rot;
    }

    private readonly List<Visual> visuals = new List<Visual>();
    private Vector3 lastPos;
    private float hopPhase;
    private bool wasMoving;
    private float squash;       // >0 aplastado, <0 estirado
    private float squashVel;
    private Vector3 lunge;
    private float idleTime;
    private float seed;
    private Vector3 lean;          // inclinación hacia donde se mueve (local)
    private float glance;          // giro de cabeza en reposo
    private float glanceTarget;
    private float glanceTimer = 2f;
    private float flash;           // destello de golpe
    private Color flashColor = Color.red;
    private Renderer[] renderers;
    private MaterialPropertyBlock block;

    // Tinte breve al recibir un golpe
    public void Flash(Color c, float amount = 1f)
    {
        flashColor = c;
        flash = amount;
        Punch(0.9f);
        if (TryGetComponent(out LimbRig rig)) rig.Flinch();
    }

    void Start()
    {
        foreach (Transform child in transform)
        {
            if (child.GetComponentInChildren<Renderer>() == null) continue;
            if (child.name == "Sombrero") continue;
            visuals.Add(new Visual { t = child, pos = child.localPosition, scale = child.localScale, rot = child.localRotation });
        }
        lastPos = transform.position;
        seed = Random.value * 10f;
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        Kickable.Register(transform);
    }

    // Golpe de aplastamiento (positivo) o estiramiento (negativo)
    public void Punch(float amount)
    {
        squashVel += amount * 12f;
    }

    // Embestida visual hacia una dirección del mundo
    public void Lunge(Vector3 worldDir, float amount = 0.35f)
    {
        lunge = worldDir.normalized * amount;
        Punch(-0.6f);
        if (amount >= 0.3f && TryGetComponent(out LimbRig rig)) rig.Strike(worldDir);
    }

    void LateUpdate()
    {
        if (visuals.Count == 0) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 delta = transform.position - lastPos;
        delta.y = 0f;
        float speed = delta.magnitude / dt;
        lastPos = transform.position;

        bool moving = speed > 0.2f && delta.magnitude < gridSize * 0.9f;
        float hop = 0f;
        float tilt = 0f;

        if (moving && !wasMoving) Punch(-0.45f);   // se estira al arrancar
        Vector3 localDir = moving ? transform.InverseTransformDirection(delta.normalized) : Vector3.zero;
        lean = Vector3.Lerp(lean, localDir, 1f - Mathf.Exp(-10f * dt));

        if (moving)
        {
            hopPhase += delta.magnitude / gridSize * Mathf.PI;
            hop = Mathf.Abs(Mathf.Sin(hopPhase)) * hopHeight;
            tilt = Mathf.Sin(hopPhase) * waddle;
            idleTime = 0f;
        }
        else
        {
            if (wasMoving)
            {
                Punch(0.9f);
                if (dustOnLand) GameFeel.Dust(transform.position - Vector3.up * 0.45f, dustColor, 4);
            }
            hopPhase = 0f;
            idleTime += dt;
            // En reposo mira a un lado y a otro de vez en cuando
            glanceTimer -= dt;
            if (glanceTimer <= 0f && !GameSettings.ReduceMotion)
            {
                glanceTarget = glanceTarget != 0f ? 0f : Random.Range(-28f, 28f);
                glanceTimer = glanceTarget != 0f ? Random.Range(0.6f, 1.2f) : Random.Range(2.5f, 5f);
            }
        }
        if (moving) glanceTarget = 0f;
        glance = Mathf.Lerp(glance, glanceTarget, 1f - Mathf.Exp(-8f * dt));
        wasMoving = moving;

        // Muelle amortiguado para el squash
        float springForce = -squash * 180f - squashVel * 14f;
        squashVel += springForce * dt;
        squash += squashVel * dt;
        squash = Mathf.Clamp(squash, -0.6f, 0.6f);

        float breath = moving ? 0f : Mathf.Sin((Time.time + seed) * 2.6f) * breathe;
        float s = squash * squashAmount + breath;
        if (moving) s -= Mathf.Abs(Mathf.Cos(hopPhase)) * 0.05f; // estirado en el aire
        Vector3 scaleK = new Vector3(1f + s * 0.6f, 1f - s, 1f + s * 0.6f);

        lunge = Vector3.Lerp(lunge, Vector3.zero, 1f - Mathf.Exp(-14f * dt));
        Vector3 lungeLocal = transform.InverseTransformDirection(lunge);

        foreach (Visual v in visuals)
        {
            if (v.t == null) continue;
            v.t.localPosition = v.pos + Vector3.up * hop + lungeLocal;
            v.t.localScale = Vector3.Scale(v.scale, scaleK);
            // Se inclina hacia delante al correr y de lado al girar
            Quaternion leanRot = Quaternion.Euler(lean.z * 9f, glance, -lean.x * 9f + tilt);
            v.t.localRotation = leanRot * v.rot;
        }

        // Destello al recibir un golpe
        if (flash > 0f || flashWasOn)
        {
            flash = Mathf.MoveTowards(flash, 0f, dt * 4f);
            Color c = Color.Lerp(Color.white, flashColor, flash);
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_Color", c);
                r.SetPropertyBlock(block);
            }
            flashWasOn = flash > 0f;
        }
    }

    private bool flashWasOn;

    void OnDisable()
    {
        foreach (Visual v in visuals)
        {
            if (v.t == null) continue;
            v.t.localPosition = v.pos;
            v.t.localScale = v.scale;
            v.t.localRotation = v.rot;
        }
    }
}
