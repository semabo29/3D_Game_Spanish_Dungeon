using UnityEngine;
using System.Collections.Generic;

// Trastos sueltos por la sala (latas, balones, botellas, sandías...) con física real:
// Torrento y los enemigos los patean al pasar, ruedan, rebotan en las paredes y, si el suelo
// se hunde o llegan al borde, caen al vacío. No bloquean a nadie.
public class Kickable : MonoBehaviour
{
    public enum Kind { Lata, Balon, Botella, Sandia, Abanico }

    private static readonly List<Transform> kickers = new List<Transform>();
    private static readonly Dictionary<Transform, Vector3> lastPos = new Dictionary<Transform, Vector3>();
    private static int lastFrame = -1;
    private static PhysicMaterial bouncy, dull;

    private Rigidbody rb;
    private Kind kind;
    private float cooldown;
    private float radius;

    public static void Register(Transform t) { if (t != null && !kickers.Contains(t)) kickers.Add(t); }

    public static void Create(Transform parent, Vector3 cell, Kind kind)
    {
        if (bouncy == null)
        {
            bouncy = new PhysicMaterial("Balon") { bounciness = 0.75f, dynamicFriction = 0.3f, staticFriction = 0.3f, bounceCombine = PhysicMaterialCombine.Maximum };
            dull = new PhysicMaterial("Trasto") { bounciness = 0.25f, dynamicFriction = 0.5f, staticFriction = 0.6f, bounceCombine = PhysicMaterialCombine.Average };
        }
        Mesh mesh = MeshFor(kind);
        Vector3 offset = new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));
        GameObject go = new GameObject("Trasto_" + kind);
        go.layer = 2;  // Ignore Raycast: el movimiento por casillas no lo ve
        go.transform.SetParent(parent, true);
        go.transform.position = cell + offset + Vector3.up * 0.1f;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        GameObject vis = VoxelLib.Spawn("Modelo", mesh, go.transform, go.transform.position, go.transform.rotation, true);
        vis.layer = 2;

        Kickable k = go.AddComponent<Kickable>();
        k.kind = kind;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.angularDrag = 0.6f;
        Bounds b = mesh.bounds;
        switch (kind)
        {
            case Kind.Balon:
            case Kind.Sandia:
                SphereCollider sc = go.AddComponent<SphereCollider>();
                sc.radius = Mathf.Max(b.extents.x, b.extents.y);
                sc.center = b.center;
                sc.sharedMaterial = kind == Kind.Balon ? bouncy : dull;
                rb.mass = kind == Kind.Balon ? 0.15f : 1.2f;
                k.radius = sc.radius;
                break;
            case Kind.Lata:
            case Kind.Botella:
                CapsuleCollider cc = go.AddComponent<CapsuleCollider>();
                cc.direction = 1;
                cc.radius = Mathf.Max(b.extents.x, b.extents.z);
                cc.height = b.size.y;
                cc.center = b.center;
                cc.sharedMaterial = dull;
                rb.mass = kind == Kind.Lata ? 0.08f : 0.25f;
                k.radius = cc.radius;
                break;
            default:
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.size = b.size;
                bc.center = b.center;
                bc.sharedMaterial = dull;
                rb.mass = 0.1f;
                k.radius = Mathf.Max(b.extents.x, b.extents.z);
                break;
        }
        k.rb = rb;
    }

    void FixedUpdate()
    {
        if (rb == null) return;
        if (transform.position.y < -30f) { Destroy(gameObject); return; }
        cooldown -= Time.fixedDeltaTime;

        // Una vez por frame de física medimos la velocidad de quien puede patear
        if (lastFrame != Time.frameCount)
        {
            lastFrame = Time.frameCount;
            kickers.RemoveAll(t => t == null);
        }
        if (cooldown > 0f) return;

        Vector3 p = transform.position;
        foreach (Transform t in kickers)
        {
            if (!t.gameObject.activeInHierarchy) continue;
            Vector3 d = p - t.position;
            if (Mathf.Abs(d.y) > 0.9f) continue;
            d.y = 0f;
            float reach = 0.32f + radius;
            if (d.sqrMagnitude > reach * reach) continue;

            Vector3 v = KickerVelocity(t);
            Vector3 dir = v.sqrMagnitude > 0.05f ? (v.normalized * 0.75f + d.normalized * 0.25f) : d.normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Random.insideUnitSphere;
            dir.y = 0f;
            dir.Normalize();

            float power = Mathf.Clamp(v.magnitude, 2f, 6f);
            float lift = kind == Kind.Balon ? 0.65f : kind == Kind.Sandia ? 0.1f : 0.35f;
            float mass = rb.mass;
            rb.AddForce((dir + Vector3.up * lift) * power * mass * (kind == Kind.Sandia ? 0.35f : 1f), ForceMode.Impulse);
            rb.AddTorque(Vector3.Cross(Vector3.up, dir) * power * mass * 0.6f + Random.insideUnitSphere * mass, ForceMode.Impulse);
            cooldown = 0.25f;

            float vol = kind == Kind.Lata ? 0.35f : 0.25f;
            float pitch = kind == Kind.Lata ? Random.Range(1.6f, 1.9f) : kind == Kind.Balon ? Random.Range(0.9f, 1.1f) : Random.Range(0.6f, 0.8f);
            Sfx.Play(SfxType.Land, vol, pitch);
            if (kind == Kind.Lata && t.GetComponent<PlayerController>() != null) Achievements.OnKick();
            break;
        }
    }

    private static Vector3 KickerVelocity(Transform t)
    {
        Vector3 now = t.position;
        Vector3 v = Vector3.zero;
        if (lastPos.TryGetValue(t, out Vector3 prev)) v = (now - prev) / Mathf.Max(Time.fixedDeltaTime, 0.001f);
        lastPos[t] = now;
        v.y = 0f;
        return v;
    }

    void OnCollisionEnter(Collision c)
    {
        // Ruidito al chocar fuerte contra paredes o suelo
        if (c.relativeVelocity.magnitude > 2.5f && cooldown < 0.15f)
        {
            float pitch = kind == Kind.Lata ? 2f : kind == Kind.Botella ? 2.3f : 1f;
            Sfx.Play(SfxType.Land, Mathf.Clamp01(c.relativeVelocity.magnitude * 0.05f), pitch * Random.Range(0.9f, 1.1f));
        }
    }

    // ---------- Modelos ----------

    private static Color C(string h) => VoxelLib.Hex(h);

    private static Mesh MeshFor(Kind k)
    {
        switch (k)
        {
            case Kind.Lata: return VoxelLib.Cached("trasto_lata", () =>
            {
                VoxelModel v = new VoxelModel();
                v.CylinderY(1.5f, 0, 1.5f, 1.7f, 6, C("#D4202C"));
                v.Paint(0, 2, 0, 3, 3, 3, C("#F2C21B"));
                v.CylinderY(1.5f, 6, 1.5f, 1.4f, 1, C("#C8CCD2"));
                v.Set(1, 7, 1, C("#9EA3AA"));
                return v.ToMesh(0.045f);
            });
            case Kind.Balon: return VoxelLib.Cached("trasto_balon", () =>
            {
                VoxelModel v = new VoxelModel();
                Color[] cols = { C("#E3122B"), C("#FFFFFF"), C("#2F7FE0"), C("#FFC400") };
                for (int x = -4; x <= 4; x++)
                    for (int y = -4; y <= 4; y++)
                        for (int z = -4; z <= 4; z++)
                        {
                            if (x * x + y * y + z * z > 18) continue;
                            float a = Mathf.Atan2(z, x) + Mathf.PI;
                            int seg = Mathf.FloorToInt(a / (Mathf.PI * 2f) * 6f) % 4;
                            v.Set(x, y + 4, z, Mathf.Abs(y) >= 4 ? C("#FFFFFF") : cols[seg]);
                        }
                return v.ToMesh(0.04f, true);
            });
            case Kind.Botella: return VoxelLib.Cached("trasto_botella", () =>
            {
                VoxelModel v = new VoxelModel();
                Color glass = C("#2E7D3A");
                v.CylinderY(1.5f, 0, 1.5f, 1.6f, 6, glass);
                v.Paint(0, 2, 0, 3, 4, 3, C("#F3E6C4"));
                v.CylinderY(1.5f, 6, 1.5f, 1f, 1, glass);
                v.Box(1, 7, 1, 2, 9, 2, glass);
                v.Box(1, 10, 1, 2, 10, 2, C("#C9A227"));
                return v.ToMesh(0.04f);
            });
            case Kind.Sandia: return VoxelLib.Cached("trasto_sandia", () =>
            {
                VoxelModel v = new VoxelModel();
                for (int x = -4; x <= 4; x++)
                    for (int y = -3; y <= 3; y++)
                        for (int z = -5; z <= 5; z++)
                        {
                            float e = x * x / 16f + y * y / 9f + z * z / 25f;
                            if (e > 1.05f) continue;
                            v.Set(x, y + 3, z, (z & 1) == 0 ? C("#2E7D32") : C("#4CAF50"));
                        }
                return v.ToMesh(0.05f, true);
            });
            default: return VoxelLib.Cached("trasto_abanico", () =>
            {
                VoxelModel v = new VoxelModel();
                Color[] cols = { C("#E3122B"), C("#FFC400") };
                for (int i = -4; i <= 4; i++)
                {
                    Vector3 a = new Vector3(4, 0, 0);
                    Vector3 b = new Vector3(4 + i, 0, 6 - Mathf.Abs(i) / 2);
                    v.Line(a, b, cols[(i + 4) % 2]);
                }
                v.Set(4, 0, 0, C("#5C3B22"));
                return v.ToMesh(0.04f);
            });
        }
    }

    public static Kind RandomKindFor(int room)
    {
        switch (room)
        {
            case 4: case 9: return Random.value < 0.5f ? Kind.Balon : Random.value < 0.5f ? Kind.Sandia : Kind.Lata;
            case 7: return Random.value < 0.6f ? Kind.Botella : Kind.Lata;
            case 8: return Random.value < 0.5f ? Kind.Abanico : Kind.Botella;
            case 5: return Random.value < 0.5f ? Kind.Sandia : Kind.Botella;
            default: return Random.value < 0.6f ? Kind.Lata : Random.value < 0.5f ? Kind.Botella : Kind.Balon;
        }
    }
}
