using System.Collections.Generic;
using UnityEngine;

// El jamón de bellota escondido: uno por nivel normal de La Vuelta.
// Solo cuenta si coges el jamón Y terminas el nivel (como las monedas grandes de toda la vida).
public class Jamon : MonoBehaviour
{
    private float baseY;
    private bool taken;

    public static Mesh Model() => VoxelLib.Cached("jamon_bellota", () =>
    {
        VoxelModel v = new VoxelModel { jitter = 0.05f };
        Color skin = VoxelLib.Hex("#8A4B23"), skin2 = VoxelLib.Hex("#6E3818"), meat = VoxelLib.Hex("#C2423A"),
              fat = VoxelLib.Hex("#F3E4D2"), bone = VoxelLib.Hex("#EFE6D0"), rope = VoxelLib.Hex("#D8B45A");
        // Maza (la parte gorda), de lado
        for (int y = 0; y < 9; y++)
        {
            int r = y < 2 ? 2 : y < 6 ? 3 : y < 8 ? 2 : 1;
            v.Box(3 - r, y, 3 - r, 3 + r, y, 3 + r, (y + r) % 3 == 0 ? skin2 : skin);
        }
        // Corte: carne y tocino a la vista
        v.Paint(1, 2, 6, 5, 6, 6, meat);
        v.Paint(1, 6, 6, 5, 6, 6, fat);
        v.Paint(2, 3, 6, 2, 3, 6, fat);
        // Caña y pezuña
        v.Box(3, 9, 3, 3, 12, 3, skin2);
        v.Box(3, 13, 3, 3, 13, 3, bone);
        v.Box(3, 14, 3, 4, 14, 3, VoxelLib.Hex("#2B1A12"));
        // Cuerdita
        v.Box(3, 10, 2, 3, 10, 2, rope);
        v.Box(3, 15, 3, 3, 16, 3, rope);
        return v.ToMesh(0.08f, true);
    });

    public static Jamon Create(Transform parent, Vector3 cell)
    {
        GameObject go = new GameObject("Jamon");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(cell.x, 1f, cell.z);
        GameObject m = VoxelLib.Spawn("Modelo", Model(), go.transform, go.transform.position, Quaternion.Euler(0f, 0f, -25f));
        m.transform.localPosition = Vector3.zero;
        // Halo dorado para que se vea entre tanto trasto
        GameObject halo = new GameObject("Brillo");
        halo.transform.SetParent(go.transform, false);
        Light l = halo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.8f, 0.35f);
        l.range = 2.4f;
        l.intensity = 1.6f;
        return go.AddComponent<Jamon>();
    }

    // Elige un sitio apartado: lejos de la salida y del principio, y a un lado del camino
    public static Vector3? PickCell(RoomLayout layout, int seed)
    {
        List<Vector3> cells = layout.floor.FindAll(p => p.x >= layout.start.x + 2f && p.x < layout.lines - 2f && layout.FarFromKeyCells(p, 2f));
        if (cells.Count == 0) return null;
        float midZ = (layout.minZ + layout.maxZ) * 0.5f;
        cells.Sort((a, b) => (Mathf.Abs(b.z - midZ) + b.x * 0.15f).CompareTo(Mathf.Abs(a.z - midZ) + a.x * 0.15f));
        int top = Mathf.Max(1, cells.Count / 4);
        System.Random rng = new System.Random(seed);
        return cells[rng.Next(top)];
    }

    void Start()
    {
        baseY = transform.position.y;
    }

    void Update()
    {
        if (taken) return;
        bool falling = TryGetComponent<Rigidbody>(out _);
        transform.Rotate(0f, 90f * Time.deltaTime, 0f);
        if (!falling)
        {
            Vector3 p = transform.position;
            p.y = baseY + Mathf.Sin(Time.time * 2.4f) * 0.1f;
            transform.position = p;
        }

        PlayerController pc = PlayerController.Instance;
        if (pc == null || MapGenerator.InputLocked) return;
        Vector3 d = pc.transform.position - transform.position;
        if (Mathf.Abs(d.x) < 0.35f && Mathf.Abs(d.z) < 0.35f) Take();
    }

    private void Take()
    {
        taken = true;
        if (LevelRunner.Instance != null) LevelRunner.Instance.TakeJamon();
        GameFeel.VoxelBurst(transform.position, new Color(0.75f, 0.3f, 0.2f), 14, 3.5f);
        GameFeel.VoxelBurst(transform.position, new Color(1f, 0.85f, 0.3f), 10, 3f);
        FxKit.Sparkle(transform.position, new Color(1f, 0.85f, 0.35f), 12, 0.5f);
        GameFeel.FloatingText(transform.position + Vector3.up * 0.4f, "¡JAMÓN DE BELLOTA!", new Color(1f, 0.8f, 0.35f), 4f);
        Sfx.Play(SfxType.Select, 0.8f, 1.3f);
        Sfx.Play(SfxType.Pickup, 0.6f, 0.8f);
        Destroy(gameObject);
    }
}
