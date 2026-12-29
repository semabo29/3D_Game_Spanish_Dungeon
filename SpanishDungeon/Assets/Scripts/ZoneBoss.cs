using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Lo que necesita la barra de vida del jefe en el HUD
public interface IBossHealth
{
    int BossHP { get; }
    int BossMaxHP { get; }
    string BossName { get; }
}

// Jefes de zona de La Vuelta a España. Cada uno tiene su ataque y su momento de debilidad:
//  - El Morlaco embiste en línea recta: esquívalo y pégale cuando se estampe.
//  - La Gaviota Reina vuela y cae en picado: pégale mientras se recompone en el suelo.
//  - El Gigante de las Aspas barre a su alrededor: pégale cuando se maree.
//  - El Basajaun te persigue y lanza aludes de nieve por filas.
//  - El Sheriff de Tabernas dispara en cruz y se esconde tras cada golpe.
public class ZoneBoss : MonoBehaviour, IBossHealth
{
    public Campaign.BossKind kind;

    private int hp, maxHp;
    private float invuln;
    private bool dead;
    private bool vulnerable;          // se le puede pegar ahora mismo (nunca durante la presentación)
    private bool airborne;            // en el aire no se le puede tocar
    private bool phase2;
    private Transform visual;
    private Transform wingL, wingR, sails;
    private LimbRig rig;
    private Vector3 lastPos;
    private float walkPhase, walkAmp, squashHit;
    private Vector3 facing = Vector3.left;
    private BoxCollider col;
    private GameObject dizzy;
    private string bossName;
    private float hurtFlash;
    private readonly List<Renderer> renderers = new List<Renderer>();
    private MaterialPropertyBlock block;

    public int BossHP => hp;
    public int BossMaxHP => maxHp;
    public string BossName => bossName;
    public bool Targetable => !dead && !airborne;
    public bool IsDead => dead;

    public static ZoneBoss Spawn(Campaign.BossKind kind, Transform parent, Vector3 pos)
    {
        GameObject go = new GameObject("Jefe_" + kind);
        go.transform.SetParent(parent, true);
        go.transform.position = pos;
        ZoneBoss b = go.AddComponent<ZoneBoss>();
        b.kind = kind;
        b.Build();
        return b;
    }

    private void Build()
    {
        block = new MaterialPropertyBlock();
        col = gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.1f, 0f);
        col.size = new Vector3(0.8f, 1.2f, 0.8f);

        GameObject v = new GameObject("Modelo");
        v.transform.SetParent(transform, false);
        v.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        visual = v.transform;

