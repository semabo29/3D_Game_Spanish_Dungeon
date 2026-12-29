using System.Diagnostics; using System.Reflection;

// dotnet run -c Release [-p:Solo=Archivo] -- [filtros...]   Esculpe los modelos cuyo nombre empiece por algún filtro
// Deja la malla en Assets/Resources/Modelos/<nombre>.bytes y una foto en Tools/Escultor/vistas/<nombre>.png
static class Programa
{
    public static bool Detalle;   // --detalle: triángulos de cada capa
    // El paisaje del fondo se simplifica más: ahí los triángulos cuestan fotogramas y no se ven.
    // En lo que está en primer plano no: se agujerean las chapas finas y se deshilachan las cenefas
    static readonly (string pre, float k)[] Ligeros =
    {
        ("zm_granvia", 2f), ("eixample", 2f), ("hotel", 2f), ("castle", 2f), ("congreso", 2f), ("bullring", 2f),   // sin biseles menudos (ver Obra.Caja)
        ("zm_mountain", 1.8f), ("zm_mesa", 1.8f), ("zm_pine", 1.8f), ("zm_cactus", 1.8f),
    };
    public static float Aligerar(string nombre) { foreach (var (pre, k) in Ligeros) if (nombre.StartsWith(pre)) return k; return 1f; }

    static void Main(string[] args)
    {
        Detalle = args.Contains("--detalle"); args = args.Where(a => !a.StartsWith("--")).ToArray();
        string raiz = Directory.GetCurrentDirectory(); while (!File.Exists(Path.Combine(raiz, "Escultor.csproj"))) raiz = Path.GetDirectoryName(raiz) ?? throw new Exception("Ejecútalo dentro de Tools/Escultor");
        string sal = Path.GetFullPath(Path.Combine(raiz, "../../SpanishDungeon/Assets/Resources/Modelos")), vis = Path.Combine(raiz, "vistas"); Directory.CreateDirectory(sal); Directory.CreateDirectory(vis);
        long total = 0; int n = 0;
        foreach (var me in Assembly.GetExecutingAssembly().GetTypes().SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)).Where(m => m.GetCustomAttribute<EsculturaAttribute>() != null))
        {
            object o = me.Invoke(null, null);
            foreach (Modelo m in o is Modelo u ? new[] { u } : (IEnumerable<Modelo>)o)
            {
                if (args.Length > 0 && !args.Any(a => a.EndsWith('!') ? m.Nombre == a.TrimEnd('!') : m.Nombre.StartsWith(a))) continue;
                var sw = Stopwatch.StartNew(); Forma todo = Forma.Union(m.Piezas.SelectMany(p => p.Capas).Where(c => !c.M.Luz).Select(c => c.F).DefaultIfEmpty(Forma.Bola(V3.Zero, 0.0001f)).ToArray());
                var ms = m.Piezas.Select(p => (p, m: Malla.Hacer(p, m, todo))).ToList(); int tris = ms.Sum(x => x.m.T.Count / 3); long b = Guardar(Path.Combine(sal, m.Nombre + ".bytes"), ms);
                Vista.Foto(Path.Combine(vis, m.Nombre + ".png"), ms); var pts = ms.SelectMany(x => x.m.P).DefaultIfEmpty(); V3 mn = pts.Aggregate(V3.Min), mx = pts.Aggregate(V3.Max);
                Console.WriteLine($"{m.Nombre,-22} {tris,6} tris {b / 1024,4} KB {sw.ElapsedMilliseconds,5} ms  min ({mn.X:0.00},{mn.Y:0.00},{mn.Z:0.00}) max ({mx.X:0.00},{mx.Y:0.00},{mx.Z:0.00})"); total += b; n++;
            }
        }
        Console.WriteLine($"{n} modelos, {total / 1024} KB");
    }

    static long Guardar(string ruta, List<(Pieza p, Malla m)> ms)
    {
        using (var w = new BinaryWriter(File.Create(ruta)))
        {
            w.Write(0x31435345); w.Write((byte)ms.Count);
            foreach (var (p, m) in ms)
            {
                w.Write(p.Nombre); w.Write(p.Padre ?? ""); V3 mn = new(0), t = new(1); if (m.P.Count > 0) { mn = m.P.Aggregate(V3.Min); t = V3.Max(m.P.Aggregate(V3.Max) - mn, new V3(1e-5f)); }
                foreach (V3 v in new[] { p.Pivote, mn, t }) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
                w.Write(m.P.Count); w.Write(m.T.Count); static byte B(float f) => (byte)Math.Clamp(f * 255f + .5f, 0, 255);
                foreach (V3 v in m.P) { V3 q = (v - mn) / t * 65535f; w.Write((ushort)q.X); w.Write((ushort)q.Y); w.Write((ushort)q.Z); }
                foreach (V3 v in m.N) { w.Write((sbyte)(v.X * 127f)); w.Write((sbyte)(v.Y * 127f)); w.Write((sbyte)(v.Z * 127f)); }
                for (int i = 0; i < m.C.Count; i++) { w.Write(B(m.C[i].R)); w.Write(B(m.C[i].G)); w.Write(B(m.C[i].B)); w.Write(B(1f - m.Luz[i])); }
                foreach (var x in m.X) { w.Write(B(x.brillo)); w.Write(B(x.metal)); w.Write(B(x.sombra)); w.Write((byte)x.patron); }
                bool gr = m.P.Count > 65535; foreach (int i in m.T) if (gr) w.Write(i); else w.Write((ushort)i);
            }
        }
        if (!File.Exists(ruta + ".meta")) File.WriteAllText(ruta + ".meta", $"fileFormatVersion: 2\nguid: {Guid.NewGuid():N}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n");
        return new FileInfo(ruta).Length;
    }
}
