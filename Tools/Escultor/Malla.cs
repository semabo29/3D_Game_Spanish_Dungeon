// Convierte cada capa en triángulos: rejilla -> superficie suave -> simplificación -> color, brillo y sombra de rincones
public sealed class Malla
{
    public List<V3> P = new(), N = new(); public List<Color> C = new(); public List<(float brillo, float metal, float sombra, float patron)> X = new(); public List<float> Luz = new(); public List<int> T = new();

    static readonly int[,] Aristas = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };

    public static V3 Grad(Func<V3, float> d, V3 p, float e)
    {
        V3 a = new(e, -e, -e), b = new(-e, -e, e), c = new(-e, e, -e), f = new(e, e, e);
        V3 g = a * d(p + a) + b * d(p + b) + c * d(p + c) + f * d(p + f); float l = g.Length(); return l < 1e-12f ? V3.UnitY : g / l;
    }

    public static (List<V3> v, List<int> t) Superficie(Forma f, float res)
    {
        V3 o = f.Min - new V3(res * 2.03f), t = f.Max - f.Min + new V3(res * 4.06f);
        int nx = (int)(t.X / res) + 2, ny = (int)(t.Y / res) + 2, nz = (int)(t.Z / res) + 2;
        while ((long)nx * ny * nz > 40_000_000) { res *= 1.25f; nx = (int)(t.X / res) + 2; ny = (int)(t.Y / res) + 2; nz = (int)(t.Z / res) + 2; }
        float[] g = new float[nx * ny * nz]; Array.Fill(g, 1f); const int B = 6; float diag = B * res * 0.5f * 1.7321f * 1.35f; int bz = (nz + B - 1) / B;
        Parallel.For(0, bz, kb =>
        {
            for (int jb = 0; jb < ny; jb += B) for (int ib = 0; ib < nx; ib += B)
            {
                int k0 = kb * B; float dc = f.D(o + new V3(ib + B * 0.5f, jb + B * 0.5f, k0 + B * 0.5f) * res); bool lejos = Math.Abs(dc) > diag;
                for (int k = k0; k < Math.Min(k0 + B, nz); k++) for (int j = jb; j < Math.Min(jb + B, ny); j++) for (int i = ib; i < Math.Min(ib + B, nx); i++)
                    g[i + nx * (j + ny * k)] = lejos ? dc : f.D(o + new V3(i, j, k) * res);
            }
        });
        var v = new List<V3>(); var tri = new List<int>(); int[] id = new int[g.Length]; Array.Fill(id, -1); float[] c = new float[8];
        for (int k = 0; k < nz - 1; k++) for (int j = 0; j < ny - 1; j++) for (int i = 0; i < nx - 1; i++)
        {
            int b = i + nx * (j + ny * k), m = 0;
            for (int q = 0; q < 8; q++) { c[q] = g[b + (q & 1) + nx * ((q >> 1 & 1) + ny * (q >> 2 & 1))]; if (c[q] < 0) m |= 1 << q; }
            if (m == 0 || m == 255) continue;
            V3 s = V3.Zero; int n = 0;
            for (int e = 0; e < 12; e++)
            {
                int a0 = Aristas[e, 0], a1 = Aristas[e, 1]; if ((c[a0] < 0) == (c[a1] < 0)) continue;
                float u = c[a0] / (c[a0] - c[a1]); V3 p0 = new(a0 & 1, a0 >> 1 & 1, a0 >> 2), p1 = new(a1 & 1, a1 >> 1 & 1, a1 >> 2); s += p0 + (p1 - p0) * u; n++;
            }
            id[b] = v.Count; v.Add(o + (new V3(i, j, k) + s / n) * res);
        }
        int[] st = { 1, nx, nx * ny };
        for (int k = 1; k < nz - 1; k++) for (int j = 1; j < ny - 1; j++) for (int i = 1; i < nx - 1; i++)
        {
            int b = i + nx * (j + ny * k);
            for (int e = 0; e < 3; e++)
            {
                bool d0 = g[b] < 0, d1 = g[b + st[e]] < 0; if (d0 == d1) continue; int u = st[(e + 1) % 3], w = st[(e + 2) % 3];
                int q0 = id[b - u - w], q1 = id[b - w], q2 = id[b], q3 = id[b - u]; if ((q0 | q1 | q2 | q3) < 0) continue;
                // Unity: caras en el sentido de las agujas del reloj
                if (!d0) { tri.Add(q0); tri.Add(q2); tri.Add(q1); tri.Add(q0); tri.Add(q3); tri.Add(q2); }
                else { tri.Add(q0); tri.Add(q1); tri.Add(q2); tri.Add(q0); tri.Add(q2); tri.Add(q3); }
            }
        }
        Parallel.For(0, v.Count, i => v[i] = Pegar(f, v[i], res));
        return (v, tri);
    }

    static V3 Pegar(Forma f, V3 p, float res)
    {
        V3 q = p; for (int k = 0; k < 3; k++) { float d = f.D(q); if (Math.Abs(d) < res * 0.01f) break; q -= Grad(f.D, q, res * 0.2f) * Math.Clamp(d, -res * 0.4f, res * 0.4f); }
        return (q - p).Length() > res ? p : q;
    }

    public static Malla Hacer(Pieza pz, Modelo mo, Forma todo)
    {
        var r = new Malla();
        for (int ci = 0; ci < pz.Capas.Count; ci++)
        {
            Capa ca = pz.Capas[ci]; V3 tam = ca.F.Max - ca.F.Min; float mayor = Math.Max(tam.X, Math.Max(tam.Y, tam.Z));
            float res = ca.Res > 0 ? ca.Res : Math.Clamp(mayor / 60f, 0.004f, 0.05f), tol = (ca.Tol > 0 ? ca.Tol : mo.Tolerancia) * Programa.Aligerar(mo.Nombre);
            var (v, t) = Superficie(ca.F, res); if (v.Count == 0) { Console.WriteLine($"  AVISO {mo.Nombre}/{pz.Nombre} capa {ci}: no sale ninguna superficie (¿res demasiado grande?)"); continue; }
            Color Col(V3 p) => ca.Pinta != null ? ca.Pinta(p) : ca.M.C;
            Color[] col = ca.Pinta != null ? v.Select(Col).ToArray() : null;
            Simplificar.Hacer(ref v, ref t, col, tol);
            // Fuera lo que queda tapado dentro de otra capa de la misma pieza
            var otras = pz.Capas.Where(k => k != ca).Select(k => k.F).ToArray(); bool[] tapado = new bool[v.Count];
            Parallel.For(0, v.Count, i => { foreach (var fo in otras) if (Dentro(fo, v[i])) { tapado[i] = true; break; } });
            if (Programa.Detalle) Console.WriteLine($"    {pz.Nombre} capa {ci}: {t.Count / 3} tris"); int b0 = r.P.Count; int[] nuevo = new int[v.Count]; Array.Fill(nuevo, -1); float azar = Azar.Celda(ci * 7 + 3, pz.Nombre.Length, (int)(tam.X * 991 + ca.F.Min.X * 577 + ca.F.Min.Y * 313));
            var usados = new List<int>();
            for (int i = 0; i < t.Count; i += 3) { if (tapado[t[i]] && tapado[t[i + 1]] && tapado[t[i + 2]]) continue; for (int k = 0; k < 3; k++) { int q = t[i + k]; if (nuevo[q] < 0) { nuevo[q] = b0 + usados.Count; usados.Add(q); } r.T.Add(nuevo[q]); } }
            var pp = new V3[usados.Count]; var nn = new V3[pp.Length]; var cc = new Color[pp.Length]; var ao = new float[pp.Length];
            Parallel.For(0, pp.Length, i => { V3 p = Pegar(ca.F, v[usados[i]], res); V3 n = Grad(ca.F.D, p, res * 0.35f); pp[i] = p; nn[i] = n; cc[i] = Col(p); ao[i] = ca.M.Luz ? 0f : Rincon(todo, p, n, mo.RadioSombra); });
            for (int i = 0; i < pp.Length; i++) { r.P.Add(pp[i]); r.N.Add(nn[i]); r.C.Add(cc[i]); r.Luz.Add(ca.M.Luz ? 1f : 0f); r.X.Add((ca.M.Brillo, ca.M.P == Patron.Ventana ? azar : ca.M.Metal, ao[i], (int)ca.M.P)); }
        }
        return r;
    }

    static bool Dentro(Forma f, V3 p) => p.X > f.Min.X && p.Y > f.Min.Y && p.Z > f.Min.Z && p.X < f.Max.X && p.Y < f.Max.Y && p.Z < f.Max.Z && f.D(p) < -0.003f;

    static float Rincon(Forma f, V3 p, V3 n, float R)
    {
        float s = 0f, w = 1f, tw = 0f;
        for (int i = 1; i <= 5; i++) { float h = R * i / 5f; s += w * Math.Clamp((h - f.D(p + n * h)) / h, 0f, 1f); tw += w; w *= 0.8f; }
        return Math.Clamp(s / tw * 1.15f - 0.05f, 0f, 0.85f);
    }
}

