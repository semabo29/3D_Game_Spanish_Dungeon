using System.Collections.Generic;
using UnityEngine;

// Luces puntuales (farolas, halos, la de Torrento) sin pases de dibujo extra.
// Unity repinta cada objeto una vez por luz que lo toca y rompe los grupos de piezas iguales. Aquí se le
// quitan esas luces y se pasan las más cercanas al sombreador, que las suma mientras pinta el objeto.
public class Lamparas : MonoBehaviour
{
    private const int Max = 8; // igual que en VoxelLit.shader
    private static readonly int IdPos = Shader.PropertyToID("_LampPos"), IdColor = Shader.PropertyToID("_LampColor"), IdNum = Shader.PropertyToID("_LampNum");

    private readonly List<Light> luces = new List<Light>();
    private readonly Vector4[] pos = new Vector4[Max], color = new Vector4[Max];
    private float busca;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        GameObject go = new GameObject("Lamparas");
        DontDestroyOnLoad(go);
        go.AddComponent<Lamparas>();
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) { Shader.SetGlobalFloat(IdNum, 0f); return; }

        busca -= Time.unscaledDeltaTime;
        if (busca <= 0f) { busca = 0.2f; Buscar(cam); }

        int n = 0;
        foreach (Light l in luces)
        {
            if (n == Max) break;
            if (l == null || !l.isActiveAndEnabled || l.intensity <= 0f) continue;
            Vector3 p = l.transform.position;
            pos[n] = new Vector4(p.x, p.y, p.z, 1f / Mathf.Max(0.01f, l.range * l.range));
            Color c = (l.color * l.intensity).linear;
            color[n] = new Vector4(c.r, c.g, c.b, 0f);
            n++;
        }
        Shader.SetGlobalVectorArray(IdPos, pos);
        Shader.SetGlobalVectorArray(IdColor, color);
        Shader.SetGlobalFloat(IdNum, n);
    }

    private void Buscar(Camera cam)
    {
        luces.Clear();
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Point) continue;
            l.cullingMask = 0; // Unity ya no la reparte: la suma el sombreador
            luces.Add(l);
        }
        if (luces.Count <= Max) return;
        // Las más cercanas al punto del suelo que mira la cámara
        Vector3 o = cam.transform.position, d = cam.transform.forward;
        Vector3 foco = o + d * (d.y < -0.05f ? Mathf.Clamp((0.5f - o.y) / d.y, 0f, 200f) : 15f);
        luces.Sort((a, b) => (a.transform.position - foco).sqrMagnitude.CompareTo((b.transform.position - foco).sqrMagnitude));
    }
}
