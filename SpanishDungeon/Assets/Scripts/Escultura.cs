using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

// Modelos esculpidos (formas suaves con piel, tela, metal...) que sustituyen a los de cubos.
// Los genera Tools/Escultor y se guardan en Resources/Modelos/<nombre>.bytes.
// Se piden con el mismo nombre que tenía el modelo voxel: si no hay escultura, se usa el de siempre.
public static class Escultura
{
    public class Pieza
    {
        public string nombre, padre;
        public Vector3 pivote;
        public Mesh malla;      // vértices respecto al pivote
    }

    private class Datos
    {
        public string nombre, padre;
        public Vector3 pivote;
        public Vector3[] v, n;
        public Color32[] c;
        public Vector4[] m;     // brillo, metal (o azar de la ventana), sombra de rincón, patrón
        public int[] t;
    }

    private static readonly Dictionary<string, List<Datos>> cargados = new Dictionary<string, List<Datos>>();
    private static readonly Dictionary<string, List<Pieza>> piezas = new Dictionary<string, List<Pieza>>();
    private static readonly Dictionary<string, Mesh> unidas = new Dictionary<string, Mesh>();

    public static bool Existe(string nombre) => Cargar(nombre) != null;

    private static List<Datos> Cargar(string nombre)
    {
        if (cargados.TryGetValue(nombre, out List<Datos> d)) return d;
        TextAsset ta = Resources.Load<TextAsset>("Modelos/" + nombre);
        d = ta != null ? Leer(ta.bytes) : null;
        cargados[nombre] = d;
        if (ta != null) Resources.UnloadAsset(ta);
        return d;
    }

