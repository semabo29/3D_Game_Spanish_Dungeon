global using V3 = System.Numerics.Vector3;
global using V2 = System.Numerics.Vector2;
using System.Numerics;

// Formas suaves definidas por distancia: D(p) < 0 dentro, > 0 fuera. Unidades: 1 = una casilla del juego.
// Ejes de Unity: x derecha, y arriba, z hacia delante.
public sealed class Forma
{
    public readonly Func<V3, float> D;
    public readonly V3 Min, Max;
    public Forma(Func<V3, float> d, V3 min, V3 max) { D = d; Min = min; Max = max; }

    // ---------- Primitivas ----------
    public static V3 V(float x, float y, float z) => new(x, y, z);

    public static Forma Bola(V3 c, float r) => new(p => (p - c).Length() - r, c - new V3(r), c + new V3(r));

    public static Forma Elipse(V3 c, V3 r) => new(p =>
    {
        V3 q = p - c; float k0 = (q / r).Length(), k1 = (q / (r * r)).Length();
        return k1 < 1e-6f ? -Math.Min(r.X, Math.Min(r.Y, r.Z)) : k0 * (k0 - 1f) / k1;
    }, c - r, c + r);

    // Cápsula con radio distinto en cada extremo: la base de brazos, piernas, dedos, cuernos...
    public static Forma Capsula(V3 a, V3 b, float ra, float rb = -1f)
    {
        if (rb < 0f) rb = ra;
        V3 ba = b - a; float l2 = V3.Dot(ba, ba), rr = ra - rb, a2 = l2 - rr * rr, il2 = 1f / Math.Max(l2, 1e-9f);
        V3 mn = V3.Min(a - new V3(ra), b - new V3(rb)), mx = V3.Max(a + new V3(ra), b + new V3(rb));
        if (a2 <= 1e-9f) return ra > rb ? Bola(a, ra) : Bola(b, rb);
        return new(p =>
        {
            V3 pa = p - a; float y = V3.Dot(pa, ba), z = y - l2;
            V3 w = pa * l2 - ba * y; float x2 = V3.Dot(w, w), y2 = y * y * l2, z2 = z * z * l2;
            float k = Math.Sign(rr) * rr * rr * x2;
            if (Math.Sign(z) * a2 * z2 > k) return MathF.Sqrt(x2 + z2) * il2 - rb;
            if (Math.Sign(y) * a2 * y2 < k) return MathF.Sqrt(x2 + y2) * il2 - ra;
            return (MathF.Sqrt(x2 * a2 * il2) + y * rr) * il2 - ra;
        }, mn, mx);
    }

    // Caja de centro c y MEDIDAS COMPLETAS t, con cantos redondeados
    public static Forma Caja(V3 c, V3 t, float redondeo = 0.01f)
    {
        V3 h = t * 0.5f - new V3(redondeo);
        return new(p =>
        {
            V3 q = V3.Abs(p - c) - h;
            return V3.Max(q, V3.Zero).Length() + Math.Min(Math.Max(q.X, Math.Max(q.Y, q.Z)), 0f) - redondeo;
        }, c - t * 0.5f, c + t * 0.5f);
    }

    // Cilindro o cono truncado de a hasta b, con cantos redondeados
    public static Forma Cilindro(V3 a, V3 b, float ra, float rb = -1f, float redondeo = 0.008f)
    {
        if (rb < 0f) rb = ra;
        float L = (b - a).Length(); V3 u = (b - a) / L; float R = Math.Max(ra, rb);
        a += u * redondeo; b -= u * redondeo; L -= 2 * redondeo; float r1 = Math.Max(ra - redondeo, 1e-4f), r2 = Math.Max(rb - redondeo, 1e-4f);
        return new(p =>
        {
            V3 pa = p - a; float y = V3.Dot(pa, u), x = (pa - u * y).Length();
            float cax = Math.Max(0f, x - (y < L * 0.5f ? r1 : r2)), cay = Math.Abs(y - L * 0.5f) - L * 0.5f;
            float ex = r2 - r1, t = Math.Clamp(((x - r1) * ex + y * L) / (ex * ex + L * L), 0f, 1f);
            float cbx = x - r1 - ex * t, cby = y - L * t;
            float s = cbx < 0f && cay < 0f ? -1f : 1f;
            return s * MathF.Sqrt(Math.Min(cax * cax + cay * cay, cbx * cbx + cby * cby)) - redondeo;
        }, V3.Min(a, b) - new V3(R + redondeo), V3.Max(a, b) + new V3(R + redondeo));
    }

