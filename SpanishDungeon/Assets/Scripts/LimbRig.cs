using System.Collections.Generic;
using UnityEngine;

// "Esqueleto" procedural para los personajes voxel, que vienen de una sola pieza:
// al empezar se trocea la malla en cabeza, tronco, brazos y piernas (cada trozo con su
// bisagra en la articulación) y se animan a mano: piernas que se alternan a cada paso,
// brazos a contrapié, cabeza que rebota con retraso, puñetazo al atacar, brazos arriba al
// ganar, pataleo al caer al vacío y algún que otro golpecito con el pie en reposo.
// Si la malla no se deja trocear con garantías (sin hueco entre piernas, sin lectura...),
// no toca nada y el personaje sigue como estaba.
public class LimbRig : MonoBehaviour
{
    public Transform Head { get; private set; }

    private Transform legL, legR, armL, armR, head, torso;
    private Transform legBL, legBR;       // patas traseras (solo cuadrúpedos)
    // Solo en los modelos esculpidos: rodillas, codos, corvejones, cola y mandíbula
    private Transform shinL, shinR, shinBL, shinBR, foreL, foreR, tail, jaw;
    // Modelo esculpido, con piezas propias en vez de una malla troceada
    public bool Articulado { get; private set; }
    // Del cuello a la frente, donde se encajan los sombreros
    public float AltoCabeza { get; private set; }
    private bool quad;
    private Vector3 rightAxis, fwdAxis;   // ejes del personaje en el espacio del modelo
    private Vector3 lastPos;
    private float phase, amp, stepSign = 1f, gridSize = 1f;
    private float strike, strikeSide = 1f;
    private float cheer, flinch;
    private float idleTime, tapTimer = 4f, tap;
    private float headLag;
    private float zzzTimer;
    private float seed;
    private bool isPlayer;
    private float swingLegs = 32f, swingArms = 38f;

    // ---------- Construcción ----------

    // Cuadrúpedo (toros): cuatro patas al trote en diagonal y cabeza que embiste
    public static LimbRig BuildQuad(GameObject root, float hipFrac = 0.3f) => Build(root, false, hipFrac, 0.72f, true);

    public static LimbRig Build(GameObject root, bool arms, float hipFrac = 0.36f, float neckFrac = 0.72f, bool quadruped = false, float armOut = -1f)
    {
        if (root.GetComponent<LimbRig>() != null) return root.GetComponent<LimbRig>();

        // Modelo esculpido: ya viene con sus piezas y articulaciones
        foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>())
        {
            if (f.sharedMesh == null) continue;
            List<Escultura.Pieza> ps = Escultura.Piezas(f.sharedMesh.name);
            if (ps != null) return Montar(root, f, ps);
        }