// Colapso de aristas con cuádricas de error (Garland-Heckbert), respetando los cambios de color
static class Simplificar
{
    struct Q { public double a, b, c, d, e, f, g, h, i, j, n; public static Q Plano(V3 n, double w) => new() { a = n.X * n.X, b = n.X * n.Y, c = n.X * n.Z, d = n.X * w, e = n.Y * n.Y, f = n.Y * n.Z, g = n.Y * w, h = n.Z * n.Z, i = n.Z * w, j = w * w, n = 1 };
        public static Q operator +(Q x, Q y) => new() { a = x.a + y.a, b = x.b + y.b, c = x.c + y.c, d = x.d + y.d, e = x.e + y.e, f = x.f + y.f, g = x.g + y.g, h = x.h + y.h, i = x.i + y.i, j = x.j + y.j, n = x.n + y.n };
        public double En(V3 v) => 3.0 / n * (a * v.X * v.X + 2 * b * v.X * v.Y + 2 * c * v.X * v.Z + 2 * d * v.X + e * v.Y * v.Y + 2 * f * v.Y * v.Z + 2 * g * v.Y + h * v.Z * v.Z + 2 * i * v.Z + j); }

    public static void Hacer(ref List<V3> vl, ref List<int> tl, Color[] col, float tol)
    {
        V3[] v = vl.ToArray(); int[] t = tl.ToArray(); int nt = t.Length / 3; Q[] q = new Q[v.Length]; var caras = new List<int>[v.Length]; for (int i = 0; i < v.Length; i++) caras[i] = new(6);
        bool[] muerta = new bool[nt], fuera = new bool[v.Length]; int[] ver = new int[v.Length]; double lim = tol * (double)tol;
        for (int i = 0; i < nt; i++)
        {
            V3 n = V3.Cross(v[t[i * 3 + 1]] - v[t[i * 3]], v[t[i * 3 + 2]] - v[t[i * 3]]); float l = n.Length(); if (l > 1e-14f) n /= l; Q p = Q.Plano(n, -V3.Dot(n, v[t[i * 3]]));
            for (int k = 0; k < 3; k++) { q[t[i * 3 + k]] += p; caras[t[i * 3 + k]].Add(i); }
        }
        var cola = new PriorityQueue<(int a, int b, int va, int vb, V3 p), double>();
        float Dif(int a, int b) { if (col == null) return 0f; Color x = col[a], y = col[b]; return MathF.Sqrt((x.R - y.R) * (x.R - y.R) + (x.G - y.G) * (x.G - y.G) + (x.B - y.B) * (x.B - y.B)); }
        void Poner(int a, int b)
        {
            Q s = q[a] + q[b]; V3 m = (v[a] + v[b]) * 0.5f; double ea = s.En(v[a]), eb = s.En(v[b]), em = s.En(m); V3 p = m; double e = em;
            if (ea < e) { e = ea; p = v[a]; } if (eb < e) { e = eb; p = v[b]; }
            double dc = Dif(a, b) * 0.02; e = Math.Max(e, 0) + dc * dc; if (e <= lim) cola.Enqueue((a, b, ver[a], ver[b], p), e);
        }
        for (int i = 0; i < nt; i++) for (int k = 0; k < 3; k++) { int a = t[i * 3 + k], b = t[i * 3 + (k + 1) % 3]; if (a < b) Poner(a, b); }
        var va = new HashSet<int>(); var vb = new HashSet<int>();
        while (cola.TryDequeue(out var x, out _))
        {
            int a = x.a, b = x.b; if (fuera[a] || fuera[b] || ver[a] != x.va || ver[b] != x.vb) continue;
            va.Clear(); vb.Clear(); foreach (int f in caras[a]) for (int k = 0; k < 3; k++) va.Add(t[f * 3 + k]); foreach (int f in caras[b]) for (int k = 0; k < 3; k++) vb.Add(t[f * 3 + k]);
            int com = 0; foreach (int i in va) if (vb.Contains(i)) com++; if (com != 4 || caras[a].Count + caras[b].Count > 26) continue;
            if (Voltea(a, b, x.p) || Voltea(b, a, x.p)) continue;
            v[a] = x.p; q[a] += q[b]; fuera[b] = true;
            foreach (int f in caras[b]) { bool comp = t[f * 3] == a || t[f * 3 + 1] == a || t[f * 3 + 2] == a; if (comp) { muerta[f] = true; continue; } for (int k = 0; k < 3; k++) if (t[f * 3 + k] == b) t[f * 3 + k] = a; caras[a].Add(f); }
            foreach (int i in va) if (i != a && i != b) caras[i].RemoveAll(f => muerta[f]); caras[a].RemoveAll(f => muerta[f]); ver[a]++;
            va.Clear(); foreach (int f in caras[a]) for (int k = 0; k < 3; k++) va.Add(t[f * 3 + k]); foreach (int i in va) if (i != a) Poner(a, i);
        }
        bool Voltea(int a, int b, V3 p)
        {
            foreach (int f in caras[a])
            {
                int i0 = t[f * 3], i1 = t[f * 3 + 1], i2 = t[f * 3 + 2]; if (i0 == b || i1 == b || i2 == b) continue;
                V3 n0 = V3.Cross(v[i1] - v[i0], v[i2] - v[i0]); V3 p0 = i0 == a ? p : v[i0], p1 = i1 == a ? p : v[i1], p2 = i2 == a ? p : v[i2]; V3 n1 = V3.Cross(p1 - p0, p2 - p0);
                float l = n0.Length() * n1.Length(); if (l < 1e-16f || V3.Dot(n0, n1) < 0.5f * l) return true;
                float per = Math.Max((p1 - p0).LengthSquared(), Math.Max((p2 - p1).LengthSquared(), (p0 - p2).LengthSquared())); if (n1.Length() < per * 0.04f) return true;
            }
            return false;
        }
        int[] mapa = new int[v.Length]; Array.Fill(mapa, -1); vl = new(); tl = new();
        for (int i = 0; i < nt; i++) if (!muerta[i]) for (int k = 0; k < 3; k++) { int s = t[i * 3 + k]; if (mapa[s] < 0) { mapa[s] = vl.Count; vl.Add(v[s]); } tl.Add(mapa[s]); }
    }
}