    // Aro: centro, eje, radio mayor y grosor
    public static Forma Aro(V3 c, V3 eje, float R, float r)
    {
        eje = V3.Normalize(eje);
        return new(p => { V3 q = p - c; float y = V3.Dot(q, eje), x = (q - eje * y).Length() - R; return MathF.Sqrt(x * x + y * y) - r; },
            c - new V3(R + r), c + new V3(R + r));
    }

    // Torno: perfil (radio, altura) de abajo arriba, girado alrededor del eje vertical que pasa por c
    public static Forma Torno(V3 c, bool suave, params (float r, float y)[] perfil)
    {
        var pts = perfil.Select(q => new V2(q.r, q.y)).ToList();
        if (suave) pts = Curva(pts, 6);
        pts.Insert(0, new V2(-0.0001f, perfil[0].y)); pts.Add(new V2(-0.0001f, perfil[^1].y));
        V2[] poly = pts.ToArray(); float R = perfil.Max(q => q.r);
        return new(p => { V3 q = p - c; return Poligono(poly, new V2(MathF.Sqrt(q.X * q.X + q.Z * q.Z), q.Y)); },
            c + V(-R, perfil.Min(q => q.y), -R), c + V(R, perfil.Max(q => q.y), R));
    }

    // Silueta 2D (en x,y) con grosor en z, centrada en z. Con suave, los puntos se unen con curvas.
    public static Forma Silueta(float grosor, float redondeo, bool suave, params (float x, float y)[] puntos)
    {
        var l = puntos.Select(q => new V2(q.x, q.y)).ToList();
        if (suave) l = CurvaCerrada(l, 6);
        V2[] poly = l.ToArray(); float h = grosor * 0.5f - redondeo;
        return new(p =>
        {
            float d = Poligono(poly, new V2(p.X, p.Y)) + redondeo, w = Math.Abs(p.Z) - h;
            return Math.Min(Math.Max(d, w), 0f) + new V2(Math.Max(d, 0f), Math.Max(w, 0f)).Length() - redondeo;
        }, V(poly.Min(q => q.X), poly.Min(q => q.Y), -grosor * 0.5f), V(poly.Max(q => q.X), poly.Max(q => q.Y), grosor * 0.5f));
    }

    // Tubo por una curva suave que pasa por los puntos; cada punto lleva su radio
    public static Forma Tubo(params (V3 p, float r)[] puntos)
    {
        var pts = new List<(V3, float)>();
        for (int i = 0; i < puntos.Length - 1; i++)
        {
            var a = puntos[Math.Max(i - 1, 0)]; var b = puntos[i]; var c = puntos[i + 1]; var d = puntos[Math.Min(i + 2, puntos.Length - 1)];
            for (int k = 0; k < 5; k++) { float t = k / 5f; pts.Add((Catmull(a.p, b.p, c.p, d.p, t), b.r + (c.r - b.r) * t)); }
        }
        pts.Add((puntos[^1].p, puntos[^1].r));
        var caps = new List<Forma>();
        for (int i = 0; i < pts.Count - 1; i++) caps.Add(Capsula(pts[i].Item1, pts[i + 1].Item1, pts[i].Item2, pts[i + 1].Item2));
        return Union(caps.ToArray());
    }

