using System.Diagnostics; using System.Numerics; using System.Reflection;
using static Forma;

// Edificios y fondos. EL FRENTE MIRA A -Z. Casi solo se ve la fachada, así que por detrás van lisos.
// La arquitectura se construye con polígonos exactos (paredes planas, vanos, biseles, tejas): sale mucho más limpia y barata que por
// distancias. Lo orgánico (leones, campanas, coches) sí va con Forma, mediante Obra.Org. Cada método guarda sus modelos él mismo.
static class Edificios
{
    // ================================================================ Taller de albañilería
    sealed class Obra
    {
        public readonly string Nombre; public float Z; public Matrix4x4 T = Matrix4x4.Identity; public Func<V3, V3> Curva;   // Z = plano de fachada
        readonly Malla m = new(); readonly List<bool> auto = new(); readonly List<Forma> bultos = new(); readonly Pieza org = new() { Nombre = "Todo" };
        readonly List<(float x, float y, float w, float h, float arco)> vanos = new(); int nv;
        public Obra(string n) { Nombre = n; }

        // ---------- Triángulos. El sentido se corrige solo según las normales. sombra < 0: se calcula sola
        public void Tri(V3 a, V3 b, V3 c, V3 na, V3 nb, V3 nc, Mat k, Color ca, Color cb, Color cc, float sa = -1, float sb = -1, float sc = -1)
        {
            if (V3.Dot(V3.Cross(b - a, c - a), na + nb + nc) < 0) { (b, c) = (c, b); (nb, nc) = (nc, nb); (cb, cc) = (cc, cb); (sb, sc) = (sc, sb); }
            int i = m.P.Count; void Ver(V3 p, V3 n, Color q, float s) { m.P.Add(V3.Transform(p, T)); m.N.Add(V3.Normalize(V3.TransformNormal(n, T))); m.C.Add(q); m.Luz.Add(k.Luz ? 1 : 0); auto.Add(s < 0 && !k.Luz); m.X.Add((k.Brillo, k.Metal, k.Luz ? 0 : Math.Max(s, 0), (int)k.P)); }
            if (V3.Cross(b - a, c - a).LengthSquared() < 1e-14f) return; Ver(a, na, ca, sa); Ver(b, nb, cb, sb); Ver(c, nc, cc, sc); m.T.Add(i); m.T.Add(i + 1); m.T.Add(i + 2);
        }
        public void Quad(V3 a, V3 b, V3 c, V3 d, V3 n, Mat k, float s = -1, Color? arriba = null, float s2 = -2)
        {   // a-b abajo, c-d arriba (el color y la sombra de arriba pueden ser otros)
            Color t = arriba ?? k.C; if (s2 < -1) s2 = s; int i = m.P.Count; Tri(a, b, c, n, n, n, k, k.C, k.C, t, s, s, s2); Tri(a, c, d, n, n, n, k, k.C, t, t, s, s2, s2);
        }
        void Suave(V3 a, V3 b, V3 c, V3 d, V3 na, V3 nb, V3 nc, V3 nd, Mat k, Color? q = null) { Color x = q ?? k.C; Tri(a, b, c, na, nb, nc, k, x, x, x); Tri(a, c, d, na, nc, nd, k, x, x, x); }
        public void Bulto(Forma f) { if (T.IsIdentity) bultos.Add(f); }

        // Caja biselada. caras: F frente, B detrás, T arriba, D abajo, L izquierda, R derecha
        public void Caja(float x, float y, float z, float w, float h, float d, Mat k, float b = .006f, string caras = "FTLR")
        {
            Bulto(Forma.Caja(V(x, y, z), V(w, h, d), .001f)); V3 c = V(x, y, z), e = V(w, h, d) / 2; b = Math.Min(b, Math.Min(w, Math.Min(h, d)) * .35f); if (Programa.Aligerar(Nombre) >= 2f && Math.Min(w, Math.Min(h, d)) < .05f) b = 0f;   // de lejos no se ve
            var ns = new List<(V3 n, V3 u, V3 v, float a, float eu, float ev, char q)> { (-V3.UnitZ, V3.UnitX, V3.UnitY, e.Z, e.X, e.Y, 'F'), (V3.UnitZ, V3.UnitX, V3.UnitY, e.Z, e.X, e.Y, 'B'), (V3.UnitY, V3.UnitX, V3.UnitZ, e.Y, e.X, e.Z, 'T'), (-V3.UnitY, V3.UnitX, V3.UnitZ, e.Y, e.X, e.Z, 'D'), (-V3.UnitX, V3.UnitZ, V3.UnitY, e.X, e.Z, e.Y, 'L'), (V3.UnitX, V3.UnitZ, V3.UnitY, e.X, e.Z, e.Y, 'R') };
            ns = ns.Where(q => caras.Contains(q.q)).ToList();
            float R(V3 dir) => b > 0 && ns.Any(q => V3.Dot(q.n, dir) > .5f) ? b : 0f;   // solo se bisela contra caras que existen
            foreach (var q in ns)
            {
                float u0 = q.eu - R(-q.u), u1 = q.eu - R(q.u), v0 = q.ev - R(-q.v), v1 = q.ev - R(q.v); V3 o = c + q.n * q.a;
                Quad(o - q.u * u0 - q.v * v0, o + q.u * u1 - q.v * v0, o + q.u * u1 + q.v * v1, o - q.u * u0 + q.v * v1, q.n, k);
            }
            if (b <= 0) return; float E(V3 n) => Math.Abs(V3.Dot(n, e));
            for (int i = 0; i < ns.Count; i++) for (int j = i + 1; j < ns.Count; j++)
            {
                V3 n1 = ns[i].n, n2 = ns[j].n; if (Math.Abs(V3.Dot(n1, n2)) > .5f) continue; V3 t = V3.Abs(V3.Cross(n1, n2)); float l0 = E(t) - R(-t), l1 = E(t) - R(t);
                V3 p1 = c + n1 * E(n1) + n2 * (E(n2) - b), p2 = c + n1 * (E(n1) - b) + n2 * E(n2); Suave(p1 - t * l0, p1 + t * l1, p2 + t * l1, p2 - t * l0, n1, n1, n2, n2, k);
                for (int s = j + 1; s < ns.Count; s++) { V3 n3 = ns[s].n; if (Math.Abs(V3.Dot(n1, n3)) > .5f || Math.Abs(V3.Dot(n2, n3)) > .5f) continue; V3 g = c + n1 * (E(n1) - b) + n2 * (E(n2) - b) + n3 * (E(n3) - b); Tri(g + n1 * b, g + n2 * b, g + n3 * b, n1, n2, n3, k, k.C, k.C, k.C); }
            }
        }
        // Pieza pegada a la fachada: centrada en x,y y saliendo lo que diga sale
        public void Fac(float x, float y, float w, float h, float sale, Mat k, float b = .006f, string caras = "FTLR") => Caja(x, y, Z - sale / 2 + .001f, w, h, sale + .002f, k, b, caras);
        public void Barra(float x, float y, float z, float w, float h, float d, Mat k) => Caja(x, y, z, w, h, d, k, 0, w > h ? "FT" : "FLR");

        // Dibujo 2D con grosor (frente en z0, fondo en z1), con bisel delante
        public void Extr(IList<V2> p, float z0, float z1, Mat k, float b = 0f, bool dorso = false, float suave = .8f, bool cantos = true)
        {
            float area = 0; for (int i = 0; i < p.Count; i++) { V2 a = p[i], q = p[(i + 1) % p.Count]; area += a.X * q.Y - q.X * a.Y; } if (area < 0) p = p.Reverse().ToList(); int n = p.Count;
            V2 No(int i) { V2 e = p[(i + 1) % n] - p[(i + n) % n]; return V2.Normalize(new V2(e.Y, -e.X)); }
            var ins = new V2[n]; for (int i = 0; i < n; i++) { V2 a = No((i + n - 1) % n), c = No(i), s = a + c; ins[i] = p[i] - (s.Length() < 1e-3f ? V2.Zero : V2.Normalize(s) * Math.Min(2.5f * b, b / Math.Max(.3f, V2.Normalize(s).X * c.X + V2.Normalize(s).Y * c.Y))); }
            foreach (var (a, c, d) in Orejas(ins)) { V3 A(int i, float z) => V(ins[i].X, ins[i].Y, z); Tri(A(a, z0), A(c, z0), A(d, z0), -V3.UnitZ, -V3.UnitZ, -V3.UnitZ, k, k.C, k.C, k.C); }
            if (dorso) foreach (var (a, c, d) in Orejas(p)) { V3 A(int i) => V(p[i].X, p[i].Y, z1); Tri(A(a), A(c), A(d), V3.UnitZ, V3.UnitZ, V3.UnitZ, k, k.C, k.C, k.C); }
            if (cantos) for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; V2 e = No(i), ea = No((i + n - 1) % n), eb = No(j); V2 q0 = V2.Dot(e, ea) > suave ? V2.Normalize(e + ea) : e, q1 = V2.Dot(e, eb) > suave ? V2.Normalize(e + eb) : e;
                V3 n0 = V(q0.X, q0.Y, 0), n1 = V(q1.X, q1.Y, 0), a = V(p[i].X, p[i].Y, z0 + b), c = V(p[j].X, p[j].Y, z0 + b); Suave(a, c, V(c.X, c.Y, z1), V(a.X, a.Y, z1), n0, n1, n1, n0, k);
                if (b > 0) Suave(V(ins[i].X, ins[i].Y, z0), V(ins[j].X, ins[j].Y, z0), c, a, -V3.UnitZ, -V3.UnitZ, n1, n0, k);
            }
        }
        // Lo mismo tumbado: contorno en planta (x,z), de y0 a y1, con tapa arriba
        public void Planta(IList<V2> p, float y0, float y1, Mat k, float b = 0f, float suave = .8f, bool debajo = false)
        {
            var g = T; T = new Matrix4x4(1, 0, 0, 0, 0, 0, 1, 0, 0, -1, 0, 0, 0, 0, 0, 1) * T; Extr(p, -y1, -y0, k, b, debajo, suave); T = g;
            Bulto(new Forma(q => Math.Max(Math.Max(y0 - q.Y, q.Y - y1), DentroPol(p, new V2(q.X, q.Z))), V(p.Min(q => q.X), y0, p.Min(q => q.Y)), V(p.Max(q => q.X), y1, p.Max(q => q.Y))));
        }
        static float DentroPol(IList<V2> v, V2 p) { float d = float.MaxValue; bool s = false; for (int i = 0, j = v.Count - 1; i < v.Count; j = i++) { V2 e = v[j] - v[i], w = p - v[i], b = w - e * Math.Clamp(V2.Dot(w, e) / Math.Max(V2.Dot(e, e), 1e-9f), 0, 1); d = Math.Min(d, b.Length()); if ((v[i].Y > p.Y) != (v[j].Y > p.Y) && p.X < (v[j].X - v[i].X) * (p.Y - v[i].Y) / (v[j].Y - v[i].Y) + v[i].X) s = !s; } return s ? -d : d; }
        static List<(int, int, int)> Orejas(IList<V2> p)
        {
            var r = new List<(int, int, int)>(); var l = Enumerable.Range(0, p.Count).ToList(); float X(V2 a, V2 b, V2 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); int tope = 5000;
            while (l.Count > 3 && tope-- > 0)
            {
                int mejor = -1; float q = -1;
                for (int i = 0; i < l.Count; i++) { V2 a = p[l[(i + l.Count - 1) % l.Count]], b = p[l[i]], c = p[l[(i + 1) % l.Count]]; float ar = X(a, b, c); if (ar <= 1e-10f) continue; bool ok = true; foreach (int k in l) { V2 w = p[k]; if (w == a || w == b || w == c) continue; if (X(a, b, w) >= -1e-9f && X(b, c, w) >= -1e-9f && X(c, a, w) >= -1e-9f) { ok = false; break; } } if (!ok) continue; float f = ar / Math.Max((a - c).LengthSquared(), Math.Max((a - b).LengthSquared(), (b - c).LengthSquared())); if (f > q) { q = f; mejor = i; } }
                if (mejor < 0) { mejor = 0; for (int i = 0; i < l.Count; i++) if (Math.Abs(X(p[l[(i + l.Count - 1) % l.Count]], p[l[i]], p[l[(i + 1) % l.Count]])) < 1e-9f) mejor = i; }
                r.Add((l[(mejor + l.Count - 1) % l.Count], l[mejor], l[(mejor + 1) % l.Count])); l.RemoveAt(mejor);
            }
            if (l.Count == 3) r.Add((l[0], l[1], l[2])); return r;
        }
        // Perfil girado (radio, altura). Con pocos lados y facetado salen pirámides y ochavados. col(i) = color de cada gajo
        public void Torno(V3 c, int lados, Mat k, (float r, float y)[] f, bool facetado = false, float giro = 0f, float a0 = 0f, float a1 = 360f, Func<int, Color> col = null, Forma bulto = null)
        {
            var no = new V2[f.Length - 1]; for (int i = 0; i < no.Length; i++) no[i] = V2.Normalize(new V2(f[i + 1].y - f[i].y + 1e-6f, f[i].r - f[i + 1].r)); float da = (a1 - a0) / lados;
            for (int i = 0; i < no.Length; i++)
            {
                V2 n0 = i > 0 && V2.Dot(no[i], no[i - 1]) > .7f ? V2.Normalize(no[i] + no[i - 1]) : no[i], n1 = i < no.Length - 1 && V2.Dot(no[i], no[i + 1]) > .7f ? V2.Normalize(no[i] + no[i + 1]) : no[i];
                for (int s = 0; s < lados; s++)
                {
                    float t0 = (giro + a0 + da * s) * MathF.PI / 180, t1 = t0 + da * MathF.PI / 180, tm = (t0 + t1) / 2, u0 = facetado ? tm : t0, u1 = facetado ? tm : t1; V3 P(float t, (float r, float y) q) => c + V(MathF.Sin(t) * q.r, q.y, -MathF.Cos(t) * q.r); V3 N(float t, V2 n) => V(MathF.Sin(t) * n.X, n.Y, -MathF.Cos(t) * n.X);
                    Suave(P(t0, f[i]), P(t1, f[i]), P(t1, f[i + 1]), P(t0, f[i + 1]), N(u0, n0), N(u1, n0), N(u1, n1), N(u0, n1), k, col?.Invoke(s));
                }
            }
            float R = f.Max(q => q.r); Bulto(bulto ?? Forma.Torno(c, false, f.Select(q => (Math.Max(q.r, .0005f), q.y)).ToArray()));
        }
        public void Bola(V3 c, V3 r, Mat k, int lados = 7, int anillos = 4)
        {
            V3 P(int i, int j) { float a = MathF.PI * i / anillos, b = 2 * MathF.PI * j / lados; return V(MathF.Sin(a) * MathF.Sin(b), MathF.Cos(a), -MathF.Sin(a) * MathF.Cos(b)); }
            for (int i = 0; i < anillos; i++) for (int j = 0; j < lados; j++) { V3 a = P(i, j), b = P(i, j + 1), d = P(i + 1, j + 1), e = P(i + 1, j); Suave(c + a * r, c + b * r, c + d * r, c + e * r, a / r, b / r, d / r, e / r, k); }
        }
        public void Bola(V3 c, float r, Mat k, int lados = 7, int anillos = 4) => Bola(c, new V3(r), k, lados, anillos);
        public void Bombilla(float x, float y, float z, float r, Color c) => Bola(V(x, y, z), r, Mat.Brilla(c), 4, 2);
        // Tubo de varios lados por una línea de puntos
        public void Tubo(Mat k, int lados, float r, params V3[] p) => Tubo(k, lados, p.Select(q => (q, r)).ToArray());
        public void Tubo(Mat k, int lados, params (V3 p, float r)[] p)
        {
            V3 u = V3.Zero; V3[] an = null, nn = null;
            for (int i = 0; i < p.Length; i++)
            {
                V3 d = V3.Normalize(p[Math.Min(i + 1, p.Length - 1)].p - p[Math.Max(i - 1, 0)].p); if (i == 0) u = Math.Abs(d.Y) > .9f ? V3.UnitX : V3.UnitY; u = V3.Normalize(u - d * V3.Dot(u, d)); V3 w = V3.Cross(d, u);
                var ne = new V3[lados]; var pu = new V3[lados]; for (int j = 0; j < lados; j++) { float t = 2 * MathF.PI * (j + .5f) / lados; ne[j] = u * MathF.Cos(t) + w * MathF.Sin(t); pu[j] = p[i].p + ne[j] * p[i].r; }
                for (int j = 0; j < lados && i > 0; j++) { int q = (j + 1) % lados; Suave(an[j], an[q], pu[q], pu[j], nn[j], nn[q], ne[q], ne[j], k); }
                if (i == 0 || i == p.Length - 1) { V3 e = i == 0 ? -d : d; for (int j = 1; j < lados - 1; j++) Tri(pu[0], pu[j], pu[j + 1], e, e, e, k, k.C, k.C, k.C); }
                an = pu; nn = ne;
            }
        }
        // Letrero de tubo, legible desde -z. Centrado en x,y
        public void Texto(string t, float x, float y, float z, float alto, float r, Mat k, int lados = 6)
        {
            float u = alto / 4, ancho = t.Length * 3 * u - u;
            for (int i = 0; i < t.Length; i++) foreach (var (a, b, c, d) in Letras.Trazos(t[i])) { V3 q = V(x - ancho / 2 + i * 3 * u, y - alto / 2, z), e = V(c - a, d - b, 0); e = V3.Normalize(e) * r * .7f; Tubo(k, lados, r, q + V(a * u, b * u, 0) - e, q + V(c * u, d * u, 0) + e); }
        }
        // Letras recortadas en chapa: trazos planos de punta redonda
        public void Rotulo(string t, float x, float y, float z, float alto, float r, float g, Mat k)
        {
            float u = alto / 4, ancho = t.Length * 3 * u - u;
            for (int i = 0; i < t.Length; i++) foreach (var (a, b, c, d) in Letras.Trazos(t[i])) Trazo(new V2(x - ancho / 2 + (i * 3 + a) * u, y - alto / 2 + b * u), new V2(x - ancho / 2 + (i * 3 + c) * u, y - alto / 2 + d * u), z, r, g, k);
        }
        public void Trazo(V2 a, V2 b, float z, float r, float g, Mat k)
        {
            float q = MathF.Atan2(b.Y - a.Y, b.X - a.X); var p = new List<V2>(); for (int i = 0; i <= 4; i++) { float t = q - MathF.PI / 2 + MathF.PI * i / 4; p.Add(b + new V2(MathF.Cos(t), MathF.Sin(t)) * r); } for (int i = 0; i <= 4; i++) { float t = q + MathF.PI / 2 + MathF.PI * i / 4; p.Add(a + new V2(MathF.Cos(t), MathF.Sin(t)) * r); } Extr(p, z - g, z, k, 0, false, .5f);
        }
        // Escultura orgánica por distancias
        public void Org(Forma f, Mat k, float res = .012f, float tol = .005f, Func<V3, Color> pinta = null) { org.Mas(f, k, res, pinta, tol); bultos.Add(f); }

        // ---------- Fachadas
        public void Vano(float x, float y, float w, float h, float arco = 0f) => vanos.Add((x, y, w, h, arco));   // base y centro; arco = flecha
        static List<V2> ArcoPts(float x, float y, float w, float h, float a, int n = 0) { if (n == 0) n = w < .16f ? 4 : w < .26f ? 6 : 8; var l = new List<V2>(); for (int i = 0; i <= n; i++) { float t = MathF.PI * i / n; l.Add(new(x + MathF.Cos(t) * w / 2, y + h - a + MathF.Sin(t) * a)); } return l; }
        // Paño con los vanos apuntados desde el último Muro que toquen este rectángulo, con sus derrames
        public void Muro(float x0, float x1, float y0, float y1, Mat k, float hondo = .05f, Color? base_ = null, float alero = 0f, bool borra = true, float cortes = 99f)
        {
            float z = Z; V3 n = -V3.UnitZ; Color b = base_ ?? k.C; float Som(float y) => .06f + alero * Math.Clamp(1 - (y1 - y) / .16f, 0, 1); Color Col(float y) => Color.Mezcla(b, k.C, (y - y0) / .4f);
            var vs = vanos.Where(v => v.x + v.w / 2 > x0 && v.x - v.w / 2 < x1 && v.y + v.h > y0 && v.y < y1).ToList(); if (borra) vanos.Clear();
            var ys = new SortedSet<float> { y0, y1 }; foreach (var v in vs) { ys.Add(Math.Max(y0, v.y)); ys.Add(Math.Min(y1, v.y + v.h)); } if (alero > 0 && y1 - .16f > y0) ys.Add(y1 - .16f); if (base_ != null && y1 - y0 > .4f) ys.Add(y0 + .4f);
            var Y = ys.ToList(); for (int i = Y.Count - 1; i > 0; i--) if (Y[i] - Y[i - 1] < .0015f) Y.RemoveAt(i == Y.Count - 1 ? i - 1 : i);
            void Pl(float a, float c, float d, float e) { for (float x = a; x < c - 1e-4f;) { float q = Math.Min(c, x + cortes); if (c - q < cortes * .2f) q = c; Tri(V(x, d, z), V(q, d, z), V(q, e, z), n, n, n, k, Col(d), Col(d), Col(e), Som(d), Som(d), Som(e)); Tri(V(x, d, z), V(q, e, z), V(x, e, z), n, n, n, k, Col(d), Col(e), Col(e), Som(d), Som(e), Som(e)); x = q; } }
            for (int i = 0; i < Y.Count - 1; i++)
            {
                float ym = (Y[i] + Y[i + 1]) / 2, x = x0; foreach (var v in vs.Where(v => v.y < ym && v.y + v.h > ym).OrderBy(v => v.x)) { if (v.x - v.w / 2 > x) Pl(x, v.x - v.w / 2, Y[i], Y[i + 1]); x = Math.Max(x, v.x + v.w / 2); } if (x < x1) Pl(x, x1, Y[i], Y[i + 1]);
            }
            foreach (var v in vs)
            {
                float a = v.x - v.w / 2, c = v.x + v.w / 2, t = v.y + v.h, s = t - v.arco, zf = z + hondo; if (v.y > y0 + .001f) Quad(V(a, v.y, z), V(c, v.y, z), V(c, v.y, zf), V(a, v.y, zf), V3.UnitY, k, .3f, null, .6f);
                Quad(V(a, v.y, z), V(a, s, z), V(a, s, zf), V(a, v.y, zf), V3.UnitX, k, .3f, null, .6f); Quad(V(c, v.y, z), V(c, s, z), V(c, s, zf), V(c, v.y, zf), -V3.UnitX, k, .3f, null, .6f);
                if (v.arco <= 0) { Quad(V(a, t, z), V(c, t, z), V(c, t, zf), V(a, t, zf), -V3.UnitY, k, .5f); continue; }
                var p = ArcoPts(v.x, v.y, v.w, v.h, v.arco); for (int i = 0; i < p.Count - 1; i++) { V2 q = p[i], r = p[i + 1], g = (q + r) / 2, ce = new(g.X < v.x ? a : c, t); Tri(V(q.X, q.Y, z), V(r.X, r.Y, z), V(ce.X, ce.Y, z), n, n, n, k, k.C, k.C, k.C, .06f, .06f, .06f); V3 d = V3.Normalize(V(v.x - g.X, s - .01f - g.Y, 0)); Quad(V(q.X, q.Y, z), V(r.X, r.Y, z), V(r.X, r.Y, zf), V(q.X, q.Y, zf), d, k, .3f, null, .6f); }
            }
        }
        // Plano con forma de vano (cristales, puertas, fondos). El cristal lleva su propio azar para encenderse por su cuenta
        public void Panel(float x, float y, float w, float h, float arco, float z, Mat k, Color? arriba = null, float sombra = .2f)
        {
            if (k.P == Patron.Ventana) k = k with { Metal = Azar.Celda(++nv * 7 + 3, Nombre.Length * 13 + Nombre[^1], nv) }; Color t = arriba ?? k.C; V3 n = -V3.UnitZ;
            Quad(V(x - w / 2, y, z), V(x + w / 2, y, z), V(x + w / 2, y + h - arco, z), V(x - w / 2, y + h - arco, z), n, k, sombra * .6f, t, sombra);
            if (arco > 0) { var p = ArcoPts(x, y, w, h, arco); for (int i = 0; i < p.Count - 1; i++) Tri(V(x, y + h - arco, z), V(p[i].X, p[i].Y, z), V(p[i + 1].X, p[i + 1].Y, z), n, n, n, k, t, t, t, sombra, sombra, sombra); }
        }
        // Moldura que rodea un vano por fuera: ancho b, resalto sale. Sin pie si es puerta
        public void Moldura(float x, float y, float w, float h, float arco, float b, float sale, Mat k, bool pie = false)
        {
            var de = new List<V2> { new(x + w / 2, y) }; var fu = new List<V2> { new(x + w / 2 + b, y) };
            if (arco > 0) { de.AddRange(ArcoPts(x, y, w, h, arco)); fu.AddRange(ArcoPts(x, y, w + 2 * b, h + b, arco + b, w < .16f ? 4 : w < .26f ? 6 : 8)); } else { de.Add(new(x + w / 2, y + h)); de.Add(new(x - w / 2, y + h)); fu.Add(new(x + w / 2 + b, y + h + b)); fu.Add(new(x - w / 2 - b, y + h + b)); }
            de.Add(new(x - w / 2, y)); fu.Add(new(x - w / 2 - b, y)); if (pie) { de.Add(de[0]); fu.Add(fu[0]); if (arco <= 0) { fu[0] -= new V2(0, b); fu[^1] = fu[0]; fu[^2] -= new V2(0, b); } } float z = Z - sale;
            for (int i = 0; i < de.Count - 1; i++)
            {
                V3 A(V2 q, float zz) => V(q.X, q.Y, zz); if ((de[i] - de[i + 1]).Length() < 1e-5f && (fu[i] - fu[i + 1]).Length() < 1e-5f) continue; Quad(A(de[i], z), A(de[i + 1], z), A(fu[i + 1], z), A(fu[i], z), -V3.UnitZ, k, .05f);
                V2 e = fu[i + 1] - fu[i], f = V2.Normalize(new V2(e.Y, -e.X)); if (V2.Dot(f, fu[i] - new V2(x, y + h / 2)) < 0) f = -f; Quad(A(fu[i], z), A(fu[i + 1], z), A(fu[i + 1], Z), A(fu[i], Z), V(f.X, f.Y, 0), k, .1f, null, .5f);
                e = de[i + 1] - de[i]; if (sale > .021f && e.Length() > 1e-5f) { f = V2.Normalize(new V2(e.Y, -e.X)); if (V2.Dot(f, new V2(x, y + h / 2) - de[i]) < 0) f = -f; Quad(A(de[i], z), A(de[i + 1], z), A(de[i + 1], Z), A(de[i], Z), V(f.X, f.Y, 0), k, .2f, null, .3f); }
            }
        }

