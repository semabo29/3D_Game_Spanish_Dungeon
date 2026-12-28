using UnityEngine;
using System.Collections.Generic;

// Rompe un personaje en trozos de su propio modelo: cada cubito sale de un punto real de la
// superficie y con el color de la textura en ese punto. Los trozos tienen física de verdad
// (rebotan, ruedan, se amontonan y caen al vacío si no hay suelo).
public static class Shatter
{
    private struct Sample
    {
        public Vector3 pos;     // espacio local de la malla
        public Color color;
    }

    private static readonly Dictionary<int, Sample[]> cache = new Dictionary<int, Sample[]>();
    private static PhysicMaterial material;
    private static int alive;
    private const int MaxAlive = 260;   // tope para que la web no sufra

    public static void Explode(GameObject source, Vector3 direction, int pieces = 40, float force = 5f, float size = 0.11f)
    {
        if (source == null) return;
        HatWearer hw = source.GetComponent<HatWearer>();
        if (hw != null) hw.Pop();
        if (material == null)
            material = new PhysicMaterial("Trozo") { bounciness = 0.35f, dynamicFriction = 0.7f, staticFriction = 0.8f, bounceCombine = PhysicMaterialCombine.Maximum };

        List<(MeshRenderer r, Sample[] s)> parts = new List<(MeshRenderer, Sample[])>();
        int total = 0;
        foreach (MeshRenderer mr in source.GetComponentsInChildren<MeshRenderer>())
        {
            if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Sample[] s = SamplesFor(mf.sharedMesh, mr.sharedMaterial);
            if (s == null || s.Length == 0) continue;
            parts.Add((mr, s));
            total += s.Length;
        }
        if (parts.Count == 0) return;

        pieces = Mathf.Min(pieces, MaxAlive - alive);
        if (!GameSettings.AmbientEffects) pieces /= 2;
        if (pieces <= 0) return;

        Vector3 center = source.transform.position + Vector3.up * 0.4f;
        Vector3 dir = direction;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f) dir.Normalize();

        for (int i = 0; i < pieces; i++)
        {
            // Elegimos parte proporcional a su número de muestras
            int k = Random.Range(0, total);
            int pi = 0;
            while (k >= parts[pi].s.Length) { k -= parts[pi].s.Length; pi++; }
            MeshRenderer mr = parts[pi].r;
            Sample sm = parts[pi].s[Random.Range(0, parts[pi].s.Length)];
            Vector3 world = mr.transform.TransformPoint(sm.pos);

            float sz = size * Random.Range(0.7f, 1.35f);
            GameObject cube = new GameObject("Trozo");
            cube.layer = 2;
            cube.transform.SetPositionAndRotation(world, mr.transform.rotation);
            cube.transform.localScale = Vector3.one * sz;
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelLib.Trozo;
            MeshRenderer r = cube.AddComponent<MeshRenderer>();
            r.sharedMaterial = VoxelLib.Lit;
            r.shadowCastingMode = i % 3 == 0 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            MaterialPropertyBlock b = new MaterialPropertyBlock();
            b.SetColor("_Color", sm.color);
            r.SetPropertyBlock(b);

            BoxCollider col = cube.AddComponent<BoxCollider>();
            col.sharedMaterial = material;
            Rigidbody rb = cube.AddComponent<Rigidbody>();
            rb.mass = 0.08f;
            rb.drag = 0.15f;
            rb.angularDrag = 0.4f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            // Onda expansiva desde el centro + empujón en la dirección del golpe
            rb.AddExplosionForce(force * 0.05f, center - dir * 0.3f, 2f, 0.5f, ForceMode.Impulse);
            rb.AddForce(dir * force * Random.Range(0.004f, 0.012f) + Random.insideUnitSphere * 0.006f, ForceMode.Impulse);
            rb.angularVelocity = Random.insideUnitSphere * 12f;

            ShrinkAndDie d = cube.AddComponent<ShrinkAndDie>();
            d.lifetime = Random.Range(2.6f, 4f);
            cube.AddComponent<ShatterCounter>();
            alive++;
        }
    }

    internal static void Released() => alive = Mathf.Max(0, alive - 1);

    // Puntos de la superficie repartidos por área, con su color de textura
    private static Sample[] SamplesFor(Mesh mesh, Material mat)
    {
        int key = mesh.GetInstanceID() * 31 + (mat != null ? mat.GetInstanceID() : 0);
        if (cache.TryGetValue(key, out Sample[] cached)) return cached;

        // Mallas sin lectura (Read/Write desactivado): sin muestras, se usan colores planos
        if (!mesh.isReadable) { cache[key] = null; return null; }
        Sample[] result = null;
        try
        {
            Vector3[] v = mesh.vertices;
            int[] tris = mesh.triangles;
            Vector2[] uv = mesh.uv;
            Color[] vc = mesh.colors;
            Texture2D tex = mat != null && mat.HasProperty("_MainTex") ? mat.mainTexture as Texture2D : null;
            if (tex != null && !tex.isReadable) tex = null;
            Color tint = mat != null && mat.HasProperty("_Color") ? mat.color : Color.white;

            int triCount = tris.Length / 3;
            if (triCount == 0 || v.Length == 0) { cache[key] = null; return null; }
            float[] cum = new float[triCount];
            float acc = 0f;
            for (int t = 0; t < triCount; t++)
            {
                Vector3 a = v[tris[t * 3]], bb = v[tris[t * 3 + 1]], c = v[tris[t * 3 + 2]];
                acc += Vector3.Cross(bb - a, c - a).magnitude * 0.5f;
                cum[t] = acc;
            }

            System.Random rng = new System.Random(mesh.vertexCount);
            const int N = 160;
            result = new Sample[N];
            for (int i = 0; i < N; i++)
            {
                float pick = (float)rng.NextDouble() * acc;
                int t = System.Array.BinarySearch(cum, pick);
                if (t < 0) t = ~t;
                t = Mathf.Clamp(t, 0, triCount - 1);
                int i0 = tris[t * 3], i1 = tris[t * 3 + 1], i2 = tris[t * 3 + 2];
                float r1 = (float)rng.NextDouble(), r2 = (float)rng.NextDouble();
                if (r1 + r2 > 1f) { r1 = 1f - r1; r2 = 1f - r2; }
                Vector3 p = v[i0] + (v[i1] - v[i0]) * r1 + (v[i2] - v[i0]) * r2;

                Color col = tint;
                if (tex != null && uv != null && uv.Length == v.Length)
                {
                    Vector2 u = (uv[i0] + uv[i1] + uv[i2]) / 3f;
                    col = tex.GetPixelBilinear(u.x, u.y) * tint;
                }
                else if (vc != null && vc.Length == v.Length)
                {
                    col = vc[i0];
                }
                col.a = 1f;
                result[i] = new Sample { pos = p, color = col };
            }
        }
        catch (System.Exception)
        {
            result = null;
        }
        cache[key] = result;
        return result;
    }
}

public class ShatterCounter : MonoBehaviour
{
    void OnDestroy() => Shatter.Released();

    // Si cae al vacío, fuera
    void Update()
    {
        if (transform.position.y < -25f) Destroy(gameObject);
    }
}