    // Texto en mayúsculas (trazo redondeado) centrado en el origen, en el plano x,y y legible mirando hacia +z.
    // Para que se lea desde delante (+z) gíralo 180 grados: .Girar(0,180,0)
    public static Forma Texto(string t, float alto, float grosor)
    {
        float u = alto / 4f, ancho = t.Length * 3f * u - u; var tr = new List<Forma>();
        for (int i = 0; i < t.Length; i++)
            foreach (var (x0, y0, x1, y1) in Letras.Trazos(t[i]))
            {
                V3 o = V(i * 3f * u - ancho * 0.5f, -alto * 0.5f, 0);
                tr.Add(Capsula(o + V(x0 * u, y0 * u, 0), o + V(x1 * u, y1 * u, 0), grosor * 0.5f));
            }
        return tr.Count == 0 ? Bola(V3.Zero, 0.001f) : Union(tr.ToArray());
    }

    // ---------- Combinar ----------
    static float DistCaja(V3 p, V3 mn, V3 mx) => V3.Max(V3.Max(mn - p, p - mx), V3.Zero).Length();

    public static Forma Union(params Forma[] f) => new(p =>
    {
        float d = float.MaxValue;
        foreach (var s in f) if (DistCaja(p, s.Min, s.Max) < d) d = Math.Min(d, s.D(p));
        return d;
    }, f.Select(s => s.Min).Aggregate(V3.Min), f.Select(s => s.Max).Aggregate(V3.Max));

    // Une fundiendo las formas entre sí, como arcilla. k = anchura de la fusión (0.02 - 0.15)
    public static Forma Fundir(float k, params Forma[] f) => new(p =>
    {
        float d = float.MaxValue;
        foreach (var s in f) if (DistCaja(p, s.Min, s.Max) < d + k) d = SMin(d, s.D(p), k);
        return d;
    }, f.Select(s => s.Min).Aggregate(V3.Min) - new V3(k * 0.25f), f.Select(s => s.Max).Aggregate(V3.Max) + new V3(k * 0.25f));

    public Forma Menos(Forma b, float k = 0.004f) => new(p => -SMin(-D(p), b.D(p), k), Min, Max);
    public Forma Corte(Forma b, float k = 0.004f) => new(p => -SMin(-D(p), -b.D(p), k), V3.Max(Min, b.Min), V3.Min(Max, b.Max));
    // Se queda con lo que hay por debajo del plano que pasa por punto y mira hacia normal
    public Forma Recortar(V3 punto, V3 normal, float k = 0.004f) { normal = V3.Normalize(normal); return new(p => -SMin(-D(p), -V3.Dot(p - punto, normal), k), Min, Max); }