        switch (kind)
        {
            case Campaign.BossKind.Morlaco:
                maxHp = 3; bossName = "EL MORLACO";
                Part(BossModels.Toro(), Vector3.zero, 1f);
                break;
            case Campaign.BossKind.Gaviota:
                maxHp = 3; bossName = "LA GAVIOTA REINA";
                Part(BossModels.GaviotaCuerpo(), Vector3.zero, 1f);
                wingL = Part(BossModels.GaviotaAla(), new Vector3(-0.3f, 0.75f, 0f), 1f).transform;
                wingR = Part(BossModels.GaviotaAla(), new Vector3(0.3f, 0.75f, 0f), 1f).transform;
                wingR.localScale = new Vector3(-1f, 1f, 1f);
                break;
            case Campaign.BossKind.Gigante:
                maxHp = 4; bossName = "EL GIGANTE DE LAS ASPAS";
                Part(VoxelModels.WindmillBody(), Vector3.zero, 1.25f).transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Part(BossModels.CaraGigante(), new Vector3(0f, 1.15f, 0.62f), 1f);
                sails = Part(VoxelModels.WindmillSails(), new Vector3(0f, 2.35f, 0.78f), 1.1f).transform;
                break;
            case Campaign.BossKind.Basajaun:
                maxHp = 5; bossName = "EL BASAJAUN";
                Part(BossModels.Basajaun(), Vector3.zero, 1f);
                break;
            case Campaign.BossKind.Sheriff:
                maxHp = 4; bossName = "EL SHERIFF DE TABERNAS";
                Part(BossModels.Sheriff(), Vector3.zero, 1f);
                break;
        }
        hp = maxHp;
        // Articulaciones: patas al trote, piernas, brazos y cabeza
        switch (kind)
        {
            case Campaign.BossKind.Morlaco: rig = LimbRig.BuildQuad(gameObject, 0.24f); break;
            case Campaign.BossKind.Gaviota: rig = LimbRig.Build(gameObject, false, 0.18f, 0.6f); break;
            case Campaign.BossKind.Basajaun: rig = LimbRig.Build(gameObject, true, 0.16f, 0.72f, false, 0.66f); break;
            case Campaign.BossKind.Sheriff: rig = LimbRig.Build(gameObject, false, 0.32f, 0.64f); break;
        }
        lastPos = transform.position;
        renderers.AddRange(GetComponentsInChildren<Renderer>());
    }

    private GameObject Part(Mesh m, Vector3 localPos, float scale)
    {
        GameObject p = VoxelLib.Spawn(m.name, m, visual, Vector3.zero, Quaternion.identity, true);
        p.transform.localPosition = localPos;
        p.transform.localRotation = Quaternion.identity;
        p.transform.localScale = Vector3.one * scale;
        return p;
    }

    void Start()
    {
        GameHUD hud = GameHUD.Create();
        if (hud != null)
        {
            hud.RegisterBoss(this);
            hud.ShowToast(Intro(), new Color(1f, 0.4f, 0.3f), 2.2f);
        }
        Face(PlayerDir());
        StartCoroutine(Brain());
    }

    private string Intro()
    {
        switch (kind)
        {
            case Campaign.BossKind.Morlaco: return "¡El Morlaco! Esquiva la embestida y pégale cuando se estampe";
            case Campaign.BossKind.Gaviota: return "¡La Gaviota Reina! Pégale cuando baje a por tu bocata";
            case Campaign.BossKind.Gigante: return "¡Un gigante! (Es un molino.) Pégale cuando se maree";
            case Campaign.BossKind.Basajaun: return "¡El Basajaun! Cuidado con los aludes";
            default: return "¡El Sheriff! Sal de la cruz antes del disparo";
        }
    }

    // ---------- Daño ----------

    // El jugador ataca la casilla del jefe
    public void OnPlayerHit(Vector3 dir)
    {
        if (dead || airborne) return;
        if (!vulnerable || invuln > 0f)
        {
            Dice(transform.position + Vector3.up * 0.8f, vulnerable ? "¡Ya va, ya va!" : "¡CLONK!", new Color(0.8f, 0.85f, 1f), 4f);
            Sfx.Play(SfxType.Land, 0.6f, 0.6f);
            FxKit.Impact(transform.position + Vector3.up * 0.3f, new Color(0.8f, 0.85f, 1f), 0.6f);
            return;
        }

        hp--;
        invuln = 1.1f;
        hurtFlash = 1f;
        squashHit = 1f;
        if (rig != null) rig.Flinch();
        GameFeel.Shake(0.22f, 0.22f);
        GameFeel.Hitstop(0.08f);
        Sfx.Play(SfxType.Smash, 0.9f, 0.8f);
        GameFeel.VoxelBurst(transform.position, ColorOf(), 12, 4f);
        FxKit.Impact(transform.position + Vector3.up * 0.3f, new Color(1f, 0.85f, 0.3f), 1.5f);

        if (hp <= 0) { Die(dir); return; }
        Dice(transform.position + Vector3.up, HitLine(), Color.white, 4.5f);
        if (!phase2 && hp <= Mathf.CeilToInt(maxHp / 2f))
        {
            phase2 = true;
            MusicDirector.SetIntensity(true);
            if (GameHUD.Instance != null) GameHUD.Instance.ShowToast(bossName + " SE CABREA", new Color(1f, 0.3f, 0.25f), 1.6f);
        }
        hitThisCycle = true;
    }

    private bool hitThisCycle;

    // Una frase cada vez: la nueva sustituye a la anterior para que no se pisen
    private GameObject frase;
    private void Dice(Vector3 pos, string texto, Color color, float size)
    {
        if (frase != null) Destroy(frase);
        frase = GameFeel.FloatingText(pos, texto, color, size);
    }

    private string HitLine()
    {
        string[] lines;
        switch (kind)
        {
            case Campaign.BossKind.Morlaco: lines = new[] { "¡MUUUU!", "¡Eso no vale!", "¡Llamo al mayoral!" }; break;
            case Campaign.BossKind.Gaviota: lines = new[] { "¡SQUAWK!", "¡Mi bocata!", "¡Me piro a Benidorm!" }; break;
            case Campaign.BossKind.Gigante: lines = new[] { "¡Ay, mis aspas!", "¡Sancho, ayuda!", "¡Que soy un gigante!" }; break;
            case Campaign.BossKind.Basajaun: lines = new[] { "¡GRRROAR!", "¡Fuera de mi monte!", "¡Mis barbas!" }; break;
            default: lines = new[] { "¡Este pueblo es pequeño!", "¡A cubierto!", "¡Me han dado!" }; break;
        }
        return lines[Random.Range(0, lines.Length)];
    }

    private Color ColorOf()
    {
        switch (kind)
        {
            case Campaign.BossKind.Morlaco: return new Color(0.15f, 0.12f, 0.12f);
            case Campaign.BossKind.Gaviota: return new Color(0.95f, 0.95f, 0.95f);
            case Campaign.BossKind.Gigante: return new Color(0.95f, 0.95f, 0.9f);
            case Campaign.BossKind.Basajaun: return new Color(0.45f, 0.3f, 0.18f);
            default: return new Color(0.6f, 0.4f, 0.2f);
        }
    }

    private void Die(Vector3 dir)
    {
        dead = true;
        StopAllCoroutines();
        ClearMarkers();
        if (dizzy != null) Destroy(dizzy);
        GameFeel.Hitstop(0.25f);
        GameFeel.Shake(0.45f, 0.6f);
        Shatter.Explode(gameObject, dir, 110, 9f, 0.13f);
        GameFeel.VoxelBurst(transform.position, new Color(1f, 0.82f, 0.15f), 18, 5f);
        Dice(transform.position + Vector3.up, "¡DERROTADO!", new Color(1f, 0.82f, 0.15f), 7f);
        Sfx.Play(SfxType.Achievement, 1f, 0.9f);
        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowToast("¡" + bossName + " DERROTADO! Cruza la puerta", new Color(1f, 0.82f, 0.15f), 2.2f);
        PlayerController player = PlayerController.Instance;
        if (player != null)
        {
            PlayerStats ps = player.GetComponent<PlayerStats>();
            if (ps != null) for (int i = 0; i < 8; i++) ps.AddCoin();
        }
        MusicDirector.SetIntensity(false);
        Destroy(gameObject);
    }

    private void HurtPlayer(string cause)
    {
        PlayerController player = PlayerController.Instance;
        if (player == null || PlayerStats.GameEnded) return;
        PlayerStats ps = player.GetComponent<PlayerStats>();
        if (ps == null || ps.IsInvincible || ps.IsDead) return;
        ps.TakeDamage(cause);
    }

    // ---------- Utilidades de casillas ----------

    private static Vector2Int Key(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));
    private static Vector3 Cell(Vector2Int k) => new Vector3(k.x, 0.5f, k.y);

    private bool Walkable(Vector3 p)
    {
        Collider[] floor = Physics.OverlapBox(new Vector3(p.x, 0f, p.z), new Vector3(0.3f, 0.1f, 0.3f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        bool hasFloor = false;
        foreach (Collider c in floor) if (c.gameObject != gameObject) { hasFloor = true; break; }
        if (!hasFloor) return false;
        Collider[] objs = Physics.OverlapBox(new Vector3(p.x, 1f, p.z), new Vector3(0.35f, 0.35f, 0.35f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (Collider c in objs)
            if (c.gameObject != gameObject && !c.transform.IsChildOf(transform) && c.GetComponent<PlayerController>() == null) return false;
        return true;
    }

    private Vector3 PlayerPos()
    {
        PlayerController p = PlayerController.Instance;
        return p != null ? p.transform.position : transform.position;
    }

    private Vector3 PlayerDir()
    {
        Vector3 d = PlayerPos() - transform.position;
        d.y = 0f;
        return d.sqrMagnitude < 0.01f ? facing : d.normalized;
    }

    private bool PlayerIn(HashSet<Vector2Int> cells)
    {
        PlayerController p = PlayerController.Instance;
        if (p == null) return false;
        return cells.Contains(Key(p.transform.position)) && cells.Contains(Key(p.targetPosition));
    }

    private void Face(Vector3 d)
    {
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) return;
        facing = d.normalized;
    }

    private readonly List<DangerMarker> markers = new List<DangerMarker>();

    private HashSet<Vector2Int> Mark(IEnumerable<Vector2Int> cells)
    {
        HashSet<Vector2Int> set = new HashSet<Vector2Int>(cells);
        Transform parent = MapGenerator.Instance != null ? MapGenerator.Instance.transform : null;
        foreach (Vector2Int k in set)
        {
            DangerMarker m = DangerMarker.Create(parent, new Vector3(k.x, 0f, k.y));
            m.Set(0.85f, true, true);
            markers.Add(m);
        }
        return set;
    }

    private void ClearMarkers()
    {
        foreach (DangerMarker m in markers) if (m != null) Destroy(m.gameObject);
        markers.Clear();
    }

    // Avanza una casilla hacia el jugador (o huyendo de él)
    private IEnumerator Step(bool flee, float speed)
    {
        Vector3 diff = PlayerPos() - transform.position;
        if (flee) diff = -diff;
        Vector3 a = Mathf.Abs(diff.x) > Mathf.Abs(diff.z) ? new Vector3(Mathf.Sign(diff.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(diff.z));
        Vector3 b = Mathf.Abs(diff.x) > Mathf.Abs(diff.z) ? new Vector3(0f, 0f, Mathf.Sign(diff.z == 0f ? 1f : diff.z)) : new Vector3(Mathf.Sign(diff.x == 0f ? 1f : diff.x), 0f, 0f);
        Vector3 dir = Walkable(transform.position + a) ? a : Walkable(transform.position + b) ? b : Vector3.zero;
        if (dir == Vector3.zero) { yield return new WaitForSeconds(0.2f); yield break; }
        yield return Avanza(dir, flee, speed);
    }

    private IEnumerator Avanza(Vector3 dir, bool flee, float speed)
    {
        Face(dir);
        Vector3 from = transform.position;
        Vector3 to = from + dir;
        // Si Torrento le pega a medio paso, retrocede en vez de aplastarlo igualmente
        while ((transform.position - Cell(Key(to))).sqrMagnitude > 0.0001f)
        {
            if (!flee && hitThisCycle) { yield return MoveTo(from, speed * 1.5f); yield break; }
            transform.position = Vector3.MoveTowards(transform.position, Cell(Key(to)), speed * Time.deltaTime);
            yield return null;
        }
    }

    private IEnumerator MoveTo(Vector3 target, float speed)
    {
        target = new Vector3(Mathf.Round(target.x), transform.position.y, Mathf.Round(target.z));
        while ((transform.position - target).sqrMagnitude > 0.0001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            yield return null;
        }
    }

    private void ShowDizzy(bool on)
    {
        if (on && dizzy == null)
        {
            dizzy = new GameObject("Mareo");
            dizzy.transform.SetParent(transform, false);
            dizzy.transform.localPosition = Vector3.up * (kind == Campaign.BossKind.Gigante ? 3.4f : 1.6f);
            for (int i = 0; i < 3; i++)
            {
                GameObject s = VoxelLib.Spawn("Estrella", BossModels.Estrellita(), dizzy.transform, Vector3.zero, Quaternion.identity, false);
                float a = i * Mathf.PI * 2f / 3f;
                s.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
            }
        }
        else if (!on && dizzy != null)
        {
            Destroy(dizzy);
            dizzy = null;
        }
    }

    // ---------- Cerebro ----------

    private IEnumerator Brain()
    {
        while (MapGenerator.InputLocked) yield return null;
        yield return new WaitForSeconds(1.2f);
        switch (kind)
        {
            case Campaign.BossKind.Morlaco: yield return MorlacoLoop(); break;
            case Campaign.BossKind.Gaviota: yield return GaviotaLoop(); break;
            case Campaign.BossKind.Gigante: yield return GiganteLoop(); break;
            case Campaign.BossKind.Basajaun: yield return BasajaunLoop(); break;
            default: yield return SheriffLoop(); break;
        }
    }

    // ===== El Morlaco: se alinea, rasca la pata y embiste =====
    private IEnumerator MorlacoLoop()
    {
        while (!dead)
        {
            vulnerable = false;
            // Alinearse con Torrento en fila o columna
            float t = 0f;
            Vector3 dir = Vector3.zero;
            while (t < 3f)
            {
                Vector3 d = PlayerPos() - transform.position;
                if (Mathf.Abs(d.x) < 0.5f && Mathf.Abs(d.z) > 0.5f) { dir = new Vector3(0f, 0f, Mathf.Sign(d.z)); break; }
                if (Mathf.Abs(d.z) < 0.5f && Mathf.Abs(d.x) > 0.5f) { dir = new Vector3(Mathf.Sign(d.x), 0f, 0f); break; }
                // Se mueve por el eje más corto para alinearse
                Vector3 step = Mathf.Abs(d.x) < Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z));
                if (Walkable(transform.position + step)) { Face(step); yield return MoveTo(transform.position + step, 4f); }
                else yield return Step(false, 4f);
                yield return new WaitForSeconds(phase2 ? 0.12f : 0.25f);
                t += 0.5f;
            }
            if (dir == Vector3.zero) dir = PlayerDir().x != 0f && Mathf.Abs(PlayerDir().x) > Mathf.Abs(PlayerDir().z) ? new Vector3(Mathf.Sign(PlayerDir().x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(PlayerDir().z));

            int charges = phase2 ? 2 : 1;
            for (int c = 0; c < charges && !dead; c++)
            {
                if (c > 0)
                {
                    Vector3 d = PlayerPos() - transform.position;
                    dir = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z));
                }
                Face(dir);
                // Camino hasta el primer obstáculo
                List<Vector2Int> path = new List<Vector2Int>();
                Vector3 p = transform.position;
                for (int i = 0; i < 20; i++)
                {
                    p += dir;
                    if (!Walkable(p)) break;
                    path.Add(Key(p));
                }
                if (path.Count == 0) break;

                Mark(path);
                Dice(transform.position + Vector3.up * 1.2f, "¡Rasca la pata!", new Color(1f, 0.5f, 0.3f), 4f);
                if (rig != null) rig.SetCharging(true);
                float warn = phase2 ? 0.6f : 0.95f;
                for (float w = 0f; w < warn; w += Time.deltaTime)
                {
                    if (dead) yield break;
                    visual.localPosition = new Vector3(Mathf.Sin(w * 60f) * 0.04f, -0.5f, 0f);
                    if (Random.value < 0.2f) GameFeel.Dust(transform.position - Vector3.up * 0.45f - dir * 0.4f, new Color(0.75f, 0.65f, 0.5f), 1);
                    yield return null;
                }
                visual.localPosition = new Vector3(0f, -0.5f, 0f);
                ClearMarkers();

                // ¡Embestida!
                Sfx.Play(SfxType.Whoosh, 0.9f, 0.7f);
                bool hit = false;
                Vector3 end = Cell(path[path.Count - 1]);
                while ((transform.position - end).sqrMagnitude > 0.0001f && !dead)
                {
                    transform.position = Vector3.MoveTowards(transform.position, end, 11f * Time.deltaTime);
                    if (!hit && Key(PlayerPos()) == Key(transform.position))
                    {
                        hit = true;
                        HurtPlayer("empitonado por el Morlaco");
                        // Se frena en la casilla anterior: no se queda encima de Torrento
                        Vector3 back = Cell(Key(PlayerPos() - dir));
                        while ((transform.position - back).sqrMagnitude > 0.0001f) { transform.position = Vector3.MoveTowards(transform.position, back, 8f * Time.deltaTime); yield return null; }
                        break;
                    }
                    if (Random.value < 0.3f) GameFeel.Dust(transform.position - Vector3.up * 0.45f, new Color(0.75f, 0.65f, 0.5f), 1);
                    yield return null;
                }
            }

            // Se estampa: aturdido y vulnerable
            if (rig != null) rig.SetCharging(false);
            GameFeel.Shake(0.3f, 0.25f);
            Sfx.Play(SfxType.Smash, 0.8f, 0.5f);
            Dice(transform.position + Vector3.up * 1.2f, "¡PUM!", Color.white, 5f);
            vulnerable = true;
            hitThisCycle = false;
            ShowDizzy(true);
            for (float s = 0f; s < (phase2 ? 1.8f : 2.4f) && !hitThisCycle; s += Time.deltaTime) yield return null;
            ShowDizzy(false);
            vulnerable = false;
            yield return new WaitForSeconds(0.4f);
        }
    }

    // ===== La Gaviota Reina: vuela, marca y cae en picado =====
    private IEnumerator GaviotaLoop()
    {
        Vector3 home = transform.position;
        while (!dead)
        {
            // Despega
            airborne = true;
            vulnerable = false;
            col.enabled = false;
            Sfx.Play(SfxType.Flap, 0.7f, 0.8f);
            float fly = phase2 ? 1.6f : 2.4f;
            for (float t = 0f; t < fly; t += Time.deltaTime)
            {
                if (dead) yield break;
                Vector3 target = PlayerPos() + new Vector3(Mathf.Cos(t * 2f) * 2f, 0f, Mathf.Sin(t * 2f) * 2f);
                Vector3 pos = Vector3.Lerp(transform.position, new Vector3(target.x, 0.5f, target.z), Time.deltaTime * 2f);
                transform.position = pos;
                visual.localPosition = Vector3.Lerp(visual.localPosition, new Vector3(0f, 2.6f, 0f), Time.deltaTime * 4f);
                Face(PlayerDir());
                yield return null;
            }

            // Elige casilla(s)
            List<Vector2Int> targets = new List<Vector2Int> { Key(PlayerPos()) };
            if (phase2)
            {
                Vector2Int extra = targets[0] + new Vector2Int(Random.value < 0.5f ? 1 : -1, 0);
                if (Walkable(Cell(extra))) targets.Add(extra);
            }
            Vector2Int landing = targets[0];
            if (!Walkable(Cell(landing))) landing = Key(home);
            HashSet<Vector2Int> zone = Mark(targets);
            GameFeel.FloatingText(PlayerPos() + Vector3.up * 1.4f, "¡SQUAAAWK!", Color.white, 4.5f);
            float warn = phase2 ? 0.75f : 1.05f;
            Vector3 above = Cell(landing);
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(transform.position, above, Time.deltaTime * 8f);
                yield return null;
            }
            transform.position = above;

            // ¡Picado!
            Sfx.Play(SfxType.Whoosh, 0.9f, 1.3f);
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                visual.localPosition = new Vector3(0f, Mathf.Lerp(2.6f, -0.5f, t / 0.2f), 0f);
                yield return null;
            }
            visual.localPosition = new Vector3(0f, -0.5f, 0f);
            ClearMarkers();
            GameFeel.Shake(0.2f, 0.15f);
            GameFeel.Dust(transform.position - Vector3.up * 0.45f, new Color(0.95f, 0.9f, 0.8f), 6);
            if (PlayerIn(zone))
            {
                HurtPlayer("picoteado por la Gaviota Reina");
                PlayerController pc = PlayerController.Instance;
                if (pc != null) pc.GetComponent<PlayerStats>().StealCoin();
            }
            // Si ha caído encima de Torrento, se aparta de un saltito a una casilla libre
            if (Key(PlayerPos()) == Key(transform.position))
            {
                Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
                foreach (Vector3 dd in dirs)
                    if (Walkable(transform.position + dd)) { yield return MoveTo(Cell(Key(transform.position + dd)), 6f); break; }
            }

            // En el suelo, aturdida
            airborne = false;
            col.enabled = true;
            vulnerable = true;
            hitThisCycle = false;
            ShowDizzy(true);
            for (float s = 0f; s < (phase2 ? 1.6f : 2.1f) && !hitThisCycle; s += Time.deltaTime) yield return null;
            ShowDizzy(false);
        }
    }

    // ===== El Gigante de las Aspas: barre en cruz y en aspa, y se marea =====
    private IEnumerator GiganteLoop()
    {
        bool diagonal = false;
        int cycle = 0;
        while (!dead)
        {
            vulnerable = false;
            int len = phase2 ? 4 : 3;
            List<Vector2Int> cells = new List<Vector2Int>();
            Vector2Int c0 = Key(transform.position);
            Vector2Int[] dirs = diagonal
                ? new[] { new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) }
                : new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            foreach (Vector2Int d in dirs)
                for (int i = 1; i <= len; i++) cells.Add(c0 + d * i);

            HashSet<Vector2Int> zone = Mark(cells);
            float warn = phase2 ? 0.65f : 0.95f;
            float from = sails != null ? sails.localEulerAngles.z : 0f;
            float to = from + 45f;
            for (float t = 0f; t < warn; t += Time.deltaTime)
            {
                if (sails != null) sails.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(from, to, t / warn));
                yield return null;
            }
            ClearMarkers();
            Sfx.Play(SfxType.Whoosh, 0.8f, 0.6f);
            GameFeel.Shake(0.08f, 0.12f);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                if (PlayerIn(zone)) { HurtPlayer("barrido por el Gigante de las Aspas"); break; }
                yield return null;
            }
            diagonal = !diagonal;
            cycle++;

            if (cycle % (phase2 ? 5 : 4) == 0)
            {
                // Se marea de tanto girar
                Dice(transform.position + Vector3.up * 3f, "¡Me mareo!", new Color(1f, 0.9f, 0.4f), 5f);
                vulnerable = true;
                hitThisCycle = false;
                ShowDizzy(true);
                for (float s = 0f; s < 2.8f && !hitThisCycle; s += Time.deltaTime)
                {
                    if (sails != null) sails.Rotate(0f, 0f, -Time.deltaTime * 20f, Space.Self);
                    yield return null;
                }
                ShowDizzy(false);
                vulnerable = false;
            }
            else
            {
                yield return new WaitForSeconds(phase2 ? 0.1f : 0.25f);
                // Si Torrento se queda lejos, el molino echa a andar hacia él: no vale esperar sentado
                Vector3 far = PlayerPos() - transform.position;
                if (Mathf.Abs(far.x) + Mathf.Abs(far.z) > 3.5f)
                {
                    GameFeel.Dust(transform.position - Vector3.up * 0.45f, new Color(0.85f, 0.75f, 0.55f), 3);
                    yield return Step(false, 3f);
                    Sfx.Play(SfxType.Land, 0.6f, 0.5f);
                }
            }
        }
    }

    // ===== El Basajaun: persigue y lanza aludes =====
    private IEnumerator BasajaunLoop()
    {
        float attack = 3f;
        while (!dead)
        {
            vulnerable = true;
            if (hitThisCycle)
            {
                // Tocado: huye y responde con un alud. Hasta que pasa no se le puede volver a pegar
                hitThisCycle = false;
                vulnerable = false;
                for (int i = 0; i < 4 && !dead; i++) yield return Step(true, 6f);
                yield return Alud();
                attack = phase2 ? 2.4f : 3.4f;
                continue;
            }
            Vector2Int gap = Key(PlayerPos()) - Key(transform.position);
            if (Mathf.Abs(gap.x) + Mathf.Abs(gap.y) == 1)
            {
                // A un paso de Torrento: avisa antes de echársele encima (hay tiempo de pegarle o apartarse)
                Vector3 dir = new Vector3(gap.x, 0f, gap.y);
                Face(dir);
                Mark(new[] { Key(PlayerPos()) });
                float warn = phase2 ? 0.45f : 0.6f;
                for (float w = 0f; w < warn && !hitThisCycle; w += Time.deltaTime)
                {
                    visual.localPosition = new Vector3(Mathf.Sin(w * 50f) * 0.03f, -0.5f, -0.15f * Mathf.Clamp01(w / warn));
                    yield return null;
                }
                visual.localPosition = new Vector3(0f, -0.5f, 0f);
                ClearMarkers();
                if (hitThisCycle) continue;
                if (Walkable(transform.position + dir)) yield return Avanza(dir, false, phase2 ? 5.5f : 4.5f);
            }
            else yield return Step(false, phase2 ? 4.2f : 3.2f);
            if (hitThisCycle) continue;
            if (Key(PlayerPos()) == Key(transform.position)) { HurtPlayer("aplastado por el Basajaun"); hitThisCycle = true; continue; }
            yield return new WaitForSeconds(phase2 ? 0.2f : 0.35f);
            attack -= 0.6f;
            if (attack > 0f) continue;
            yield return Alud();
            attack = phase2 ? 2.4f : 3.4f;
        }
    }

    // ¡Alud! Bolas de nieve que barren filas enteras
    private readonly List<Transform> balls = new List<Transform>();
    private IEnumerator Alud()
    {
        List<int> rows = new List<int> { Mathf.RoundToInt(PlayerPos().x) };
        if (phase2) rows.Add(rows[0] + (Random.value < 0.5f ? 2 : -2));
        List<Vector2Int> cells = new List<Vector2Int>();
        foreach (int x in rows)
            for (int z = -8; z <= 8; z++)
                if (Walkable(new Vector3(x, 0.5f, z)) || Key(PlayerPos()) == new Vector2Int(x, z)) cells.Add(new Vector2Int(x, z));
        HashSet<Vector2Int> zone = Mark(cells);
        Dice(transform.position + Vector3.up * 1.6f, "¡ALUD!", new Color(0.8f, 0.95f, 1f), 5f);
        yield return new WaitForSeconds(phase2 ? 0.8f : 1.1f);
        ClearMarkers();

        // Las bolas ruedan
        Transform parent = MapGenerator.Instance != null ? MapGenerator.Instance.transform : null;
        balls.Clear();
        foreach (int x in rows)
        {
            GameObject b = VoxelLib.Spawn("BolaNieve", BossModels.BolaNieve(), parent, new Vector3(x, 0.45f, 8f), Quaternion.identity, true);
            balls.Add(b.transform);
        }
        Sfx.Play(SfxType.Thunder, 0.5f, 1.8f);
        if (rig != null) rig.Cheer();   // ruge con los brazos en alto
        bool hurt = false;
        for (float t = 0f; t < 1.1f; t += Time.deltaTime)
        {
            float z = Mathf.Lerp(8f, -8f, t / 1.1f);
            foreach (Transform b in balls)
            {
                b.position = new Vector3(b.position.x, 0.45f, z);
                b.Rotate(-600f * Time.deltaTime, 0f, 0f, Space.World);
                if (!hurt && Key(PlayerPos()) == Key(b.position) && zone.Contains(Key(PlayerPos()))) { hurt = true; HurtPlayer("sepultado por un alud"); }
            }
            yield return null;
        }
        foreach (Transform b in balls)
        {
            if (b == null) continue;
            GameFeel.VoxelBurst(b.position, Color.white, 10, 3f);
            Destroy(b.gameObject);
        }
        balls.Clear();
    }

    // ===== El Sheriff: dispara en cruz y se esconde =====
    private IEnumerator SheriffLoop()
    {
        int shots = 0;
        while (!dead)
        {
            vulnerable = true;
            float wait = phase2 ? 1.4f : 2.1f;
            for (float t = 0f; t < wait && !hitThisCycle; t += Time.deltaTime) { Face(PlayerDir()); yield return null; }

            if (hitThisCycle || shots >= 3)
            {
                hitThisCycle = false;
                shots = 0;
                yield return Teleport();
                continue;
            }

            int bursts = phase2 ? 2 : 1;
            for (int b = 0; b < bursts && !dead; b++)
            {
                Vector2Int pc = Key(PlayerPos());
                List<Vector2Int> cells = new List<Vector2Int>();
                for (int i = -8; i <= 8; i++)
                {
                    cells.Add(new Vector2Int(pc.x + i, pc.y));
                    cells.Add(new Vector2Int(pc.x, pc.y + i));
                }
                HashSet<Vector2Int> zone = Mark(cells);
                Dice(transform.position + Vector3.up * 1.4f, "¡Desenfunda, forastero!", new Color(1f, 0.85f, 0.4f), 4f);
                yield return new WaitForSeconds(phase2 ? 0.7f : 1.0f);
                ClearMarkers();
                Sfx.Play(SfxType.Smash, 1f, 1.8f);
                if (rig != null) rig.Strike(facing);
                squashHit = 0.5f;
                GameFeel.Shake(0.12f, 0.12f);
                GameFeel.FloatingText(new Vector3(pc.x, 1.2f, pc.y), "¡BANG!", new Color(1f, 0.6f, 0.2f), 6f);
                GameFeel.VoxelBurst(transform.position + Vector3.up * 0.6f + facing * 0.5f, new Color(1f, 0.8f, 0.3f), 6, 3f);
                if (PlayerIn(zone)) HurtPlayer("acribillado por el Sheriff de Tabernas");
                shots++;
                yield return new WaitForSeconds(0.25f);
            }
        }
    }

    private IEnumerator Teleport()
    {
        vulnerable = false;
        GameFeel.VoxelBurst(transform.position, new Color(0.85f, 0.65f, 0.4f), 14, 3f);
        Sfx.Play(SfxType.Whoosh, 0.7f, 1.1f);
        visual.gameObject.SetActive(false);
        col.enabled = false;
        yield return new WaitForSeconds(0.6f);
        // Busca una casilla lejos de Torrento
        Vector3 best = transform.position;
        float bestD = -1f;
        for (int i = 0; i < 30; i++)
        {
            Vector3 c = new Vector3(Mathf.Round(transform.position.x + Random.Range(-5, 6)), 0.5f, Mathf.Round(Random.Range(-4, 5)));
            if (!Walkable(c)) continue;
            float d = (c - PlayerPos()).sqrMagnitude;
            if (d > bestD) { bestD = d; best = c; }
        }
        transform.position = best;
        visual.gameObject.SetActive(true);
        col.enabled = true;
        GameFeel.VoxelBurst(transform.position, new Color(0.85f, 0.65f, 0.4f), 14, 3f);
        Dice(transform.position + Vector3.up * 1.4f, "¡Aquí, forastero!", Color.white, 4f);
    }

    // ---------- Animación ----------

    void Update()
    {
        if (dead) return;
        float dt = Time.deltaTime;
        invuln = Mathf.Max(0f, invuln - dt);

        // Mira hacia donde toca
        if (facing.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(facing), dt * 10f);

        // Respiración / aleteo
        float t = Time.time;
        // Al andar: contoneo y saltito (el Gigante, que no tiene piernas, se bambolea entero)
        Vector3 dp = transform.position - lastPos; dp.y = 0f;
        lastPos = transform.position;
        bool walking = dt > 0f && dp.magnitude / dt > 0.2f && dp.magnitude < 0.9f;
        if (walking) walkPhase += dp.magnitude * Mathf.PI;
        walkAmp = Mathf.MoveTowards(walkAmp, walking ? 1f : 0f, dt * (walking ? 8f : 4f));
        squashHit = Mathf.MoveTowards(squashHit, 0f, dt * 2.5f);
        float wobble = kind == Campaign.BossKind.Gigante ? 7f : 3f;
        visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(walkPhase) * wobble * walkAmp + Mathf.Sin(squashHit * 25f) * squashHit * 6f);
        if (kind != Campaign.BossKind.Gaviota || !airborne)
        {
            float b = 1f + Mathf.Sin(t * 3f) * 0.03f + Mathf.Abs(Mathf.Sin(walkPhase)) * 0.05f * walkAmp
                      - Mathf.Sin(Mathf.Clamp01(1f - squashHit) * Mathf.PI) * 0.18f * (squashHit > 0f ? 1f : 0f);
            visual.localScale = new Vector3(1f / Mathf.Sqrt(b), b, 1f / Mathf.Sqrt(b));
        }
        if (wingL != null)
        {
            float flap = airborne ? Mathf.Sin(t * 16f) * 50f : -15f + Mathf.Sin(t * 2f) * 5f;
            wingL.localRotation = Quaternion.Euler(0f, 0f, flap);
            wingR.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
        if (dizzy != null) dizzy.transform.Rotate(0f, 240f * dt, 0f);

        // Destello al recibir golpe y parpadeo de invulnerable
        hurtFlash = Mathf.MoveTowards(hurtFlash, 0f, dt * 3f);
        Color c = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), hurtFlash);
        if (vulnerable && invuln <= 0f && kind != Campaign.BossKind.Sheriff)
            c = Color.Lerp(c, new Color(1f, 1f, 0.6f), 0.35f + 0.25f * Mathf.Sin(t * 10f));
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
            if (invuln > 0f && hurtFlash <= 0f) r.enabled = Mathf.Repeat(t * 12f, 1f) > 0.3f;
            else if (!r.enabled) r.enabled = true;
        }

        // Si Torrento se le echa encima mientras no está aturdido, le hace daño (salvo el Gigante y el Sheriff)
        if (!airborne && !vulnerable && (kind == Campaign.BossKind.Morlaco))
        {
            if (Key(PlayerPos()) == Key(transform.position)) HurtPlayer("empitonado por el Morlaco");
        }
    }

    void OnDestroy()
    {
        ClearMarkers();
        // Si cae a mitad de un alud, las bolas no se quedan congeladas en la sala
        foreach (Transform b in balls) if (b != null) Destroy(b.gameObject);
    }
}