        // La malla del personaje: la más grande de sus hijos
        MeshFilter mf = null;
        float best = 0f;
        foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>())
        {
            if (f.sharedMesh == null || f.transform == root.transform) continue;
            Vector3 s = f.sharedMesh.bounds.size;
            float v = s.x * s.y * s.z;
            if (v > best) { best = v; mf = f; }
        }
        if (mf == null || !mf.sharedMesh.isReadable || mf.sharedMesh.subMeshCount != 1) return null;
        MeshRenderer mr = mf.GetComponent<MeshRenderer>();
        if (mr == null) return null;

        Mesh mesh = mf.sharedMesh;
        Vector3[] v3 = mesh.vertices;
        Vector3[] nrm = mesh.normals;
        Vector2[] uv = mesh.uv;
        Color[] col = mesh.colors;
        int[] tris = mesh.triangles;
        if (v3.Length == 0 || tris.Length == 0) return null;

        Transform mt = mf.transform;
        Vector3 up = mt.InverseTransformDirection(root.transform.up).normalized;
        Vector3 right = mt.InverseTransformDirection(root.transform.right).normalized;
        Vector3 fwd = mt.InverseTransformDirection(root.transform.forward).normalized;

        float minH = float.MaxValue, maxH = float.MinValue, minS = float.MaxValue, maxS = float.MinValue, minD = float.MaxValue, maxD = float.MinValue;
        foreach (Vector3 p in v3)
        {
            float h = Vector3.Dot(p, up), s = Vector3.Dot(p, right), d = Vector3.Dot(p, fwd);
            minH = Mathf.Min(minH, h); maxH = Mathf.Max(maxH, h);
            minS = Mathf.Min(minS, s); maxS = Mathf.Max(maxS, s);
            minD = Mathf.Min(minD, d); maxD = Mathf.Max(maxD, d);
        }
        float H = maxH - minH, W = maxS - minS;
        if (H < 0.0001f) return null;
        float hipH = minH + hipFrac * H;
        float neckH = minH + neckFrac * H;
        float midD = (minD + maxD) * 0.5f;

        // Hueco entre las piernas: el mayor salto lateral entre vértices bajos
        List<float> legS = new List<float>();
        foreach (Vector3 p in v3) if (Vector3.Dot(p, up) < hipH - 0.04f * H) legS.Add(Vector3.Dot(p, right));
        if (legS.Count < 8) return null;
        legS.Sort();
        float lo = legS[0], hi = legS[legS.Count - 1];
        float gap = 0f, split = 0f;
        for (int i = 1; i < legS.Count; i++)
        {
            float a = legS[i - 1], b = legS[i];
            float mid = (a + b) * 0.5f;
            if (mid < lo + (hi - lo) * 0.25f || mid > lo + (hi - lo) * 0.75f) continue;
            if (b - a > gap) { gap = b - a; split = mid; }
        }
        bool legs = gap > W * 0.03f;
        if (!legs) return null;

        // Cuadrúpedo: además, hueco entre patas delanteras y traseras, y la cabeza en el extremo más gordo
        float dSplit = 0f, headD = float.MaxValue, headSign = 1f, lowMinD = 0f, lowMaxD = 0f;
        if (quadruped)
        {
            List<float> legD = new List<float>();
            foreach (Vector3 p in v3) if (Vector3.Dot(p, up) < hipH - 0.04f * H) legD.Add(Vector3.Dot(p, fwd));
            legD.Sort();
            lowMinD = legD[0]; lowMaxD = legD[legD.Count - 1];
            float dGap = 0f;
            for (int i = 1; i < legD.Count; i++)
            {
                float a = legD[i - 1], b = legD[i];
                float mid = (a + b) * 0.5f;
                if (mid < lowMinD + (lowMaxD - lowMinD) * 0.25f || mid > lowMinD + (lowMaxD - lowMinD) * 0.75f) continue;
                if (b - a > dGap) { dGap = b - a; dSplit = mid; }
            }
            if (dGap < (maxD - minD) * 0.03f) return null;
            int front = 0, back = 0;
            foreach (Vector3 p in v3)
            {
                float d = Vector3.Dot(p, fwd);
                if (d > lowMaxD) front++; else if (d < lowMinD) back++;
            }
            headSign = front >= back ? 1f : -1f;
            float L = maxD - minD;
            headD = headSign > 0f ? lowMaxD + 0.06f * L : -(lowMinD - 0.06f * L);
        }

        // Clasificamos cada triángulo por su centro
        const int TORSO = 0, LEGL = 1, LEGR = 2, ARML = 3, ARMR = 4, HEAD = 5, LEGBL = 6, LEGBR = 7;
        List<int>[] parts = new List<int>[8];
        for (int i = 0; i < 8; i++) parts[i] = new List<int>();
        float halfW = W * 0.5f, midS = (minS + maxS) * 0.5f;
        for (int t = 0; t < tris.Length; t += 3)
        {
            Vector3 c = (v3[tris[t]] + v3[tris[t + 1]] + v3[tris[t + 2]]) / 3f;
            float h = Vector3.Dot(c, up), s = Vector3.Dot(c, right), dd = Vector3.Dot(c, fwd);
            int part = TORSO;
            if (quadruped)
            {
                bool frontLeg = (dd > dSplit) == (headSign > 0f);
                if (h < hipH) part = s < split ? (frontLeg ? LEGL : LEGBL) : (frontLeg ? LEGR : LEGBR);
                else if (dd * headSign > headD) part = HEAD;
            }
            else if (h < hipH) part = s < split ? LEGL : LEGR;
            else if (h > neckH) part = HEAD;
            else if (arms && armOut > 0f && s < midS - armOut * halfW) part = ARML;
            else if (arms && armOut > 0f && s > midS + armOut * halfW) part = ARMR;
            else if (arms && armOut <= 0f && s < lo - W * 0.015f) part = ARML;
            else if (arms && armOut <= 0f && s > hi + W * 0.015f) part = ARMR;
            parts[part].Add(tris[t]); parts[part].Add(tris[t + 1]); parts[part].Add(tris[t + 2]);
        }
        // Una pierna con muy poco no es una pierna
        if (parts[LEGL].Count < 18 || parts[LEGR].Count < 18) return null;
        if (quadruped && (parts[LEGBL].Count < 18 || parts[LEGBR].Count < 18)) return null;

        LimbRig rig = root.AddComponent<LimbRig>();
        rig.isPlayer = arms && root.GetComponent<PlayerController>() != null;
        rig.quad = quadruped;
        rig.rightAxis = right;
        rig.fwdAxis = fwd;
        Material[] mats = mr.sharedMaterials;
        UnityEngine.Rendering.ShadowCastingMode shadows = mr.shadowCastingMode;

        Transform Make(string name, List<int> idx, Vector3 pivot)
        {
            if (idx.Count == 0) return null;
            Dictionary<int, int> map = new Dictionary<int, int>();
            List<Vector3> pv = new List<Vector3>(); List<Vector3> pn = new List<Vector3>();
            List<Vector2> pu = new List<Vector2>(); List<Color> pc = new List<Color>();
            int[] nt = new int[idx.Count];
            for (int i = 0; i < idx.Count; i++)
            {
                int o = idx[i];
                if (!map.TryGetValue(o, out int n))
                {
                    n = pv.Count; map[o] = n;
                    pv.Add(v3[o] - pivot);
                    if (nrm.Length == v3.Length) pn.Add(nrm[o]);
                    if (uv.Length == v3.Length) pu.Add(uv[o]);
                    if (col.Length == v3.Length) pc.Add(col[o]);
                }
                nt[i] = n;
            }
            Mesh m = new Mesh { name = name };
            if (pv.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(pv);
            if (pn.Count == pv.Count) m.SetNormals(pn);
            if (pu.Count == pv.Count) m.SetUVs(0, pu);
            if (pc.Count == pv.Count) m.SetColors(pc);
            m.SetTriangles(nt, 0);
            if (pn.Count != pv.Count) m.RecalculateNormals();
            m.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(mt, false);
            go.transform.localPosition = pivot;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.layer = mt.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows;
            r.receiveShadows = mr.receiveShadows;
            return go.transform;
        }

        Vector3 P(float s, float h, float d) => right * s + up * h + fwd * d;

        // Bisagras: caderas arriba de cada pierna, hombros en el borde interior de cada brazo, cuello
        float legLc = (lo + split) * 0.5f, legRc = (split + hi) * 0.5f;
        rig.torso = Make("Tronco", parts[TORSO], Vector3.zero);
        if (quadruped)
        {
            float fD = headSign > 0f ? (dSplit + lowMaxD) * 0.5f : (lowMinD + dSplit) * 0.5f;
            float bD = headSign > 0f ? (lowMinD + dSplit) * 0.5f : (dSplit + lowMaxD) * 0.5f;
            rig.legL = Make("PataDI", parts[LEGL], P(legLc, hipH, fD));
            rig.legR = Make("PataDD", parts[LEGR], P(legRc, hipH, fD));
            rig.legBL = Make("PataTI", parts[LEGBL], P(legLc, hipH, bD));
            rig.legBR = Make("PataTD", parts[LEGBR], P(legRc, hipH, bD));
            rig.head = Make("Cabeza", parts[HEAD], P(midS, minH + 0.55f * H, headD * headSign));
        }
        else
        {
            rig.legL = Make("PiernaI", parts[LEGL], P(legLc, hipH, midD));
            rig.legR = Make("PiernaD", parts[LEGR], P(legRc, hipH, midD));
            rig.head = Make("Cabeza", parts[HEAD], P(midS, neckH, midD));
        }
        float shoulderH = minH + (hipFrac + (neckFrac - hipFrac) * 0.85f) * H;
        float shL = armOut > 0f ? midS - armOut * halfW : lo, shR = armOut > 0f ? midS + armOut * halfW : hi;
        if (parts[ARML].Count >= 12) rig.armL = Make("BrazoI", parts[ARML], P(shL, shoulderH, midD));
        if (parts[ARMR].Count >= 12) rig.armR = Make("BrazoD", parts[ARMR], P(shR, shoulderH, midD));
        rig.Head = rig.head;

        // Fuera la pieza única (destruida, no desactivada: así nadie la vuelve a encender)
        Object.DestroyImmediate(mr);
        Object.DestroyImmediate(mf);

        rig.lastPos = root.transform.position;
        rig.seed = Random.value * 10f;
        if (!arms) { rig.swingLegs = 26f; }
        if (quadruped) { rig.swingLegs = 30f; }
        return rig;
    }

    // Esqueleto de un modelo esculpido: cada pieza cuelga de su articulación
    private static LimbRig Montar(GameObject root, MeshFilter mf, List<Escultura.Pieza> ps)
    {
        MeshRenderer mr = mf.GetComponent<MeshRenderer>();
        Transform mt = mf.transform;
        LimbRig rig = root.AddComponent<LimbRig>();
        rig.Articulado = true;
        rig.rightAxis = Vector3.right;
        rig.fwdAxis = Vector3.forward;
        Dictionary<string, Transform> t = new Dictionary<string, Transform>();
        Dictionary<string, Vector3> piv = new Dictionary<string, Vector3>();
        foreach (Escultura.Pieza p in ps)
        {
            GameObject go = new GameObject(p.nombre);
            bool hijo = !string.IsNullOrEmpty(p.padre) && t.ContainsKey(p.padre);
            go.transform.SetParent(hijo ? t[p.padre] : mt, false);
            go.transform.localPosition = hijo ? p.pivote - piv[p.padre] : p.pivote;
            go.layer = mt.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = p.malla;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mr.sharedMaterials;
            r.shadowCastingMode = mr.shadowCastingMode;
            r.receiveShadows = mr.receiveShadows;
            t[p.nombre] = go.transform;
            piv[p.nombre] = p.pivote;
            if (p.nombre == "Cabeza") rig.AltoCabeza = p.malla.bounds.max.y - 0.1f;
        }
        Transform G(string n) => t.TryGetValue(n, out Transform x) ? x : null;
        rig.torso = G("Tronco"); rig.head = G("Cabeza"); rig.Head = rig.head;
        rig.quad = t.ContainsKey("PataDI");
        rig.legL = G(rig.quad ? "PataDI" : "PiernaI"); rig.legR = G(rig.quad ? "PataDD" : "PiernaD");
        rig.legBL = G("PataTI"); rig.legBR = G("PataTD");
        rig.shinL = G(rig.quad ? "CanaDI" : "EspinillaI"); rig.shinR = G(rig.quad ? "CanaDD" : "EspinillaD");
        rig.shinBL = G("CanaTI"); rig.shinBR = G("CanaTD");
        rig.armL = G("BrazoI"); rig.armR = G("BrazoD"); rig.foreL = G("AntebrazoI"); rig.foreR = G("AntebrazoD");
        rig.tail = G("Cola"); rig.jaw = G("Mandibula");
        rig.isPlayer = root.GetComponent<PlayerController>() != null;
        rig.lastPos = root.transform.position;
        rig.seed = Random.value * 10f;
        rig.swingLegs = rig.quad ? 26f : 30f;
        rig.swingArms = 34f;
        Object.DestroyImmediate(mr);
        Object.DestroyImmediate(mf);
        return rig;
    }

    // Con articulaciones de verdad sobran los brincos y el contoneo de los muñecos de una pieza
    public static void Suavizar(GameObject go, JuiceAnimator a)
    {
        if (!go.TryGetComponent(out LimbRig rig) || !rig.Articulado) return;
        a.hopHeight *= 0.3f;
        a.waddle *= 0.45f;
        a.squashAmount *= 0.5f;
        a.breathe *= 0.6f;
    }

    // ---------- Acciones ----------

    public void Strike(Vector3 worldDir)
    {
        strike = 1f;
        // Pega con el brazo del lado hacia el que golpea (o con el que tenga)
        float side = Vector3.Dot(worldDir, transform.right);
        strikeSide = armR == null ? -1f : armL == null ? 1f : (side >= 0f ? 1f : -1f);
    }

    public void Cheer() => cheer = 1f;
    // Cabeza gacha mientras dura la embestida (cuadrúpedos)
    public void SetCharging(bool on) => chargeTarget = on ? 1f : 0f;
    private float charge, chargeTarget;
    public void Flinch() => flinch = 1f;

    // ---------- Animación ----------

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 delta = transform.position - lastPos;
        float vy = delta.y / dt;
        delta.y = 0f;
        float dist = delta.magnitude;
        lastPos = transform.position;
        bool moving = dist / dt > 0.2f && dist < gridSize * 0.9f;
        bool reduce = GameSettings.ReduceMotion;

        if (moving)
        {
            float before = phase;
            phase += dist / gridSize * Mathf.PI;
            // A cada casilla cambia la pierna que va delante
            if (Mathf.Floor(phase / Mathf.PI) != Mathf.Floor(before / Mathf.PI))
            {
                stepSign = -stepSign;
                // Polvillo a cada pisada de Torrento
                if (isPlayer && GameSettings.AmbientEffects) GameFeel.Dust(transform.position - Vector3.up * 0.45f, new Color(0.8f, 0.76f, 0.68f), 2);
            }
            amp = Mathf.MoveTowards(amp, 1f, dt * 10f);
            idleTime = 0f;
        }
        else
        {
            amp = Mathf.MoveTowards(amp, 0f, dt * 6f);
            idleTime += dt;
        }
        if (reduce) amp *= 0.5f;

        float swing = Mathf.Sin(phase) * stepSign * amp;
        float t = Time.time + seed;

        // Golpecito con el pie si lleva un rato quieto (solo Torrento)
        if (isPlayer && !moving && idleTime > 3f)
        {
            tapTimer -= dt;
            if (tapTimer <= 0f) { tap = 1f; tapTimer = Random.Range(3f, 6f); }
        }
        tap = Mathf.MoveTowards(tap, 0f, dt * 1.6f);
        // Si lo dejas mucho rato quieto, se queda frito
        bool asleep = isPlayer && idleTime > 12f && !PlayerStats.GameEnded;
        if (asleep)
        {
            zzzTimer -= dt;
            if (zzzTimer <= 0f)
            {
                zzzTimer = 1.4f;
                Vector3 hp = head != null ? head.position : transform.position + Vector3.up;
                GameFeel.FloatingText(hp + Vector3.up * 0.5f + transform.right * 0.2f, "z", new Color(0.75f, 0.85f, 1f), 2.5f);
            }
        }
        float sleepK = asleep ? Mathf.Clamp01((idleTime - 12f) * 1.5f) : 0f;
        float tapAngle = tap > 0f ? Mathf.Abs(Mathf.Sin(tap * Mathf.PI * 3f)) * -14f : 0f;

        strike = Mathf.MoveTowards(strike, 0f, dt * 4.5f);
        cheer = Mathf.MoveTowards(cheer, 0f, dt * 0.45f);
        flinch = Mathf.MoveTowards(flinch, 0f, dt * 3f);
        charge = Mathf.MoveTowards(charge, chargeTarget, dt * 5f);

        // Cayendo al vacío: pataleo y brazos al cielo
        bool falling = vy < -2.5f;
        float flail = falling ? 1f : 0f;

        // Piernas
        float legA = swing * swingLegs;
        float legFlail = flail * Mathf.Sin(t * 22f) * 35f;
        SetRot(legL, -legA + legFlail, 0f);
        SetRot(legR, legA - legFlail + tapAngle, 0f);
        // Trote en diagonal: la trasera de cada lado va con la delantera del otro
        SetRot(legBL, legA - legFlail, 0f);
        SetRot(legBR, -legA + legFlail, 0f);

        // Rodillas: la pierna que vuelve hacia delante se recoge; la que apoya va casi recta
        if (Articulado)
        {
            float ciclo = Mathf.Cos(phase) * stepSign * amp;
            float L = 6f * amp + Mathf.Max(0f, ciclo) * (quad ? 38f : 52f) + Mathf.Abs(legFlail), R = 6f * amp + Mathf.Max(0f, -ciclo) * (quad ? 38f : 52f) + Mathf.Abs(legFlail);
            SetRot(shinL, L, 0f);
            SetRot(shinR, R, 0f);
            SetRot(shinBL, R, 0f);
            SetRot(shinBR, L, 0f);
            if (tail != null) tail.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.1f) * 6f - amp * 14f, Mathf.Sin(t * 3.3f) * (12f + amp * 14f), 0f);
            if (jaw != null) SetRot(jaw, Mathf.Max(cheer, charge * 0.6f, strike) * 26f, 0f);
        }

        // Brazos: a contrapié de la pierna de su lado, más puñetazo, celebración y susto
        float idleSway = Mathf.Sin(t * 1.8f) * 3f * (1f - amp);
        float cheerK = Mathf.Clamp01(cheer * 3f);
        float cheerWave = cheerK * Mathf.Sin(t * 14f) * 12f;
        float punch = Mathf.Sin(Mathf.Clamp01(1f - strike) * Mathf.PI) * (strike > 0f ? 1f : 0f);
        for (int i = 0; i < 2; i++)
        {
            Transform arm = i == 0 ? armL : armR;
            if (arm == null) continue;
            float sideSign = i == 0 ? -1f : 1f;
            float pitch = (i == 0 ? legA : -legA) * (swingArms / swingLegs) + idleSway;
            float roll = 0f;
            if (strikeSide == sideSign && strike > 0f) pitch += -punch * 85f;
            roll += sideSign * (cheerK * 150f + cheerWave + flinch * 35f + flail * (110f + Mathf.Sin(t * 18f + i) * 25f));
            SetRot(arm, pitch, roll);
            // Codos: algo doblados al andar, armados al pegar
            if (Articulado)
            {
                bool pega = strikeSide == sideSign && strike > 0f;
                SetRot(i == 0 ? foreL : foreR, -(8f + amp * 34f + flinch * 60f + flail * 25f) * (pega ? 1f - punch : 1f) - (pega ? (1f - punch) * 60f : 0f), 0f);
            }
        }

        // Cabeza: rebota con retraso, asiente al pegar y mira al cielo al celebrar
        headLag = Mathf.Lerp(headLag, Mathf.Abs(swing), 1f - Mathf.Exp(-10f * dt));
        if (head != null)
        {
            float nod = -headLag * 5f + Mathf.Sin(t * 2.2f) * 1.5f * (1f - amp) + strike * 8f - cheerK * 12f + flinch * 10f
                        + sleepK * (22f + Mathf.Sin(t * 1.3f) * 4f);
            // El toro baja los cuernos al embestir y cabecea al trotar
            if (quad) nod = Mathf.Sin(phase * 2f) * 6f * amp + Mathf.Sin(t * 1.7f) * 3f * (1f - amp) + charge * 24f - flinch * 14f;
            float tilt = swing * 4f;
            SetRot(head, nod, tilt);
        }
        // El tronco se retuerce un pelín al andar
        if (torso != null)
        {
            if (quad) torso.localRotation = Quaternion.AngleAxis(Mathf.Sin(phase * 2f) * 2.5f * amp, rightAxis);
            else torso.localRotation = Quaternion.AngleAxis(swing * 4f, Vector3.Cross(rightAxis, fwdAxis));
        }
    }

    // pitch: giro adelante/atrás (eje lateral); roll: giro hacia los lados (eje frontal)
    private void SetRot(Transform tr, float pitch, float roll)
    {
        if (tr == null) return;
        tr.localRotation = Quaternion.AngleAxis(pitch, rightAxis) * Quaternion.AngleAxis(roll, fwdAxis);
    }
}