    // ---------- Transformar ----------
    public Forma Mover(float x, float y, float z) { V3 t = V(x, y, z); return new(p => D(p - t), Min + t, Max + t); }
    public Forma Mover(V3 t) => Mover(t.X, t.Y, t.Z);
    // Giro en grados alrededor del origen, con el orden de Unity (z, x, y)
    public Forma Girar(float x, float y, float z)
    {
        Quaternion q = Quaternion.CreateFromYawPitchRoll(y * MathF.PI / 180f, x * MathF.PI / 180f, z * MathF.PI / 180f), i = Quaternion.Inverse(q);
        var (mn, mx) = Limites(p => V3.Transform(p, q));
        return new(p => D(V3.Transform(p, i)), mn, mx);
    }
    public Forma GirarEn(V3 c, float x, float y, float z) => Mover(-c).Girar(x, y, z).Mover(c);
    public Forma Escalar(float s) => new(p => D(p / s) * s, Min * s, Max * s);
    public Forma Escalar(float x, float y, float z) { V3 s = V(x, y, z); float m = Math.Min(x, Math.Min(y, z)); return new(p => D(p / s) * m, Min * s, Max * s); }
    // La forma y su reflejo al otro lado de x = 0
    public Forma Doble() { V3 mx = V(Math.Max(Math.Abs(Min.X), Math.Abs(Max.X)), Max.Y, Max.Z); return new(p => Math.Min(D(p), D(V(-p.X, p.Y, p.Z))), V(-mx.X, Min.Y, Min.Z), mx); }
    // Solo el reflejo
    public Forma Reflejo() => new(p => D(V(-p.X, p.Y, p.Z)), V(-Max.X, Min.Y, Min.Z), V(-Min.X, Max.Y, Max.Z));
    public Forma Inflar(float r) => new(p => D(p) - r, Min - new V3(r), Max + new V3(r));
    public Forma Cascara(float g) => new(p => Math.Abs(D(p)) - g * 0.5f, Min - new V3(g), Max + new V3(g));
    // Relieve irregular: arrugas, piedra, pelo. amp en unidades, frec en ondas por unidad
    public Forma Ruido(float amp, float frec, float ex = 1f, float ey = 1f, float ez = 1f) => new(p =>
    {
        float d = D(p); if (d > amp * 4f) return d;
        return d - (Azar.Ruido(V(p.X * ex, p.Y * ey, p.Z * ez) * frec) - 0.5f) * 2f * amp;
    }, Min - new V3(amp), Max + new V3(amp));
    // Relieve a medida: desplaza la superficie hacia fuera lo que diga f(p)
    public Forma Relieve(float max, Func<V3, float> f) => new(p => { float d = D(p); return d > max * 4f ? d : d - f(p); }, Min - new V3(max), Max + new V3(max));
    // Deforma el espacio: f recibe el punto final y devuelve el punto original
    public Forma Deformar(Func<V3, V3> f, V3 min, V3 max, float seguridad = 0.7f) => new(p => D(f(p)) * seguridad, min, max);

    (V3, V3) Limites(Func<V3, V3> f)
    {
        V3 a = new(float.MaxValue), b = new(float.MinValue);
        for (int i = 0; i < 8; i++) { V3 q = f(V((i & 1) > 0 ? Max.X : Min.X, (i & 2) > 0 ? Max.Y : Min.Y, (i & 4) > 0 ? Max.Z : Min.Z)); a = V3.Min(a, q); b = V3.Max(b, q); }
        return (a, b);
    }

    public static float SMin(float a, float b, float k)
    {
        if (k <= 0f || a == float.MaxValue) return Math.Min(a, b);
        float h = Math.Max(k - Math.Abs(a - b), 0f) / k; return Math.Min(a, b) - h * h * k * 0.25f;
    }

    static float Poligono(V2[] v, V2 p)
    {
        float d = V2.DistanceSquared(p, v[0]), s = 1f;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
        {
            V2 e = v[j] - v[i], w = p - v[i]; V2 b = w - e * Math.Clamp(V2.Dot(w, e) / Math.Max(V2.Dot(e, e), 1e-12f), 0f, 1f);
            d = Math.Min(d, V2.Dot(b, b));
            bool c1 = p.Y >= v[i].Y, c2 = p.Y < v[j].Y, c3 = e.X * w.Y > e.Y * w.X;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
        }
        return s * MathF.Sqrt(d);
    }
    static V3 Catmull(V3 a, V3 b, V3 c, V3 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    static V2 Catmull(V2 a, V2 b, V2 c, V2 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    static List<V2> Curva(List<V2> l, int n)
    {
        var r = new List<V2>();
        for (int i = 0; i < l.Count - 1; i++) for (int k = 0; k < n; k++) { V2 q = Catmull(l[Math.Max(i - 1, 0)], l[i], l[i + 1], l[Math.Min(i + 2, l.Count - 1)], k / (float)n); r.Add(new V2(Math.Max(q.X, 0f), q.Y)); }
        r.Add(l[^1]); return r;
    }
    static List<V2> CurvaCerrada(List<V2> l, int n)
    {
        var r = new List<V2>(); int c = l.Count;
        for (int i = 0; i < c; i++) for (int k = 0; k < n; k++) r.Add(Catmull(l[(i + c - 1) % c], l[i], l[(i + 1) % c], l[(i + 2) % c], k / (float)n));
        return r;
    }
}

public static class Azar
{
    static float H(int x, int y, int z) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; } }
    // Ruido suave 0..1
    public static float Ruido(V3 p)
    {
        int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), z = (int)MathF.Floor(p.Z); V3 f = p - new V3(x, y, z); f = f * f * (new V3(3f) - 2f * f);
        float L(float a, float b, float t) => a + (b - a) * t;
        return L(L(L(H(x, y, z), H(x + 1, y, z), f.X), L(H(x, y + 1, z), H(x + 1, y + 1, z), f.X), f.Y), L(L(H(x, y, z + 1), H(x + 1, y, z + 1), f.X), L(H(x, y + 1, z + 1), H(x + 1, y + 1, z + 1), f.X), f.Y), f.Z);
    }
    public static float Celda(float a, float b = 0, float c = 0) => H((int)MathF.Floor(a), (int)MathF.Floor(b), (int)MathF.Floor(c));
}