// Modelos voxel de los jefes (mirando hacia +Z)
public static class BossModels
{
    private static Color C(string h) => VoxelLib.Hex(h);

    public static Mesh Toro() => VoxelLib.Cached("boss_toro", () =>
    {
        VoxelModel v = new VoxelModel();
        Color black = C("#1E1A1A"), dark = C("#2C2626"), horn = C("#F1E6C8"), tip = C("#3A3030"), red = C("#D4202C"), eye = C("#FF3B2F"), nose = C("#5A4A48");
        // Cuerpo
        for (int z = 0; z < 16; z++)
            for (int y = 4; y < 13; y++)
                for (int x = -5; x <= 5; x++)
                {
                    float ry = (y - 8.5f) / 4.6f, rx = x / 5.6f;
                    if (rx * rx + ry * ry > 1f) continue;
                    v.Set(x, y, z, (x + y + z) % 5 == 0 ? dark : black);
                }
        // Morrillo (joroba)
        v.Sphere(0, 12, 11, 3.6f, black);
        // Patas
        foreach (int px in new[] { -3, 3 })
            foreach (int pz in new[] { 2, 12 })
            {
                v.Box(px - 1, 0, pz - 1, px + 1, 4, pz + 1, black);
                v.Box(px - 1, 0, pz - 1, px + 1, 0, pz + 1, C("#3A2A20"));
            }
        // Cabeza
        v.Box(-3, 7, 16, 3, 12, 21, black);
        v.Box(-2, 6, 20, 2, 9, 23, nose);
        v.Set(-1, 8, 24, C("#1A1010")); v.Set(1, 8, 24, C("#1A1010"));
        v.Set(-3, 11, 21, VoxelModel.Glow(eye)); v.Set(3, 11, 21, VoxelModel.Glow(eye));
        // Cuernos
        for (int i = 0; i < 6; i++)
        {
            Color hc = i >= 5 ? tip : horn;
            v.Set(-4 - i, 12 + i / 2, 18 + i / 3, hc);
            v.Set(4 + i, 12 + i / 2, 18 + i / 3, hc);
        }
        // Pañuelo rojo de San Fermín al cuello
        for (int x = -4; x <= 4; x++) v.Set(x, 8, 15, red);
        v.Box(-1, 5, 15, 1, 7, 15, red);
        // Cola
        v.Line(new Vector3(0, 10, 0), new Vector3(0, 4, -2), black);
        v.Set(0, 4, -3, dark);
        return v.ToMesh(0.075f);
    });