        // ---------- Acabado: sombra de rincones, curva opcional, archivo y foto
        public void Fin()
        {
            var sw = Stopwatch.StartNew(); Forma todo = bultos.Count == 0 ? Forma.Bola(V3.Zero, .0001f) : Union(bultos.ToArray());
            Parallel.For(0, m.P.Count, i => { if (!auto[i]) return; var x = m.X[i]; m.X[i] = (x.brillo, x.metal, Rincon(todo, m.P[i], m.N[i]), x.patron); });
            if (org.Capas.Count > 0) { var mo = new Modelo(Nombre) { RadioSombra = .16f }; var o = Malla.Hacer(org, mo, todo); int b = m.P.Count; m.P.AddRange(o.P); m.N.AddRange(o.N); m.C.AddRange(o.C); m.X.AddRange(o.X); m.Luz.AddRange(o.Luz); m.T.AddRange(o.T.Select(t => t + b)); }
            if (Curva != null) for (int i = 0; i < m.P.Count; i++) { V3 p = m.P[i], q = Curva(p); m.N[i] = V3.Normalize(Curva(p + m.N[i] * .002f) - q); m.P[i] = q; }
            Soldar(); string raiz = Directory.GetCurrentDirectory(); while (!File.Exists(Path.Combine(raiz, "Escultor.csproj"))) raiz = Path.GetDirectoryName(raiz);
            var ms = new List<(Pieza p, Malla m)> { (new Pieza { Nombre = "Todo", Padre = "" }, m) }; string ruta = Path.GetFullPath(Path.Combine(raiz, "../../SpanishDungeon/Assets/Resources/Modelos", Nombre + ".bytes"));
            long kb = (long)typeof(Programa).GetMethod("Guardar", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { ruta, ms }) / 1024; Vista.Foto(Path.Combine(raiz, "vistas", Nombre + ".png"), ms);
            V3 mn = m.P.Aggregate(V3.Min), mx = m.P.Aggregate(V3.Max); Console.WriteLine($"{Nombre,-18} {m.T.Count / 3,6} tris {kb,4} KB {sw.ElapsedMilliseconds,5} ms  min ({mn.X:0.00},{mn.Y:0.00},{mn.Z:0.00}) max ({mx.X:0.00},{mx.Y:0.00},{mx.Z:0.00})");
        }
        static float Rincon(Forma f, V3 p, V3 n) { float s = 0, w = 1, tw = 0; for (int i = 1; i <= 5; i++) { float h = .16f * i / 5; s += w * Math.Clamp((h - f.D(p + n * h)) / h, 0, 1); tw += w; w *= .8f; } return Math.Clamp(s / tw * 1.1f - .05f, 0, .75f); }
        void Soldar()   // une vértices idénticos
        {
            var d = new Dictionary<(V3, V3, Color, (float, float, float, float), float), int>(); var r = new Malla(); int[] id = new int[m.P.Count];
            for (int i = 0; i < id.Length; i++) { V3 n = m.N[i]; var k = (m.P[i], new V3(MathF.Round(n.X, 3), MathF.Round(n.Y, 3), MathF.Round(n.Z, 3)), m.C[i], m.X[i], m.Luz[i]); if (!d.TryGetValue(k, out int j)) { d[k] = j = r.P.Count; r.P.Add(m.P[i]); r.N.Add(n); r.C.Add(m.C[i]); r.X.Add(m.X[i]); r.Luz.Add(m.Luz[i]); } id[i] = j; }
            for (int i = 0; i < m.T.Count; i++) m.T[i] = id[m.T[i]]; m.P = r.P; m.N = r.N; m.C = r.C; m.X = r.X; m.Luz = r.Luz;
        }
    }

    // ¿Lo pide la línea de órdenes? (mismas reglas que Programa)
    static bool Toca(string n) { var a = Environment.GetCommandLineArgs().Skip(1).Where(x => !x.StartsWith("--")).ToArray(); return a.Length == 0 || a.Any(x => x.EndsWith('!') ? n == x.TrimEnd('!') : n.StartsWith(x)); }
    static IEnumerable<Modelo> Hacer(string nombre, Action<Obra> f) { if (Toca(nombre)) { var o = new Obra(nombre); f(o); o.Fin(); } yield break; }
    static IEnumerable<Modelo> Serie(string raiz, int n, Action<Obra, int> f) { for (int v = 0; v < n; v++) { int k = v; foreach (var _ in Hacer(raiz + v, o => f(o, k))) { } } yield break; }

    // ================================================================ Elementos repetidos
    static readonly Color Vidrio = "#3E5670", VidrioAlto = "#7C9AB4"; static readonly Mat Forja = Mat.Metalico("#2A2A2E", .35f);
    static Mat Tono(Mat m, int s, float amp = .06f) => m with { C = m.C.Por(1 + (Azar.Celda(s, 17) - .5f) * 2 * amp) };

    // Ventana hundida: cristal, cerco, parteluz, travesaño, moldura y alféizar. y = base. Llamar antes de Muro (deja el vano apuntado)
    static void Ventana(Obra o, float x, float y, float w, float h, Mat cerco, Mat? moldura = null, float arco = 0f, float hondo = .045f, int hojas = 2, bool trav = true, bool alf = true, bool visillo = false, float b = .018f, Color? cristal = null)
    {
        o.Vano(x, y, w, h, arco); float z = o.Z + hondo, m = .012f; o.Panel(x, y, w, h, arco, z, Mat.Ventana(cristal ?? Vidrio), VidrioAlto);
        void Tira(float cx, float cy, float a, float t) => o.Quad(V(cx - a / 2, cy - t / 2, z - .008f), V(cx + a / 2, cy - t / 2, z - .008f), V(cx + a / 2, cy + t / 2, z - .008f), V(cx - a / 2, cy + t / 2, z - .008f), -V3.UnitZ, cerco, .15f);
        float he = h - arco; Tira(x - w / 2 + m / 2, y + he / 2, m, he); Tira(x + w / 2 - m / 2, y + he / 2, m, he); Tira(x, y + m / 2, w, m); if (arco <= 0) Tira(x, y + h - m / 2, w, m); else Tira(x, y + he, w, m);
        for (int i = 1; i < hojas; i++) Tira(x - w / 2 + w * i / hojas, y + (arco > 0 ? he : h) / 2, m, arco > 0 ? he : h); if (trav && arco <= 0) Tira(x, y + h * .68f, w, m * .9f);
        if (visillo) foreach (int s in new[] { -1, 1 }) { float a = w * .2f; Mat v = Mat.Tela("#EDE6D6"); o.Tri(V(x + s * (w / 2 - m), y + h - arco - m, z - .004f), V(x + s * (w / 2 - m - a * 1.4f), y + h - arco - m, z - .004f), V(x + s * (w / 2 - m), y + m, z - .004f), -V3.UnitZ, -V3.UnitZ, -V3.UnitZ, v, v.C, v.C, v.C.Por(.8f), .2f, .2f, .2f); }
        if (moldura is Mat q) { o.Moldura(x, y, w, h, arco, b, .012f, q, false); if (alf) o.Fac(x, y - .011f, w + b * 2 + .025f, .022f, .034f, q, 0); }
    }
    // Contraventanas abiertas de tablero hundido
    static void Postigos(Obra o, float x, float y, float w, float h, Mat k, float b = .018f)
    {
        float a = w * .5f; foreach (int s in new[] { -1, 1 })
        {
            float cx = x + s * (w / 2 + b + a / 2 + .003f), z = o.Z - .022f; o.Fac(cx, y + h / 2, a, h, .02f, k, .004f);
            Mat os = k with { C = k.C.Por(.68f) }, cl = k with { C = k.C.Por(1.08f) }; for (int i = 0; i < 6; i++) { float yy = y + h * (.09f + i * .142f), hh = h * .105f; o.Quad(V(cx - a * .33f, yy, z), V(cx + a * .33f, yy, z), V(cx + a * .33f, yy + hh, z), V(cx - a * .33f, yy + hh, z), V3.Normalize(V(0, .5f, -1)), os, .1f, cl.C, .1f); }
        }
    }
    // Balcón de forja: losa moldurada, pasamanos y barrotes. y = suelo
    static void Balcon(Obra o, float x, float y, float w, float sale, float alto, Mat losa, float paso = .055f, Mat? hierro = null, bool panza = false)
    {
        Mat fe = hierro ?? Forja; o.Fac(x, y - .014f, w + .03f, .028f, sale + .012f, losa, .007f); o.Fac(x, y - .038f, w - .03f, .022f, sale - .03f, losa, .006f, "FLR"); float z = o.Z - sale; const float g = .0095f;
        o.Caja(x, y + alto, z, w + g, .013f, .016f, fe, 0, "FT"); o.Barra(x, y + .022f, z, w, .008f, g, fe);
        int n = Math.Max(2, (int)MathF.Round(w / paso)); for (int i = 0; i <= n; i++) { float cx = x - w / 2 + w * i / n; if (!panza) o.Caja(cx, y + alto / 2, z, g, alto, g, fe, 0, i <= n / 2 ? "FR" : "FL"); else o.Tubo(fe, 3, .0065f, V(cx, y, z + .008f), V(cx, y + alto * .35f, z - .02f), V(cx, y + alto, z)); }
        foreach (int s in new[] { -1, 1 }) { float cx = x + s * w / 2; o.Caja(cx, y + alto, o.Z - sale / 2, .013f, .013f, sale, fe, 0, "TLR"); for (int i = 1; i * paso < sale - .01f; i++) o.Caja(cx, y + alto / 2, z + i * paso, g, alto, g, fe, 0, s < 0 ? "FR" : "FL"); }
    }
    static void Maceta(Obra o, float x, float y, float z, Color flor, int s, float e = 1f)
    {
        o.Torno(V(x, y, z), 7, Mat.Piedra("#B5613A"), new[] { (.019f * e, 0f), (.026f * e, .036f * e), (.031f * e, .037f * e), (.03f * e, .048f * e), (0f, .046f * e) });
        o.Bola(V(x, y + .066f * e, z), V(.042f, .032f, .038f) * e, Tono(Mat.Mate("#4F8238"), s, .12f), 6, 4);
        for (int i = 0; i < 5; i++) { float a = i * 1.257f + Azar.Celda(s, i), r = .028f * e; o.Bola(V(x + MathF.Sin(a) * r, y + (.074f + .014f * Azar.Celda(s, i, 3)) * e, z - MathF.Cos(a) * r - .008f), .0135f * e, Mat.Mate(flor), 5, 3); }
    }
    static void Puerta(Obra o, float x, float y, float w, float h, Mat madera, Mat piedra, float arco = 0f, float hondo = .05f, float b = .035f)
    {
        o.Vano(x, y, w, h, arco); float z = o.Z + hondo; Mat os = madera with { C = madera.C.Por(.6f) }, cl = madera with { C = madera.C.Por(1.15f) }; o.Panel(x, y, w, h, arco, z, madera, madera.C.Por(.8f), .25f); float hh = h - arco;
        foreach (int s in new[] { -1, 1 }) foreach (var (k0, k1) in new[] { (.07f, .42f), (.5f, .93f) }) { float cx = x + s * w * .25f, a = w * .17f; o.Caja(cx, y + hh * (k0 + k1) / 2, z - .001f, a * 2, hh * (k1 - k0), .014f, cl, .006f); }
        o.Barra(x, y + hh / 2, z - .003f, .008f, hh, .006f, os); if (arco > 0) o.Barra(x, y + hh, z - .008f, w, .02f, .016f, cl); o.Bola(V(x + .018f, y + h * .4f, z - .014f), .009f, Mat.Metalico("#D9A93C"), 6, 3); o.Moldura(x, y, w, h, arco, b, .02f, piedra);
    }
    // Faldón de teja árabe de la cumbrera al alero; V2 = (z, y). Cada teja tapa a la de abajo
    static void Tejas(Obra o, float x0, float x1, V2 cumbre, V2 alero, Color barro, float paso = .095f, int filas = 4)
    {
        int n = Math.Max(2, (int)MathF.Round((x1 - x0) / paso)); float p = (x1 - x0) / n, r = p * .36f; V2 e = (alero - cumbre) / filas, d = V2.Normalize(e), no = d.X < 0 ? new V2(d.Y, -d.X) : new V2(-d.Y, d.X); V3 N = V(0, no.Y, no.X), D = V(0, d.Y, d.X); Mat k0 = Mat.Piedra(barro);
        o.Quad(V(x0, alero.Y, alero.X), V(x1, alero.Y, alero.X), V(x1, cumbre.Y, cumbre.X), V(x0, cumbre.Y, cumbre.X), N, k0 with { C = barro.Por(.62f) }, .45f);
        V3 P(float x, V2 q, float h) => V(x, q.Y, q.X) + N * h; const int S = 4;
        for (int i = 0; i < n; i++) for (int j = 0; j < filas; j++)
        {
            Color c = barro.Por(.8f + .38f * Azar.Celda(i + 40, j, n)); if (Azar.Celda(i, j, 77) > .9f) c = Color.Mezcla(c, "#8A8A5A", .35f); float x = x0 + p * (i + .5f); V2 a = cumbre + e * j, b = cumbre + e * (j + 1.06f); float r0 = r * .92f, r1 = r * 1.12f;
            for (int s = 0; s < S; s++)
            {
                float t0 = MathF.PI * s / S, t1 = MathF.PI * (s + 1) / S; V3 n0 = V(-MathF.Cos(t0), 0, 0) + N * MathF.Sin(t0), n1 = V(-MathF.Cos(t1), 0, 0) + N * MathF.Sin(t1);
                V3 a0 = P(x - MathF.Cos(t0) * r0, a, MathF.Sin(t0) * r0), a1 = P(x - MathF.Cos(t1) * r0, a, MathF.Sin(t1) * r0), b0 = P(x - MathF.Cos(t0) * r1, b, MathF.Sin(t0) * r1 + .006f), b1 = P(x - MathF.Cos(t1) * r1, b, MathF.Sin(t1) * r1 + .006f);
                float s0 = s == 0 ? .45f : 0, s1 = s == S - 1 ? .45f : 0; o.Tri(a0, a1, b1, n0, n1, n1, k0, c.Por(.8f), c.Por(.8f), c, s0 + .15f, s1 + .15f, s1); o.Tri(a0, b1, b0, n0, n1, n0, k0, c.Por(.8f), c, c, s0 + .15f, s1, s0);
                if (s > 0 && s < S) o.Tri(P(x - r1, b, .006f), b0, b1, D, D, D, k0, c.Por(.5f), c.Por(.6f), c.Por(.6f), .3f, .2f, .2f);
            }
        }
    }
    // Tejado a dos aguas (cumbrera a lo largo de x)
    static void Tejado(Obra o, float x0, float x1, float y0, float y1, float zf, float zd, Color barro, float paso = .095f, int filas = 4)
    {
        float zc = (zf + zd) / 2; Mat k = Mat.Piedra(barro.Por(.8f)), v = Mat.Madera("#6B4A30"); Tejas(o, x0, x1, new(zc, y1), new(zf, y0), barro, paso, filas);
        o.Quad(V(x0, y0, zd), V(x1, y0, zd), V(x1, y1, zc), V(x0, y1, zc), V3.Normalize(V(0, zd - zc, y1 - y0)), k, .1f); o.Barra((x0 + x1) / 2, y0 - .012f, zf + .012f, x1 - x0, .024f, .02f, v);
        foreach (float x in new[] { x0, x1 }) { V3 n = V(x < 0 ? -1 : 1, 0, 0); o.Tri(V(x, y0 - .02f, zf), V(x, y0 - .02f, zd), V(x, y1, zc), n, n, n, k, k.C, k.C, k.C, .1f, .1f, .1f); }
        int m = (int)((x1 - x0) / .19f); for (int i = 0; i < m; i++) { float a = x0 + (x1 - x0) * i / m, b = x0 + (x1 - x0) * (i + 1.08f) / m; if (i == m - 1) b = x1 + .01f; Mat q = Mat.Piedra(barro.Por(.85f + .3f * Azar.Celda(i, 5))); o.Tubo(q, 6, (V(a, y1 + .004f, zc), .03f), (V(b, y1 + .006f, zc), .037f)); }
        o.Bulto(Silueta(x1 - x0, .002f, false, (-(zd - zf) / 2, y0), ((zd - zf) / 2, y0), (0, y1)).Girar(0, 90, 0).Mover((x0 + x1) / 2, 0, zc));
    }
    static void Chimenea(Obra o, float x, float z, float y0, float y1, Mat cal, Color barro)
    {
        Mat b = Mat.Piedra(barro); o.Caja(x, (y0 + y1) / 2, z, .15f, y1 - y0, .14f, cal, .01f, "FTLRB"); o.Caja(x, y1, z, .19f, .03f, .18f, b, .008f, "FTLRB"); foreach (float s in new[] { -.055f, 0, .055f }) o.Caja(x + s, y1 + .04f, z, .025f, .06f, .13f, b, .004f);
        o.Planta(new V2[] { new(x - .1f, z - .09f), new(x + .1f, z - .09f), new(x + .1f, z + .09f), new(x - .1f, z + .09f) }, y1 + .068f, y1 + .092f, b, .01f);
    }
    // Volumen que hay detrás de la fachada: costados, trasera y azotea
    static void Cuerpo(Obra o, float x0, float x1, float y0, float y1, float zf, float zd, Mat k, Mat? techo = null)
    {
        Color b = k.C.Por(.9f); o.Quad(V(x0, y0, zf), V(x0, y0, zd), V(x0, y1, zd), V(x0, y1, zf), -V3.UnitX, k, .1f); o.Quad(V(x1, y0, zf), V(x1, y0, zd), V(x1, y1, zd), V(x1, y1, zf), V3.UnitX, k, .1f); o.Quad(V(x0, y0, zd), V(x1, y0, zd), V(x1, y1, zd), V(x0, y1, zd), V3.UnitZ, k, .1f);
        o.Quad(V(x0, y1, zf), V(x1, y1, zf), V(x1, y1, zd), V(x0, y1, zd), V3.UnitY, techo ?? k, .1f); o.Bulto(Forma.Caja(V((x0 + x1) / 2, (y0 + y1) / 2, (zf + zd) / 2 + .001f), V(x1 - x0, y1 - y0, zd - zf), .001f));
    }
    // Cornisa: molduras apiladas que vuelan cada vez más
    static void Cornisa(Obra o, float x, float y, float w, Mat k, float s = 1f, float lado = .02f)
    {
        o.Fac(x, y + .012f * s, w + lado, .024f * s, .02f * s, k, .006f * s, "FTLR"); o.Fac(x, y + .036f * s, w + lado * 2, .026f * s, .045f * s, k, .009f * s); o.Fac(x, y + .06f * s, w + lado * 3, .024f * s, .07f * s, k, .006f * s);
    }
    static V2[] Pol(params float[] c) { var r = new V2[c.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new(c[i * 2], c[i * 2 + 1]); return r; }

    // ================================================================ Casas de pueblo
    [Escultura] static IEnumerable<Modelo> Casas() => Serie("house", 4, (o, v) =>
    {
        var (w, h, pisos, nv, sube) = new[] { (1.62f, 1.34f, 2, 3, .4f), (1.86f, 1.14f, 2, 4, .38f), (1.5f, 1.72f, 3, 3, .4f), (1.74f, 1.47f, 2, 3, .4f) }[v];
        Color cal = new Color[] { "#EDBE9C", "#F3EFE4", "#F5F1E8", "#EBCB7C" }[v], zoc = new Color[] { "#A8563E", "#3E6A9A", "#C9A24A", "#8C5A3A" }[v], post = new Color[] { "#3F7A4C", "#2F6A8C", "#28598F", "#6E4326" }[v], barro = new Color[] { "#BE6E4A", "#B46342", "#AC5C3E", "#C07A52" }[v];
        float zf = -.34f, zd = .42f; o.Z = zf; Mat mCal = Mat.Piedra(cal), pie = Mat.Piedra("#DDD2BC"), mPost = Mat.Madera(post), cerco = Mat.Madera(v == 3 ? "#5A3820" : "#F2EBDD"); Color[] flores = { "#D9263A", "#F0608E", "#F6F2EA", "#E8702A" };
        float alto = (h - .1f) / pisos; int puerta = v == 3 ? 0 : 1;
        for (int p = 0; p < pisos; p++) for (int i = 0; i < nv; i++)
        {
            float x = (i - (nv - 1) / 2f) * (w - .06f) / nv, y0 = .1f + p * alto; int s = v * 97 + p * 11 + i;
            if (p == 0 && i == puerta)
            {
                Puerta(o, x, 0, .25f, .47f, Mat.Madera(v == 1 ? "#2E5E86" : v == 2 ? "#2F5F94" : "#7A4826"), pie, v == 1 ? 0 : .125f); o.Fac(x, .012f, .36f, .024f, .09f, pie, .008f);
                if (v == 1 || v == 3) { o.Caja(x - .2f, .4f, zf - .03f, .012f, .012f, .06f, Forja, 0); o.Caja(x - .2f, .375f, zf - .055f, .045f, .06f, .045f, Mat.Brilla("#FFD890"), .01f); o.Torno(V(x - .2f, .405f, zf - .055f), 4, Forja, new[] { (.04f, 0f), (.006f, .03f) }, true, 45); }
                continue;
            }
            if (p == 0)
            {   // Planta baja: ventana con reja
                float yv = y0 + alto * .3f; Ventana(o, x, yv, .2f, .25f, cerco, pie, 0, .045f, 2, true, true, true);
                if (v == 1 || v == 2) { for (int k = 0; k < 5; k++) o.Barra(x - .09f + k * .045f, yv + .125f, zf - .026f, .0095f, .28f, .0095f, Forja); foreach (float q in new[] { .02f, .23f }) o.Barra(x, yv + q, zf - .028f, .22f, .0095f, .0095f, Forja); }
                else { Postigos(o, x, yv, .2f, .25f, mPost); Maceta(o, x, yv, zf - .012f, flores[s % 4], s, .95f); }
                continue;
            }
            bool balcon = (i + v + p) % 2 == 0; float hv = balcon ? .34f : .24f, yb = balcon ? y0 + .02f : y0 + alto * .28f;
            Ventana(o, x, yb, .2f, hv, cerco, pie, 0, .045f, 2, true, !balcon, true); Postigos(o, x, yb, .2f, hv, mPost);
            if (balcon) { Balcon(o, x, yb, .47f, .125f, .13f, pie); Maceta(o, x - .16f, yb, zf - .075f, flores[s % 4], s, 1.25f); Maceta(o, x + .13f, yb, zf - .075f, flores[(s + 1) % 4], s + 5, 1.35f); if (v % 2 == 0) for (int k = 0; k < 4; k++) o.Bola(V(x - .03f + k * .022f, yb + .1f - k * .02f, zf - .137f), V(.022f, .026f, .012f), Tono(Mat.Mate("#5C9142"), s + k), 5, 3); }
            else Maceta(o, x + .03f, yb, zf - .012f, flores[(s + 2) % 4], s, 1.05f);
        }
        if (v == 0) { float x = -0f; Tejas(o, -.2f, .2f, new(zf, .7f), new(zf - .14f, .6f), barro, .08f, 2); foreach (int s in new[] { -1, 1 }) o.Tubo(Mat.Madera("#6B4A30"), 4, .011f, V(x + s * .17f, .53f, zf), V(x + s * .17f, .6f, zf - .11f)); }
        o.Muro(-w / 2, w / 2, 0, h, mCal, .05f, Color.Mezcla(cal, "#B39A78", .28f), .4f); Cuerpo(o, -w / 2, w / 2, 0, h, zf, zd, mCal);
        foreach (var (a, b) in puerta == 1 ? new[] { (-w / 2 - .01f, (1 - (nv - 1) / 2f) * (w - .06f) / nv - .16f), ((1 - (nv - 1) / 2f) * (w - .06f) / nv + .16f, w / 2 + .01f) } : new[] { (-w / 2 - .01f, -(w - .06f) / 3 - .16f), (-(w - .06f) / 3 + .16f, w / 2 + .01f) }) o.Fac((a + b) / 2, .07f, b - a, .14f, .014f, Mat.Piedra(zoc), .006f);
        foreach (int s in new[] { -1, 1 }) o.Fac(s * (w / 2 - .02f), h / 2, .05f, h, .01f, v == 1 || v == 2 ? Mat.Piedra(zoc) : pie, .003f, "FLR"); o.Fac(0, .1f + alto - .02f, w + .02f, .024f, .014f, pie, .005f); o.Fac(0, h - .035f, w + .03f, .035f, .04f, pie, .012f);
        Tejado(o, -w / 2 - .07f, w / 2 + .07f, h, h + sube, zf - .095f, zd + .05f, barro); if (v != 1) Chimenea(o, v == 2 ? w * .3f : -w * .28f, .16f, h + .1f, h + .32f, mCal, barro);
    });

    // ================================================================ Campanarios
    [Escultura] static IEnumerable<Modelo> Torres() => Serie("tower", 2, (o, v) =>
    {
        float h = v == 0 ? 2.05f : 2.35f, a = .33f; Color cal = v == 0 ? "#E6CFA2" : "#F1ECDF", lad = v == 0 ? "#B06A48" : "#CDB891"; Mat mC = Mat.Piedra(cal), mL = Mat.Piedra(lad), br = Mat.Metalico("#B08038", .55f), mad = Mat.Madera("#6B4226"); o.Z = -a;
        Puerta(o, 0, 0, .28f, .54f, mad, mL, .14f); Ventana(o, 0, .86f, .13f, .3f, mad, mL, .065f, .05f, 1); if (v == 1) Ventana(o, 0, 1.36f, .13f, .26f, mad, mL, .065f, .05f, 1);
        o.Muro(-a, a, 0, h, mC, .05f, Color.Mezcla(cal, "#A58D6A", .35f), .3f); Cuerpo(o, -a, a, 0, h, -a, a, mC);
        foreach (int s in new[] { -1, 1 }) { o.Fac(s * .255f, .08f, .19f, .16f, .03f, mL, .01f); int n = (int)((h - .2f) / .15f); for (int k = 0; k < n; k++) { float l = k % 2 == 0 ? .15f : .095f; o.Fac(s * (a + .008f - l / 2), .245f + k * .15f, l, .138f, .016f, Tono(mL, k * 5 + s, .1f), .008f); } }
        // Reloj
        float yr = h - .3f; o.Extr(Circ(0, yr, .165f, 20), -a - .03f, -a, mL, .012f); o.Extr(Circ(0, yr, .13f, 20), -a - .034f, -a - .03f, Mat.Plastico("#FBF6E6")); Mat ne = Mat.Mate("#1E1E22"); o.Tubo(ne, 4, (V(0, yr, -a - .04f), .008f), (V(0, yr + .1f, -a - .04f), .004f)); o.Tubo(ne, 4, (V(0, yr, -a - .04f), .009f), (V(.058f, yr - .034f, -a - .04f), .005f));
        for (int k = 0; k < 12; k++) { float t = k * MathF.PI / 6; o.Barra(MathF.Sin(t) * .108f, yr + MathF.Cos(t) * .108f, -a - .038f, .011f, .011f, .006f, ne); }
        void Corn(float y, float r) { o.Caja(0, y, 0, r * 2 + .06f, .045f, r * 2 + .06f, mL, .012f); o.Caja(0, y + .036f, 0, r * 2 + .15f, .032f, r * 2 + .15f, mL, .01f); }
        Corn(h + .01f, a);
        // Cuerpo de campanas: cuatro pilares y arcos a los cuatro lados
        float b = .29f, y0 = h + .055f, hb = .62f; var g = o.T;
        for (int q = 0; q < 4; q++) { o.T = Matrix4x4.CreateRotationY(q * MathF.PI / 2) * g; o.Z = -b; o.Vano(0, y0 + .05f, .3f, .49f, .15f); o.Muro(-b, b, y0, y0 + hb, mC, .09f, null, .25f); if (q % 2 == 0 || true) { o.Moldura(0, y0 + .05f, .3f, .49f, .15f, .032f, .014f, mL); o.Fac(0, y0 + .28f, .1f, .001f, .001f, mL, 0, "F"); } foreach (float s in new[] { -.255f, .255f }) o.Fac(s, y0 + hb / 2, .055f, hb, .012f, mL, .004f, "FLR"); }
        o.T = g; o.Quad(V(-b, y0 + .02f, -b), V(b, y0 + .02f, -b), V(b, y0 + .02f, b), V(-b, y0 + .02f, b), V3.UnitY, mL, .5f); foreach (int s in new[] { -1, 1 }) { o.Caja(s * .22f, y0 + hb / 2, -.22f, .13f, hb, .13f, mC, 0, "LRBF"); o.Caja(s * .22f, y0 + hb / 2, .22f, .13f, hb, .13f, mC, 0, "LRBF"); }
        o.Torno(V(0, y0 + .12f, 0), 12, br, new[] { (.118f, 0f), (.112f, .018f), (.088f, .06f), (.07f, .14f), (.06f, .19f), (.03f, .215f), (0f, .22f) }); o.Bola(V(0, y0 + .115f, 0), .028f, br, 6, 4); o.Caja(0, y0 + .37f, 0, .5f, .055f, .06f, mad, .01f);
        for (int k = 0; k < 2; k++) o.Barra(0, y0 + .1f + k * .05f, -b + .03f, .3f, .009f, .009f, Forja); Corn(y0 + hb + .01f, b); float yt = y0 + hb + .06f;
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) o.Torno(V(sx * .31f, yt, sz * .31f), 6, mL, new[] { (.034f, 0f), (.034f, .035f), (.014f, .05f), (.03f, .085f), (.018f, .115f), (.003f, .16f) });
        float top; if (v == 0) { top = yt + .73f; Mat[] pz = { Mat.Piedra("#59626F"), Mat.Piedra("#4C5460") }; o.Torno(V(0, yt, 0), 8, pz[0], new[] { (.3f, 0f), (.285f, .035f) }, true, 22.5f); for (int k = 0; k < 6; k++) { float f0 = k / 6f, f1 = (k + 1) / 6f, r0 = .285f * MathF.Pow(1 - f0, 1.25f) + .012f, r1 = .285f * MathF.Pow(1 - f1, 1.25f) + .003f; o.Torno(V(0, yt, 0), 8, pz[k % 2], new[] { (r0 + .008f, .035f + f0 * .7f), (r1, .035f + f1 * .7f) }, true, 22.5f); } }
        else { top = yt + .53f; Color az = "#2F73A6", bl = "#EDE8D8"; o.Torno(V(0, yt, 0), 16, Mat.Plastico(az), new[] { (.27f, 0f), (.27f, .045f), (.255f, .12f), (.21f, .21f), (.14f, .275f), (.06f, .305f) }, false, 0, 0, 360, i => i % 2 == 0 ? az : bl); o.Torno(V(0, yt + .29f, 0), 8, mC, new[] { (.075f, 0f), (.075f, .02f), (.055f, .025f), (.055f, .13f), (.08f, .135f), (.08f, .15f) }, true); for (int k = -1; k < 2; k++) o.Barra(k * .038f, yt + .365f, -.05f, .02f, .075f, .01f, Mat.Mate("#3A4656")); o.Torno(V(0, yt + .44f, 0), 10, Mat.Plastico(az), new[] { (.075f, 0f), (.05f, .04f), (.006f, .1f) }); }
        o.Bola(V(0, top + .02f, 0), .034f, br, 8, 5); o.Tubo(br, 4, .009f, V(0, top, 0), V(0, top + .22f, 0)); o.Tubo(br, 4, .009f, V(-.055f, top + .15f, 0), V(.055f, top + .15f, 0));
        if (v == 0)
        {   // Nido de cigüeña
            V3 n = V(.2f, yt - .01f, -.2f); o.Org(Forma.Torno(n, false, (.05f, 0), (.125f, .07f), (.1f, .09f), (.05f, .06f)).Ruido(.012f, 38f), Mat.Madera("#8A6A40"), .013f, .008f);
            o.Org(Fundir(.03f, Elipse(V(0, 0, 0), V(.08f, .05f, .048f)).Girar(0, 0, -14).Mover(n + V(0, .2f, 0)), Capsula(n + V(-.055f, .215f, 0), n + V(-.072f, .31f, 0), .022f, .017f), Bola(n + V(-.078f, .325f, 0), .027f)), Mat.Mate("#F6F3EC"), .01f, .005f);
            o.Org(Elipse(n + V(.065f, .2f, 0), V(.06f, .026f, .043f)), Mat.Mate("#22201F"), .01f, .005f); Mat ro = Mat.Plastico("#D8452E"); o.Tubo(ro, 4, (n + V(-.095f, .325f, 0), .011f), (n + V(-.2f, .295f, 0), .003f)); foreach (float d in new[] { -.012f, .014f }) o.Tubo(ro, 3, .007f, n + V(d, .05f, d), n + V(d, .17f, d));
        }
    });
    static V2[] Circ(float x, float y, float r, int n, float ry = 0) { var p = new V2[n]; for (int i = 0; i < n; i++) { float t = 2 * MathF.PI * i / n; p[i] = new(x + MathF.Cos(t) * r, y + MathF.Sin(t) * (ry > 0 ? ry : r)); } return p; }
    static V2[] Arco2(float x, float y, float w, float h, float a, int n = 10) { var p = new List<V2> { new(x - w / 2, y), new(x + w / 2, y) }; for (int i = 0; i <= n; i++) { float t = MathF.PI * i / n; p.Add(new(x + MathF.Cos(t) * w / 2, y + h - a + MathF.Sin(t) * a)); } return p.ToArray(); }

    static void Bandera(Obra o, float x, float y0, float y1, float z, float w, float h)
    {   // Mástil y bandera al viento
        o.Tubo(Mat.Metalico("#B8BCC2", .5f), 5, .012f, V(x, y0, z), V(x, y1, z)); o.Bola(V(x, y1 + .012f, z), .02f, Mat.Metalico("#D9B24A"), 6, 4); const int N = 6; Color ro = "#C4182C", am = "#F2B91E"; var fr = new[] { (0f, .25f, ro), (.25f, .75f, am), (.75f, 1f, ro) };
        V3 P(int i, float f) => V(x + .01f + w * i / N, y1 - .01f - h + h * f - MathF.Sin(i * .5f) * .02f, z + MathF.Sin(i * 1.25f) * w * .07f);
        for (int i = 0; i < N; i++) foreach (var (a, b, c) in fr) { V3 n = V3.Normalize(V3.Cross(P(i, 1) - P(i, 0), P(i + 1, 0) - P(i, 0))); if (n.Z > 0) n = -n; foreach (int s in new[] { 1, -1 }) o.Quad(P(i, a) + n * .001f * s, P(i + 1, a) + n * .001f * s, P(i + 1, b) + n * .001f * s, P(i, b) + n * .001f * s, n * s, Mat.Tela(c), .05f); }
    }

    // ================================================================ Plaza de toros
    [Escultura] static IEnumerable<Modelo> Plaza() => Hacer("bullring", o =>
    {
        const float R = 7.6f, zc = -.7f; o.Curva = p => { float r = R - (p.Z - zc), t = p.X / R; return V(MathF.Sin(t) * r, p.Y, zc + R - MathF.Cos(t) * r); }; float L = MathF.Asin(3.8f / R) * R; o.Z = zc;
        Mat lad = Mat.Piedra("#BE7049"), cal = Mat.Piedra("#F0DDB4"), roj = Mat.Madera("#8E2A20"), osc = Mat.Mate("#38241C"), alb = Mat.Piedra("#E2C27A"); const int N = 13; float p = 2 * L / N, h = 1.42f;
        for (int i = 0; i < N; i++)
        {
            float x = -L + p * (i + .5f); bool centro = i == N / 2;
            if (centro) { Puerta(o, x, 0, .4f, .72f, roj, cal, .2f, .08f, .05f); o.Extr(Circ(x, 1.06f, .15f, 18), zc - .06f, zc, cal, .015f); o.Extr(Circ(x, 1.06f, .11f, 18), zc - .064f, zc - .05f, Mat.Plastico("#C4182C")); o.Extr(Circ(x, 1.06f, .06f, 14), zc - .068f, zc - .05f, Mat.Plastico("#F2B91E")); }
            else
            {
                o.Vano(x, .1f, .32f, .5f, .16f); if (i % 3 == 0) o.Panel(x, .1f, .32f, .5f, .16f, zc + .08f, roj, roj.C.Por(.7f), .3f); else { o.Panel(x, .1f, .32f, .5f, .16f, zc + .08f, osc, "#1E1512", .3f); for (int k = -1; k < 2; k++) o.Barra(x + k * .08f, .3f, zc + .05f, .012f, .4f, .012f, Forja); o.Barra(x, .42f, zc + .045f, .32f, .014f, .012f, Forja); }
                o.Moldura(x, .1f, .32f, .5f, .16f, .045f, .018f, cal);
                foreach (int s in new[] { -1, 1 }) { float xx = x + s * .09f; o.Vano(xx, .82f, .125f, .34f, .0625f); o.Panel(xx, .82f, .125f, .34f, .0625f, zc + .05f, Mat.Ventana("#46536A"), "#7A8CA4"); o.Moldura(xx, .82f, .125f, .34f, .0625f, .022f, .016f, cal); } o.Fac(x, .808f, .4f, .028f, .035f, cal, 0);
            }
            if (i > 0) { float xx = x - p / 2; o.Fac(xx, h / 2, .085f, h, .04f, i % 2 == 0 || true ? lad : cal, .01f, "FLR"); o.Fac(xx, .05f, .12f, .1f, .055f, cal, .008f); o.Fac(xx, .7f, .11f, .05f, .055f, cal, .008f); o.Fac(xx, h - .06f, .11f, .06f, .055f, cal, .008f); }
        }
        o.Muro(-L, L, 0, h, lad, .06f, Color.Mezcla(lad.C, "#7A5038", .3f), .25f, true, .3f);
        for (int i = 0; i < N; i++) { float x = -L + p * (i + .5f); if (i != N / 2) o.Fac(x, .035f, p, .07f, .022f, cal, .006f); o.Fac(x, .7f, p, .03f, .03f, cal, .008f); o.Fac(x, h - .04f, p, .045f, .035f, cal, .01f); o.Fac(x, h, p, .035f, .07f, cal, .01f);
            // Tejadillo del corredor alto y gradería que asoma por detrás
            Tejas(o, x - p / 2, x + p / 2, new(zc + .2f, h + .13f), new(zc - .09f, h + .015f), "#C0744E", p / 5.99f, 2); for (int g = 0; g < 3; g++) o.Caja(x, h + .07f - g * .09f, zc + .3f + g * .12f, p, .12f, .12f, g % 2 == 0 ? alb : cal, .008f, "T"); o.Quad(V(x - p / 2, 0, zc + .6f), V(x + p / 2, 0, zc + .6f), V(x + p / 2, h - .06f, zc + .6f), V(x - p / 2, h - .06f, zc + .6f), V3.UnitZ, cal, .1f); }
        for (int i = 0; i < 5; i++) Bandera(o, -L * .84f + i * L * .42f, h + .05f, h + .5f, zc + .12f, .24f, .15f);
    });

    // ================================================================ Ensanche modernista
    [Escultura] static IEnumerable<Modelo> Ensanche() => Serie("eixample", 3, (o, v) =>
    {
        float w = new[] { 1.5f, 1.4f, 1.72f }[v], h = 2.3f, zf = -.38f; o.Z = zf; Color c = new Color[] { "#E8C99E", "#A9C2B2", "#DDA08C" }[v]; Mat mur = Mat.Piedra(c), pie = Mat.Piedra(new Color[] { "#F3E6CB", "#F1EAD8", "#F0DCC4" }[v]), cer = Mat.Madera(new Color[] { "#7A4A2C", "#F1EAD8", "#3F6A58" }[v]); int nv = v == 2 ? 5 : 4; float y1 = .44f, alto = (h - y1) / 4;
        // Bajos: escaparates, portal y toldo
        float pw = w / 3; for (int i = 0; i < 3; i++) { float x = (i - 1) * pw; if (i == 1) Puerta(o, x, 0, .24f, .38f, cer, pie, .1f, .06f, .03f); else { Ventana(o, x, .07f, pw - .14f, .29f, cer, pie, 0, .06f, 2, false, false, false, .022f, "#5A6C74"); Color t = new Color[] { "#3F7FB5", "#3C8A66", "#C2453A" }[v]; for (int k = 0; k < 6; k++) { float a = (pw - .08f) / 6, xx = x - (pw - .08f) / 2 + a * (k + .5f); Mat q = Mat.Tela(k % 2 == 0 ? t : "#F4EEE0"); V3 n = V3.Normalize(V(0, .8f, -.6f)); o.Quad(V(xx - a / 2, .31f, zf - .15f), V(xx + a / 2, .31f, zf - .15f), V(xx + a / 2, .4f, zf - .01f), V(xx - a / 2, .4f, zf - .01f), n, q, .02f); o.Extr(Pol(xx - a / 2, .312f, xx + a / 2, .312f, xx + a / 2, .285f, xx, .27f, xx - a / 2, .285f), zf - .152f, zf - .15f, q, 0, true); } } }
        // Pisos
        for (int p = 0; p < 4; p++) for (int i = 0; i < nv; i++)
        {
            float x = (i - (nv - 1) / 2f) * (w - .08f) / nv, y = y1 + p * alto + .04f, hv = p == 3 ? .27f : .33f; bool mirador = v != 1 ? (p < 3 && (nv == 5 ? i == 2 : i == 1 || i == 2)) : p < 2 && (i == 0 || i == 3); if (mirador) continue;
            Ventana(o, x, y, .17f, hv, cer, pie, p == 3 || v == 1 ? .085f : .035f, .045f, 2, true, false, true, .02f); if (p == 3) Balcon(o, x, y, .25f, .05f, .09f, pie, .042f, null, true); else Balcon(o, x, y, .29f, .1f, .11f, pie, .048f, null, v != 2);
            if ((i * 3 + p + v) % 4 == 0) Maceta(o, x + .06f, y, zf - .06f, "#E0405A", i + p * 7, .95f);
        }
        o.Muro(-w / 2, w / 2, 0, h, mur, .05f, Color.Mezcla(c, "#A58A6A", .25f), .3f); Cuerpo(o, -w / 2, w / 2, 0, h, zf, .5f, mur, Mat.Piedra("#B98A66"));
        for (int k = 0; k < 2; k++) { o.Fac(0, .425f - k * 0, w + .02f, .03f, .035f, pie, .008f); } o.Fac(0, y1 + 3 * alto + .005f, w + .02f, .025f, .03f, pie, .008f); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 14; k++) o.Fac(s * (w / 2 - (k % 2 == 0 ? .045f : .03f)), .5f + k * .13f, k % 2 == 0 ? .1f : .07f, .115f, .012f, Tono(pie, k, .05f), 0, "FT" + (s > 0 ? "L" : "R"));
        // Galerías acristaladas (miradores) de planta ochavada
        void Mirador(float x, float mw, int p0, int p1)
        {
            float d = .16f, y0 = y1 + p0 * alto, yt = y1 + p1 * alto + .02f; V2[] Pl(float g) => Pol(x - mw / 2 - g, zf, x - mw / 2 + .06f - g, zf - d - g, x + mw / 2 - .06f + g, zf - d - g, x + mw / 2 + g, zf);
            o.Torno(V(x, y0 - .13f, zf), 8, pie, new[] { (.02f, 0f), (mw * .22f, .06f), (mw * .3f, .13f) }, false, 0, -90, 90);
            for (int p = p0; p <= p1; p++) o.Planta(Pl(.015f), y1 + p * alto - .02f, y1 + p * alto + (p == p1 ? .03f : .06f), pie, .01f); float zz = zf - d;
            for (int p = p0; p < p1; p++)
            {
                float a = y1 + p * alto + .06f, b = y1 + (p + 1) * alto - .02f, fw = mw - .12f; int n = Math.Max(2, (int)MathF.Round(fw / .12f));
                for (int k = 0; k < n; k++) { float xx = x - fw / 2 + fw * (k + .5f) / n; o.Panel(xx, a, fw / n, b - a, 0, zz, Mat.Ventana(Vidrio), VidrioAlto, .05f); o.Barra(xx, a + (b - a) * .7f, zz - .004f, fw / n, .01f, .008f, cer); }
                for (int k = 0; k <= n; k++) o.Barra(x - fw / 2 + fw * k / n, (a + b) / 2, zz - .006f, .014f, b - a, .014f, cer);
                foreach (int s in new[] { -1, 1 }) { V3 q0 = V(x + s * fw / 2, a, zz), q1 = V(x + s * mw / 2, a, zf), up = V(0, b - a, 0); V3 nn = V3.Normalize(V(s * d, 0, -.06f)); Mat g = Mat.Ventana(Vidrio) with { Metal = Azar.Celda(p, s + 5, v) }; o.Quad(q0, q1, q1 + up, q0 + up, nn, g, .1f, VidrioAlto); }
            }
        }
        if (v == 0) Mirador(0, .68f, 0, 3); else if (v == 2) Mirador(0, .5f, 0, 3); else { float x = 1.5f * (w - .08f) / 4; Mirador(-x, .36f, 0, 2); Mirador(x, .36f, 0, 2); }
        if (v != 1) Balcon(o, 0, y1 + 3 * alto + .035f, v == 0 ? .7f : .52f, .16f, .1f, pie, .05f, null, true);
        // Remate de cada casa
        Cornisa(o, 0, h - .06f, w, pie, .9f); float z0 = zf - .05f, z1 = zf + .06f;
        if (v == 0)
        {   // Coronación ondulada con medallones de cerámica
            var l = new List<V2> { new(w / 2 + .02f, h), new(-w / 2 - .02f, h) }; for (int i = 0; i <= 24; i++) { float t = i / 24f; l.Add(new(-w / 2 - .02f + (w + .04f) * t, h + .1f + .15f * MathF.Pow(MathF.Sin(t * MathF.PI), 2) + .035f * MathF.Cos(t * MathF.PI * 6))); } o.Extr(l, z0, z1, pie, .015f, true); o.Extr(Circ(0, h + .13f, .07f, 16), z0 - .02f, z0, Mat.Plastico("#3F7FB5"), .012f); foreach (int s in new[] { -1, 1 }) o.Extr(Circ(s * .4f, h + .085f, .042f, 12), z0 - .015f, z0, Mat.Plastico("#C2683A"), .01f);
        }
        else if (v == 1)
        {   // Azotea con balaustrada y dos pináculos de trencadís
            for (int k = 0; k < 15; k++) { float x = -w / 2 + .1f + k * (w - .2f) / 14; o.Torno(V(x, h, zf), 5, pie, new[] { (.014f, 0f), (.024f, .04f), (.012f, .075f), (.018f, .1f) }); } o.Caja(0, h + .112f, zf, w + .02f, .026f, .06f, pie, .008f);
            foreach (int s in new[] { -1, 1 }) { o.Caja(s * (w / 2 - .05f), h + .08f, zf, .11f, .17f, .11f, pie, .012f); Color[] t = { "#3C8A66", "#E9E2CF", "#D9A93C" }; o.Torno(V(s * (w / 2 - .05f), h + .165f, zf), 9, Mat.Plastico(t[0]), new[] { (.045f, 0f), (.062f, .04f), (.045f, .09f), (.004f, .16f) }, false, 0, 0, 360, i => t[i % 3]); }
        }
        else
        {   // Frontón escalonado de aire flamenco con óculo
            o.Extr(Pol(-w / 2, h, -w / 2, h + .06f, -.5f, h + .06f, -.5f, h + .12f, -.34f, h + .12f, -.34f, h + .19f, -.18f, h + .19f, -.18f, h + .25f, 0, h + .31f, .18f, h + .25f, .18f, h + .19f, .34f, h + .19f, .34f, h + .12f, .5f, h + .12f, .5f, h + .06f, w / 2, h + .06f, w / 2, h), z0, z1, pie, .012f, true); o.Extr(Circ(0, h + .13f, .075f, 14), z0 - .015f, z0, mur, .01f); o.Extr(Circ(0, h + .13f, .05f, 14), z0 - .017f, z0, Mat.Ventana(Vidrio)); foreach (int s in new[] { -1, 1 }) o.Bola(V(s * (w / 2 - .05f), h + .1f, zf), .045f, pie, 8, 5);
        }
        o.Caja(-w * .28f, h + .1f, .2f, .34f, .22f, .3f, mur, .012f, "FTLRB"); foreach (float x in new[] { .12f, .2f, .5f }) { o.Torno(V(x, h, .15f), 6, Mat.Piedra("#A86444"), new[] { (.03f, 0f), (.03f, .16f), (.045f, .165f), (.04f, .19f), (0f, .22f) }); }
    });

    // ================================================================ Banderillas de la trampa
    // Van aquí y no esculpidas: hay niveles con más de 60 trampas y así cada franja queda nítida con pocos triángulos
    [Escultura] static IEnumerable<Modelo> Banderillas() => Hacer("trampa_pinchos", o =>
    {
        Mat ro = Mat.Tela("#D22F27"), gu = Mat.Tela("#F4BE2C"), pa = Mat.Madera("#A57442"), ac = Mat.Metalico("#D5D9DE", .8f);
        for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++)
        {
            float x = -.33f + i * .22f, z = -.25f + j * .25f, h = 1f - .05f * ((i + j) % 2), g = (i * 5 + j * 3) * 17f;
            o.Torno(V(x, 0, z), 6, pa, new[] { (.03f, 0f), (.03f, h - .72f) }, false, g);
            for (int k = 0; k < 4; k++) o.Torno(V(x, h - .725f + k * .115f, z), 6, k % 2 == 0 ? ro : gu, new[] { (.05f, 0f), (.037f, .118f) }, false, g);
            o.Torno(V(x, h - .265f, z), 6, ac, new[] { (.034f, 0f), (.022f, .13f), (.002f, .262f) }, false, g);
            // Lengüetas del arpón
            foreach (int s in new[] { -1, 1 }) o.Tri(V(x + s * .02f, h - .1f, z), V(x + s * .058f, h - .21f, z), V(x + s * .022f, h - .17f, z), -V3.UnitZ, -V3.UnitZ, -V3.UnitZ, ac, ac.C, ac.C, ac.C, .0f, .0f, .0f);
        }
    });

    // ================================================================ Mercado de abastos (edificio inventado)
    // Nave ancha de hierro y cristal con abanico de vidrieras, tenderetes y una torre de reloj a un lado.
    // Se sigue llamando "spires" porque es el nombre con el que lo pide el paisaje de Las Ramblas.
    [Escultura] static IEnumerable<Modelo> Mercado() => Hacer("spires", o =>
    {
        Mat la = Mat.Piedra("#C4683F"), cr = Mat.Piedra("#F1E3C4"), hi = Mat.Metalico("#2F6B5E", .3f), te = Mat.Plastico("#2F7F78"), oro = Mat.Metalico("#E0B040", .6f), ma = Mat.Madera("#6B4226"); o.Z = -.25f;
        Color[] vid = { "#4FA3B8", "#F0B53A", "#D8553F", "#7DB65A", "#3F78B0" };
        // Dos alas de ladrillo a franjas, con arcos y toldos
        foreach (int s in new[] { -1, 1 })
        {
            float c = s * 1.32f; for (int k = -1; k < 2; k++) { float x = c + k * .27f; o.Vano(x, .02f, .19f, .5f, .095f); o.Panel(x, .02f, .19f, .5f, .095f, -.2f, Mat.Ventana(Vidrio), VidrioAlto, .3f); o.Moldura(x, .02f, .19f, .5f, .095f, .025f, .03f, cr); o.Barra(x, .27f, -.206f, .012f, .5f, .01f, hi); }
            o.Muro(c - .44f, c + .44f, 0, .92f, la, .06f, "#9C4F30", .12f); Cuerpo(o, c - .44f, c + .44f, 0, .92f, -.25f, .3f, la);
            for (int k = 0; k < 3; k++) o.Fac(c, .62f + k * .09f, .88f, .03f, .012f, cr, 0); Cornisa(o, c, .92f, .9f, cr);
            for (int k = -1; k < 2; k++) { float x = c + k * .27f; Mat to = Mat.Tela(vid[(k + 2 + (s > 0 ? 2 : 0)) % 5]), bl = Mat.Tela("#F6F0E2"); for (int q = 0; q < 6; q++) { float a = x - .12f + q * .04f; o.Quad(V(a, .36f, -.43f), V(a + .04f, .36f, -.43f), V(a + .04f, .45f, -.255f), V(a, .45f, -.255f), V3.Normalize(V(0, .9f, -.45f)), q % 2 == 0 ? to : bl); o.Quad(V(a, .325f, -.432f), V(a + .04f, .325f, -.432f), V(a + .04f, .361f, -.432f), V(a, .361f, -.432f), -V3.UnitZ, q % 2 == 0 ? to : bl); } }
            foreach (float x in new[] { c - .4f, c, c + .4f }) o.Torno(V(x, .97f, -.2f), 8, cr, new[] { (.05f, 0f), (.03f, .03f), (.055f, .08f), (.04f, .13f), (0f, .16f) });
        }
        // Nave central: testero de cristal en abanico sobre cinco puertas
        const float W = 1.76f, Y = .62f, A = .86f; o.Z = -.32f;
        for (int k = -2; k < 3; k++) { float x = k * .32f; o.Vano(x, 0, .24f, .46f, .05f); o.Panel(x, 0, .24f, .46f, .05f, -.27f, k == 0 ? ma : Mat.Ventana(Vidrio), k == 0 ? "#3A2416" : VidrioAlto, .3f); o.Barra(x, .23f, -.276f, .012f, .46f, .01f, hi); }
        o.Muro(-W / 2, W / 2, 0, Y, cr, .05f, "#D3BE95", .12f); Cuerpo(o, -W / 2, W / 2, 0, Y, -.32f, .3f, cr);
        V2 P(float g, float r) => new(MathF.Cos(g) * r * W / 2, Y + MathF.Sin(g) * r * A); const int N = 14; float[] ani = { .2f, .46f, .72f, .93f };
        for (int i = 0; i < N; i++) for (int r = 0; r < 3; r++) { float g0 = MathF.PI * i / N, g1 = MathF.PI * (i + 1) / N; V2 a = P(g0, ani[r]), b = P(g1, ani[r]), c = P(g1, ani[r + 1]), d = P(g0, ani[r + 1]); o.Extr(new[] { a, b, c, d }, -.3f, -.29f, Mat.Ventana(vid[(i * 2 + r * 3) % 5]), 0, false, .8f, false); }
        for (int i = 0; i <= N; i++) { float g = MathF.PI * i / N; V2 a = P(g, .2f), b = P(g, .95f); o.Trazo(a, b, -.33f, .009f, .03f, hi); }
        foreach (float r in new[] { .46f, .72f }) for (int i = 0; i < N; i++) o.Trazo(P(MathF.PI * i / N, r), P(MathF.PI * (i + 1) / N, r), -.33f, .009f, .03f, hi);
        // Sol de cerámica en el centro del abanico y arco de la nave
        var so = new List<V2>(); for (int i = 0; i <= 12; i++) so.Add(P(MathF.PI * i / 12, .2f)); o.Extr(so, -.35f, -.29f, oro, .01f);
        for (int i = 0; i < 20; i++) { float g0 = MathF.PI * i / 20, g1 = MathF.PI * (i + 1) / 20; o.Extr(new[] { P(g0, .92f), P(g1, .92f), P(g1, 1.04f), P(g0, 1.04f) }, -.38f, .3f, i % 2 == 0 ? te : cr, .008f, true); }
        o.Fac(0, Y, W + .06f, .05f, .07f, hi); o.Caja(0, Y + .02f, -.4f, .98f, .16f, .03f, te, .008f); o.Rotulo("MERCADO", 0, Y + .02f, -.415f, .1f, .011f, .012f, oro);
        o.Torno(V(0, Y + A * 1.03f, -.1f), 10, te, new[] { (.13f, 0f), (.13f, .1f), (.17f, .11f), (.12f, .2f), (.03f, .27f), (.012f, .4f), (0f, .42f) }); o.Bola(V(0, Y + A * 1.03f + .43f, -.1f), .03f, oro, 8, 5);
        // Torre del reloj, solo a un lado: rompe la simetría y se reconoce de lejos
        const float T = 2.06f; o.Z = -.3f; o.Vano(T, .5f, .1f, .3f, .05f); o.Panel(T, .5f, .1f, .3f, .05f, -.26f, Mat.Ventana(Vidrio), VidrioAlto, .3f); o.Vano(T, 1.0f, .1f, .3f, .05f); o.Panel(T, 1.0f, .1f, .3f, .05f, -.26f, Mat.Ventana(Vidrio), VidrioAlto, .3f);
        o.Muro(T - .22f, T + .22f, 0, 1.95f, la, .04f, "#9C4F30", .12f); Cuerpo(o, T - .22f, T + .22f, 0, 1.95f, -.3f, .14f, la); for (int k = 0; k < 7; k++) o.Fac(T, .2f + k * .19f, .44f, .025f, .01f, cr, 0);
        o.Extr(Circ(T, 1.68f, .165f, 20), -.335f, -.3f, cr, .012f); o.Extr(Circ(T, 1.68f, .13f, 20), -.34f, -.335f, Mat.Mate("#FFFDF4")); o.Trazo(new(T, 1.68f), new(T, 1.775f), -.348f, .009f, .006f, hi); o.Trazo(new(T, 1.68f), new(T + .06f, 1.65f), -.348f, .011f, .006f, hi);
        for (int k = 0; k < 12; k++) { float g = MathF.PI * k / 6; o.Trazo(new(T + MathF.Cos(g) * .1f, 1.68f + MathF.Sin(g) * .1f), new(T + MathF.Cos(g) * .115f, 1.68f + MathF.Sin(g) * .115f), -.345f, .006f, .004f, hi); }
        o.Caja(T, 1.98f, -.08f, .54f, .06f, .54f, cr, .014f, "FTLRB"); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) o.Caja(T + x * .17f, 2.13f, -.08f + z * .17f, .06f, .26f, .06f, cr, .006f, "FBLR"); o.Bola(V(T, 2.14f, -.08f), V(.07f, .08f, .07f), oro, 10, 6);
        o.Caja(T, 2.28f, -.08f, .5f, .05f, .5f, cr, .012f, "FTLRB"); o.Torno(V(T, 2.3f, -.08f), 8, te, new[] { (.25f, 0f), (.22f, .1f), (.13f, .24f), (.05f, .36f), (.015f, .46f), (0f, .6f) }); o.Bola(V(T, 2.88f, -.08f), .035f, oro, 8, 5);
    });

    // ================================================================ Rascacielos de playa
    [Escultura] static IEnumerable<Modelo> Rascacielos() => Serie("sky", 4, (o, v) =>
    {
        float w = v % 2 == 0 ? .88f : 1.08f, h = new[] { 3.3f, 3.0f, 4.7f, 4.4f }[v], zf = -.2f, zd = .38f; o.Z = zf; Mat bl = Mat.Piedra(new Color[] { "#F3F0E8", "#F2E4CE", "#EAF0F2", "#F5EDE4" }[v]), ac = Mat.Piedra(new Color[] { "#5FA8C4", "#D98A5A", "#3F7FA8", "#E0A43C" }[v]), cr = Mat.Plastico(new Color[] { "#9FD0DE", "#E8DCC4", "#8FC0D8", "#F6EFE2" }[v]); int n = (int)MathF.Round((h - .3f) / .235f); float fh = (h - .3f) / n; Color[] toa = { "#E8506A", "#F2B632", "#3FA7C9", "#F2F2F2", "#5FAE6A" };
        Cuerpo(o, -w / 2, w / 2, 0, h, zf, zd, bl); o.Quad(V(-w / 2, 0, zf), V(w / 2, 0, zf), V(w / 2, .3f, zf), V(-w / 2, .3f, zf), -V3.UnitZ, bl, .3f);
        for (int i = 0; i < 4; i++) { float x = (i - 1.5f) * w * .23f; o.Panel(x, .02f, w * .2f, .2f, 0, zf - .004f, Mat.Ventana(Vidrio), VidrioAlto, .3f); o.Torno(V((i - 1.5f) * w * .3f, 0, zf - .13f), 6, bl, new[] { (.022f, 0f), (.022f, .25f) }); }
        // Contorno del balcón: recto, en proa, ondulado o redondo según la torre
        V2[] Pl(int p, float g)
        {
            float a = w / 2 + g; var l = new List<V2> { new(a, zf + .05f), new(-a, zf + .05f) }; int m = v == 0 || v == 3 ? 8 : 2;
            for (int i = 0; i <= m; i++) { float t = i / (float)m, x = -a + 2 * a * t; float d = v == 0 ? .1f + .1f * MathF.Sin(t * MathF.PI) : v == 1 ? .15f : v == 2 ? .15f : .14f + .045f * MathF.Sin(t * MathF.PI * 2 + p * .55f); l.Add(new(x, zf - d - g)); } if (v == 2) { l.Clear(); l.AddRange(Pol(a, zf + .05f, -a, zf + .05f, -a, zf - .06f, -a + .12f, zf - .17f - g, a - .12f, zf - .17f - g, a, zf - .06f)); } return l.ToArray();
        }
        for (int p = 0; p < n; p++)
        {
            float y = .3f + p * fh; int nv = v % 2 == 0 ? 3 : 4; float vw = (w - .06f) / nv; for (int i = 0; i < nv; i++) { float x = -w / 2 + .03f + vw * (i + .5f); if (v == 1 && i == 3) { o.Panel(x, y, vw, fh, 0, zf - .168f, ac, null, .02f); continue; } o.Panel(x, y + .02f, vw - .02f, fh - .045f, 0, zf - .003f, Mat.Ventana((i + p) % 3 == 0 ? "#4A6A84" : Vidrio), VidrioAlto, .25f); }
            o.Planta(Pl(p, 0), y - .014f, y + .014f, bl, .006f); var q = Pl(p, -.008f); float al = .085f; Mat an = v == 2 || v == 0 ? cr : bl;
            for (int i = 2; i < q.Length - 1; i++) { if (v == 1 && false) break; V2 a = q[i], b = q[i + 1], d = V2.Normalize(new V2(b.Y - a.Y, a.X - b.X)); if (d.Y > 0) d = -d; V2 d0 = i > 2 && v != 2 ? V2.Normalize(new V2(b.Y - q[i - 1].Y, q[i - 1].X - b.X)) : d; if (d0.Y > 0) d0 = -d0; o.Quad(V(a.X, y + .014f, a.Y), V(b.X, y + .014f, b.Y), V(b.X, y + al, b.Y), V(a.X, y + al, a.Y), V(d.X, 0, d.Y), an, .04f, an.C.Por(1.05f), .0f); V2 e = d * .008f; o.Quad(V(a.X + e.X, y + al, a.Y + e.Y), V(b.X + e.X, y + al, b.Y + e.Y), V(b.X - e.X, y + al, b.Y - e.Y), V(a.X - e.X, y + al, a.Y - e.Y), V3.UnitY, bl, .0f); }
            foreach (int s in new[] { -1, 1 }) o.Caja(s * (w / 2 - .012f), y + fh / 2, zf - .03f, .022f, fh, .1f, bl, 0, "FLR"); if (nv == 4) o.Barra(0, y + fh / 2, zf - .03f, .016f, fh, .08f, bl);
            // Vida en los balcones: toallas, sombrillas y toldos
            float az = Azar.Celda(p, v, 9); if (az > .35f) { float x = (Azar.Celda(p, v, 3) - .5f) * w * .62f; int k = Math.Clamp((int)((x + w / 2) / w * (q.Length - 3)) + 2, 2, q.Length - 2); float zz = v is 0 or 3 ? q[k].Y + (q[k + 1].Y - q[k].Y) * .5f - .012f : v == 1 ? zf - .155f : zf - .174f; if (az > .8f) o.Caja(x, y + fh - .04f, zf - .1f, .2f, .016f, .16f, Mat.Tela(toa[(p * 3 + v) % 5]), .004f); else o.Caja(x, y + .05f, zz, .085f, .075f, .01f, Mat.Tela(toa[(p * 7 + v) % 5]), .003f); }
        }
        // Coronación: ático retranqueado, pérgola, antena con luz roja
        o.Planta(Pl(n, 0), h - .02f, h + .03f, bl, .01f); if (v == 2) { o.Caja(0, h + .1f, .08f, w * .72f, .18f, .4f, bl, .02f); o.Caja(0, h + .22f, .1f, w * .42f, .1f, .28f, ac, .02f); } else if (v == 1) { o.Caja(-w * .2f, h + .1f, .12f, w * .4f, .16f, .34f, ac, .016f); for (int k = 0; k < 5; k++) o.Caja(w * .1f + k * .09f, h + .12f, .05f, .02f, .02f, .4f, bl, .004f); foreach (float x in new[] { w * .08f, w * .1f + .38f }) o.Barra(x, h + .07f, -.13f, .02f, .1f, .02f, bl); } else { o.Torno(V(0, h + .02f, .06f), 14, bl, new[] { (.27f, 0f), (.27f, .1f), (.3f, .105f), (.3f, .13f), (0f, .15f) }); if (v == 3) o.Torno(V(0, h + .16f, .06f), 12, ac, new[] { (.16f, 0f), (.16f, .06f), (0f, .1f) }); }
        o.Caja(w * .3f, h + .08f, .22f, .14f, .1f, .14f, Mat.Plastico("#C8CDD0"), .012f); float hx = h + .49f; o.Tubo(Mat.Metalico("#B9BEC4", .5f), 5, (V(0, h + .1f, .08f), .018f), (V(0, hx, .08f), .008f)); foreach (float q in new[] { .27f, .36f }) o.Tubo(Mat.Metalico("#B9BEC4", .5f), 3, .006f, V(-.05f, h + q, .08f), V(.05f, h + q, .08f)); o.Bola(V(0, hx, .08f), .022f, Mat.Brilla("#FF5548"), 6, 4);
    });

    // ================================================================ Hoteles con neón
    [Escultura] static IEnumerable<Modelo> Hoteles()
    {
        foreach (var (t, w, h, c, ne, est) in new (string, float, float, string, string, int)[] { ("HOTEL", 2.24f, 2.1f, "#F4ECDD", "#FF4F5E", 0), ("MAGALUF", 3.04f, 2.3f, "#F6DCC0", "#FF55C8", 1), ("BAR", 1.46f, 1.7f, "#DDEBEE", "#4FE6F2", 2), ("DISCO", 2.24f, 1.9f, "#E6DAF0", "#B06BFF", 3) })
            foreach (var _ in Hacer("hotel" + t, o =>
            {
                float zf = -.22f, zd = .38f; o.Z = zf; Mat mu = Mat.Piedra(c), bl = Mat.Piedra("#FBF8F0"), ac = Mat.Piedra(new Color[] { "#D9785A", "#3FA3B5", "#3E7FB0", "#7A4FA8" }[est]), ce = Mat.Plastico("#F2F2EE"); int n = (int)MathF.Round((h - .42f) / .28f), nv = (int)MathF.Round((w - .1f) / .27f); float fh = (h - .42f) / n, vw = (w - .1f) / nv;
                for (int p = 0; p < n; p++) for (int i = 0; i < nv; i++)
                {
                    float x = -w / 2 + .05f + vw * (i + .5f), y = .42f + p * fh; bool torre = est == 0 && i == nv / 2 || est == 3 && (i == 0 || i == nv - 1); if (torre) { if (est == 0) Ventana(o, x, y + .06f, .12f, .14f, ce, null, .06f, .04f, 1); else Ventana(o, x, y + .07f, .13f, .13f, ce, null, 0, .04f, 1); continue; }
                    Ventana(o, x, y + .014f, vw * .66f, fh * .74f, ce, null, 0, .05f, 2, false, false);
                    float sb = .12f; if (est == 2) { Balcon(o, x, y + .012f, vw * .84f, sb, .09f, bl, .05f, Mat.Metalico("#E8ECEE", .5f)); }
                    else { o.Fac(x, y - .004f, vw - .015f, .026f, sb, bl, 0, "FT"); o.Caja(x, y + .05f, zf - sb + .008f, vw - .02f, .075f, .014f, est == 1 ? (i + p) % 2 == 0 ? ac : bl : est == 3 ? bl : Mat.Plastico("#BFE0E6"), 0, "FT"); o.Barra(x - vw / 2, y + .06f, zf - sb / 2, .016f, .14f, sb, bl); }
                    float az = Azar.Celda(i, p, est + 3); if (az > .72f) { Color[] q = { "#E8506A", "#F2B632", "#3FA7C9", "#5FAE6A" }; o.Caja(x + vw * .1f, y + .06f, zf - sb - .004f, .085f, .07f, .01f, Mat.Tela(q[(i * 3 + p) % 4]), .003f); }
                }
                // Bajos con marquesina, puertas de cristal y palmeritas en maceta
                float pw = Math.Min(.66f, w * .42f); o.Vano(0, .02f, pw, .3f); for (int k = 0; k < 4; k++) o.Panel(-pw / 2 + pw * (k + .5f) / 4, .02f, pw / 4 - .012f, .3f, 0, zf + .05f, Mat.Ventana("#7A8E98"), "#B8CCD4"); foreach (int s in new[] { -1, 1 }) { float lw = w / 2 - pw / 2 - .22f; if (lw > .12f) Ventana(o, s * (pw / 2 + .11f + lw / 2), .1f, lw, .2f, ce, bl, 0, .05f, Math.Max(2, (int)(lw / .13f)), false); }
                o.Muro(-w / 2, w / 2, 0, h, mu, .05f, null, .2f); Cuerpo(o, -w / 2, w / 2, 0, h, zf, zd, mu, Mat.Piedra("#CFC6B8")); o.Caja(0, .37f, zf - .1f, pw + .2f, .04f, .26f, ac, .012f); foreach (int s in new[] { -1, 1 }) { o.Torno(V(s * (pw / 2 + .06f), 0, zf - .15f), 7, bl, new[] { (.02f, 0f), (.02f, .35f) }); for (int k = 0; k < 3; k++) o.Bombilla(s * (pw / 2 + .06f) * (k + .2f) / 2.4f, .345f, zf - .225f, .012f, "#FFE6A8"); }
                foreach (int s in new[] { -1, 1 }) { float x = s * (pw / 2 + .17f); if (Math.Abs(x) > w / 2) continue; o.Torno(V(x, 0, zf - .1f), 7, Mat.Piedra("#B5613A"), new[] { (.03f, 0f), (.045f, .08f), (0f, .075f) }); o.Tubo(Mat.Madera("#8A6A44"), 5, .01f, V(x, .07f, zf - .1f), V(x, .2f, zf - .1f)); for (int k = 0; k < 7; k++) { float a = k * .9f; V3 d = V(MathF.Cos(a), 0, MathF.Sin(a)); o.Tubo(Mat.Mate("#4F8A3E"), 3, (V(x, .2f, zf - .1f), .011f), (V(x, .235f, zf - .1f) + d * .045f, .013f), (V(x, .19f, zf - .1f) + d * .09f, .002f)); } }
                o.Fac(0, .4f, w + .02f, .03f, .03f, bl, .008f); if (est == 0) o.Fac(0, h / 2 + .2f, .012f, .01f, .01f, bl, 0); if (est == 3) foreach (int s in new[] { -1, 1 }) for (int k = 0; k < n * 3; k++) o.Bombilla(s * (w / 2 - .02f), .48f + k * fh / 3, zf - .02f, .014f, k % 2 == 0 ? "#FF6BD6" : "#6BE8FF");
                o.Fac(0, h + .01f, w + .04f, .06f, .05f, bl, .014f); o.Caja(0, h + .015f, zd - .02f, w, .06f, .05f, bl, .01f); foreach (int s in new[] { -1, 1 }) o.Caja(s * (w / 2 - .02f), h + .015f, .08f, .05f, .06f, zd - zf, bl, .01f); o.Caja(-w * .33f, h + .1f, .2f, .3f, .2f, .24f, mu, .014f); foreach (float x in new[] { w * .22f, w * .32f }) o.Caja(x, h + .06f, .2f, .15f, .12f, .16f, Mat.Plastico("#C8CDD0"), .014f);
                // Letrero: bastidor, letras negras de chapa y tubo de neón
                float al = est == 2 ? .5f : est == 1 ? .44f : .46f, u = al / 4, tw = t.Length * 3 * u - u + .14f, yl = h + .13f + al / 2, zl = -.04f; Mat hi = Mat.Metalico("#55585E", .4f); foreach (float y in new[] { h + .075f, yl, h + .185f + al }) o.Caja(0, y, zl + .05f, tw + .06f, .018f, .018f, hi, 0, "FTB"); int np = Math.Max(3, (int)(tw / .35f)); for (int k = 0; k <= np; k++) { float x = -tw / 2 + tw * k / np; o.Barra(x, h + .1f + al / 2, zl + .05f, .018f, al + .2f, .018f, hi); o.Tubo(hi, 3, .008f, V(x, h + al * .8f, zl + .05f), V(x, h + .03f, zl + .28f)); }
                Color nc = ne; o.Texto(t, 0, yl, zl + .018f, al, .042f, Mat.Plastico(nc.Por(.32f)), 5); o.Texto(t, 0, yl, zl - .022f, al, .021f, Mat.Brilla(Color.Mezcla(nc, "#FFFFFF", .25f)), 5);
            })) { }
        yield break;
    }

    // ================================================================ Castillo
    [Escultura] static IEnumerable<Modelo> Castillo() => Hacer("castle", o =>
    {
        Mat pi = Mat.Piedra("#C4B08A"), cl = Mat.Piedra("#D6C5A0"), os = Mat.Mate("#2E241C"); Color ba = "#8F7D5C";
        void Almena(float x, float y, float z, float w, float d) { o.Caja(x, y + .05f, z, w, .1f, d, pi, .008f); o.Torno(V(x, y + .1f, z), 4, cl, new[] { (Math.Min(w, d) * .74f, 0f), (0f, .035f) }, true, 45); }
        void Lienzo(float x0, float x1, float h, float z) { o.Z = z; float m = (x0 + x1) / 2; for (int i = -1; i < 2; i += 2) { o.Vano(m + i * (x1 - x0) * .22f, .42f, .03f, .17f); o.Panel(m + i * (x1 - x0) * .22f, .42f, .03f, .17f, 0, z + .05f, os); } o.Muro(x0, x1, 0, h, pi, .05f, ba); Cuerpo(o, x0, x1, 0, h, z, .3f, pi, cl); o.Fac(m, h - .012f, x1 - x0, .026f, .025f, cl, .008f); int n = (int)MathF.Round((x1 - x0) / .15f); for (int i = 0; i < n; i++) Almena(x0 + (x1 - x0) * (i + .5f) / n, h, z + .035f, .085f, .075f); Hiladas(x0, x1, h, z, (int)(x0 * 10) + 30); }
        void Hiladas(float x0, float x1, float h, float z, int s) { for (int i = 0; i < 16; i++) { float x = x0 + .06f + Azar.Celda(s, i) * (x1 - x0 - .12f), y = .06f + MathF.Floor(Azar.Celda(s, i, 3) * (h - .14f) / .07f) * .07f; if (y > .36f && y < .64f) continue; o.Z = z; o.Fac(x, y, .085f + .04f * Azar.Celda(s, i, 5), .055f, .008f, Tono(pi, s + i, .14f), .005f); } }
        Lienzo(-1.1f, -.42f, .82f, -.16f); Lienzo(.42f, 1.1f, .82f, -.16f);
        // Cubos redondos en las puntas
        foreach (var (x, r, h) in new[] { (-1.26f, .32f, 1.18f), (1.26f, .32f, 1.3f) })
        {
            o.Torno(V(x, 0, 0), 16, pi, new[] { (r + .05f, 0f), (r + .02f, .16f), (r, .2f), (r - .015f, h - .1f) }, false, 0, 0, 360, i => pi.C.Por(.95f + .1f * Azar.Celda(i, (int)(x * 9)))); for (int k = 0; k < 16; k++) { float a = k * 22.5f * MathF.PI / 180; V3 d = V(MathF.Sin(a), 0, -MathF.Cos(a)); if (d.Z < .3f) o.Tubo(cl, 4, (V(x, h - .16f, 0) + d * (r - .03f), .012f), (V(x, h - .09f, 0) + d * (r + .02f), .02f)); }
            o.Torno(V(x, 0, 0), 16, cl, new[] { (r - .02f, h - .1f), (r + .045f, h - .09f), (r + .045f, h), (r - .05f, h), (r - .05f, h - .02f), (0f, h - .02f) }); for (int k = 0; k < 10; k++) { float a = k * 36f; var g = o.T; o.T = Matrix4x4.CreateRotationY(-a * MathF.PI / 180) * Matrix4x4.CreateTranslation(x, 0, 0); Almena(0, h, -r + .005f, .1f, .075f); o.T = g; }
            for (int k = 0; k < 13; k++) { float a = (Azar.Celda(k, (int)(x * 7)) - .5f) * 2.4f, y = .25f + MathF.Floor(Azar.Celda(k, 4, (int)(x * 7)) * 9) * .075f; o.T = Matrix4x4.CreateRotationY(-a) * Matrix4x4.CreateTranslation(x, 0, 0); o.Caja(0, y, -r + .008f, .09f, .055f, .02f, Tono(pi, k + 70, .14f), .006f); o.T = Matrix4x4.Identity; } o.Caja(x, .74f, -r - .004f, .06f, .2f, .02f, cl, .006f); o.Caja(x, .74f, -r - .008f, .026f, .16f, .02f, os, 0, "F");
        }
        // Torre del homenaje con puerta, matacán y escudo
        float zf = -.34f, H = 1.36f; o.Z = zf; Puerta(o, 0, 0, .34f, .5f, Mat.Madera("#5E3D24"), cl, .17f, .07f, .06f); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 4; k++) o.Bola(V(s * .085f, .1f + k * .085f, zf + .05f), .011f, Forja, 5, 3);
        foreach (int s in new[] { -1, 1 }) { o.Vano(s * .1f, .98f, .085f, .17f, .042f); o.Panel(s * .1f, .98f, .085f, .17f, .042f, zf + .05f, os); o.Moldura(s * .1f, .98f, .085f, .17f, .042f, .02f, .014f, cl, true); } o.Muro(-.42f, .42f, 0, H, pi, .05f, ba); Cuerpo(o, -.42f, .42f, 0, H, zf, .36f, pi, cl); Hiladas(-.4f, -.22f, H, zf, 5); Hiladas(.22f, .4f, H, zf, 9); Hiladas(-.4f, -.2f, H, zf, 15); Hiladas(.2f, .4f, H, zf, 19);
        o.Extr(Pol(-.075f, .87f, .075f, .87f, .075f, .76f, .05f, .7f, 0, .67f, -.05f, .7f, -.075f, .76f), zf - .03f, zf, cl, .01f); o.Extr(Pol(-.055f, .85f, .0f, .85f, 0, .7f, -.036f, .715f, -.055f, .76f), zf - .034f, zf - .03f, Mat.Mate("#A83228")); o.Extr(Pol(0, .85f, .055f, .85f, .055f, .76f, .036f, .715f, 0, .7f), zf - .034f, zf - .03f, Mat.Mate("#D8A93A"));
        for (int k = 0; k < 9; k++) o.Fac(-.4f + k * .1f, H - .05f, .04f, .07f, .06f, cl, .012f); o.Caja(0, H + .03f, .01f, .94f, .08f, .78f, cl, .01f); for (int k = 0; k < 7; k++) Almena(-.43f + k * .1435f, H + .07f, zf - .02f, .085f, .08f); foreach (int s in new[] { -1, 1 }) for (int k = 1; k < 4; k++) Almena(s * .43f, H + .07f, zf + k * .18f, .08f, .085f);
        Bandera(o, .24f, H + .05f, 1.72f, .1f, .26f, .15f); foreach (var (x, y) in new[] { (-.95f, .1f), (.72f, .06f), (-.5f, .05f), (1.02f, .05f), (-1.5f, .05f) }) o.Bola(V(x, y, -.24f), V(.1f, .075f, .07f), Tono(Mat.Mate("#6E8A44"), (int)(x * 50), .15f), 7, 5);
    });

    // ================================================================ Casetas de feria
    [Escultura] static IEnumerable<Modelo> Casetas() => Serie("caseta", 3, (o, v) =>
    {
        Color ra = new Color[] { "#C8203A", "#2F8F5B", "#2C6DB0" }[v]; Mat a = Mat.Tela(ra), b = Mat.Tela("#F7F2E6"), mad = Mat.Madera("#8A5A34"); const int N = 10; float w = 1.2f, zf = -.36f, zd = .46f, h = .74f, p = w / N, zc = .02f, top = 1.13f; o.Z = zf;
        // Lonas: techo, trasera y costados a rayas, con una pizca de panza entre palos
        for (int i = 0; i < N; i++)
        {
            float x0 = -w / 2 + p * i, x1 = x0 + p, xm = (x0 + x1) / 2; Mat q = i % 2 == 0 ? a : b; const int S = 4; for (int s = 0; s < S; s++) { float t0 = s / (float)S, t1 = (s + 1) / (float)S; V3 P(float x, float t) => V(x, top + (h + .02f - top) * t - MathF.Sin(t * MathF.PI) * .035f + (x == xm ? .008f : 0), zc + (zf - .07f - zc) * t); V3 n = V3.Normalize(V(0, zc - zf + .07f, -(top - h))); foreach (var (l, m) in new[] { (x0, xm), (xm, x1) }) o.Quad(P(l, t1), P(m, t1), P(m, t0), P(l, t0), V3.Normalize(n + V(l == x0 ? -.12f : .12f, 0, 0)), q, .02f + .1f * t0 * t0); }
            o.Quad(V(x0, h + .02f, zd + .03f), V(x1, h + .02f, zd + .03f), V(x1, top, zc), V(x0, top, zc), V3.Normalize(V(0, .5f, .5f)), q, .05f); o.Quad(V(x0, 0, zd), V(x1, 0, zd), V(x1, h + .03f, zd), V(x0, h + .03f, zd), V3.UnitZ, q, .1f);
            // Faldón de ondas con ribete
            float z = zf - .07f; var l2 = new List<V2> { new(x1, h + .031f), new(x0, h + .031f) }; for (int k = 0; k <= 6; k++) { float t = MathF.PI * k / 6; l2.Add(new(xm - MathF.Cos(t) * p / 2, h - .06f - MathF.Sin(t) * .042f)); } o.Extr(l2, z - .008f, z, q, 0, true); for (int k = 0; k < 6; k++) o.Tubo(Mat.Tela("#E8B93A"), 3, .0065f, V(l2[k + 2].X, l2[k + 2].Y, z - .008f), V(l2[k + 3].X, l2[k + 3].Y, z - .008f));
        }
        foreach (int s in new[] { -1, 1 }) { V3 n = V(s, 0, 0); const int M = 6; for (int i = 0; i < M; i++) { float z0 = zf + (zd - zf) * i / M, z1 = zf + (zd - zf) * (i + 1) / M; float H(float z) => z < zc ? h + (top - h) * (z - zf + .07f) / (zc - zf + .07f) : top - (top - h) * (z - zc) / (zd + .03f - zc); o.Quad(V(s * w / 2, 0, z0), V(s * w / 2, 0, z1), V(s * w / 2, H(z1) - .01f, z1), V(s * w / 2, H(z0) - .01f, z0), n, i % 2 == 0 ? a : b, .08f); } }
        o.Bulto(Forma.Caja(V(0, .8f, .2f), V(w, .5f, .5f), .01f)); o.Tubo(Mat.Tela("#E8B93A"), 6, .02f, V(-w / 2 - .02f, top + .004f, zc), V(w / 2 + .02f, top + .004f, zc));
        // Frente: palos, cortinones recogidos, fondo en penumbra con farolillo y mostrador
        o.Quad(V(-w / 2, 0, zf + .3f), V(w / 2, 0, zf + .3f), V(w / 2, h, zf + .3f), V(-w / 2, h, zf + .3f), -V3.UnitZ, Mat.Mate("#6A3A28"), .25f, "#3A2018", .55f); o.Quad(V(-w / 2, .012f, zf), V(w / 2, .012f, zf), V(w / 2, .012f, zf + .3f), V(-w / 2, .012f, zf + .3f), V3.UnitY, mad, .2f, null, .55f);
        foreach (float x in new[] { -w / 2 + .015f, w / 2 - .015f }) { o.Tubo(mad, 6, .02f, V(x, 0, zf - .02f), V(x, h + .02f, zf - .02f)); o.Bola(V(x, h + .05f, zf - .05f), .025f, Mat.Metalico("#E8B93A"), 6, 4); }
        foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 4; k++) { float xt = s * (w / 2 - .06f - k * .072f), xb = s * (w / 2 - .05f - k * .022f), xe = s * (w / 2 - .05f - k * .034f); Mat q = k % 2 == 0 ? a : b; o.Tubo(q, 5, (V(xt, h - .02f, zf + .02f), .037f), (V((xt * .4f + xb * .6f), .42f, zf + .01f), .03f), (V(xb, .3f, zf), .017f), (V(xe, .02f, zf + .01f), .032f)); }
        foreach (int s in new[] { -1, 1 }) o.Bola(V(s * (w / 2 - .085f), .3f, zf - .005f), V(.055f, .022f, .03f), Mat.Tela("#E8B93A"), 7, 4);
        for (int k = 0; k < 7; k++) { float x = -.3f + k * .1f; o.Barra(x, .12f, zf - .04f, .016f, .2f, .014f, b with { P = Patron.Madera }); } o.Caja(0, .23f, zf - .04f, .68f, .026f, .05f, a with { P = Patron.Madera }, .008f); o.Barra(0, .07f, zf - .042f, .66f, .018f, .016f, b with { P = Patron.Madera });
        // Farolillos y bombillas, y el cartel de la peña
        Color[] fa = { "#FF6B5E", "#FFD84A", "#7CE08A", "#7AC8FF", "#FF9AD0" }; for (int k = 0; k < 7; k++) { float t = k / 6f, x = -.54f + t * 1.08f, y = h - .1f - MathF.Sin(t * MathF.PI) * .035f; o.Torno(V(x, y - .085f, zf - .1f), 8, Mat.Brilla(fa[(k + v) % 5]), new[] { (.014f, 0f), (.036f, .02f), (.042f, .038f), (.036f, .056f), (.014f, .076f) }, false, 0, 0, 360, i => ((Color)fa[(k + v) % 5]).Por(i % 2 == 0 ? 1 : .82f)); o.Tubo(Forja, 3, .004f, V(x, y - .01f, zf - .1f), V(x, y + .05f, zf - .09f)); }
        float yc = h + .13f, zz = zf - .1f; o.Extr(Pol(-.23f, yc - .06f, .23f, yc - .06f, .25f, yc + .05f, .12f, yc + .085f, 0, yc + .125f, -.12f, yc + .085f, -.25f, yc + .05f), zz - .025f, zz, b with { P = Patron.Madera }, .01f, true); o.Rotulo(new[] { "OLE", "ARSA", "FINO" }[v], 0, yc + .005f, zz - .025f, .09f, .0095f, .006f, Mat.Mate(ra));
        foreach (float x in new[] { -.66f, .66f }) { } foreach (int s in new[] { -1, 1 }) { o.Tubo(mad, 5, .012f, V(s * .56f, h + .02f, zf - .06f), V(s * .56f, h + .26f, zf - .06f)); for (int k = 0; k < 2; k++) o.Tri(V(s * .56f, h + .25f, zf - .06f), V(s * .56f, h + .15f, zf - .06f), V(s * .43f, h + .2f, zf - .075f), k == 0 ? -V3.UnitZ : V3.UnitZ, k == 0 ? -V3.UnitZ : V3.UnitZ, k == 0 ? -V3.UnitZ : V3.UnitZ, a, ra, ra, ra); }
    });

    // ================================================================ Portada monumental de la feria
    [Escultura] static IEnumerable<Modelo> Portada() => Hacer("portada", o =>
    {
        Mat bl = Mat.Piedra("#F5EEDD"), ro = Mat.Piedra("#C2362E"), am = Mat.Piedra("#E9B23C"), az = Mat.Piedra("#2F6FA5"), ve = Mat.Piedra("#2F8460"); float zf = -.12f, zd = .14f; o.Z = zf; Color[] lu = { "#FFE28A", "#FFFFFF", "#FF7A5E" }; int nb = 0; void Luz(float x, float y, float sale = .03f, float r = .027f) => o.Bombilla(x, y, zf - sale, r, lu[nb++ % 3]);
        void Luces(float x, float y, float w, float h, float a, int n, float sale) { for (int i = 0; i <= n; i++) { float t = MathF.PI * i / n; Luz(x + MathF.Cos(t) * w / 2, y + h - a + MathF.Sin(t) * a, sale); } int m = (int)((h - a) / .13f); for (int k = 0; k < m; k++) foreach (int s in new[] { -1, 1 }) Luz(x + s * w / 2, y + .08f + k * .13f, sale); }
        // Tres arcos de herradura y sus roscas de dovelas alternas
        var ar = new[] { (0f, .84f, 1.86f), (-.98f, .62f, 1.42f), (.98f, .62f, 1.42f) };
        foreach (var (x, w, h) in ar) { o.Vano(x, 0, w, h, w / 2); }
        o.Muro(-1.6f, 1.6f, 0, 2.2f, bl, zd - zf, "#E3D3B4", 0);
        o.T = Matrix4x4.CreateRotationY(MathF.PI); o.Z = -zd; foreach (var (x, w, h) in ar) o.Vano(-x, 0, w, h, w / 2); o.Muro(-1.6f, 1.6f, 0, 2.2f, bl, .001f); o.T = Matrix4x4.Identity; o.Z = zf;
        foreach (var (x, w, h) in ar)
        {
            const int N = 15; float r0 = w / 2, r1 = w / 2 + .11f, yc = h - w / 2; for (int i = 0; i < N; i++) { float a = MathF.PI * i / N, b = MathF.PI * (i + 1) / N; Mat q = i % 2 == 0 ? ro : am; V2 P(float t, float r) => new(x + MathF.Cos(t) * r, yc + MathF.Sin(t) * r); o.Extr(new[] { P(a, r0), P(a, r1), P(b, r1), P(b, r0) }, zf - .035f, zf, q, .006f); }
            foreach (int s in new[] { -1, 1 }) { o.Fac(x + s * (w / 2 + .055f), yc / 2, .1f, yc, .035f, s * x > 0 || x == 0 ? ve : ve, .01f, "FLR"); o.Fac(x + s * (w / 2 + .055f), yc - .02f, .14f, .05f, .055f, am, .012f); o.Fac(x + s * (w / 2 + .055f), .05f, .14f, .1f, .055f, bl, .012f); }
            Luces(x, 0, w + .25f, h + .125f, (w + .25f) / 2, x == 0 ? 16 : 12, .03f);
        }
        // Torres laterales con remate de cúpula
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * 1.53f; o.Caja(x, 1.22f, .01f, .3f, 2.44f, .36f, bl, .014f, "FTLRB"); for (int k = 0; k < 4; k++) { float y = .3f + k * .52f; o.Caja(x, y + .16f, -.172f, .17f, .38f, .02f, k % 2 == 0 ? az : ro, .006f); o.Extr(Circ(x, y + .16f, .05f, 8), -.19f, -.18f, am, .006f); foreach (int q in new[] { -1, 1 }) for (int j = 0; j < 4; j++) o.Bombilla(x + q * .117f, y + j * .11f, -.182f, .018f, lu[nb++ % 3]); }
            o.Caja(x, 2.46f, .01f, .38f, .05f, .4f, am, .014f, "FTLR"); o.Torno(V(x, 2.48f, .01f), 8, bl, new[] { (.14f, 0f), (.14f, .24f) }, true, 22.5f); for (int k = -1; k < 2; k++) { o.T = Matrix4x4.CreateRotationY(-k * MathF.PI / 4) * Matrix4x4.CreateTranslation(x, 0, .01f); o.Caja(0, 2.6f, -.13f, .055f, .16f, .01f, Mat.Brilla("#FFD98A"), 0, "F"); o.T = Matrix4x4.Identity; }
            o.Torno(V(x, 2.72f, .01f), 12, Mat.Plastico("#C2362E"), new[] { (.17f, 0f), (.175f, .03f), (.165f, .1f), (.12f, .18f), (.05f, .24f), (.012f, .3f) }, false, 0, 0, 360, i => i % 2 == 0 ? "#C2362E" : "#F5EEDD"); o.Bola(V(x, 3.04f, .01f), .035f, Mat.Brilla("#FFE28A"), 7, 5);
        }
        // Friso, frontón curvo con roseta y corona
        o.Fac(0, 2.04f, 2.76f, .04f, .05f, am, .012f); o.Fac(0, 2.2f, 2.76f, .05f, .07f, am, .014f); for (int i = 0; i < 17; i++) { float x = -1.28f + i * .16f; o.Extr(Pol(x - .06f, 2.12f, x, 2.07f, x + .06f, 2.12f, x, 2.17f), zf - .02f, zf, i % 2 == 0 ? az : ve, .006f); } for (int i = 0; i < 18; i++) Luz(-1.3f + i * .153f, 2.2f, .085f, .019f);
        var fr = new List<V2> { new(1.3f, 2.2f), new(-1.3f, 2.2f) }; const int F = 28; float Cu(float t) => 2.32f + .78f * MathF.Pow(MathF.Max(0, MathF.Sin(t * MathF.PI)), 1.7f) + (MathF.Abs(t - .5f) < .17f ? .0f : 0) + .05f * MathF.Cos(t * MathF.PI * 8); for (int i = 0; i <= F; i++) { float t = i / (float)F; fr.Add(new(-1.3f + 2.6f * t, Cu(t))); } o.Extr(fr, zf, zd - .04f, bl, .015f, true, .7f);
        for (int i = 1; i < 26; i++) { float t = i / 26f; Luz(-1.3f + 2.6f * t, Cu(t) - .05f, .02f, .023f); }
        o.Extr(Circ(0, 2.68f, .27f, 24), zf - .04f, zf, ro, .015f); for (int k = 0; k < 12; k++) { float a = k * MathF.PI / 6; V2 D(float t, float r) => new(MathF.Sin(t) * r, 2.68f + MathF.Cos(t) * r); o.Extr(new[] { D(a - .16f, .09f), D(a - .2f, .19f), D(a, .235f), D(a + .2f, .19f), D(a + .16f, .09f) }, zf - .06f, zf - .04f, k % 2 == 0 ? am : bl, .008f); Luz(D(a + .26f, .245f).X, D(a + .26f, .245f).Y, .055f, .018f); } o.Bola(V(0, 2.68f, zf - .055f), V(.08f, .08f, .035f), Mat.Brilla("#FFE28A"), 10, 5);
        foreach (int s in new[] { -1, 1 }) { o.Extr(Circ(s * .68f, 2.46f, .13f, 18), zf - .025f, zf, s < 0 ? az : ve, .01f); o.Extr(Circ(s * .68f, 2.46f, .075f, 14), zf - .035f, zf, am, .01f); for (int k = 0; k < 8; k++) { float a = k * MathF.PI / 4; Luz(s * .68f + MathF.Cos(a) * .103f, 2.46f + MathF.Sin(a) * .103f, .035f, .015f); } }
        o.Torno(V(0, 3.1f, 0), 8, am, new[] { (.09f, 0f), (.11f, .03f), (.06f, .06f), (.05f, .12f) }); o.Bola(V(0, 3.29f, 0), .085f, bl, 10, 6); Color es = "#FFD45E"; for (int k = 0; k < 8; k++) { float a = k * MathF.PI / 4; o.Tubo(Mat.Brilla(es), 4, (V(MathF.Sin(a) * .06f, 3.29f + MathF.Cos(a) * .06f, -.03f), .025f), (V(MathF.Sin(a) * .2f, 3.29f + MathF.Cos(a) * .2f, -.03f), .003f)); }
        foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 3; k++) { } o.Bulto(Forma.Caja(V(0, 2.3f, .02f), V(3f, .5f, .2f), .01f));
    });

    // ================================================================ Congreso neoclásico
    static void Leon(Obra o, float x, float y, float z)
    {   // León sentado mirando al frente, con una garra sobre la bola del mundo
        Mat br = Mat.Metalico("#9A6E36", .5f), os = Mat.Metalico("#6E4A22", .4f); Forma en(Forma f) => f.Mover(x, y, z);
        o.Org(en(Fundir(.05f, Elipse(V(0, .17f, .03f), V(.105f, .15f, .11f)), Elipse(V(0, .09f, .13f), V(.125f, .1f, .13f)), Capsula(V(-.065f, .2f, -.06f), V(-.068f, .035f, -.125f), .036f, .03f), Capsula(V(.065f, .2f, -.06f), V(.07f, .075f, -.15f), .036f, .03f), Elipse(V(-.07f, .022f, -.15f), V(.036f, .024f, .05f)), Elipse(V(.105f, .03f, .03f), V(.036f, .032f, .1f)), Elipse(V(-.105f, .03f, .03f), V(.036f, .032f, .1f)))), br, .015f, .011f);
        o.Org(en(Elipse(V(0, .33f, -.045f), V(.128f, .14f, .105f)).Ruido(.014f, 22f, 1, .6f, 1)), os, .015f, .011f);
        o.Org(en(Fundir(.03f, Elipse(V(0, .345f, -.12f), V(.075f, .082f, .065f)), Elipse(V(0, .318f, -.18f), V(.042f, .036f, .045f)), Bola(V(-.07f, .425f, -.09f), .024f), Bola(V(.07f, .425f, -.09f), .024f))), br, .01f, .0065f); o.Bola(V(x, y + .334f, z - .224f), V(.018f, .012f, .01f), Mat.Mate("#2A1A0C"), 6, 4); foreach (int s in new[] { -1, 1 }) o.Bola(V(x + s * .03f, y + .37f, z - .178f), .0095f, Mat.Mate("#2A1A0C"), 5, 3);
        o.Bola(V(x + .07f, y + .04f, z - .16f), .042f, br, 9, 6); o.Tubo(br, 5, (V(x - .08f, y + .05f, z + .2f), .018f), (V(x - .15f, y + .05f, z + .12f), .016f), (V(x - .16f, y + .06f, z + .02f), .024f));
    }
    [Escultura] static IEnumerable<Modelo> Congreso() => Hacer("congreso", o =>
    {
        Mat pi = Mat.Piedra("#EADFC8"), cl = Mat.Piedra("#F4ECDA"), zo = Mat.Piedra("#CDBFA4"), cer = Mat.Madera("#F4ECDA"); const float W = 2.28f; float zf = -.12f, zd = .82f, y0 = .26f, h = 1.62f; o.Z = zf;
        // Zócalo y alas
        o.Caja(0, y0 / 2, .3f, 4.86f, y0, 1.08f, zo, .02f, "FTLR"); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 9; k++) o.Fac(s * (1.12f + k * .155f), .13f, .145f, .2f, .126f, Tono(zo, k * 3 + s, .07f), .01f, "F");
        foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++)
        {
            float x = s * (1.16f + i * .295f); Ventana(o, x, y0 + .12f, .15f, .36f, cer, cl, 0, .05f, 2, true, true, false, .024f); Ventana(o, x, y0 + .77f, .15f, .34f, cer, cl, i == 1 || i == 2 ? 0 : .04f, .05f, 2, true, true, false, .024f);
            if (i % 2 == 0) o.Extr(Pol(x - .13f, y0 + 1.145f, x + .13f, y0 + 1.145f, x, y0 + 1.215f), zf - .04f, zf, cl, .008f); else o.Extr(Arco2(x, y0 + 1.145f, .26f, .055f, .05f, 6), zf - .04f, zf, cl, .008f); o.Fac(x, y0 + .52f, .24f, .026f, .04f, cl, .008f); if (i < 3) o.Fac(x + s * .1475f, y0 + .66f, .05f, 1.3f, .022f, cl, .006f, "FLR");
        }
        foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 10; k++) o.Fac(s * (W - (k % 2 == 0 ? .055f : .04f)), y0 + .07f + k * .132f, k % 2 == 0 ? .12f : .09f, .12f, .022f, Tono(cl, k, .05f), .008f);
        Puerta(o, 0, y0, .28f, .7f, Mat.Madera("#5A3520"), cl, 0, .06f, .04f); foreach (int s in new[] { -1, 1 }) { Ventana(o, s * .42f, y0 + .16f, .17f, .5f, cer, cl, 0, .05f, 2, true, true, false, .024f); }
        o.Muro(-W, W, y0, h, pi, .06f, null, .3f); Cuerpo(o, -W, W, y0, h, zf, zd, pi, Mat.Piedra("#B9AE98")); o.Fac(0, y0 + .605f, W * 2, .03f, .02f, cl, .006f);
        Cornisa(o, 0, h - .1f, W * 2, cl, 1.3f, .01f); foreach (int s in new[] { -1, 1 }) { for (int k = 0; k < 11; k++) o.Torno(V(s * (1.02f + k * .115f), h, zf), 4, cl, new[] { (.016f, 0f), (.026f, .05f), (.013f, .09f), (.02f, .12f) }); o.Caja(s * (.97f + W) / 2, h + .135f, zf, W - .95f, .03f, .07f, cl, .008f); foreach (float x in new[] { W - .04f, 1.62f }) { o.Caja(s * x, h + .09f, zf, .1f, .18f, .1f, cl, .012f); if (x > 2) o.Torno(V(s * x, h + .18f, zf), 7, cl, new[] { (.035f, 0f), (.02f, .02f), (.05f, .07f), (.045f, .1f), (.012f, .14f), (0f, .16f) }); } }
        // Pórtico: escalinata, seis columnas estriadas con capitel, friso y frontón con relieve
        for (int k = 0; k < 6; k++) { float d = .5f - k * .055f, w = 1.92f - k * .035f; o.Caja(0, .0217f + k * .0433f, zf - .1f - d / 2, w, .0433f, d, cl, .008f); } float zp = zf - .27f; o.Caja(0, y0 - .01f, zf - .16f, 1.86f, .03f, .36f, cl, .008f, "FTLR");
        for (int i = 0; i < 6; i++)
        {
            float x = -.8f + i * .32f, yb = y0 + .005f, yc = 1.36f; o.Caja(x, yb + .018f, zp, .15f, .036f, .15f, cl, .008f); o.Torno(V(x, yb + .034f, zp), 12, cl, new[] { (.07f, 0f), (.074f, .014f), (.066f, .03f), (.058f, .036f) });
            const int G = 9; o.Torno(V(x, 0, zp), G * 2, cl, new[] { (.057f, yb + .065f), (.055f, .8f), (.047f, yc - .1f) }, false, 0, -100, 260, g => g % 2 == 0 ? cl.C : cl.C.Por(.8f)); o.Torno(V(x, yc - .1f, zp), 8, cl, new[] { (.05f, 0f), (.056f, .012f), (.05f, .022f), (.062f, .05f), (.082f, .078f) }); for (int k = -1; k < 2; k++) o.Bola(V(x + k * .044f, yc - .035f, zp - .06f + Math.Abs(k) * .02f), .019f, cl, 5, 4); o.Caja(x, yc - .01f, zp, .17f, .026f, .17f, cl, .006f);
        }
        o.Caja(0, 1.42f, zf - .165f, 1.84f, .12f, .37f, cl, .008f); o.Caja(0, 1.425f, zf - .352f, 1.5f, .05f, .01f, Mat.Metalico("#B08038"), .004f, "FT"); for (int k = 0; k < 23; k++) o.Caja(-.88f + k * .08f, 1.492f, zf - .36f, .035f, .025f, .03f, cl, 0, "FLR"); o.Caja(0, 1.52f, zf - .185f, 1.96f, .035f, .43f, cl, .01f);
        float yf = 1.537f, zt = zf - .4f; o.Extr(Pol(-.98f, yf, .98f, yf, 0, yf + .4f), zf - .34f, .25f, pi, 0, false, .99f); foreach (int s in new[] { -1, 1 }) { V3 A = V(s * 1.0f, yf + .012f, 0), B = V(0, yf + .425f, 0); V3 d = V3.Normalize(B - A), n = V(-d.Y * -s * -1, 0, 0); n = V3.Normalize(V(s * (B.Y - A.Y), Math.Abs(A.X), 0)); o.Extr(new[] { new V2(A.X, A.Y), new V2(B.X, B.Y), new V2(B.X, B.Y - .055f), new V2(A.X - s * .13f, A.Y) }, zt, .27f, cl, .01f, false, .99f); }
        // Relieve del frontón: figuras alrededor de un escudo
        o.Extr(Circ(0, yf + .17f, .085f, 14, .1f), zf - .375f, zf - .34f, cl, .014f); o.Extr(Circ(0, yf + .17f, .05f, 12, .062f), zf - .385f, zf - .37f, Mat.Metalico("#B08038"), .008f); for (int k = 1; k <= 5; k++) foreach (int s in new[] { -1, 1 }) { float x = s * (.02f + k * .125f), q = .29f - k * .04f, bz = zf - .35f; o.Bola(V(x, yf + q * .36f, bz), V(.034f, q * .34f, .022f), cl, 6, 4); o.Bola(V(x - s * .008f, yf + q * .78f, bz), .021f, cl, 6, 4); o.Tubo(cl, 4, (V(x, yf + q * .5f, bz), .012f), (V(x - s * .055f, yf + q * .62f, bz - .006f), .009f)); }
        o.Bulto(Forma.Caja(V(0, 1.6f, 0), V(1.9f, .2f, .6f), .01f));
        // Pedestales y leones, farolas y banderas
        foreach (int s in new[] { -1, 1 }) { float x = s * 1.24f, z = -.6f; o.Caja(x, .05f, z, .44f, .1f, .5f, zo, .012f); o.Caja(x, .19f, z, .36f, .2f, .42f, cl, .012f); o.Caja(x, .3f, z, .41f, .035f, .47f, cl, .01f); o.Fac(x, .19f, .001f, .001f, .001f, cl, 0, "F"); Leon(o, x, .317f, z + .02f); Bandera(o, s * 1.75f, h - .02f, 2.76f, .25f, .52f, .32f); float fx = s * 1.98f, fz = -.5f; o.Torno(V(fx, 0, fz), 7, Forja, new[] { (.05f, 0f), (.045f, .04f), (.018f, .07f), (.014f, .5f), (.026f, .52f), (.012f, .54f) }); o.Bola(V(fx, .59f, fz), .05f, Mat.Brilla("#FFE9B4"), 8, 6); o.Torno(V(fx, .632f, fz), 6, Forja, new[] { (.026f, 0f), (.004f, .04f) }); }
    });

    // ================================================================ Playa: sombrillas y veleros
    [Escultura] static IEnumerable<Modelo> Sombrillas() => Serie("umbrella", 3, (o, v) =>
    {
        Color c = new Color[] { "#E0444E", "#2C86C8", "#F0A92E" }[v]; Mat a = Mat.Tela(c), b = Mat.Tela("#F8F3E6"), bl = Mat.Plastico("#F2F0EA"), or = Mat.Madera("#B98A58"); V3 cu = V(.06f, 1.02f, .1f);
        // Tela con gajos tensos, ondulada en el borde, inclinada hacia el sol
        o.T = Matrix4x4.CreateRotationX(-.2f) * Matrix4x4.CreateRotationZ(.07f) * Matrix4x4.CreateTranslation(cu); const int G = 10, R = 5, S = 2; float rr = .47f;
        V3 P(float g, float t) { float f = g - MathF.Floor(g + 1e-4f), hu = MathF.Sin(f * MathF.PI), r = rr * t * (1 - .045f * hu * t), an = g * 2 * MathF.PI / G; return V(MathF.Sin(an) * r, -.27f * MathF.Pow(t, 1.8f) + .02f * hu * t * t - .0f, -MathF.Cos(an) * r); }
        for (int g = 0; g < G; g++) for (int i = 0; i < R; i++) for (int j = 0; j < S; j++)
        {
            float g0 = g + j / (float)S, g1 = g + (j + 1) / (float)S, t0 = i / (float)R, t1 = (i + 1) / (float)R; V3 p0 = P(g0, t1), p1 = P(g1, t1), p2 = P(g1, t0), p3 = P(g0, t0); if (j == S - 1) { p1 = P(g + .9999f, t1); p2 = P(g + .9999f, t0); }
            V3 n = V3.Cross(p1 - p0, p3 - p0); if (n.LengthSquared() < 1e-12f) n = V3.Cross(p1 - p0, p2 - p0); n = V3.Normalize(n); if (n.Y < 0) n = -n; V3 N(V3 q) => V3.Normalize(n * .5f + V3.Normalize(V(q.X * 1.3f, .32f, q.Z * 1.3f))); Mat k = g % 2 == 0 ? a : b;
            o.Tri(p0, p1, p2, N(p0), N(p1), N(p2), k, k.C, k.C, k.C, 0, 0, 0); if (i > 0) o.Tri(p0, p2, p3, N(p0), N(p2), N(p3), k, k.C, k.C, k.C, 0, 0, 0); if (i > 1) { Mat u = k with { C = k.C.Por(.6f) }; V3 q = V(0, -.004f, 0); o.Tri(p0 + q, p1 + q, p2 + q, -n, -n, -n, u, u.C, u.C, u.C, .4f, .4f, .5f); o.Tri(p0 + q, p2 + q, p3 + q, -n, -n, -n, u, u.C, u.C, u.C, .4f, .5f, .5f); }
            if (i == R - 1) { V3 d = V(0, -.045f, 0); V3 f = V3.Normalize(V(p0.X + p1.X, 0, p0.Z + p1.Z)); o.Quad(p0 + d * (j == 0 ? .75f : 1.15f), p1 + d * (j == 0 ? 1.15f : .75f), p1, p0, f, k, .05f); o.Quad(p0 + d * (j == 0 ? .75f : 1.15f), p1 + d * (j == 0 ? 1.15f : .75f), p1, p0, -f, k, .4f); }
        }
        o.Bola(V(0, .015f, 0), .024f, bl, 7, 5); o.Tubo(bl, 6, .013f, V(0, 0, 0), V(0, -.32f, 0)); o.T = Matrix4x4.Identity; o.Tubo(bl, 6, .015f, cu + V(.02f, -.3f, .06f), V(.09f, 0, .19f)); o.Bola(V(.09f, .0f, .19f), V(.09f, .04f, .08f), Mat.Piedra("#E8CF9A"), 8, 4); o.Bulto(Elipse(cu + V(0, -.15f, 0), V(.45f, .13f, .45f)));
        // Hamaca de madera con lona y toalla
        o.T = Matrix4x4.CreateRotationY(.28f) * Matrix4x4.CreateTranslation(-.2f, 0, -.2f); float hw = .13f; foreach (int s in new[] { -1, 1 }) { o.Tubo(or, 4, .014f, V(s * hw, .14f, -.32f), V(s * hw, .14f, .1f)); o.Tubo(or, 4, .014f, V(s * hw, .14f, .06f), V(s * hw, .33f, .3f)); foreach (float z in new[] { -.27f, .07f }) o.Tubo(or, 4, .013f, V(s * hw, .14f, z), V(s * hw, 0, z)); o.Tubo(or, 4, .009f, V(s * hw, .26f, .22f), V(s * hw, .14f, .22f)); } foreach (float z in new[] { -.31f }) o.Tubo(or, 4, .012f, V(-hw, .14f, z), V(hw, .14f, z)); o.Tubo(or, 4, .012f, V(-hw, .33f, .3f), V(hw, .33f, .3f));
        var l = new (float z, float y)[] { (-.31f, .15f), (-.2f, .138f), (-.02f, .138f), (.07f, .15f), (.17f, .222f), (.3f, .34f) }; for (int f = 0; f < 5; f++) { float x0 = -hw + .012f + f * (hw * 2 - .024f) / 5, x1 = x0 + (hw * 2 - .024f) / 5; Mat q = f % 2 == 0 ? a : b; for (int i = 0; i < l.Length - 1; i++) { V3 n = V3.Normalize(V(0, l[i + 1].z - l[i].z, l[i].y - l[i + 1].y)); o.Quad(V(x0, l[i].y, l[i].z), V(x1, l[i].y, l[i].z), V(x1, l[i + 1].y, l[i + 1].z), V(x0, l[i + 1].y, l[i + 1].z), n, q, .04f); } } o.Tubo(b, 6, .026f, V(-.09f, .335f, .265f), V(.09f, .335f, .265f)); o.T = Matrix4x4.Identity;
        // Nevera, balón o capazo
        if (v == 0) { o.Caja(.34f, .085f, -.22f, .2f, .17f, .15f, Mat.Plastico("#2F78B8"), .02f, "FTLRB"); o.Caja(.34f, .19f, -.22f, .215f, .045f, .165f, bl, .018f, "FTLRB"); o.Tubo(bl, 5, .01f, V(.25f, .17f, -.305f), V(.25f, .24f, -.3f), V(.43f, .24f, -.3f), V(.43f, .17f, -.305f)); }
        else if (v == 1) { Color[] t = { "#E0444E", "#F8F3E6", "#F0B62C", "#F8F3E6", "#2C86C8", "#F8F3E6" }; var pf = new (float, float)[8]; for (int i = 0; i < 8; i++) { float q = MathF.PI * i / 7; pf[i] = (MathF.Sin(q) * .1f, .1f - MathF.Cos(q) * .1f); } o.T = Matrix4x4.CreateTranslation(0, -.1f, 0) * Matrix4x4.CreateRotationX(-.7f) * Matrix4x4.CreateRotationZ(.4f) * Matrix4x4.CreateTranslation(.34f, .1f, -.24f); o.Torno(V3.Zero, 12, bl, pf, false, 0, 0, 360, i => t[i / 2]); o.T = Matrix4x4.Identity; }
        else { o.Torno(V(.34f, 0, -.22f), 10, Mat.Tela("#D8B070"), new[] { (.075f, 0f), (.1f, .07f), (.105f, .15f), (.09f, .15f), (0f, .13f) }, false, 0, 0, 360, i => i % 2 == 0 ? "#D8B070" : "#C49A58"); foreach (float z in new[] { -.28f, -.16f }) o.Tubo(Mat.Cuero("#8A5A34"), 4, .009f, V(.28f, .14f, z), V(.3f, .22f, z), V(.38f, .22f, z), V(.4f, .14f, z)); o.Bola(V(.36f, .15f, -.22f), V(.05f, .035f, .04f), Mat.Tela("#3FA7C9"), 6, 4); }
    });
    [Escultura] static IEnumerable<Modelo> Veleros() => Serie("boat", 3, (o, v) =>
    {
        Color casco = new Color[] { "#F4F1EA", "#B8303A", "#234A78" }[v], ra = new Color[] { "#2C6DB0", "#E8E2D2", "#E0A030" }[v]; Mat mad = Mat.Madera("#B47C48"), mk = Mat.Plastico(casco), vela = Mat.Tela("#FBF5E6"), rv = Mat.Tela(new Color[] { "#D8404A", "#2C86C8", "#E8A32E" }[v]);
        // Casco lofteado con la proa a -x
        const int N = 12, M = 6; float Ma(float t) => .175f * MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * MathF.Min(1, .04f + t * .72f))), .75f); V3 P(int i, int j) { float t = i / (float)N, m = Ma(t), y1 = .2f + .07f * MathF.Pow(1 - t, 2), a = MathF.PI * j / M, q = MathF.Cos(a), s = MathF.Max(0, MathF.Sin(a)); return V(-.6f + 1.17f * t + (1 - t) * (1 - t) * .1f * MathF.Pow(s, 1.5f), y1 - (y1 - .0f) * MathF.Pow(s, .6f) * (t < .05f ? .8f : 1), q * m); }
        for (int i = 0; i < N; i++) for (int j = 0; j < M; j++) { V3 a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1); V3 Nr(V3 p) => V3.Normalize(V((p.X < -.3f ? (p.X + .3f) * 1.6f : 0), (p.Y - .2f) * 2.2f, p.Z * 6f + 1e-4f)); Mat k = j == 0 || j == M - 1 ? Mat.Plastico(ra) : mk; o.Tri(a, b, c, Nr(a), Nr(b), Nr(c), k, k.C, k.C, k.C, .05f, .05f, .15f); o.Tri(a, c, d, Nr(a), Nr(c), Nr(d), k, k.C, k.C, k.C, .05f, .15f, .15f); }
        for (int i = 0; i < N; i++) { V3 a = P(i, 0), b = P(i + 1, 0), c = P(i + 1, M), d = P(i, M); V3 y = V(0, -.012f, 0); o.Quad(a + y, b + y, c + y, d + y, V3.UnitY, mad, .12f); o.Tubo(mad, 4, .012f, a, b); o.Tubo(mad, 4, .012f, d, c); } { var e = new List<V3>(); for (int j = 0; j <= M; j++) e.Add(P(N, j)); for (int j = 1; j < M; j++) o.Tri(e[0], e[j], e[j + 1], V3.UnitX, V3.UnitX, V3.UnitX, mad, mad.C, mad.C, mad.C); }
        o.Bulto(Elipse(V(0, .12f, 0), V(.58f, .12f, .16f))); o.Caja(.0f, .225f, 0, .34f, .07f, .17f, mk, .02f, "FTLRB"); foreach (float x in new[] { -.09f, .0f, .09f }) o.Extr(Circ(x, .228f, .019f, 8), -.089f, -.08f, Mat.Ventana("#3E5670")); o.Caja(.32f, .2f, 0, .16f, .02f, .2f, mad, .006f); o.Tubo(Mat.Metalico("#D8DCE0"), 4, .007f, V(-.52f, .26f, .0f), V(-.52f, .34f, 0), V(-.36f, .33f, -.09f), V(-.36f, .24f, -.11f));
        o.Tubo(mad, 6, (V(-.08f, .2f, 0), .018f), (V(-.08f, 1.36f, 0), .009f)); o.Tubo(mad, 5, .013f, V(-.08f, .36f, 0), V(.46f, .35f, -.03f)); o.Bola(V(-.08f, 1.37f, 0), .016f, Mat.Metalico("#E0B040"), 5, 4);
        // Velas hinchadas: mayor con franja y foque. Dos caras
        void Vela(V3 a, V3 b, V3 c, float pan, bool foque)
        {   // a = puño bajo del palo, b = tope, c = puño de escota
            const int U = 6, W = 8; V3 Q(int i, int j) { float t = j / (float)W, s = i / (float)U; V3 l = V3.Lerp(a, b, t), r = V3.Lerp(c, b, t); V3 p = V3.Lerp(l, r, s); float bo = MathF.Sin(s * MathF.PI) * MathF.Sin(MathF.Min(1, t * .85f + .15f) * MathF.PI) * pan; return p + V(MathF.Sin(t * MathF.PI) * s * (foque ? .0f : .045f), 0, -bo); }
            for (int j = 0; j < W; j++) for (int i = 0; i < U; i++) { V3 p = Q(i, j), q = Q(i + 1, j), r = Q(i + 1, j + 1), s = Q(i, j + 1); V3 Nv(int a1, int b1) { b1 = Math.Min(b1, W - 1); V3 c1 = V3.Cross(Q(Math.Min(a1 + 1, U), b1) - Q(Math.Max(a1 - 1, 0), b1), Q(a1, Math.Min(b1 + 1, W)) - Q(a1, Math.Max(b1 - 1, 0))); c1 = V3.Normalize(c1); return c1.Z > 0 ? -c1 : c1; } V3 n = Nv(i, j); Mat k = !foque && (j == 2 || j == 4) || foque && v == 2 && j < 3 ? rv : vela; float so = .02f + .06f * (i % 2); foreach (int z in new[] { 1, -1 }) { V3 e = n * z * .002f; Mat m2 = z > 0 ? k : k with { C = k.C.Por(.85f) }; V3 a0 = Nv(i, j) * z, a1 = Nv(i + 1, j) * z, a2 = Nv(i + 1, j + 1) * z, a3 = Nv(i, j + 1) * z; o.Tri(p + e, q + e, r + e, a0, a1, a2, m2, m2.C, m2.C, m2.C, .03f, .03f, .03f); o.Tri(p + e, r + e, s + e, a0, a2, a3, m2, m2.C, m2.C, m2.C, .03f, .03f, .03f); } }
        }
        Vela(V(-.062f, .39f, -.002f), V(-.072f, 1.33f, 0), V(.45f, .38f, -.03f), .085f, false); Vela(V(-.54f, .3f, 0), V(-.095f, 1.2f, 0), V(-.13f, .37f, -.05f), .06f, true); o.Tubo(Forja, 3, .004f, V(-.57f, .28f, 0), V(-.085f, 1.24f, 0)); o.Tubo(Forja, 3, .004f, V(.55f, .22f, 0), V(-.075f, 1.35f, 0));
        for (int z = -1; z < 2; z += 2) o.Tri(V(-.08f, 1.385f, 0), V(-.08f, 1.32f, 0), V(.05f, 1.35f, -.01f), V(0, 0, z), V(0, 0, z), V(0, 0, z), rv, rv.C, rv.C, rv.C); if (v == 1) o.Torno(V(.3f, .13f, -.165f), 8, Mat.Plastico("#F08A2A"), new[] { (.02f, 0f), (.03f, .03f), (.02f, .06f) });
    });

    // ================================================================ Coches (el morro mira a +x)
    [Escultura] static IEnumerable<Modelo> Coches() => Serie("car", 4, (o, v) =>
    {
        Color c = new Color[] { "#2F5F94", "#F0EADA", "#D8583E", "#E2AE3C" }[v]; Mat pin = Mat.Plastico(c), cro = Mat.Metalico("#D4D8DC", .8f), ne = Mat.Mate("#1E1E20"), go = Mat.Mate("#232326"); const float B = .235f;
        // Carrocería por secciones: s recorre el contorno del alzado, con hombros redondeados hacia el techo
        var pf = v switch { 1 => new[] { (-.47f, .135f), (-.4f, .125f), (-.2f, .12f), (0f, .12f), (.2f, .12f), (.4f, .125f), (.47f, .135f), (.492f, .2f), (.485f, .3f), (.3f, .335f), (.2f, .345f), (-.44f, .35f), (-.49f, .3f), (-.495f, .2f) }, 3 => new[] { (-.47f, .135f), (-.4f, .125f), (-.2f, .12f), (0f, .12f), (.2f, .12f), (.4f, .125f), (.47f, .135f), (.492f, .2f), (.49f, .27f), (.42f, .315f), (.22f, .335f), (-.36f, .345f), (-.47f, .29f), (-.495f, .2f) }, _ => new[] { (-.47f, .135f), (-.4f, .125f), (-.2f, .12f), (0f, .12f), (.2f, .12f), (.4f, .125f), (.47f, .135f), (.492f, .2f), (.49f, .28f), (.4f, .315f), (.2f, .33f), (-.36f, .335f), (-.48f, .31f), (-.495f, .2f) } };
        Forma ruedas = Union(new[] { -.29f, .3f }.SelectMany(x => new[] { -B, B }.Select(z => Cilindro(V(x, .105f, z - .07f), V(x, .105f, z + .07f), .125f))).ToArray());
        o.Org(Silueta(B * 2, .035f, true, pf).Menos(ruedas, .006f), pin, .0115f, .0022f);
        var te = v switch { 1 => new[] { (-.45f, .32f), (.24f, .32f), (.12f, .5f), (.06f, .525f), (-.38f, .525f), (-.43f, .5f) }, 3 => new[] { (-.36f, .32f), (.26f, .32f), (.12f, .48f), (.02f, .515f), (-.14f, .505f), (-.28f, .44f) }, _ => new[] { (-.36f, .32f), (.22f, .32f), (.1f, .49f), (.04f, .52f), (-.2f, .52f), (-.27f, .49f) } }; float sub = .0f;
        Forma cab(float g) => Silueta(.4f + g * 2, .02f, false, te.Select(q => (q.Item1, q.Item2)).ToArray()).Deformar(p => V(p.X, p.Y, p.Z * (1 + Math.Max(0, p.Y - .32f) * .75f)), V(-.47f, .3f, -.23f), V(.28f, .535f, .23f), .85f); o.Org(cab(0), pin, .0115f, .0035f);
        // Lunas: laterales y parabrisas pegados a la cabina
        Mat lu = Mat.Ventana("#46647E"); float Zl(float y) => .2f / (1 + (y - .32f) * .75f) + .004f; void Luna(params float[] q) { var p = Pol(q); foreach (int s in new[] { -1, 1 }) { V3 P(int i) => V(p[i].X, p[i].Y, s * Zl(p[i].Y)); V3 n = V3.Normalize(V(0, .15f, s)); Mat k = lu with { Metal = .1f }; for (int i = 1; i < p.Length - 1; i++) o.Tri(P(0), P(i), P(i + 1), n, n, n, k, p[0].Y > .42f ? "#9CC0D4" : k.C, p[i].Y > .42f ? "#9CC0D4" : k.C, p[i + 1].Y > .42f ? "#9CC0D4" : k.C, .05f, .05f, .05f); } }
        if (v == 1) { Luna(-.42f, .36f, -.24f, .36f, -.24f, .485f, -.39f, .485f); Luna(-.215f, .36f, -.03f, .36f, -.03f, .485f, -.215f, .485f); Luna(-.005f, .36f, .18f, .36f, .1f, .475f, .08f, .485f, -.005f, .485f); } else if (v == 3) { Luna(-.29f, .355f, -.09f, .355f, -.09f, .465f, -.15f, .465f, -.235f, .425f); Luna(-.065f, .355f, .19f, .355f, .1f, .455f, .03f, .475f, -.065f, .475f); } else { Luna(-.31f, .355f, -.095f, .355f, -.095f, .48f, -.2f, .48f, -.25f, .455f); Luna(-.07f, .355f, .155f, .355f, .075f, .46f, .04f, .48f, -.07f, .48f); }
        void Fren(V2 a, V2 b) { V2 d = V2.Normalize(b - a); V3 n = V(Math.Abs(d.Y) * MathF.Sign(a.X), Math.Abs(d.X), 0); V3 e = n * .004f; Mat k = lu with { Metal = .1f }; V3 G(V2 q, int s) => V(q.X, q.Y, s * (Zl(q.Y) - .03f)) + e; o.Quad(G(a, -1), G(a, 1), G(b, 1), G(b, -1), n, k, .05f, "#A8CCDE", .02f); } V2 T(int i) => new(te[i].Item1, te[i].Item2); Fren(V2.Lerp(T(1), T(2), .22f), V2.Lerp(T(1), T(2), .93f)); int ul = te.Length - 1; Fren(V2.Lerp(T(0), T(ul), .25f), V2.Lerp(T(0), T(ul), .92f));
        // Ruedas con tapacubos, parachoques, faros, tiradores y retrovisor
        foreach (float x in new[] { -.29f, .3f }) foreach (int s in new[] { -1, 1 }) { o.T = Matrix4x4.CreateRotationX(s < 0 ? -MathF.PI / 2 : MathF.PI / 2) * Matrix4x4.CreateTranslation(x, .105f, s * (B - .055f)); o.Torno(V3.Zero, 16, go, new[] { (.09f, 0f), (.105f, .015f), (.105f, .05f), (.092f, .065f), (.068f, .066f) }); o.Torno(V3.Zero, 12, cro, new[] { (.068f, .06f), (.06f, .066f), (.03f, .062f), (.022f, .074f), (0f, .078f) }); o.T = Matrix4x4.Identity; }
        foreach (int s in new[] { -1, 1 }) { o.Tubo(cro, 6, .02f, V(s * .47f, .165f, -.24f), V(s * .505f, .165f, -.2f), V(s * .505f, .165f, .2f), V(s * .47f, .165f, .24f)); foreach (int z in new[] { -1, 1 }) { if (s > 0) { o.Bola(V(.487f, .245f, z * .165f), V(.02f, .036f, .036f), Mat.Brilla("#FFF0B8"), 8, 5); o.Tubo(cro, 5, .007f, V(.49f, .285f, z * .165f), V(.49f, .27f, z * .2f), V(.49f, .235f, z * .205f), V(.49f, .205f, z * .165f)); } else o.Bola(V(-.488f, .25f, z * .175f), V(.014f, .034f, .026f), Mat.Brilla("#E8382C"), 7, 4); } }
        for (int k = 0; k < 3; k++) o.Caja(.497f, .205f + k * .022f, 0, .012f, .01f, .2f, ne, 0, "RT"); foreach (int s in new[] { -1, 1 }) { o.Caja(.0f, .31f, s * (B + .001f), .035f, .012f, .012f, cro, .003f, s < 0 ? "FT" : "BT"); o.Caja(-.082f, .25f, s * (B - .001f), .006f, .16f, .006f, ne, 0, s < 0 ? "F" : "B"); o.Caja(0, .222f, s * (B - .0005f), .34f, .012f, .008f, cro, 0, s < 0 ? "FT" : "BT"); o.Bola(V(.165f, .375f, s * .212f), V(.018f, .022f, .024f), pin, 7, 5); }
        if (v == 1) { Mat mt = Mat.Metalico("#8A8E94"); foreach (float x in new[] { -.32f, -.02f }) o.Tubo(mt, 4, .008f, V(x, .52f, -.15f), V(x, .55f, -.15f), V(x, .55f, .15f), V(x, .52f, .15f)); foreach (int s in new[] { -1, 1 }) o.Tubo(mt, 4, .008f, V(-.36f, .55f, s * .15f), V(.02f, .55f, s * .15f)); o.Caja(-.25f, .588f, .03f, .17f, .07f, .19f, Mat.Cuero("#8A5230"), .014f, "FTLRB"); o.Caja(-.08f, .58f, -.02f, .15f, .055f, .2f, Mat.Cuero("#3E6A58"), .014f, "FTLRB"); foreach (float x in new[] { -.3f, -.2f }) o.Caja(x, .588f, .03f, .014f, .074f, .194f, Mat.Cuero("#D8B070"), .002f, "FTLRB"); o.Tubo(Mat.Tela("#E0444E"), 6, .03f, V(-.33f, .59f, -.12f), V(.0f, .59f, -.13f)); } else if (v == 2) o.Tubo(Forja, 3, .004f, V(.12f, .47f, .15f), V(.05f, .63f, .15f)); if (sub > 0) o.Bola(V3.Zero, .01f, ne);
        o.Bulto(Forma.Caja(V(0, .24f, 0), V(.9f, .2f, .42f), .02f));
    });

    // ================================================================ Carteles de autovía
    [Escultura] static IEnumerable<Modelo> Carteles()
    {
        foreach (var (t, w) in new[] { ("A-7", 2.04f), ("SONRIA", 3.42f) }) foreach (var _ in Hacer("sign" + t, o =>
        {
            Mat bl = Mat.Plastico("#F6F6F2") with { Brillo = .35f }, az = Mat.Plastico("#1F5BA8") with { Brillo = .35f }, ga = Mat.Metalico("#A9AFB5", .5f); float y0 = .98f, y1 = 2.04f; V2[] Red(float a, float b, float c, float r) { var l = new List<V2>(); foreach (var (x, y, g) in new[] { (a - r, b + r, 270), (a - r, c - r, 0), (-a + r, c - r, 90), (-a + r, b + r, 180) }) for (int i = 0; i <= 4; i++) { float q = (g + i * 22.5f) * MathF.PI / 180; l.Add(new(x + MathF.Cos(q) * r, y + MathF.Sin(q) * r)); } return l.ToArray(); }
            o.Extr(Red(w / 2, y0, y1, .11f), -.06f, -.02f, bl, .008f, true); o.Extr(Red(w / 2 - .045f, y0 + .045f, y1 - .045f, .075f), -.064f, -.058f, az, .003f); o.Bulto(Forma.Caja(V(0, 1.5f, -.04f), V(w, 1.06f, .04f), .01f));
            float al = .58f; if (t == "A-7") { o.Rotulo(t, 0, 1.51f, -.064f, al, .046f, .012f, bl); foreach (int s in new[] { -1, 1 }) o.Extr(s < 0 ? Pol(-.9f, 1.51f, -.79f, 1.62f, -.79f, 1.4f) : Pol(.9f, 1.51f, .79f, 1.62f, .79f, 1.4f), -.07f, -.06f, bl); }
            else { o.Rotulo(t, 0, 1.46f, -.064f, .54f, .043f, .012f, bl); float u = .54f / 4, x = -(6 * 3 * u - u) / 2 + 4 * 3 * u + u; o.Trazo(new(x, 1.83f), new(x + .06f, 1.9f), -.064f, .03f, .012f, bl); }
            int n = w > 3 ? 3 : 2; for (int i = 0; i < n; i++) { float x = (i - (n - 1) / 2f) * w * (n == 3 ? .4f : .56f); o.Caja(x, 1.0f, .02f, .07f, 2f, .07f, ga, .012f, "FTLRB"); o.Caja(x, .03f, .02f, .24f, .06f, .2f, Mat.Piedra("#B8B2A6"), .014f, "FTLR"); o.Tubo(ga, 4, .02f, V(x, .95f, .04f), V(x, .05f, .17f)); foreach (float q in new[] { .1f, .96f }) foreach (int s in new[] { -1, 1 }) o.Bola(V(x + s * .05f, y0 + q, -.066f), .013f, ga, 5, 3); } foreach (float y in new[] { 1.2f, 1.8f }) o.Caja(0, y, -.008f, w * .94f, .04f, .025f, ga, 0, "BTD");
        })) { }
        yield break;
    }

    // ================================================================ Molino manchego
    [Escultura] static IEnumerable<Modelo> MolinoCuerpo() => Hacer("windmill_body", o =>
    {
        Mat cal = Mat.Piedra("#F4F1E8"), pie = Mat.Piedra("#B7A98E"), az = Mat.Piedra("#4F86B4"), pi = Mat.Piedra("#4A4640"), mad = Mat.Madera("#5E3A20"); const float y1 = 1.66f; float R(float y) => .485f - .075f * y / y1;
        o.Torno(V3.Zero, 24, az, new[] { (.505f, 0f), (.5f, .15f), (.485f, .165f) }); o.Torno(V3.Zero, 24, cal, new[] { (R(.16f), .16f), (R(.8f) - .003f, .8f), (R(y1), y1) }); o.Torno(V3.Zero, 24, pie, new[] { (.41f, y1 - .015f), (.445f, y1), (.445f, y1 + .035f), (.4f, y1 + .045f) });
        // Desconchones que dejan ver la piedra
        for (int k = 0; k < 9; k++) { float a = (Azar.Celda(k, 2) - .5f) * 3.4f, y = .3f + Azar.Celda(k, 8) * 1.2f; if (Math.Abs(a) < .5f && y < .75f || Math.Abs(a) < .45f && y > .85f) continue; o.T = Matrix4x4.CreateRotationX(-.045f) * Matrix4x4.CreateRotationY(-a) * Matrix4x4.CreateTranslation(MathF.Sin(a) * R(y), y, -MathF.Cos(a) * R(y)); for (int j = 0; j < 3; j++) o.Caja((j - 1) * .055f, (j % 2) * .038f, .006f, .05f, .034f, .02f, Tono(pie, k * 3 + j, .15f), .008f); o.T = Matrix4x4.Identity; }
        // Puerta, ventanas y ventanucos altos
        o.Z = -.505f; o.Moldura(0, 0, .28f, .56f, .14f, .05f, .035f, pie); o.Panel(0, 0, .28f, .56f, .14f, -.508f, mad, mad.C.Por(.8f), .15f); foreach (float x in new[] { -.07f, .07f }) o.Caja(x, .21f, -.51f, .1f, .34f, .012f, mad with { C = mad.C.Por(1.2f) }, .005f); o.Barra(0, .28f, -.514f, .008f, .54f, .006f, mad with { C = mad.C.Por(.6f) }); foreach (float y in new[] { .1f, .36f }) o.Barra(0, y, -.518f, .25f, .018f, .006f, Forja); o.Bola(V(.03f, .25f, -.522f), .011f, Mat.Metalico("#D9A93C"), 6, 4); o.Caja(0, .015f, -.54f, .4f, .03f, .11f, pie, .01f);
        void Vent(float a, float y, float w, float h) { o.T = Matrix4x4.CreateRotationY(-a) * Matrix4x4.Identity; float r = R(y); o.Z = -r + .004f; o.Panel(0, y - h / 2, w, h, 0, -r - .002f, Mat.Ventana(Vidrio), VidrioAlto, .3f); o.Moldura(0, y - h / 2, w, h, 0, .022f, .024f, az, true); o.Barra(0, y, -r - .008f, .011f, h, .008f, mad); o.Barra(0, y, -r - .008f, w, .011f, .008f, mad); o.T = Matrix4x4.Identity; } Vent(0, 1.0f, .14f, .17f); for (int k = -2; k < 3; k++) if (k != 0) Vent(k * .52f, 1.5f, .075f, .075f); Vent(-.75f, .72f, .11f, .14f);
        // Capirote cónico de madera embreada, con eje y palo de gobierno
        const int L = 18; for (int k = 0; k < 5; k++) { float f0 = k / 5f, f1 = (k + 1) / 5f, r0 = .5f * (1 - f0) + .02f, r1 = .5f * (1 - f1) + .012f; int kk = k; o.Torno(V(0, y1 + .035f, 0), L, pi, new[] { (r0 + .012f, f0 * .54f), (r1, f1 * .54f) }, true, k * 10, 0, 360, i => pi.C.Por(.85f + .4f * Azar.Celda(i, kk, 3))); } o.Torno(V(0, y1 + .56f, 0), 8, mad, new[] { (.03f, 0f), (.018f, .02f), (.03f, .045f), (.004f, .08f) });
        o.Tubo(mad, 8, .05f, V(0, 1.75f, -.3f), V(0, 1.75f, -.58f)); o.Caja(0, 1.75f, -.4f, .17f, .17f, .16f, mad, .015f); o.Tubo(mad, 5, .02f, V(0, 1.8f, .3f), V(.05f, .7f, .56f));
    });
    [Escultura] static IEnumerable<Modelo> MolinoAspas() => Hacer("windmill_sails", o =>
    {
        Mat mad = Mat.Madera("#8A5E38"), os = Mat.Madera("#6B4526"), lo = Mat.Tela("#F1E8D2"); o.Torno(V3.Zero, 8, os, new[] { (0f, 0f), (0.001f, 0f) });
        for (int a = 0; a < 4; a++)
        {
            o.T = Matrix4x4.CreateRotationZ(a * MathF.PI / 2); o.Tubo(os, 5, (V(0, 0, .0f), .036f), (V(0, 1.6f, .0f), .02f)); const float x0 = .06f, x1 = .4f, y0 = .46f, y1 = 1.56f; foreach (float x in new[] { x0, (x0 + x1) / 2, x1 }) o.Caja(x, (y0 + y1) / 2, .012f, .02f, y1 - y0, .02f, mad, 0, "FBLR"); const int N = 7; for (int k = 0; k <= N; k++) o.Caja((x1 - .02f) / 2, y0 + (y1 - y0) * k / N, .0f, x1 + .04f, .021f, .022f, mad, 0, "FBTD");
            // Lona hinchada, atada en las esquinas; en un aspa va medio recogida
            float top = a == 1 ? y0 + (y1 - y0) * .72f : y1 - .02f; const int U = 4, W = 6; V3 P(int i, int j) { float u = i / (float)U, w = j / (float)W; return V(x0 + .01f + (x1 - x0 - .02f) * u, y0 + .02f + (top - y0 - .02f) * w, -.022f - MathF.Sin(u * MathF.PI) * MathF.Sin(w * MathF.PI) * .05f - .008f * MathF.Sin(w * MathF.PI * 7) * 0); }
            for (int i = 0; i < U; i++) for (int j = 0; j < W; j++) { V3 p = P(i, j), q = P(i + 1, j), r = P(i + 1, j + 1), s = P(i, j + 1); V3 Nl(int a1, int b1) { V3 c1 = V3.Normalize(V3.Cross(P(Math.Min(a1 + 1, U), b1) - P(Math.Max(a1 - 1, 0), b1), P(a1, Math.Min(b1 + 1, W)) - P(a1, Math.Max(b1 - 1, 0)))); return c1.Z > 0 ? -c1 : c1; } V3 n = Nl(i, j); Mat kl = (j == 2 && a % 2 == 0) ? lo with { C = "#E4D8BC" } : lo; o.Tri(p, q, r, n, Nl(i + 1, j), Nl(i + 1, j + 1), kl, kl.C, kl.C, kl.C, .05f, .05f, .05f); o.Tri(p, r, s, n, Nl(i + 1, j + 1), Nl(i, j + 1), kl, kl.C, kl.C, kl.C, .05f, .05f, .05f); V3 e = V(0, 0, .003f); o.Quad(p + e, q + e, r + e, s + e, -n, lo with { C = lo.C.Por(.8f) }, .1f); } if (a == 1) o.Tubo(lo, 6, .035f, V(x0, top + .02f, -.03f), V(x1, top + .02f, -.03f)); foreach (float x in new[] { x0, x1 }) foreach (float y in new[] { y0 + .02f, top }) o.Bola(V(x, y, -.024f), .016f, os, 5, 3);
        }
        o.T = Matrix4x4.CreateRotationX(-MathF.PI / 2); o.Torno(V(0, -.06f, 0), 10, os, new[] { (.1f, 0f), (.1f, .1f), (.075f, .12f), (.04f, .15f), (0f, .16f) }); o.Torno(V(0, .02f, 0), 10, Forja, new[] { (.106f, 0f), (.106f, .025f) }); o.T = Matrix4x4.Identity;
    });

    // ================================================================ Zonas: borda pirenaica, saloon y Gran Vía
    [Escultura] static IEnumerable<Modelo> Borda() => Hacer("zm_chalet0", o =>
    {
        Mat pi = Mat.Piedra("#9A9186"), cl = Mat.Piedra("#B5AB9C"), mad = Mat.Madera("#7A4E2C"), osc = Mat.Madera("#4E3019"), ni = Mat.Mate("#F4F8FC"), pz = Mat.Piedra("#4A525C"); float zf = -.46f, zd = .54f, w = 1.5f, h = .86f, yt = 1.76f; o.Z = zf; Color ca = "#FFC46A";
        // Muro de piedra seca abajo, tablazón arriba y hastial al frente
        Puerta(o, 0, 0, .27f, .5f, mad, cl, 0, .06f, .045f); foreach (int s in new[] { -1, 1 }) { Ventana(o, s * .41f, .2f, .2f, .24f, osc, cl, 0, .05f, 2, true, true, false, .03f, ca); Postigos(o, s * .41f, .2f, .16f, .24f, Mat.Madera("#A83A30"), .03f); }
        o.Muro(-w / 2, w / 2, 0, h, pi, .06f, "#857C70", .2f); Cuerpo(o, -w / 2, w / 2, 0, h, zf, zd, pi); for (int k = 0; k < 74; k++) { float y = .04f + (k % 9) * .092f, x = -w / 2 + .06f + Azar.Celda(k, 3) * (w - .12f), a = .09f + .06f * Azar.Celda(k, 6); if (y < .6f && Math.Abs(x) < .24f || y > .13f && y < .52f && Math.Abs(Math.Abs(x) - .41f) < .3f) continue; o.Fac(x, y, a, .078f, .016f, Tono(k % 4 == 0 ? cl : pi, k, .16f), .012f); }
        foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 8; k++) o.Fac(s * (w / 2 - (k % 2 == 0 ? .07f : .05f)), .055f + k * .107f, k % 2 == 0 ? .16f : .12f, .1f, .03f, Tono(cl, k * 2 + s, .12f), .014f);
        // Hastial de madera: tablas verticales
        const int T = 15; for (int i = 0; i < T; i++) { float a = -w / 2 + w * i / T, b = a + w / T - .008f; float H(float x) => h + (yt - .1f - h) * (1 - Math.Abs(x) / (w / 2 + .02f)); var p = new List<V2> { new(a, h - .04f), new(b, h - .04f), new(b, H(b)) }; if (a < 0 && b > 0) p.Add(new(0, H(0))); p.Add(new(a, H(a))); o.Extr(p, zf - .02f, zf, Tono(mad, i, .14f), .004f); } o.Quad(V(-w / 2, h - .05f, zf - .001f), V(w / 2, h - .05f, zf - .001f), V(0.001f, yt - .06f, zf - .001f), V(-.001f, yt - .06f, zf - .001f), -V3.UnitZ, osc, .3f);
        o.Z = zf - .02f; foreach (float x in new[] { -.17f, .17f }) { o.Panel(x, h + .1f, .17f, .27f, 0, o.Z - .003f, Mat.Ventana(ca), "#FFE0A0", .12f); o.Moldura(x, h + .1f, .17f, .27f, 0, .028f, .024f, osc, true); o.Barra(x, h + .235f, o.Z - .012f, .014f, .27f, .01f, osc); o.Barra(x, h + .27f, o.Z - .012f, .17f, .014f, .01f, osc); } o.Panel(0, h + .53f, .1f, .11f, .05f, o.Z - .003f, Mat.Ventana(ca), "#FFE0A0", .1f); o.Moldura(0, h + .53f, .1f, .11f, .05f, .022f, .02f, osc, true);
        // Balcón corrido de madera con nieve en el pasamanos
        float by = h + .02f, bz = zf - .17f; o.Caja(0, by, zf - .1f, 1.2f, .035f, .2f, mad, .008f); for (int k = 0; k < 5; k++) o.Caja(-.5f + k * .25f, by - .04f, zf - .07f, .045f, .05f, .16f, osc, .008f); for (int k = 0; k <= 12; k++) o.Caja(-.58f + k * .0967f, by + .1f, bz, .034f, .17f, .016f, k % 2 == 0 ? mad : Tono(mad, k, .2f), .004f, "FLR"); o.Caja(0, by + .19f, bz, 1.22f, .03f, .04f, osc, .008f); Nieve(-.6f, .6f, by + .205f, bz, .045f, .022f); foreach (int s in new[] { -1, 1 }) o.Caja(s * .59f, by + .19f, zf - .1f, .03f, .03f, .17f, osc, .006f);
        void Nieve(float x0, float x1, float y, float z, float d, float g) { int n = Math.Max(2, (int)((x1 - x0) / .1f)); for (int i = 0; i < n; i++) { float a = x0 + (x1 - x0) * i / n, b = x0 + (x1 - x0) * (i + 1) / n; o.Bola(V((a + b) / 2, y, z), V((b - a) * .62f, g * (.8f + .5f * Azar.Celda(i, (int)(y * 50))), d * .62f), ni, 6, 4); } }
        // Tejado a dos aguas con la cumbrera hacia el frente: pizarra, nieve gorda encima y carámbanos
        float z0 = -.64f, z1 = .64f, ex = .9f; foreach (int s in new[] { -1, 1 })
        {
            V2 A = new(0, yt), B = new(s * ex, h - .1f); V2 d = V2.Normalize(B - A), n = new V2(-d.Y * s, d.X * s) * 1f; if (n.Y < 0) n = -n; V2 Q(float t, float g) => A + (B - A) * t + n * g; o.Extr(new[] { Q(0, -.05f), Q(1, -.05f), Q(1, .0f), Q(0, .0f) }, z0 + .03f, z1 - .02f, osc, .006f, true, .99f); for (int k = 0; k < 7; k++) o.Extr(new[] { Q(k / 7f, 0), Q((k + 1.05f) / 7f, .0f), Q((k + 1.05f) / 7f, .032f), Q(k / 7f, .012f) }, z0, z1, Tono(pz, k + s, .12f), .004f, true, .99f);
            // Manto de nieve ondulado
            const int U = 9, W = 9; float Al(int i, int j) { float u = i / (float)U, v = j / (float)W; float e = MathF.Min(1, MathF.Min(MathF.Min(v, 1 - v) * 7f, (1 - u) * 6f)); return .03f + .085f * MathF.Sqrt(MathF.Max(0, e)) * (.8f + .4f * Azar.Ruido(V(u * 4, v * 4, s + 3))); } V3 P(int i, int j) { float ue = .94f + .05f * Azar.Celda(j, s + 5), t = i / (float)U * ue; V2 q = Q(t, i == 0 ? Al(i, j) * 1.05f : Al(i, j)); if (i == 0) q.X = 0; return V(q.X, q.Y, z0 - .004f + (z1 - z0 + .008f) * j / W); }
            V3 Nn(int i, int j) { V3 a = P(Math.Min(i + 1, U), j) - P(Math.Max(i - 1, 0), j), b = P(i, Math.Min(j + 1, W)) - P(i, Math.Max(j - 1, 0)); V3 c = V3.Normalize(V3.Cross(a, b)); if (c.Y < 0) c = -c; if (i == 0) c = V3.Normalize(V(0, c.Y, c.Z)); if (i == U) c = V3.Normalize(c + V(d.X, d.Y, 0)); if (j == 0) c = V3.Normalize(c - V3.UnitZ * .8f); return c; }
            for (int i = 0; i < U; i++) for (int j = 0; j < W; j++) { o.Tri(P(i, j), P(i + 1, j), P(i + 1, j + 1), Nn(i, j), Nn(i + 1, j), Nn(i + 1, j + 1), ni, ni.C, ni.C, ni.C, 0, 0, 0); o.Tri(P(i, j), P(i + 1, j + 1), P(i, j + 1), Nn(i, j), Nn(i + 1, j + 1), Nn(i, j + 1), ni, ni.C, ni.C, ni.C, 0, 0, 0); if (j == 0) { V2 q0 = Q(i / (float)U * .95f, 0), q1 = Q((i + 1) / (float)U * .95f, 0); if (i == 0) q0.X = 0; o.Quad(V(q0.X, q0.Y, z0 - .004f), V(q1.X, q1.Y, z0 - .004f), P(i + 1, 0), P(i, 0), -V3.UnitZ, ni with { C = "#DCE8F4" }, .05f); } }
            for (int k = 0; k < 6; k++) { V2 q = Q(.16f + k * .15f, -.05f); float l = .05f + .06f * Azar.Celda(k, s + 2); o.Tubo(Mat.Plastico("#D8ECF8"), 4, (V(q.X, q.Y + .01f, z0 + .05f), .012f), (V(q.X, q.Y - l, z0 + .05f), .001f)); }
        }
        o.Tubo(osc, 6, .035f, V(0, yt - .06f, z0 + .02f), V(0, yt - .06f, zf)); o.Bulto(Silueta(1.1f, .01f, false, (-ex, h - .1f), (ex, h - .1f), (0, yt)).Mover(0, 0, .1f));
        // Chimenea con sombrerete, leña y montones de nieve
        o.Caja(.42f, 1.62f, .15f, .2f, .5f, .2f, pi, .014f, "FTLRB"); for (int k = 0; k < 8; k++) o.Caja(.42f + (k % 2 == 0 ? -.045f : .05f), 1.45f + (k / 2) * .1f, .047f, .09f, .075f, .02f, Tono(cl, k, .15f), .01f); o.Caja(.42f, 1.88f, .15f, .26f, .035f, .26f, cl, .01f, "FTLRB"); foreach (int s in new[] { -1, 1 }) o.Caja(.42f + s * .08f, 1.93f, .15f, .04f, .07f, .2f, cl, .006f); o.Caja(.42f, 1.975f, .15f, .25f, .025f, .25f, pz, .006f, "FTLRB"); o.Bola(V(.42f, 1.985f, .15f), V(.13f, .045f, .13f), ni, 9, 5);
        for (int f = 0; f < 3; f++) for (int k = 0; k < 4 - f; k++) { float x = .57f + k * .075f + f * .037f - .02f, y = .035f + f * .062f; if (x > .87f) continue; o.Tubo(Tono(mad, f * 5 + k, .15f), 7, .036f, V(x, y, -.6f), V(x, y, -.47f)); o.Extr(Circ(x, y, .027f, 7), -.603f, -.6f, Mat.Madera("#D8B07A")); } foreach (var (x, r) in new[] { (-.72f, .15f), (-.5f, .1f), (.33f, .08f), (.8f, .1f), (-.85f, .1f) }) o.Bola(V(x, 0, -.56f), V(r, r * .45f, .1f), ni, 8, 4); o.Caja(0, .02f, -.53f, .4f, .04f, .14f, cl, .012f);
    });

    [Escultura] static IEnumerable<Modelo> Saloones() => Serie("zm_saloon", 2, (o, v) =>
    {
        float w = v == 0 ? 1.72f : 3.0f, zf = -.28f, zd = .68f, h = v == 0 ? 1.5f : 1.42f; o.Z = zf; Color ca = v == 0 ? "#B98350" : "#A8564A"; Mat ta = Mat.Madera(ca), cr = Mat.Madera("#EADBB8"), os = Mat.Madera("#5E3C22"), ve = Mat.Madera(v == 0 ? "#3F6E62" : "#E3CFA4"); int nv = v == 0 ? 3 : 5; float yp = .74f;
        // Puertas batientes, ventanas y piso alto
        o.Vano(0, .06f, .34f, .52f); o.Panel(0, .06f, .34f, .52f, 0, zf + .05f, Mat.Mate("#5A3018"), "#2A160C", .3f); foreach (int s in new[] { -1, 1 }) { o.Caja(s * .083f, .3f, zf + .02f, .15f, .26f, .018f, os, .006f); for (int k = 0; k < 5; k++) o.Barra(s * .083f, .215f + k * .042f, zf + .006f, .105f, .018f, .012f, Mat.Madera("#8A5A34")); } o.Moldura(0, .06f, .34f, .52f, 0, .04f, .024f, cr);
        for (int i = 0; i < nv; i++) { float x = (i - (nv - 1) / 2f) * (w - .1f) / nv; if (i != nv / 2) { Ventana(o, x, .22f, .26f, .32f, cr, cr, 0, .05f, 2, true, true, true, .028f, "#7A6A4C"); } float yw = yp + .13f; if (i != nv / 2 || true) { if (v == 1 && i % 2 == 1 || v == 0 && i != 1) { Ventana(o, x, yw, .2f, .27f, cr, cr, 0, .05f, 2, true, true, true, .026f, "#7A6A4C"); Postigos(o, x, yw, .18f, .27f, ve, .026f); } else if (v == 1) Ventana(o, x, yw, .2f, .27f, cr, cr, 0, .05f, 2, true, true, true, .026f, "#7A6A4C"); else Ventana(o, x, yw, .22f, .27f, cr, cr, .06f, .05f, 2, true, true, true, .026f, "#7A6A4C"); } }
        o.Muro(-w / 2, w / 2, .05f, h, ta, .05f, ca.Por(.75f), .1f); Cuerpo(o, -w / 2, w / 2, 0, h - .18f, zf, zd, ta, Mat.Madera("#7A5A3C")); foreach (float zz in new[] { zf + .055f }) o.Quad(V(-w / 2, h - .2f, zz), V(w / 2, h - .2f, zz), V(w / 2, h, zz), V(-w / 2, h, zz), V3.UnitZ, ta, .1f);
        // Tablas solapadas: listones de sombra entre vanos
        for (int k = 1; k < 18; k++) { float y = .06f + k * .078f; if (y > h - .03f) break; float x = -w / 2; var cor = new List<(float, float)>(); void Tapa(float a, float b, float y0, float y1) { if (y > y0 - .02f && y < y1 + .02f) cor.Add((a, b)); } Tapa(-.21f, .21f, 0, .62f); for (int i = 0; i < nv; i++) { float c = (i - (nv - 1) / 2f) * (w - .1f) / nv; if (i != nv / 2) Tapa(c - .16f, c + .16f, .2f, .57f); Tapa(c - .24f, c + .24f, yp + .1f, yp + .43f); } cor.Add((w / 2, 9)); foreach (var (a, b) in cor.OrderBy(q => q.Item1)) { if (a - x > .03f) { o.Quad(V(x, y - .011f, zf - .001f), V(a, y - .011f, zf - .001f), V(a, y, zf - .009f), V(x, y, zf - .009f), V3.Normalize(V(0, -.75f, -1)), ta with { C = ca.Por(.62f) }, .15f); o.Quad(V(x, y, zf - .009f), V(a, y, zf - .009f), V(a, y + .055f, zf - .001f), V(x, y + .055f, zf - .001f), V3.Normalize(V(0, .15f, -1)), Tono(ta, k * 7 + (int)(x * 9), .1f), .04f); } x = Math.Max(x, b); } }
        foreach (int s in new[] { -1, 1 }) o.Fac(s * (w / 2 - .03f), h / 2, .07f, h, .03f, cr, .008f);
        // Porche: tarima, postes torneados, tejadillo de tablas y barandilla
        float zp = -.66f; o.Caja(0, .03f, (zf + zp) / 2 - .02f, w + .04f, .06f, zf - zp + .06f, Mat.Madera("#8A6844"), .008f); int np = v == 0 ? 3 : 5; for (int k = 0; k < 20; k++) o.Barra(-w / 2 + w * (k + .5f) / 20, .0615f, zp + .18f, .006f, .001f, .36f, os); for (int i = 0; i <= np; i++) { float x = -w / 2 + .03f + (w - .06f) * i / np; o.Torno(V(x, .06f, zp), 7, cr, new[] { (.03f, 0f), (.03f, .1f), (.018f, .12f), (.024f, .3f), (.018f, .5f), (.03f, .52f), (.03f, .62f) }); foreach (int s in new[] { -1, 1 }) if (i + s >= 0 && i + s <= np) o.Tubo(cr, 4, .012f, V(x, .56f, zp), V(x + s * .09f, .66f, zp)); if (i < np && !(i == np / 2)) { float x2 = -w / 2 + .03f + (w - .06f) * (i + 1) / np, m = (x + x2) / 2, l = x2 - x; o.Caja(m, .28f, zp, l, .024f, .03f, cr, .006f); o.Barra(m, .12f, zp, l, .018f, .02f, cr); int q = (int)(l / .075f); for (int k = 1; k < q; k++) o.Barra(x + l * k / q, .2f, zp, .016f, .15f, .014f, cr); } }
        int nt = (int)(w / .13f); for (int i = 0; i < nt; i++) { float x0 = -w / 2 - .05f + (w + .1f) * i / nt, x1 = x0 + (w + .1f) / nt - .008f; Mat q = Tono(os, i * 3, .16f); V3 n = V3.Normalize(V(0, .4f, -.12f)); o.Quad(V(x0, .69f, zp - .06f), V(x1, .69f, zp - .06f), V(x1, .8f, zf), V(x0, .8f, zf), n, q with { C = q.C.Por(1.35f) }, .06f); o.Quad(V(x0, .665f, zp - .06f), V(x1, .665f, zp - .06f), V(x1, .69f, zp - .06f), V(x0, .69f, zp - .06f), -V3.UnitZ, q, .05f); } o.Caja(0, .67f, zp, w + .04f, .035f, .04f, cr, .008f); o.Bulto(Forma.Caja(V(0, .74f, -.47f), V(w, .06f, .4f), .01f));
        // Falsa fachada con remate y rótulo
        float a0 = v == 0 ? .62f : .92f, yt = h; Cornisa(o, 0, h - .05f, w, cr, .7f); o.Extr(Pol(-a0 - .12f, yt, a0 + .12f, yt, a0 + .08f, yt + .1f, a0, yt + .12f, a0, yt + .36f, a0 * .55f, yt + .38f, 0, yt + .43f, -a0 * .55f, yt + .38f, -a0, yt + .36f, -a0, yt + .12f, -a0 - .08f, yt + .1f), zf - .05f, zf + .03f, ta, .01f, true); foreach (int s in new[] { -1, 1 }) { o.Tubo(cr, 5, .02f, V(s * a0, yt + .37f, zf - .05f), V(s * a0 * .55f, yt + .39f, zf - .05f), V(0, yt + .44f, zf - .05f)); o.Fac(s * a0, yt + .24f, .04f, .26f, .07f, cr, .008f); o.Bola(V(s * a0, yt + .4f, zf - .02f), .034f, cr, 7, 5); foreach (float x in new[] { w / 2 - .05f }) o.Torno(V(s * x, yt + .02f, zf), 7, cr, new[] { (.035f, 0f), (.02f, .02f), (.04f, .07f), (.03f, .1f), (.003f, .15f) }); }
        o.Caja(0, yt + .2f, zf - .058f, a0 * 1.88f, .27f, .02f, Mat.Madera(v == 0 ? "#2E4A44" : "#F0E2BE"), .008f); o.Rotulo("SALOON", 0, yt + .195f, zf - .068f, v == 0 ? .17f : .185f, .016f, .012f, Mat.Metalico(v == 0 ? "#E8B84A" : "#8A2A20", .4f) with { Metal = v == 0 ? .3f : 0 }); int nl = v == 0 ? 11 : 16; for (int k = 0; k < nl; k++) o.Bombilla(-a0 * .9f + a0 * 1.8f * k / (nl - 1), yt + .322f, zf - .078f, .011f, "#FFD98A");
        // Barril, abrevadero y farol
        Mat du = Mat.Madera("#8E5F36"); foreach (float x in v == 0 ? new[] { -.62f } : new[] { -1.16f, -.98f, 1.2f }) { o.Torno(V(x, .06f, -.45f), 10, du, new[] { (.055f, 0f), (.072f, .09f), (.055f, .18f), (0f, .175f) }, false, 0, 0, 360, i => du.C.Por(.85f + .3f * Azar.Celda(i, 3))); foreach (float y in new[] { .035f, .145f }) o.Torno(V(x, .06f + y, -.45f), 10, Forja, new[] { (.067f, 0f), (.067f, .014f) }); } foreach (int s in new[] { -1, 1 }) { o.Caja(s * .27f, .56f, zf - .05f, .04f, .06f, .04f, Mat.Brilla("#FFD27A"), .008f, "FTLR"); o.Torno(V(s * .27f, .59f, zf - .05f), 4, Forja, new[] { (.038f, 0f), (.006f, .03f) }, true, 45); }
    });

    [Escultura] static IEnumerable<Modelo> GranVia() => Serie("zm_granvia", 3, (o, v) =>
    {
        var (w, h, H) = new[] { (1.24f, 3.3f, 4.8f), (1.36f, 2.68f, 3.84f), (1.36f, 2.42f, 3.36f) }[v]; float zf = -.36f, zd = .44f; o.Z = zf; Color c = new Color[] { "#E9DDC4", "#EFE6D6", "#D9B99A" }[v]; Mat mu = Mat.Piedra(c), pi = Mat.Piedra(new Color[] { "#F5EDDC", "#D9C6A4", "#F2E8D6" }[v]), cer = Mat.Madera(v == 2 ? "#4A5E52" : "#F0EADC"), pz = Mat.Piedra("#4B545F"), or = Mat.Metalico("#D9A93C", .6f); int nv = v == 0 ? 4 : 5; float y1 = .52f; int n = (int)MathF.Round((h - y1) / .4f); float fh = (h - y1) / n, vw = (w - .16f) / nv; float tx = v == 0 ? 0 : v == 1 ? -1 : 1;
        // Bajos comerciales con marquesina
        for (int i = 0; i < 3; i++) { float x = (i - 1) * w / 3; if (i == 1) Puerta(o, x, 0, .24f, .42f, Mat.Madera("#4E3020"), pi, .12f, .06f, .035f); else Ventana(o, x, .05f, w / 3 - .12f, .33f, Mat.Metalico("#B08A4A"), pi, 0, .06f, 2, true, false, false, .022f, "#6A7A80"); }
        foreach (int s in new[] { -1, 1 }) { o.Caja(s * w / 3, .425f, zf - .08f, w / 3 - .06f, .03f, .17f, Mat.Tela(new Color[] { "#8A2433", "#2F5F4C", "#2A4A78" }[v]), .008f); for (int k = 0; k < 4; k++) o.Bombilla(s * w / 3 + (k - 1.5f) * .08f, .405f, zf - .155f, .011f, "#FFE6A8"); }
        for (int p = 0; p < n; p++) for (int i = 0; i < nv; i++)
        {
            float x = (i - (nv - 1) / 2f) * vw, y = y1 + p * fh + .06f, hv = fh * .66f; bool arc = p == n - 1; bool cen = nv % 2 == 1 ? i == nv / 2 : i == 1 || i == 2;
            Ventana(o, x, y, vw * .54f, hv, cer, pi, arc ? vw * .27f : 0, .045f, 2, true, false, false, .016f); if (p == 0 || p == n - 2 || (cen && p % 2 == 1)) Balcon(o, x, y, vw * .84f, .075f, .1f, pi, .05f, p == 0 ? null : Forja, false); else o.Fac(x, y - .012f, vw * .7f, .022f, .032f, pi, 0);
            if (p == 1 || p == 0) { if (i % 2 == 0) o.Extr(Pol(x - vw * .38f, y + hv + .02f, x + vw * .38f, y + hv + .02f, x, y + hv + .065f), zf - .035f, zf, pi, .006f); else o.Extr(Arco2(x, y + hv + .02f, vw * .72f, .042f, .038f, 5), zf - .035f, zf, pi, .006f); }
        }
        o.Muro(-w / 2, w / 2, 0, h, mu, .05f, c.Por(.86f), .3f); Cuerpo(o, -w / 2, w / 2, 0, h, zf, zd, mu, Mat.Piedra("#A89A88"));
        // Pilastras gigantes, impostas y cornisa
        for (int i = 0; i <= nv; i++) { float x = (i - nv / 2f) * vw; if (i > 0 && i < nv && v == 2 && i % 2 == 1) continue; o.Fac(x, (y1 + fh + h) / 2, .05f, h - y1 - fh, .024f, pi, 0, "FLR"); o.Fac(x, h - .1f, .075f, .05f, .04f, pi, .01f); } foreach (int s in new[] { -1, 1 }) for (int k = 0; k < (int)(h / .16f); k++) o.Fac(s * (w / 2 - (k % 2 == 0 ? .045f : .032f)), .08f + k * .16f, k % 2 == 0 ? .095f : .07f, .145f, .018f, Tono(pi, k, .05f), 0, "FT" + (s > 0 ? "L" : "R"));
        o.Fac(0, y1 - .02f, w + .03f, .04f, .05f, pi, .01f); o.Fac(0, y1 + fh, w + .02f, .026f, .035f, pi, .008f); o.Fac(0, h - fh + .01f, w + .02f, .03f, .045f, pi, .008f); Cornisa(o, 0, h - .05f, w, pi, 1.15f, .012f); for (int k = 0; k < 16; k++) o.Fac(-w / 2 + w * (k + .5f) / 16, h - .065f, .03f, .035f, .045f, pi, 0, "FLR");
        // Balaustrada de azotea
        for (int k = 0; k < 13; k++) { float x = -w / 2 + .06f + k * (w - .12f) / 12; o.Torno(V(x, h + .03f, zf + .01f), 5, pi, new[] { (.013f, 0f), (.022f, .035f), (.011f, .065f), (.017f, .09f) }); } o.Caja(0, h + .13f, zf + .01f, w + .02f, .024f, .055f, pi, .008f);
        // Torreón y cúpula
        float cx = tx * (w / 2 - .3f), rc = v == 0 ? .34f : .28f, cz = v == 0 ? 0 : zf + .3f, yT = h + .02f, hr = v == 0 ? .52f : .42f; void Cupula(float x, float z, float r, float y0, float hu, float htot, bool grande)
        {
            const int L = 8; o.Torno(V(x, y0, z), L, pi, new[] { (r + .03f, 0f), (r + .03f, .05f), (r, .055f) }, true, 22.5f); o.Torno(V(x, y0, z), L, mu, new[] { (r, .05f), (r, hu) }, true, 22.5f); float ap = r * MathF.Cos(MathF.PI / 8), la = 2 * r * MathF.Sin(MathF.PI / 8); for (int k = -2; k < 3; k++) { o.T = Matrix4x4.CreateRotationY(-k * MathF.PI / 4) * Matrix4x4.CreateTranslation(x, 0, z); o.Z = -ap; o.Panel(0, y0 + .1f, la * .5f, hu - .17f, la * .25f, -ap - .003f, Mat.Ventana(Vidrio), VidrioAlto, .2f); o.Moldura(0, y0 + .1f, la * .5f, hu - .17f, la * .25f, .02f, .016f, pi, true); o.Barra(0, y0 + .1f + (hu - .17f) / 2, -ap - .008f, .01f, hu - .18f, .008f, cer); o.T = Matrix4x4.CreateRotationY(-(k + .5f) * MathF.PI / 4) * Matrix4x4.CreateTranslation(x, 0, z); o.Torno(V(0, y0 + .055f, -r), 6, pi, new[] { (.026f, 0f), (.018f, .02f), (.016f, hu - .1f), (.028f, hu - .07f) }); o.T = Matrix4x4.Identity; }
            float yc = y0 + hu, q = r + .06f; o.Torno(V(x, yc - .02f, z), L * 2, pi, new[] { (r, 0f), (q, .02f), (q, .045f), (r, .06f) }); float hc = (htot - yc) * .56f; var cu = new (float, float)[8]; for (int i = 0; i < 8; i++) { float a = i / 7f * 1.36f; cu[i] = (r * .97f * MathF.Cos(a), .04f + hc * MathF.Sin(a) / MathF.Sin(1.36f)); } o.Torno(V(x, yc, z), 16, pz, cu, false, 0, 0, 360, i => pz.C.Por(i % 2 == 0 ? 1.12f : .9f)); for (int k = -2; k < 3; k++) { float a = (k + .5f) * MathF.PI / 4; if (k == 2) continue; o.Tubo(or, 4, cu.Select(t => (V(x + MathF.Sin(a) * (t.Item1 + .004f), yc + t.Item2, z - MathF.Cos(a) * (t.Item1 + .004f)), .009f)).ToArray()); }
            float yl = yc + .04f + hc - .01f, re = htot - yl; o.Torno(V(x, yl, z), 8, pi, new[] { (r * .3f, 0f), (r * .3f, re * .08f), (r * .2f, re * .1f), (r * .2f, re * .38f), (r * .32f, re * .4f), (r * .32f, re * .46f) }); o.Torno(V(x, yl + re * .45f, z), 10, or, new[] { (r * .27f, 0f), (r * .2f, re * .1f), (r * .06f, re * .17f), (r * .05f, re * .25f) });
            if (grande)
            {   // Figura alada dorada, brazo en alto
                float f = re * .55f, b = yl + re * .62f; o.Torno(V(x, b, z), 7, or, new[] { (.034f, 0f), (.022f, f * .32f), (.03f, f * .5f), (.012f, f * .6f) }); o.Bola(V(x, b + f * .67f, z), f * .075f, or, 7, 5); o.Tubo(or, 4, (V(x + .01f, b + f * .52f, z), .011f), (V(x + .04f, b + f * .66f, z - .01f), .009f), (V(x + .035f, b + f * .84f, z - .01f), .007f)); foreach (int s in new[] { -1, 1 }) o.Extr(Pol(x + s * .012f, b + f * .4f, x + s * .05f, b + f * .5f, x + s * .115f, b + f * .82f, x + s * .06f, b + f * .72f, x + s * .015f, b + f * .56f), z + .012f, z + .02f, or, 0, true);
            } else { o.Bola(V(x, yl + re * .74f, z), r * .1f, or, 7, 5); o.Tubo(or, 4, (V(x, yl + re * .74f, z), .012f), (V(x, htot, z), .003f)); }
        }
        if (v == 0) { o.Caja(0, h + .12f, .06f, w * .8f, .26f, .68f, mu, .012f, "FTLRB"); o.Caja(0, h + .26f, .06f, w * .84f, .03f, .72f, pi, .01f, "FTLRB"); Cupula(0, .05f, rc, h + .27f, hr, H, true); foreach (int s in new[] { -1, 1 }) { o.Torno(V(s * (w / 2 - .07f), h + .14f, zf + .03f), 7, pi, new[] { (.045f, 0f), (.025f, .02f), (.055f, .08f), (.04f, .13f), (.004f, .24f) }); } }
        else
        {
            Cupula(cx, cz, rc, yT, hr, H, v == 1); // Mansarda de pizarra con buhardillas al otro lado
            float m0 = tx < 0 ? cx + rc + .04f : -w / 2 + .02f, m1 = tx < 0 ? w / 2 - .02f : cx - rc - .04f, z0 = zf + .1f, hm = .34f; o.Quad(V(m0, h + .03f, z0), V(m1, h + .03f, z0), V(m1, h + hm, z0 + .15f), V(m0, h + hm, z0 + .15f), V3.Normalize(V(0, .15f, -.31f)), pz, .15f, pz.C.Por(1.1f), .02f); o.Quad(V(m0, h + hm, z0 + .15f), V(m1, h + hm, z0 + .15f), V(m1, h + hm, zd), V(m0, h + hm, zd), V3.UnitY, pz, .02f); o.Quad(V(m0, h, zd), V(m1, h, zd), V(m1, h + hm, zd), V(m0, h + hm, zd), V3.UnitZ, pz, .1f); foreach (var (x, s) in new[] { (m0, -1), (m1, 1) }) { V3 k = V(s, 0, 0); o.Quad(V(x, h, z0), V(x, h, zd), V(x, h + hm, zd), V(x, h + hm, z0 + .15f), k, pz, .1f); } o.Caja((m0 + m1) / 2, h + hm, z0 + .14f, m1 - m0 + .02f, .03f, .04f, pi, .008f);
            for (int k = 0; k < 2; k++) { float x = m0 + (m1 - m0) * (k + .5f) / 2; o.Caja(x, h + .15f, z0 + .06f, .17f, .24f, .17f, pi, .008f, "FTLR"); o.Panel(x, h + .06f, .1f, .16f, .05f, z0 - .028f, Mat.Ventana(Vidrio), VidrioAlto, .1f); o.Barra(x, h + .13f, z0 - .032f, .01f, .15f, .008f, cer); o.Extr(Arco2(x, h + .26f, .2f, .06f, .055f, 6), z0 - .045f, z0 + .16f, pz, .006f); } o.Caja((m0 + m1) / 2, h + hm + .1f, .3f, .22f, .2f, .16f, Mat.Piedra("#B5704E"), .012f, "FTLRB");
        }
    });
}