    private static List<Datos> Leer(byte[] bytes)
    {
        using (BinaryReader r = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8))
        {
            if (r.ReadInt32() != 0x31435345) return null;
            int count = r.ReadByte();
            List<Datos> l = new List<Datos>(count);
            Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int k = 0; k < count; k++)
            {
                Datos d = new Datos { nombre = r.ReadString(), padre = r.ReadString(), pivote = V() };
                Vector3 mn = V(), size = V() / 65535f;
                int nv = r.ReadInt32(), nt = r.ReadInt32();
                d.v = new Vector3[nv]; d.n = new Vector3[nv]; d.c = new Color32[nv]; d.m = new Vector4[nv]; d.t = new int[nt];
                for (int i = 0; i < nv; i++) d.v[i] = mn + new Vector3(r.ReadUInt16() * size.x, r.ReadUInt16() * size.y, r.ReadUInt16() * size.z);
                for (int i = 0; i < nv; i++) d.n[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
                for (int i = 0; i < nv; i++) d.c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                for (int i = 0; i < nv; i++) d.m[i] = new Vector4(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte());
                bool big = nv > 65535;
                for (int i = 0; i < nt; i++) d.t[i] = big ? r.ReadInt32() : r.ReadUInt16();
                l.Add(d);
            }
            return l;
        }
    }

    private static Mesh Crear(string nombre, Vector3[] v, Vector3[] n, Color32[] c, Vector4[] m, int[] t)
    {
        Mesh mesh = new Mesh { name = nombre };
        if (v.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = v;
        mesh.normals = n;
        mesh.colors32 = c;
        mesh.SetUVs(0, new List<Vector4>(m));
        mesh.triangles = t;
        mesh.RecalculateBounds();
        return mesh;
    }

    // Piezas articuladas (Tronco, Cabeza, BrazoI...), o null si el modelo es de una sola pieza
    public static List<Pieza> Piezas(string nombre)
    {
        if (piezas.TryGetValue(nombre, out List<Pieza> l)) return l;
        List<Datos> ds = Cargar(nombre);
        if (ds != null && ds.Count > 1)
        {
            l = new List<Pieza>();
            foreach (Datos d in ds)
            {
                Vector3[] v = new Vector3[d.v.Length];
                for (int i = 0; i < v.Length; i++) v[i] = d.v[i] - d.pivote;
                l.Add(new Pieza { nombre = d.nombre, padre = d.padre, pivote = d.pivote, malla = Crear(nombre + "/" + d.nombre, v, d.n, d.c, d.m, d.t) });
            }
        }
        piezas[nombre] = l;
        return l;
    }

    // Todo el modelo en una malla. Acepta los nombres con los que se pedían los voxel:
    //   "house3True"      -> escultura "house3" (o la variante que toque) con las ventanas encendidas
    //   "banderinFF0000"  -> escultura "banderin" teñida de rojo
    public static Mesh Malla(string clave)
    {
        if (unidas.TryGetValue(clave, out Mesh hecha) && hecha != null) return hecha;
        string nombre = clave;
        bool noche = false;
        Color? tinte = null;
        if (Cargar(nombre) == null)
        {
            if (nombre.EndsWith("True")) { noche = true; nombre = nombre.Substring(0, nombre.Length - 4); }
            else if (nombre.EndsWith("False")) nombre = nombre.Substring(0, nombre.Length - 5);
            if (Cargar(nombre) == null && nombre.Length > 6 && ColorUtility.TryParseHtmlString("#" + nombre.Substring(nombre.Length - 6), out Color c))
            {
                tinte = c;
                nombre = nombre.Substring(0, nombre.Length - 6);
            }
            // "hotel3BAR" -> "hotelBAR": el letrero manda sobre la variante
            if (Cargar(nombre) == null && nombre.StartsWith("hotel")) nombre = "hotel" + nombre.Substring(5).TrimStart('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            if (Cargar(nombre) == null) nombre = Variante(nombre);
        }
        List<Datos> ds = nombre != null ? Cargar(nombre) : null;
        if (ds == null) return null;

        int nv = 0, nt = 0;
        foreach (Datos d in ds) { nv += d.v.Length; nt += d.t.Length; }
        Vector3[] v = new Vector3[nv], n = new Vector3[nv];
        Color32[] col = new Color32[nv];
        Vector4[] m = new Vector4[nv];
        int[] t = new int[nt];
        int bv = 0, bt = 0;
        foreach (Datos d in ds)
        {
            d.v.CopyTo(v, bv); d.n.CopyTo(n, bv); d.c.CopyTo(col, bv); d.m.CopyTo(m, bv);
            for (int i = 0; i < d.t.Length; i++) t[bt + i] = d.t[i] + bv;
            bv += d.v.Length; bt += d.t.Length;
        }
        for (int i = 0; i < nv; i++)
        {
            if (tinte.HasValue) { Color c = col[i]; float a = c.a; c *= tinte.Value; c.a = a; col[i] = c; }
            if (Mathf.RoundToInt(m[i].w) == 6)
            {
                // Dos de cada tres ventanas, encendidas de noche
                if (noche && m[i].y > 0.35f) col[i] = m[i].y > 0.75f ? new Color32(255, 214, 140, 0) : new Color32(255, 184, 92, 0);
                m[i].y = 0f;
            }
        }
        Mesh mesh = Crear(clave, v, n, col, m, t);
        unidas[clave] = mesh;
        return mesh;
    }

    // "palm5" con solo tres palmeras esculpidas -> "palm2"
    private static string Variante(string nombre)
    {
        int i = nombre.Length;
        while (i > 0 && char.IsDigit(nombre[i - 1])) i--;
        if (i == nombre.Length) return null;
        string raiz = nombre.Substring(0, i);
        if (!int.TryParse(nombre.Substring(i), out int k)) return null;
        int total = 0;
        while (total < 12 && Cargar(raiz + total) != null) total++;
        if (total > 0) return raiz + (k % total);
        return Cargar(raiz) != null ? raiz : null;
    }

    // ---------- Prefabs que venían de MagicaVoxel ----------

    private struct Traje
    {
        public string nombre; public float suelo, giro; public int variantes; public bool montada;
        public Traje(string nombre, float suelo, float giro = 0f, int variantes = 0, bool montada = false) { this.nombre = nombre; this.suelo = suelo; this.giro = giro; this.variantes = variantes; this.montada = montada; }
    }

    // Hijo del prefab -> escultura, altura a la que apoya respecto al centro del prefab y giro.
    // "montada": conserva la colocación del prefab (piezas que se mueven o giran solas)
    private static readonly Dictionary<string, Traje> trajes = new Dictionary<string, Traje>
    {
        { "Torrento", new Traje("torrento", -0.5f) },
        { "personaje_chandal_parodia", new Traje("carterista", -0.5f, 0f, 3) },
        { "guiri", new Traje("guiri", -0.5f, 0f, 3) },
        { "Pedro", new Traje("presidente", -0.5f) },
        { "toro", new Traje("toro", -0.5f) },
        { "Multa", new Traje("multa", 0f) },
        { "Radar", new Traje("radar", -0.5f) },
        { "boca_de_incendios", new Traje("boca_incendios", -0.5f) },
        { "cerveza", new Traje("cerveza_rota", -0.5f) },
        { "Enemigo_basico", new Traje("coche_policia", -0.5f) },
        { "moneda_oro", new Traje("moneda", 0.08f) },
        { "Door", new Traje("puerta", -1f) },
        { "mesa_mitin_esoe", new Traje("mesa_mitin", -0.5f, 180f) },
        { "puesto_de_loteria", new Traje("puesto_loteria", -0.5f, 180f) },
        { "Tile", new Traje("losa", -1f, 0f, 4) },
        { "Wall", new Traje("muro", -1f, 0f, 3) },
        { "MolinoBase", new Traje("trampa_molino", -1f) },
        { "Aspa", new Traje("trampa_aspa", 0f, 0f, 0, true) },
        { "BaseTrampa1", new Traje("trampa_base", -1f) },
        { "Pinchos", new Traje("trampa_pinchos", 0f, 0f, 0, true) },
    };

    // Cambia el modelo de un prefab recién creado. La lógica, los choques y los nombres no se tocan.
    // zona: 11 nieve, 12 arena, 13 ciudad; el suelo y los muros tienen piedra propia en cada una
    public static void Vestir(GameObject raiz, int zona = 0)
    {
        string piedra = zona == 11 ? "_nieve" : zona == 12 ? "_arena" : zona == 13 ? "_ciudad" : "";
        foreach (MeshFilter mf in raiz.GetComponentsInChildren<MeshFilter>(true))
        {
            Transform caja = mf.transform.parent;
            if (caja == null || mf.gameObject == raiz || !trajes.TryGetValue(caja.name, out Traje tr)) continue;
            MeshRenderer mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || mr.sharedMaterial == VoxelLib.Lit) continue;
            string nombre = tr.nombre;
            if (piedra != "" && (nombre == "losa" || nombre == "muro") && Existe(nombre + piedra + "0")) nombre += piedra;
            if (tr.variantes > 0)
            {
                int total = 0;
                while (total < tr.variantes && Existe(nombre + total)) total++;
                if (total > 0) nombre += UnityEngine.Random.Range(0, total);
            }
            Mesh m = Malla(nombre);
            if (m == null) continue;
            if (!tr.montada)
            {
                Vector3 s = caja.parent.lossyScale;
                caja.position = raiz.transform.position + raiz.transform.up * tr.suelo;
                caja.rotation = raiz.transform.rotation * Quaternion.Euler(0f, tr.giro, 0f);
                caja.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
                mf.transform.localPosition = Vector3.zero;
                mf.transform.localRotation = Quaternion.identity;
                mf.transform.localScale = Vector3.one;
            }
            mf.sharedMesh = m;
            mr.sharedMaterials = new[] { VoxelLib.Lit };
            // El suelo solo haría sombra hacia abajo, donde no hay nada
            bool suelo = tr.nombre == "losa" || tr.nombre == "trampa_base";
            mr.shadowCastingMode = suelo ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
        }
    }
}