    public static Mesh GaviotaCuerpo() => VoxelLib.Cached("boss_gaviota", () =>
    {
        VoxelModel v = new VoxelModel();
        Color white = C("#F4F4F2"), grey = C("#B8BCC4"), beak = C("#FFC21A"), spot = C("#E3122B"), leg = C("#F2A93B"), gold = C("#FFC400");
        for (int z = 0; z < 14; z++)
            for (int y = 3; y < 12; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float rz = (z - 7f) / 7f, ry = (y - 7.5f) / 4.5f, rx = x / 4.4f;
                    if (rx * rx + ry * ry + rz * rz > 1f) continue;
                    v.Set(x, y, z, y > 9 && z < 9 ? grey : white);
                }
        v.Sphere(0, 12, 12, 3.2f, white);
        v.Box(-1, 11, 15, 1, 12, 18, beak);
        v.Set(0, 11, 18, spot);
        v.Set(-2, 13, 14, C("#111111")); v.Set(2, 13, 14, C("#111111"));
        v.Box(-2, 15, 12, -2, 15, 12, C("#111111"));
        // Ceja de mala uva
        v.Box(-3, 14, 14, -1, 14, 14, C("#555555")); v.Box(1, 14, 14, 3, 14, 14, C("#555555"));
        // Corona
        v.Box(-2, 15, 10, 2, 15, 13, gold);
        v.Set(-2, 16, 10, gold); v.Set(2, 16, 10, gold); v.Set(0, 16, 13, gold); v.Set(-2, 16, 13, gold); v.Set(2, 16, 13, gold);
        v.Set(0, 17, 13, VoxelModel.Glow(C("#E3122B")));
        // Cola
        v.Box(-2, 6, -2, 2, 8, 0, grey);
        // Patas
        v.Box(-2, 0, 6, -2, 3, 6, leg); v.Box(2, 0, 6, 2, 3, 6, leg);
        v.Box(-3, 0, 6, -1, 0, 8, leg); v.Box(1, 0, 6, 3, 0, 8, leg);
        return v.ToMesh(0.08f);
    });