static class Letras
{
    // Trazos en una rejilla de 2 de ancho por 4 de alto
    static readonly Dictionary<char, string> T = new()
    {
        ['A'] = "00-03 03-14 14-23 23-20 02-22", ['B'] = "00-04 04-13 13-02 02-12 12-21 21-10 10-00", ['C'] = "24-04 04-00 00-20", ['D'] = "00-04 04-14 14-23 23-21 21-10 10-00",
        ['E'] = "24-04 04-00 00-20 02-12", ['F'] = "24-04 04-00 02-12", ['G'] = "24-04 04-00 00-20 20-22 22-12", ['H'] = "00-04 20-24 02-22", ['I'] = "10-14", ['J'] = "24-21 21-10 10-01",
        ['K'] = "00-04 24-02 02-20", ['L'] = "04-00 00-20", ['M'] = "00-04 04-12 12-24 24-20", ['N'] = "00-04 04-20 20-24", ['Ñ'] = "00-03 03-20 20-23 04-24", ['O'] = "00-04 04-24 24-20 20-00",
        ['P'] = "00-04 04-24 24-22 22-02", ['Q'] = "00-04 04-24 24-20 20-00 11-20", ['R'] = "00-04 04-24 24-22 22-02 02-20", ['S'] = "24-04 04-02 02-22 22-20 20-00", ['T'] = "10-14 04-24",
        ['U'] = "04-00 00-20 20-24", ['V'] = "04-10 10-24", ['W'] = "04-00 00-12 12-20 20-24", ['X'] = "00-24 04-20", ['Y'] = "04-12 24-12 12-10", ['Z'] = "04-24 24-00 00-20",
        ['0'] = "00-04 04-24 24-20 20-00", ['1'] = "03-14 14-10", ['2'] = "04-24 24-22 22-02 02-00 00-20", ['3'] = "04-24 24-20 20-00 02-22", ['4'] = "04-02 02-22 24-20", ['5'] = "24-04 04-02 02-22 22-20 20-00",
        ['6'] = "24-04 04-00 00-20 20-22 22-02", ['7'] = "04-24 24-10", ['8'] = "00-04 04-24 24-20 20-00 02-22", ['9'] = "22-02 02-04 04-24 24-20 20-00", ['-'] = "02-22", ['!'] = "14-12 10-10", ['.'] = "10-10",
        ['€'] = "24-04 04-00 00-20 02-12 03-13", ['%'] = "00-24 04-04 20-20", ['$'] = "24-04 04-02 02-22 22-20 20-00 10-14",
    };
    public static IEnumerable<(float, float, float, float)> Trazos(char c)
    {
        if (!T.TryGetValue(char.ToUpperInvariant(c), out string s)) yield break;
        foreach (string t in s.Split(' ')) yield return (t[0] - '0', t[1] - '0', t[3] - '0', t[4] - '0');
    }
}
