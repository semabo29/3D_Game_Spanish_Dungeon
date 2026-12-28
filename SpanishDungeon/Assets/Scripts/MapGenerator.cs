using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class MapGenerator : MonoBehaviour
{
    public static MapGenerator Instance { get; private set; }

    // Bloquea el control mientras la sala se está montando
    public static bool InputLocked { get; private set; }

    public RoomLayout Layout { get; private set; }

    [Header("Archivos de Mapas (.txt)")]
    [Tooltip("Arrastra aquí tus archivos txt en orden (Sala 1 a 10)")]
    [SerializeField] private TextAsset[] mapFiles;

    [Header("Prefabs de Estructura")]
    [SerializeField] private GameObject tilePrefab;
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject doorPrefab;
    [SerializeField] private GameObject exitTriggerPrefab;
    [SerializeField] private GameObject coinPrefab;

    [Header("Prefabs de Enemigos")]
    [SerializeField] private GameObject enemy1Prefab; 
    [SerializeField] private GameObject enemy2Prefab; 
    [SerializeField] private GameObject enemy3Prefab; 
    [SerializeField] private GameObject bossPrefab;   

    [Header("Prefabs de Trampas")]
    [SerializeField] private GameObject trap1Prefab; 
    [SerializeField] private GameObject trap2Prefab; 
    [SerializeField] private GameObject trap3Prefab; 

    [Header("Prefabs de Decoración")]
    [SerializeField] private GameObject[] decorPrefabs; 

    [Header("Configuración del Suelo (Caída)")]
    [SerializeField] private float timeBeforeFalling = 3f;
    [SerializeField] private float fallSpeed = 1.5f;
    [Tooltip("Segundos que tiembla una fila antes de caer (aviso al jugador)")]
    [SerializeField] private float crumbleWarningTime = 0.6f;

    [Header("Depuración")]
    [Tooltip("Permite saltar de sala con las teclas 0-9 (siempre activo en el editor)")]
    [SerializeField] private bool debugRoomKeysInBuild = false;

    private Coroutine crumbleCoroutine;
    private Coroutine assembleCoroutine;
    private int currentMapLength = 0;

    void Awake()
    {
        Instance = this;
        InputLocked = false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        InputLocked = false;
    }

    // Modo pruebas para la versión web: añade ?dev=1 a la URL
    private static bool? devMode;
    public static bool DevMode
    {
        get
        {
            if (!devMode.HasValue)
            {
                string url = Application.absoluteURL ?? "";
                devMode = url.Contains("dev=1");
            }
            return devMode.Value;
        }
    }

    void Start()
    {
        if (Campaign.Active)
        {
            // La Vuelta a España: un nivel suelto con su ambiente, su crono y quizá su jefe
            LevelRunner.Create();
            LoadMapFromFile(-1);
            if (Campaign.Current.crumble) crumbleCoroutine = StartCoroutine(CrumbleFloorRoutine(5));
            return;
        }
        LoadMapFromFile(0);
        crumbleCoroutine = StartCoroutine(CrumbleFloorRoutine(1));
    }

    // Texto del nivel de la campaña: "SalaN" sale de los mapas de la escena; el resto, de Resources
    private string CampaignMapText()
    {
        string map = Campaign.Current.map;
        if (map.StartsWith("Sala"))
        {
            int n;
            if (int.TryParse(map.Substring(4), out n) && n >= 1 && n <= mapFiles.Length) return mapFiles[n - 1].text;
        }
        TextAsset ta = Resources.Load<TextAsset>(map);
        return ta != null ? ta.text : mapFiles[0].text;
    }

    void Update()
    {
        if (!(Application.isEditor || Debug.isDebugBuild || debugRoomKeysInBuild || DevMode)) return;
        if (Time.timeScale == 0f || ModalMenu.IsOpen) return;

        // Modo pruebas: T abre el chiringuito
        if (Input.GetKeyDown(KeyCode.T) && PlayerController.Instance != null)
        {
            PlayerStats ps = PlayerController.Instance.GetComponent<PlayerStats>();
            if (ps != null) ModalMenu.OpenShop(ps, ps.currentRoom, null);
        }
        if (Campaign.Active)
        {
            // Pruebas en la Vuelta: N supera el nivel, J va al jefe de la zona, 1-6 a cada zona
            if (Input.GetKeyDown(KeyCode.N) && PlayerController.Instance != null && LevelRunner.Instance != null)
                LevelRunner.Instance.Complete(PlayerController.Instance.GetComponent<PlayerStats>());
            // G trae el jamón escondido a la casilla de delante de Torrento
            if (Input.GetKeyDown(KeyCode.G) && PlayerController.Instance != null)
            {
                Jamon j = FindObjectOfType<Jamon>();
                if (j != null)
                {
                    Vector3 pp = PlayerController.Instance.transform.position;
                    j.transform.position = new Vector3(Mathf.Round(pp.x) + 1f, j.transform.position.y, Mathf.Round(pp.z));
                }
            }
            if (Input.GetKeyDown(KeyCode.J) && !SceneFader.Busy) { Campaign.Start(Campaign.WorldIndex, Campaign.CurrentWorld.levels.Length - 1); SceneFader.Load("SampleScene"); }
            for (int w = 0; w < Campaign.Worlds.Length; w++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + w) && !SceneFader.Busy) { Campaign.Start(w, 0); SceneFader.Load("SampleScene"); }
            return;
        }
        // Modo pruebas: V gana la partida (para probar la pantalla de victoria)
        if (Input.GetKeyDown(KeyCode.V) && PlayerController.Instance != null)
        {
            PlayerStats ps = PlayerController.Instance.GetComponent<PlayerStats>();
            if (ps != null && !PlayerStats.GameEnded) ps.WinGame();
        }
        // Modo pruebas: E ofrece estampitas
        if (Input.GetKeyDown(KeyCode.E) && PlayerController.Instance != null)
        {
            PlayerStats ps = PlayerController.Instance.GetComponent<PlayerStats>();
            if (ps != null) ModalMenu.OpenBlessing(ps, null);
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) JumpToRoom(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) JumpToRoom(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) JumpToRoom(3);
        if (Input.GetKeyDown(KeyCode.Alpha4)) JumpToRoom(4);
        if (Input.GetKeyDown(KeyCode.Alpha5)) JumpToRoom(5);
        if (Input.GetKeyDown(KeyCode.Alpha6)) JumpToRoom(6);
        if (Input.GetKeyDown(KeyCode.Alpha7)) JumpToRoom(7);
        if (Input.GetKeyDown(KeyCode.Alpha8)) JumpToRoom(8);
        if (Input.GetKeyDown(KeyCode.Alpha9)) JumpToRoom(9);
        if (Input.GetKeyDown(KeyCode.Alpha0)) JumpToRoom(10);
    }

    private void JumpToRoom(int targetRoom)
    {
        PlayerController player = PlayerController.Instance;
        if (player != null)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            stats.currentRoom = targetRoom - 1;
            stats.AddRoom();
            LoadNextRoom(player, targetRoom);
        }
    }

    public void LoadNextRoom(PlayerController player, int roomNumber)
    {
        //Comprobamos si nos hemos pasado del número de mapas (¡Victoria!)
        if (roomNumber > mapFiles.Length)
        {
            player.GetComponent<PlayerStats>().WinGame();
            return; // Detenemos la función aquí para que no destruya el suelo ni intente cargar la sala 11
        }

        if (crumbleCoroutine != null) StopCoroutine(crumbleCoroutine);
        if (assembleCoroutine != null) StopCoroutine(assembleCoroutine);

        RoomEvents.Clear();
        if (GameHUD.Instance != null) GameHUD.Instance.PlayRoomTransition();
        Sfx.Play(SfxType.Whoosh, 0.7f);

        CervezaRota[] cervezasActivas = FindObjectsByType<CervezaRota>(FindObjectsSortMode.None);
        foreach (CervezaRota cerveza in cervezasActivas)
        {
            Destroy(cerveza.gameObject);
        }

        // Las multas en vuelo no son hijas del generador: también hay que limpiarlas
        ArrowProjectile[] multas = FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None);
        foreach (ArrowProjectile multa in multas)
        {
            Destroy(multa.gameObject);
        }

        foreach (Transform child in transform)
        {
            // Lo sacamos ya de la jerarquía para que la nueva sala no lo vea (Destroy es diferido)
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        LoadMapFromFile(roomNumber - 1);
        crumbleCoroutine = StartCoroutine(CrumbleFloorRoutine(roomNumber));
    }

    private void LoadMapFromFile(int mapIndex)
    {
        bool campaign = mapIndex < 0 && Campaign.Active;
        if (!campaign && (mapIndex < 0 || mapIndex >= mapFiles.Length)) return;

        string[] lines = (campaign ? CampaignMapText() : mapFiles[mapIndex].text).Trim().Split('\n');
        currentMapLength = lines.Length;

        int room = campaign ? Campaign.Current.theme : mapIndex + 1;
        RoomLayout layout = new RoomLayout { room = room, lines = lines.Length };
        Layout = layout;
        DoorController.AnyOpen = false;

        // Salas en espejo al azar: la misma sala, pero cada partida se juega distinta
        // (la del jefe se queda como está)
        bool mirror = (campaign ? !Campaign.Current.IsBoss : mapIndex < 9) && Random.value < 0.5f;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (mirror)
            {
                char[] cs = line.ToCharArray();
                System.Array.Reverse(cs);
                for (int c = 0; c < cs.Length; c++)
                {
                    // Las trampas que disparan a lo ancho cambian de sentido
                    char u = char.ToUpperInvariant(cs[c]);
                    if (u == 'J') cs[c] = 'K';
                    else if (u == 'K') cs[c] = 'J';
                }
                line = new string(cs);
            }
            int x = (lines.Length - 1) - i;

            for (int zIndex = 0; zIndex < line.Length; zIndex++)
            {
                // Mayúsculas y minúsculas valen lo mismo (p. ej. la 's' de Sala10.txt)
                char tileChar = char.ToUpperInvariant(line[zIndex]);

                int z = (line.Length / 2) - zIndex;

                Vector3 floorPos = new Vector3(x, 0f, z);
                Vector3 objectPos = new Vector3(x, 0.5f, z);
                Vector3 wallPos = new Vector3(x, 1f, z);

                if (tileChar != ' ')
                {
                    layout.minZ = Mathf.Min(layout.minZ, z);
                    layout.maxZ = Mathf.Max(layout.maxZ, z);
                }

                if (tileChar != ' ' && tileChar != 'T')
                {
                    Instantiate(tilePrefab, floorPos, Quaternion.identity, transform);
                }

                switch (tileChar)
                {
                    case '.': layout.floor.Add(objectPos); break;

                    case '#': Instantiate(wallPrefab, wallPos, Quaternion.identity, transform); break;
                    case 'D':
                        Instantiate(doorPrefab, wallPos, Quaternion.identity, transform);
                        layout.doors.Add(objectPos);
                        break;
                    case 'X':
                        Instantiate(exitTriggerPrefab, objectPos, Quaternion.identity, transform);
                        layout.exits.Add(objectPos);
                        break;

                    case 'S':
                        layout.start = objectPos;
                        PlayerController player = PlayerController.Instance;
                        if (player != null)
                        {
                            player.transform.position = objectPos;
                            player.targetPosition = objectPos;
                        }
                        break;

                    case 'C': Instantiate(coinPrefab, objectPos, Quaternion.identity, transform); break;

                    case '1': Instantiate(enemy1Prefab, objectPos, Quaternion.identity, transform); break;
                    case '2': Instantiate(enemy2Prefab, objectPos, Quaternion.identity, transform); break;
                    case '3': Instantiate(enemy3Prefab, objectPos, Quaternion.identity, transform); break;
                    case 'B':
                        if (campaign && Campaign.Current.boss != Campaign.BossKind.Pedro && Campaign.Current.boss != Campaign.BossKind.None)
                            ZoneBoss.Spawn(Campaign.Current.boss, transform, objectPos);
                        else
                            Instantiate(bossPrefab, objectPos, Quaternion.identity, transform);
                        break;

                    case 'T': Instantiate(trap1Prefab, floorPos, Quaternion.identity, transform); break;

                    case 'Y': Instantiate(trap2Prefab, objectPos + new Vector3(0, 0.5f, 0), Quaternion.identity, transform); break;

                    case 'U':
                        GameObject trapU = Instantiate(trap3Prefab, objectPos, Quaternion.identity, transform);
                        trapU.GetComponent<ArrowTrap>().SetDirection(Vector3.right);
                        break;
                    case 'H':
                        GameObject tpH = Instantiate(trap3Prefab, objectPos, Quaternion.identity, transform);
                        tpH.GetComponent<ArrowTrap>().SetDirection(Vector3.left);
                        break;
                    case 'J':
                        GameObject tpJ = Instantiate(trap3Prefab, objectPos, Quaternion.identity, transform);
                        tpJ.GetComponent<ArrowTrap>().SetDirection(Vector3.forward);
                        break;
                    case 'K':
                        GameObject tpK = Instantiate(trap3Prefab, objectPos, Quaternion.identity, transform);
                        tpK.GetComponent<ArrowTrap>().SetDirection(Vector3.back);
                        break;

                    case 'O':
                        if (decorPrefabs.Length > 0 && decorPrefabs[0] != null)
                            Instantiate(decorPrefabs[0], objectPos, Quaternion.identity, transform);
                        break;
                    case 'P':
                        if (decorPrefabs.Length > 1 && decorPrefabs[1] != null)
                            Instantiate(decorPrefabs[1], objectPos, Quaternion.identity, transform);
                        break;
                    case 'Q':
                        if (decorPrefabs.Length > 2 && decorPrefabs[2] != null)
                            Instantiate(decorPrefabs[2], objectPos, Quaternion.identity, transform);
                        break;
                    case 'R':
                        if (decorPrefabs.Length > 3 && decorPrefabs[3] != null)
                            Instantiate(decorPrefabs[3], objectPos, Quaternion.identity, transform);
                        break;
                    case 'V':
                        if (decorPrefabs.Length > 4 && decorPrefabs[4] != null)
                            Instantiate(decorPrefabs[4], objectPos, Quaternion.identity, transform);
                        break;
                }
            }
        }

        SpawnReinforcements(layout);
        // La Vuelta: un jamón de bellota escondido en cada nivel normal
        if (campaign && !Campaign.Current.IsBoss)
        {
            Vector3? jc = Jamon.PickCell(layout, Campaign.WorldIndex * 97 + Campaign.LevelIndex * 13 + 7);
            if (jc.HasValue) Jamon.Create(transform, jc.Value);
        }

        List<Transform> spawned = new List<Transform>();
        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeSelf) continue;
            spawned.Add(child);
            Escultura.Vestir(child.gameObject, layout.room);
            AddEnemyAnimator(child.gameObject);
        }

        Backdrop.ApplyTheme(layout.room);
        // El aire de la sala: ahí se ven los haces de luz
        PostFx.SetVolume(new Vector3(-1f, -0.5f, layout.minZ - 1f), new Vector3(layout.lines, 3.6f, layout.maxZ + 1f));
        TintTiles(layout.room);
        RoomDressing.Dress(layout, transform, coinPrefab);
        RoomClearBonus.Create(transform);
        MusicDirector.PlayRoom(campaign && Campaign.Current.IsBoss ? 10 : layout.room);

        // Estampita del botijo: cada sala empieza con un abanico
        if (Estampitas.Has(Estampitas.Id.Botijo) && PlayerController.Instance != null)
        {
            PlayerPowerUps pu = PlayerController.Instance.GetComponent<PlayerPowerUps>();
            if (pu != null) pu.GiveShield();
        }

        if (assembleCoroutine != null) StopCoroutine(assembleCoroutine);
        // Con "movimiento reducido" la sala aparece directamente, sin montaje animado
        if (!GameSettings.ReduceMotion) assembleCoroutine = StartCoroutine(AssembleRoom(spawned, layout.start));
        else assembleCoroutine = null;
    }

    // Refuerzos: a partir de la sala 3 puede colarse algún enemigo más (de los que ya hay en la sala),
    // así ninguna partida es igual. En Turista no hay; en Ibérico siempre.
    private void SpawnReinforcements(RoomLayout layout)
    {
        if (Campaign.Active)
        {
            if (Campaign.WorldIndex == 0 || Campaign.Current.IsBoss) return;
        }
        else if (layout.room < 3 || layout.room >= mapFiles.Length) return;
        int difficulty = GameSettings.Difficulty;
        if (difficulty == 0) return;
        int extra = difficulty == 2 ? 1 + (Random.value < 0.4f ? 1 : 0) : (Random.value < 0.45f ? 1 : 0);
        if (extra == 0) return;

        List<GameObject> templates = new List<GameObject>();
        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeSelf) continue;
            if (child.GetComponent<EnemyPatrol>() != null || child.GetComponent<Enemigo_basico>() != null || child.GetComponent<Guiri>() != null)
                templates.Add(child.gameObject);
        }
        if (templates.Count == 0) return;

        List<Vector3> cells = layout.floor.FindAll(p => p.x >= layout.start.x + 3f && p.x < layout.lines - 2.5f && layout.FarFromKeyCells(p, 2f));
        foreach (GameObject t in templates)
            cells.RemoveAll(p => Mathf.Abs(p.x - t.transform.position.x) + Mathf.Abs(p.z - t.transform.position.z) < 2f);

        for (int i = 0; i < extra && cells.Count > 0; i++)
        {
            int k = Random.Range(0, cells.Count);
            Vector3 cell = cells[k];
            cells.RemoveAt(k);
            layout.floor.Remove(cell);
            GameObject template = templates[Random.Range(0, templates.Count)];
            GameObject e = Instantiate(template, cell, template.transform.rotation, transform);
            e.name = template.name;
        }
    }

    private static void AddEnemyAnimator(GameObject go)
    {
        if (go.GetComponent<JuiceAnimator>() != null) return;
        if (go.GetComponent<EnemyPatrol>() != null)
        {
            // Toros: cuatro patas al trote y cabeza que cabecea
            LimbRig.BuildQuad(go, 0.38f);
            JuiceAnimator a = go.AddComponent<JuiceAnimator>();
            a.hopHeight = 0.12f;
            a.waddle = 9f;
            a.dustOnLand = true;
            a.dustColor = new Color(0.8f, 0.7f, 0.5f);
            LimbRig.Suavizar(go, a);
        }
        else if (go.GetComponent<Enemigo_basico>() != null || go.GetComponent<Guiri>() != null)
        {
            // Piernas que andan (sin brazos: no todos los modelos los separan bien)
            LimbRig.Build(go, false);
            JuiceAnimator a = go.AddComponent<JuiceAnimator>();
            a.hopHeight = 0.18f;
            a.waddle = 10f;
            LimbRig.Suavizar(go, a);
            // El guiri con su sombrero de paja; el carterista, con boina para disimular
            if (go.GetComponent<HatWearer>() == null)
            {
                bool guiri = go.GetComponent<Guiri>() != null;
                if (guiri || (Random.value < 0.6f && !Escultura.Existe("carterista0"))) go.AddComponent<HatWearer>().fixedHat = guiri ? 4 : 1;
            }
        }
        else if (go.GetComponent<Pedro>() != null)
        {
            LimbRig.Build(go, true);
            JuiceAnimator a = go.AddComponent<JuiceAnimator>();
            a.hopHeight = 0.1f;
            a.waddle = 4f;
            a.breathe = 0.04f;
            LimbRig.Suavizar(go, a);
        }
    }

    // Suelo y muros con el color del ambiente (nieve en los Pirineos, arena en Tabernas...)
    private void TintTiles(int theme)
    {
        Color tint;
        switch (theme)
        {
            case 11: tint = new Color(0.86f, 0.93f, 1.05f); break;
            case 12: tint = new Color(1.08f, 0.82f, 0.6f); break;
            case 13: tint = new Color(0.92f, 0.9f, 0.95f); break;
            default: return;
        }
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeSelf || child.position.y > 1.6f) continue;
            if (child.GetComponent<EnemyPatrol>() != null || child.GetComponent<Enemigo_basico>() != null || child.GetComponent<Guiri>() != null || child.GetComponent<ZoneBoss>() != null) continue;
            if (child.GetComponent<Pedro>() != null) continue;
            bool isTile = child.name.StartsWith("Tile") || child.name.StartsWith("Wall") || child.name.StartsWith("Door");
            if (!isTile) continue;
            foreach (Renderer r in child.GetComponentsInChildren<Renderer>())
            {
                // La piedra esculpida ya trae el color de su zona
                if (r.sharedMaterial == VoxelLib.Lit) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_Color", tint);
                Texture2D re = Retexture(r.sharedMaterial, theme);
                if (re != null) mpb.SetTexture("_MainTex", re);
                r.SetPropertyBlock(mpb);
            }
        }
    }

    // La hierba verde de baldosas y muros no pega en la nieve, el desierto ni Madrid:
    // se repinta (una vez por textura y ambiente) con nieve, arena o adoquín
    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> retextured = new System.Collections.Generic.Dictionary<string, Texture2D>();

    private static Texture2D Retexture(Material mat, int theme)
    {
        if (mat == null || !mat.HasProperty("_MainTex")) return null;
        Texture2D src = mat.mainTexture as Texture2D;
        if (src == null || !src.isReadable) return null;
        string key = src.GetInstanceID() + "_" + theme;
        if (retextured.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

        Color a, b;
        switch (theme)
        {
            case 11: a = new Color(0.93f, 0.96f, 1f); b = new Color(0.78f, 0.86f, 0.95f); break;   // nieve
            case 12: a = new Color(0.93f, 0.76f, 0.48f); b = new Color(0.8f, 0.6f, 0.36f); break;  // arena
            default: a = new Color(0.62f, 0.6f, 0.58f); b = new Color(0.48f, 0.47f, 0.46f); break; // adoquín
        }
        Color[] px = src.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            if (c.g > c.r * 1.12f && c.g > c.b * 1.08f && c.g > 0.12f)
            {
                float lum = Mathf.Clamp01((c.r + c.g + c.b) / 3f * 2.2f);
                px[i] = Color.Lerp(b, a, lum);
                px[i].a = c.a;
            }
        }
        Texture2D t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
        t.filterMode = src.filterMode;
        t.wrapMode = src.wrapMode;
        t.SetPixels(px);
        t.Apply(false, true);
        retextured[key] = t;
        return t;
    }

    // Flechas verdes sobre la salida cuando la puerta se abre
    public void ShowExitArrows()
    {
        if (Layout == null) return;
        foreach (Vector3 exit in Layout.exits) ExitArrow.Create(transform, exit);
    }

    // La sala se monta sola: el suelo emerge desde el jugador hacia fuera,
    // las paredes caen del cielo y el resto aparece con un saltito.
    private IEnumerator AssembleRoom(List<Transform> items, Vector3 origin)
    {
        InputLocked = true;
        const float pieceTime = 0.3f;

        // Los enemigos y radares esperan a que termine el montaje
        List<Behaviour> paused = new List<Behaviour>();
        foreach (Transform t in items)
        {
            foreach (Behaviour b in t.GetComponents<Behaviour>())
            {
                if ((b is EnemyPatrol || b is Enemigo_basico || b is Guiri || b is ArrowTrap) && b.enabled)
                {
                    b.enabled = false;
                    paused.Add(b);
                }
            }
        }

        int n = items.Count;
        Vector3[] pos = new Vector3[n];
        Vector3[] scale = new Vector3[n];
        float[] delay = new float[n];
        int[] mode = new int[n]; // 0 = suelo, 1 = pared que cae, 2 = aparece
        float total = 0f;
        for (int i = 0; i < n; i++)
        {
            Transform t = items[i];
            pos[i] = t.position;
            scale[i] = t.localScale;
            float d = Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(origin.x, origin.z));
            delay[i] = d * 0.035f + Random.Range(0f, 0.04f);
            mode[i] = t.position.y <= 0.05f ? 0 : t.position.y >= 0.9f ? 1 : 2;
            if (mode[i] == 1) delay[i] += 0.08f;
            if (mode[i] == 2) delay[i] += 0.15f;
            total = Mathf.Max(total, delay[i] + pieceTime);
            Apply(t, pos[i], scale[i], mode[i], 0f);
        }

        float time = 0f;
        while (time < total)
        {
            time += Time.deltaTime;
            if (time > 0.3f) InputLocked = false;
            for (int i = 0; i < n; i++)
            {
                if (items[i] == null) continue;
                float k = Mathf.Clamp01((time - delay[i]) / pieceTime);
                Apply(items[i], pos[i], scale[i], mode[i], k);
            }
            yield return null;
        }

        for (int i = 0; i < n; i++)
        {
            if (items[i] == null) continue;
            if (mode[i] != 2) items[i].position = pos[i];
            items[i].localScale = scale[i];
        }
        foreach (Behaviour b in paused) if (b != null) b.enabled = true;
        InputLocked = false;
        assembleCoroutine = null;
    }

    private static void Apply(Transform t, Vector3 pos, Vector3 scale, int mode, float k)
    {
        float e = EaseOutBack(k);
        switch (mode)
        {
            case 0:
                // Nunca baja más de 0.25 para que el suelo siga detectándose
                t.position = pos + Vector3.down * (1f - Mathf.Clamp01(e)) * 0.25f;
                t.localScale = Vector3.Scale(scale, new Vector3(Mathf.Lerp(0.4f, 1f, e), Mathf.Lerp(0.3f, 1f, e), Mathf.Lerp(0.4f, 1f, e)));
                break;
            case 1:
                float fall = 1f - k * k;
                t.position = pos + Vector3.up * fall * 3f;
                t.localScale = scale;
                break;
            default:
                // Solo escala: los que se mueven solos (Pedro) no deben quedarse enganchados
                t.localScale = scale * Mathf.Max(0.001f, e);
                break;
        }
    }

    private static float EaseOutBack(float x)
    {
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }

    private IEnumerator CrumbleFloorRoutine(int roomNumber)
    {
        // Sin derrumbe en las dos primeras salas ni en la del jefe
        if (roomNumber < 3 || roomNumber == mapFiles.Length) yield break;

        // La cuenta empieza cuando ya se puede jugar (no mientras se monta la sala)
        while (InputLocked) yield return null;
        yield return new WaitForSeconds(timeBeforeFalling + Estampitas.CrumbleDelayBonus + (Campaign.Active ? 2f : 0f));
        float fallSpeed = this.fallSpeed * Estampitas.CrumbleSlowdown;

        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.ShowToast("¡El suelo se hunde! ¡Corre!", new Color(1f, 0.45f, 0.2f), 1.2f);
        }

        float warning = Mathf.Min(crumbleWarningTime, fallSpeed);

        for (int x = -1; x <= currentMapLength; x++)
        {
            List<Transform> row = new List<Transform>();
            foreach (Transform child in transform)
            {
                if (child.gameObject.activeSelf && Mathf.RoundToInt(child.position.x) == x) row.Add(child);
            }

            // Aviso: el suelo (y lo que está a ras de suelo) tiembla antes de caer
            if (row.Count > 0 && warning > 0f)
            {
                yield return StartCoroutine(ShakeRow(row, warning));
            }

            foreach (Transform child in row)
            {
                if (child == null) continue;

                Rigidbody rb = child.GetComponent<Rigidbody>();
                if (rb == null) rb = child.gameObject.AddComponent<Rigidbody>();

                rb.isKinematic = false;
                rb.useGravity = true;
                rb.angularVelocity = Random.insideUnitSphere * 1.5f;

                Destroy(child.gameObject, 3f);
            }

            if (row.Count > 0) GameFeel.Shake(0.05f, 0.12f);

            yield return new WaitForSeconds(fallSpeed - warning);
        }
    }

    private IEnumerator ShakeRow(List<Transform> row, float duration)
    {
        List<Transform> floorPieces = new List<Transform>();
        List<Vector3> origins = new List<Vector3>();
        foreach (Transform t in row)
        {
            // Solo baldosas y trampas de suelo: los enemigos se mueven solos y no deben bloquearse
            if (t != null && t.position.y < 0.3f)
            {
                floorPieces.Add(t);
                origins.Add(t.position);
            }
        }

        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            float strength = Mathf.Lerp(0.02f, 0.07f, timer / duration);
            for (int i = 0; i < floorPieces.Count; i++)
            {
                if (floorPieces[i] == null) continue;
                floorPieces[i].position = origins[i] + new Vector3(Random.Range(-strength, strength), Random.Range(-strength, 0f), Random.Range(-strength, strength));
            }
            yield return null;
        }

        for (int i = 0; i < floorPieces.Count; i++)
        {
            if (floorPieces[i] != null) floorPieces[i].position = origins[i];
        }
    }
}