    public static Mesh GaviotaAla() => VoxelLib.Cached("boss_gaviota_ala", () =>
    {
        VoxelModel v = new VoxelModel();
        Color grey = C("#B8BCC4"), tip = C("#2A2A2E");
        for (int x = 0; x < 14; x++)
            for (int z = 0; z < 8 - x / 3; z++)
                v.Set(-x, 0, z + x / 4, x > 10 ? tip : grey);
        Mesh m = v.ToMesh(0.08f);
        return m;
    });

    public static Mesh CaraGigante() => VoxelLib.Cached("boss_cara_gigante", () =>
    {
        VoxelModel v = new VoxelModel();
        Color eye = C("#FFFFFF"), pupil = C("#111111"), brow = C("#3A2A1A"), mouth = C("#5A1010");
        v.Box(-4, 4, 0, -2, 6, 0, eye); v.Box(2, 4, 0, 4, 6, 0, eye);
        v.Set(-3, 5, 1, pupil); v.Set(3, 5, 1, pupil);
        v.Box(-5, 7, 0, -2, 7, 0, brow); v.Box(2, 7, 0, 5, 7, 0, brow);
        v.Set(-5, 8, 0, brow); v.Set(5, 8, 0, brow);
        v.Box(-3, 0, 0, 3, 1, 0, mouth);
        v.Set(-4, 2, 0, mouth); v.Set(4, 2, 0, mouth);
        // Bigote quijotesco
        v.Box(-5, 2, 1, -1, 2, 1, brow); v.Box(1, 2, 1, 5, 2, 1, brow);
        return v.ToMesh(0.1f);
    });

    public static Mesh Basajaun() => VoxelLib.Cached("boss_basajaun", () =>
    {
        VoxelModel v = new VoxelModel();
        Color fur = C("#6B4A2B"), fur2 = C("#7E5A36"), skin = C("#C9A27E"), beard = C("#D9D2C2"), eye = C("#FFE066"), wood = C("#5C3B22"), leaf = C("#3E8E3B");
        // Cuerpo peludo
        for (int y = 2; y < 18; y++)
            for (int x = -5; x <= 5; x++)
                for (int z = -4; z <= 4; z++)
                {
                    float ry = (y - 9f) / 9.5f, rx = x / 5.5f, rz = z / 4.5f;
                    if (rx * rx + ry * ry + rz * rz > 1f) continue;
                    v.Set(x, y + 2, z, (x * 3 + y * 7 + z) % 4 == 0 ? fur2 : fur);
                }
        // Piernas
        v.Box(-4, 0, -2, -2, 3, 1, fur); v.Box(2, 0, -2, 4, 3, 1, fur);
        // Cabeza
        v.Sphere(0, 21, 0, 3.8f, fur);
        v.Box(-2, 19, 3, 2, 22, 4, skin);
        v.Set(-1, 21, 5, VoxelModel.Glow(eye)); v.Set(1, 21, 5, VoxelModel.Glow(eye));
        // Barba larguísima
        for (int y = 9; y < 20; y++)
            for (int x = -2 + (19 - y) / 5; x <= 2 - (19 - y) / 5; x++) v.Set(x, y, 5, beard);
        // Brazos
        v.Box(-8, 9, -1, -6, 17, 1, fur); v.Box(6, 9, -1, 8, 17, 1, fur);
        // Cayado con ramitas
        // (lo lleva en la mano: va con el brazo)
        v.Box(8, 5, 3, 8, 15, 3, wood);
        v.Set(9, 15, 3, leaf); v.Set(7, 16, 3, leaf); v.Set(9, 16, 3, leaf); v.Set(8, 17, 3, leaf);
        return v.ToMesh(0.075f);
    });

    public static Mesh Sheriff() => VoxelLib.Cached("boss_sheriff", () =>
    {
        VoxelModel v = new VoxelModel();
        Color poncho = C("#B5552F"), poncho2 = C("#E8C07A"), jeans = C("#2E4A7A"), boots = C("#4A2C18"), skin = C("#D9A574"), hat = C("#8A5A2B"), band = C("#2A1A10"), stache = C("#2A1A10"), star = C("#FFC400"), gun = C("#5A5A62");
        v.Box(-2, 0, -1, -1, 1, 1, boots); v.Box(1, 0, -1, 2, 1, 1, boots);
        v.Box(-2, 2, -1, -1, 7, 1, jeans); v.Box(1, 2, -1, 2, 7, 1, jeans);
        // Poncho
        for (int y = 8; y < 16; y++)
        {
            int w = 2 + (16 - y) / 2;
            for (int x = -w; x <= w; x++)
                for (int z = -2; z <= 2; z++)
                    v.Set(x, y, z, (y % 3 == 0) ? poncho2 : poncho);
        }
        v.Set(-2, 13, 3, VoxelModel.Glow(star));
        // Cabeza
        v.Box(-2, 16, -2, 2, 20, 2, skin);
        v.Set(-1, 18, 3, C("#111111")); v.Set(1, 18, 3, C("#111111"));
        v.Box(-2, 17, 3, 2, 17, 3, stache); v.Set(-3, 16, 3, stache); v.Set(3, 16, 3, stache);
        // Sombrero de ala ancha
        v.CylinderY(0, 21, 0, 5.5f, 1, hat);
        v.Box(-2, 22, -2, 2, 24, 2, hat);
        v.Box(-2, 22, -2, 2, 22, 2, band);
        // Revólver
        v.Box(4, 9, 0, 4, 11, 0, C("#3A2A1A"));
        v.Box(4, 11, 0, 4, 11, 3, gun);
        return v.ToMesh(0.075f);
    });

    public static Mesh BolaNieve() => VoxelLib.Cached("boss_bola_nieve", () =>
    {
        VoxelModel v = new VoxelModel();
        v.Sphere(0, 0, 0, 5f, C("#F4FAFF"));
        v.Paint(-5, -5, -5, 5, -2, 5, C("#DCEBF7"));
        return v.ToMesh(0.09f, true);
    });

    public static Mesh Estrellita() => VoxelLib.Cached("boss_estrellita", () =>
    {
        VoxelModel v = new VoxelModel();
        Color g = VoxelModel.Glow(C("#FFE14A"));
        v.Set(1, 0, 0, g); v.Set(0, 1, 0, g); v.Set(1, 1, 0, g); v.Set(2, 1, 0, g); v.Set(1, 2, 0, g);
        return v.ToMesh(0.06f, true);
    });
}
