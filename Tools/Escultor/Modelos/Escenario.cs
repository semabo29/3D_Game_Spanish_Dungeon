using static Forma;
// Suelos, muros, trampas, plaza del menú y naturaleza del decorado
static class Escenario
{
    // ---------- Ayudas ----------
    static float R(float a, float b = 0, float c = 0) => Azar.Celda(a * 17.3f + 5, b * 7.1f + 2, c * 3.7f + 11);
    static float Sm(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    // Color con manchas suaves
    static Func<V3, Color> Vario(Color c, float amt = .22f, float f = 3f) => p => c.Por(1 + (Azar.Ruido(p * f + new V3(31)) - .5f) * 2 * amt);
    static Mat Piedra(Color c) => Mat.Piedra(c);

    // Recorta un polígono convexo: se queda con el lado donde dot(p, n) < d
    static List<V2> Recorta(List<V2> l, V2 n, float d)
    {
        var r = new List<V2>();
        for (int i = 0; i < l.Count; i++)
        {
            V2 a = l[i], b = l[(i + 1) % l.Count]; float da = V2.Dot(a, n) - d, db = V2.Dot(b, n) - d;
            if (da < 0) r.Add(a); if (da < 0 != db < 0) r.Add(a + (b - a) * (da / (da - db)));
        }
        return r;
    }
    static List<V2> Encoge(List<V2> l, float g)
    {
        var r = new List<V2>(l); V2 c = V2.Zero; foreach (V2 v in l) c += v / l.Count;
        for (int i = 0; i < l.Count; i++) { V2 a = l[i], e = l[(i + 1) % l.Count] - a; if (e.Length() < 1e-4f) continue; V2 n = V2.Normalize(new V2(e.Y, -e.X)); if (V2.Dot(c - a, n) > 0) n = -n; r = Recorta(r, n, V2.Dot(a, n) - g); }
        return r;
    }
    // Cuadrado de una casilla partido por cortes (x, z, grados, trozo que se parte; -1 = todos)
    static List<List<V2>> Trocea(float medio, params (float x, float z, float ang, int quien)[] cortes)
    {
        var ps = new List<List<V2>> { new() { new(-medio, -medio), new(medio, -medio), new(medio, medio), new(-medio, medio) } };
        foreach (var (x, z, ang, q) in cortes)
        {
            V2 n = new(MathF.Cos(ang * MathF.PI / 180), MathF.Sin(ang * MathF.PI / 180)); float d = V2.Dot(new V2(x, z), n); var nu = new List<List<V2>>();
            for (int i = 0; i < ps.Count; i++)
            {
                if (q >= 0 && q != i) { nu.Add(ps[i]); continue; }
                foreach (var t in new[] { Recorta(ps[i], n, d), Recorta(ps[i], -n, -d) }) if (t.Count >= 3) nu.Add(t);
            }
            ps = nu;
        }
        return ps;
    }
    // Piedra tallada: poliedro convexo con cantos achaflanados. El chaflán pesa poco en la normal, así las caras grandes
    // se ven planas con muy pocos triángulos. Los planos opuestos no llevan canto.
    static Forma Tallada(List<(V3 n, float d)> pl, float canto, V3 mn, V3 mx, bool soloLados = false, bool sinBase = false)
    {
        var ch = new List<(V3 n, float d)>();
        for (int i = 0; i < pl.Count; i++) for (int j = i + 1; j < pl.Count; j++) { V3 q = pl[i].n + pl[j].n; float l = q.Length(); if (l < 1.05f || soloLados && MathF.Abs(q.Y) > .5f || sinBase && q.Y < -.5f) continue; ch.Add((q / l, (pl[i].d + pl[j].d) / l - canto * .7f)); }
        var a = pl.ToArray(); var b = ch.ToArray();
        return new(p => { float x = -9, y = -9; foreach (var (n, d) in a) x = MathF.Max(x, V3.Dot(p, n) - d); foreach (var (n, d) in b) y = MathF.Max(y, V3.Dot(p, n) - d); return MathF.Max(x, y * .35f); }, mn, mx);
    }
    // Sillar: caja tallada a mano, con las caras algo torcidas hacia dentro
    static Forma Sillar(V3 c, V3 t, float canto, int s, float torcido = .03f, bool soloLados = false, bool sinBase = false)
    {
        var pl = new List<(V3, float)>(); V3 h = t / 2; V3[] e = { V3.UnitX, V3.UnitY, V3.UnitZ };
        for (int i = 0; i < 6; i++) { V3 u = e[i / 2] * (i % 2 * 2 - 1), v = e[(i / 2 + 1) % 3], w = e[(i / 2 + 2) % 3]; float a = (R(s, i, 1) - .5f) * 2 * torcido, b = (R(s, i, 2) - .5f) * 2 * torcido; V3 n = V3.Normalize(u + v * a + w * b); V3 esq = V3.Abs(u) * h * (i % 2 * 2 - 1) - v * h * MathF.Sign(a) - w * h * MathF.Sign(b); pl.Add((n, V3.Dot(n, c + esq))); }
        return Tallada(pl, canto, c - h, c + h, soloLados, sinBase);
    }
    // Capa que no se dibuja (rejilla enorme): solo sirve para quitar lo que quede tapado dentro de ella
    static void Tapa(Pieza p, Forma f) => p.Mas(f, Mat.Mate("#000000"), 100f);
    // Losa tumbada con la planta dada, de y0 a y1
    static Forma Losa(List<V2> planta, float y0, float y1, float red)
    {
        var pl = new List<(V3, float)> { (V3.UnitY, y1), (-V3.UnitY, -y0) }; V2 c = V2.Zero, mn = new(9), mx = new(-9); foreach (V2 v in planta) { c += v / planta.Count; mn = V2.Min(mn, v); mx = V2.Max(mx, v); }
        for (int i = 0; i < planta.Count; i++) { V2 a = planta[i], e = planta[(i + 1) % planta.Count] - a; if (e.Length() < .004f) continue; V2 n = V2.Normalize(new V2(e.Y, -e.X)); if (V2.Dot(c - a, n) > 0) n = -n; pl.Add((V(n.X, 0, n.Y), V2.Dot(a, n))); }
        return Tallada(pl, red * 1.3f, V(mn.X, y0, mn.Y), V(mx.X, y1, mx.Y), false, true);
    }
    static Forma Mancha(float x, float z, float r, float y0, float y1, int s, float red = .006f)
    {
        var l = new (float, float)[8]; for (int i = 0; i < 8; i++) { float a = i * MathF.Tau / 8, q = r * (.62f + .75f * R(s, i)); l[i] = (Math.Clamp(x + MathF.Cos(a) * q, -.485f, .485f), Math.Clamp(z + MathF.Sin(a) * q, -.485f, .485f)); }
        return Silueta(y1 - y0, red, true, l).Girar(90, 0, 0).Mover(0, (y0 + y1) / 2, 0);
    }

    // ---------- Losas ----------
    static void Costados(Pieza p, Pieza Fondo, Color c, Color junta, int s, float alto = .86f)
    {
        // Dos hiladas de sillares alrededor de un corazón oscuro
        Tapa(p, Caja(V(0, .54f, 0), V(.932f, .87f, .932f), .004f)); Fondo.Mas(Sillar(V(0, .5f, 0), V(.93f, .94f, .93f), .05f, 0, 0, true), Piedra(junta), .05f, null, .02f);
        float m = .4925f, y = .43f + (R(s) - .5f) * .1f, u = (R(s, 1) - .5f) * .5f, w = (R(s, 2) - .5f) * .5f; const float g = .012f;
        void B(float x0, float x1, float y0, float y1, float z0, float z1, float k) => p.Mas(Sillar(V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), .04f, s * 9 + (int)(k * 100), .006f, false, y0 < .01f), Piedra(c.Por(k)), .026f, null, .009f);
        if (s % 2 == 0) { B(-m, u - g, 0, y - g, -m, m, .94f); B(u + g, m, 0, y - g, -m, m, .84f); B(-m, m, y + g, alto, -m, m, .95f); }
        else { B(-m, m, 0, y - g, -m, m, .88f); B(-m, m, y + g, alto, -m, w - g, .9f); B(-m, m, y + g, alto, w + g, m, 1f); }
    }

    static readonly (float, float, float, int)[][] cortes =
    {
        new[] { (.08f, 0f, 8f, -1), (0f, .12f, 84f, 0), (0f, -.14f, 97f, 2) },
        new[] { (0f, -.1f, 95f, -1), (-.12f, 0f, -6f, 0), (.16f, 0f, 9f, 2) },
        new[] { (-.05f, 0f, 24f, -1), (.1f, .1f, 105f, 1) },
        new[] { (.18f, 0f, -5f, -1), (0f, -.02f, 82f, 1), (0f, .2f, 93f, 0) },
    };

    [Escultura] static IEnumerable<Modelo> Losas()
    {
        for (int v = 0; v < 4; v++)
        {
            var m = new Modelo("losa" + v) { RadioSombra = .1f }; var p = m.Pieza("Todo");
            Costados(p, m.Pieza("Fondo"), "#827B72", "#4E4A45", v);
            var ps = Trocea(.5f, cortes[v].Take(2).ToArray()); int k = 0;
            foreach (var q in ps) p.Mas(Losa(Encoge(q, .0095f), .8f, 1f, .02f), Piedra(Color.Mezcla("#9A938A", "#8A8278", R(v, k, 3)).Por(.87f + .08f * R(v, k++))), .024f, null, .011f);
            // Musgo en las juntas
            var (x, z, a, _) = cortes[v][0]; V2 dir = new(-MathF.Sin(a * MathF.PI / 180), MathF.Cos(a * MathF.PI / 180)); float t = v % 2 == 0 ? .36f : -.3f;
            p.Mas(Mancha(x + dir.X * t, z + dir.Y * t, .15f, .95f, 1.006f, v + 40, .012f), Mat.Mate("#6F8A42"), .014f, null, .013f);
            yield return m;
        }
    }

    [Escultura] static IEnumerable<Modelo> LosasNieve()
    {
        for (int v = 0; v < 3; v++)
        {
            var m = new Modelo("losa_nieve" + v) { RadioSombra = .1f }; var p = m.Pieza("Todo");
            Costados(p, m.Pieza("Fondo"), "#7E838B", "#4C5058", v + 10);
            var ps = Trocea(.5f, cortes[(v + 1) % 4].Take(2).ToArray()); int k = 0;
            foreach (var q in ps) p.Mas(Losa(Encoge(q, .0095f), .8f, .985f, .02f), Piedra(Color.Mezcla("#989DA5", "#868B94", R(v, k++, 5)).Por(.91f)), .024f, null, .011f);
            (float x, float z, float r)[] n = v == 0 ? new[] { (-.24f, .22f, .27f), (.33f, -.3f, .17f) } : v == 1 ? new[] { (.2f, .16f, .33f) } : new[] { (-.2f, -.22f, .3f), (.32f, .32f, .16f) };
            foreach (var (x, z, r) in n) p.Mas(Mancha(x, z, r, .93f, 1f, v * 5 + k++, .013f), Mat.Mate("#E9F0F7"), .016f, null, .011f);
            yield return m;
        }
    }

    [Escultura] static IEnumerable<Modelo> LosasArena()
    {
        for (int v = 0; v < 3; v++)
        {
            var m = new Modelo("losa_arena" + v) { RadioSombra = .1f }; var p = m.Pieza("Todo");
            Costados(p, m.Pieza("Fondo"), "#B98F62", "#7C5C3C", v + 20);
            var ps = Trocea(.5f, cortes[(v + 2) % 4].Take(2).ToArray()); int k = 0;
            foreach (var q in ps) p.Mas(Losa(Encoge(q, .0095f), .8f, .988f, .022f), Piedra(Color.Mezcla("#CFA878", "#BE9464", R(v, k++, 8)).Por(.91f)), .024f, null, .011f);
            (float x, float z, float r)[] n = v == 0 ? new[] { (.22f, .24f, .28f) } : v == 1 ? new[] { (-.22f, -.12f, .3f), (.34f, .3f, .15f) } : new[] { (.1f, -.26f, .27f), (-.32f, .32f, .16f) };
            foreach (var (x, z, r) in n) p.Mas(Mancha(x, z, r, .94f, 1f, v * 5 + 50 + k++, .01f), Mat.Mate("#E3C48E"), .016f, null, .011f);
            yield return m;
        }
    }

    [Escultura] static IEnumerable<Modelo> LosasCiudad()
    {
        for (int v = 0; v < 3; v++)
        {
            var m = new Modelo("losa_ciudad" + v) { RadioSombra = .08f }; var p = m.Pieza("Todo"); int k = 0;
            Tapa(p, Caja(V(0, .54f, 0), V(.932f, .87f, .932f), .004f)); m.Pieza("Fondo").Mas(Sillar(V(0, .5f, 0), V(.93f, .94f, .93f), .05f, 0, 0, true), Piedra("#5C5B5A"), .05f, null, .02f);
            // Costado: bordillo de granito sobre hormigón
            p.Mas(Sillar(V(0, .3f, 0), V(.985f, .59f, .985f), .03f, v, .004f), Piedra("#7F7C78"), .028f, null, .009f);
            for (int i = -1; i <= 1; i += 2) p.Mas(Sillar(V(i * .2475f, .745f, 0), V(.49f, .27f, .985f), .035f, v + i, .01f), Piedra(i < 0 ? "#9B9892" : "#918E88"), .028f, null, .009f);
            if (v == 0) foreach (var q in Trocea(.5f, (0, 0, 0, -1), (0, 0, 90, -1))) p.Mas(Losa(Encoge(q, .008f), .88f, 1f, .012f), Piedra(((k & 1) ^ (k >> 1)) == 0 ? "#97928B" : "#87827A"), .015f, null, .008f + .0001f * k++);
            else if (v == 1) foreach (var q in Trocea(.5f, (-.17f, 0, 0, -1), (.165f, 0, 0, 1), (0, -.02f, 90, 0), (0, .2f, 90, 2), (0, -.2f, 90, 3), (0, .05f, 90, 5))) p.Mas(Losa(Encoge(q, .0095f), .88f, 1f, .022f), Piedra(Color.Mezcla("#8F8D8B", "#A29D95", R(k++, 4)).Por(.9f)), .022f, null, .011f);
            else
            {
                foreach (var q in Trocea(.5f, (.02f, 0, 0, -1))) p.Mas(Losa(Encoge(q, .008f), .88f, 1f, .012f), Piedra(k++ == 0 ? "#928D86" : "#8A867F"), .015f, null, .008f);
                p.Mas(Cilindro(V(.02f, .95f, .0f), V(.02f, 1.008f, 0f), .21f, .21f, .005f), Mat.Metalico("#625E5B", .45f), .018f, null, .011f); p.Mas(Aro(V(.02f, 1.004f, 0), V3.UnitY, .15f, .012f), Mat.Metalico("#8A8580", .5f), .01f, null, .012f);
            }
            yield return m;
        }
    }

    // ---------- Muros ----------
    static Modelo Muro(string nombre, int s, Color c1, Color c2, Color junta, int remate)
    {
        var m = new Modelo(nombre) { RadioSombra = .12f }; var p = m.Pieza("Todo");
        Tapa(p, Caja(V(0, .93f, 0), V(.92f, 1.85f, .92f), .004f)); m.Pieza("Fondo").Mas(Sillar(V(0, .945f, 0), V(.91f, 1.83f, .91f), .05f, 0, 0, true), Piedra(junta), .06f, null, .02f);
        // Cuatro hiladas en molinete: cada cara enseña una junta a distinta altura
        const float g = .011f; float y = 0; float[] al = { .5f, .45f, .47f, .4f };
        for (int f = 0; f < 4; f++)
        {
            float y1 = y + al[f], a = .1f + .16f * R(s, f), o = f % 2 == 0 ? a : -a; 
            void B(float x0, float x1, float z0, float z1, int i)
            {
                Color c = Color.Mezcla(c1, c2, R(s * 5 + f, i, 7)).Por(.93f + .14f * R(s, f, i));
                p.Mas(Sillar(V((x0 + x1) / 2, (y + y1) / 2, (z0 + z1) / 2), V(x1 - x0 - 2 * g, y1 - y - 2 * g, z1 - z0 - 2 * g), .042f, s * 31 + f * 4 + i, .035f), Piedra(c), .03f, null, .013f);
            }
            float e = .5f + g;
            if (f % 2 == 0) { B(-e, o, -e, -.1f, 0); B(o, e, -e, o, 1); B(-.1f, e, o, e, 2); B(-e, -.1f, -.1f, e, 3); }
            else { B(-e, o, .1f, e, 0); B(o, e, -o, e, 1); B(.1f, e, -e, -o, 2); B(-e, .1f, -e, .1f, 3); }
            y = y1;
        }
        float n(V3 q, float f) => Azar.Ruido(new V3(q.X * f + s * 9, 3, q.Z * f));
        if (remate == 0) // Tejadillo de musgo y hierba que gotea por los lados
        {
            Forma mus = new(q =>
            {
                float bajo = 1.8f + .1f * MathF.Sin(MathF.Atan2(q.Z, q.X) * 5 + s) * Sm(.25f, .5f, MathF.Max(MathF.Abs(q.X), MathF.Abs(q.Z))) , alto = 1.965f + .035f * MathF.Cos(q.X * 6.2832f) * MathF.Cos(q.Z * 6.2832f) * 0 + .03f * (n(q, 5) - .5f);
                V3 h = V3.Abs(q) - new V3(.47f, 0, .47f); float l = MathF.Max(h.X, h.Z) - .028f; float dy = MathF.Max(q.Y - alto, bajo - q.Y);
                float d = -SMin(-l, -dy, .07f); return d * .8f;
            }, V(-.5f, 1.68f, -.5f), V(.5f, 2f, .5f));
            p.Mas(mus, Mat.Mate("#6B8A3E"), .04f, q => Color.Mezcla("#55743A", "#86A24C", Sm(.3f, .7f, n(q, 4)) * .8f + (q.Y - 1.9f) * 2), .017f);
        }
        else if (remate == 1) // Gorro de nieve
        {
            Forma ni = new(q =>
            {
                float bajo = 1.8f + .09f * MathF.Sin(MathF.Atan2(q.Z, q.X) * 4 + s * 2), alto = 1.99f - .5f * MathF.Pow(MathF.Max(MathF.Abs(q.X), MathF.Abs(q.Z)), 4);
                V3 h = V3.Abs(q) - new V3(.47f, 0, .47f); return -SMin(-(MathF.Max(h.X, h.Z) - .03f), -MathF.Max(q.Y - alto, bajo - q.Y), .1f) * .8f;
            }, V(-.5f, 1.66f, -.5f), V(.5f, 2f, .5f));
            p.Mas(ni, Mat.Mate("#EEF4FA"), .035f, null, .014f);
        }
        else if (remate == 2) // Albardilla de barro cocido
        {
            p.Mas(Sillar(V(0, 1.86f, 0), V(1f, .08f, 1f), .025f, 1, 0), Piedra("#C9A06C"), .02f, null, .008f);
            foreach (int i in new[] { -1, 0, 1 }) p.Mas(Capsula(V(i * .333f, 1.88f, -.42f), V(i * .333f, 1.88f, .42f), .15f).Corte(Caja(V(i * .333f, 1.9f, 0), V(.32f, .2f, 1f), .01f), .01f), Piedra(i == s % 3 - 1 ? "#B9653C" : "#C87547"), .025f, null, .01f);
        }
        else // Coronación de piedra labrada con bola de musgo de ciudad
        {
            p.Mas(Sillar(V(0, 1.87f, 0), V(1f, .1f, 1f), .025f, 1, 0), Piedra("#C4BDB0"), .02f, null, .008f);
            p.Mas(Sillar(V(0, 1.95f, 0), V(1f, .1f, .8f), .05f, 2, 0), Piedra("#B5AEA2"), .02f, null, .008f);
        }
        return m;
    }
    [Escultura] static IEnumerable<Modelo> Muros()
    {
        for (int v = 0; v < 3; v++) yield return Muro("muro" + v, v, "#8E8880", "#777068", "#48433E", 0);
        for (int v = 0; v < 2; v++) yield return Muro("muro_nieve" + v, v + 4, "#8A9099", "#737983", "#454A53", 1);
        for (int v = 0; v < 2; v++) yield return Muro("muro_arena" + v, v + 7, "#CDA274", "#B5885A", "#76553A", 2);
        for (int v = 0; v < 2; v++) yield return Muro("muro_ciudad" + v, v + 10, "#B0A597", "#978B7C", "#5A524A", 3);
    }

    // ---------- Puerta ----------
    [Escultura] static Modelo Puerta()
    {
        var m = new Modelo("puerta") { Tolerancia = .0055f }; var p = m.Pieza("Todo"); var fo = m.Pieza("Fondo"); void Mas(Forma f, Mat a, float res, Func<V3, Color> c = null, float tol = 0) => p.Mas(f.Girar(0, 90, 0), a, res, c == null ? null : q => c(V(-q.Z, q.Y, q.X)), tol);
        const float ri = .37f, yc = 1.36f; Forma Hueco(float r, float g) => Union(Caja(V(0, yc / 2 - .5f, 0), V(2 * r, yc + 1, g), .001f), Cilindro(V(0, yc, -g / 2), V(0, yc, g / 2), r, r, .001f));
        fo.Mas(Caja(V(0, .98f, 0), V(.97f, 1.95f, .2f), .01f).Menos(Hueco(ri + .02f, 1f)).Girar(0, 90, 0), Piedra("#6A635A"), .02f, null, .006f); fo.Mas(Caja(V(0, .86f, 0), V(.76f, 1.72f, .09f), .005f).Corte(Hueco(ri + .02f, 1f)).Girar(0, 90, 0), Mat.Madera("#3A2414"), .02f, null, .008f);
        // Jambas, dovelas y enjutas
        for (int l = -1; l <= 1; l += 2) for (int i = 0; i < 4; i++) { float a = i % 2 == 0 ? .135f : .12f, h = yc / 4; Mas(Sillar(V(l * (.5f - .0675f), h * (i + .5f), 0), V(.133f, h - .016f, i % 2 == 0 ? .3f : .27f), .025f, i * 2 + l + 60, .03f), Piedra(Color.Mezcla("#9A938A", "#827B72", R(i, l + 2))), .018f, null, .006f); }
        for (int i = 0; i < 7; i++)
        {
            float a = (i - 3) * 180f / 7; bool clave = i == 3; Color c = clave ? "#B0A89C" : Color.Mezcla("#9C958B", "#857E75", R(i, 9)); float rr = ri + .068f + (clave ? .012f : 0);
            Mas(Silueta(clave ? .33f : .29f, .016f, false, (-.0765f, -.068f), (.0765f, -.068f), (.105f, clave ? .09f : .065f), (-.105f, clave ? .09f : .065f)).Mover(0, rr, 0).Girar(0, 0, -a).Mover(0, yc, 0).Corte(Caja(V(0, 1, 0), V(1, 2, 1), .002f)), Piedra(c), .016f, null, .006f);
        }
        for (int l = -1; l <= 1; l += 2) Mas(Caja(V(l * .37f, 1.77f, 0), V(.255f, .37f, .24f), .02f).Menos(Cilindro(V(0, yc, -1), V(0, yc, 1), .51f, .51f, .001f)), Piedra("#8B847A"), .018f, null, .006f);
        Mas(Sillar(V(0, 1.965f, 0), V(1f, .07f, .3f), .022f, 5, 0), Piedra("#A19A90"), .018f, null, .006f);
        // Tablones
        Forma hoja = Hueco(ri + .012f, 1f); for (int i = 0; i < 5; i++) { float x = (i - 2) * .152f; Color c = Color.Mezcla("#7A4A28", "#965F36", R(i, 21)); Mas(Caja(V(x, .87f, 0), V(.146f, 1.74f, .13f), .014f).Corte(hoja), Mat.Madera(c), .012f, null, .005f); }
        Mat hierro = Mat.Metalico("#4A474A", .55f);
        foreach (float y in new[] { .3f, .82f, 1.34f })
        {
            Mas(Caja(V(0, y, 0), V(.74f, .075f, .16f), .01f), hierro, .012f, null, .005f);
            for (int i = 0; i < 5; i++) for (int l = -1; l <= 1; l += 2) Mas(Elipse(V((i - 2) * .152f, y, l * .08f), V(.021f, .021f, .02f)), Mat.Metalico("#8C8580", .7f), .007f, null, .004f);
        }
        foreach (float y in new[] { .56f, 1.08f, 1.55f }) for (int i = 0; i < 5; i++) { if (y > 1.5f && i % 4 == 0) continue; for (int l = -1; l <= 1; l += 2) Mas(Elipse(V((i - 2) * .152f, y, l * .064f), V(.017f, .017f, .016f)), hierro, .006f, null, .004f); }
        for (int l = -1; l <= 1; l += 2) { Mas(Elipse(V(.2f, 1.08f, l * .07f), V(.045f, .045f, .02f)), Mat.Metalico("#C79A45", .7f), .009f); Mas(Aro(V(.2f, 1.015f, l * .1f), V(0, .25f, 1), .06f, .013f), Mat.Metalico("#D9AC50", .75f), .006f, null, .003f); }
        return m;
    }

    // ---------- Trampas ----------
    static readonly float[] px = { -.33f, -.11f, .11f, .33f }, pz = { -.25f, 0, .25f };
    [Escultura] static Modelo TrampaBase()
    {
        var m = new Modelo("trampa_base") { RadioSombra = .1f }; var p = m.Pieza("Todo"); Costados(p, m.Pieza("Fondo"), "#827B72", "#4E4A45", 33);
        var agu = new List<Forma>(); foreach (float x in px) foreach (float z in pz) agu.Add(Cilindro(V(x, .5f, z), V(x, 1.1f, z), .06f, .06f, .001f));
        // El hueco se ve negro por dentro
        var fo = m.Piezas[1]; fo.Capas[0].F = Sillar(V(0, .475f, 0), V(.945f, .89f, .945f), .05f, 0, 0, true); fo.Capas[0].M = Mat.Mate("#17130F");
        Forma plancha = Caja(V(0, .955f, 0), V(.86f, .066f, .72f), .008f);
        foreach (var a in agu) plancha = plancha.Menos(a, .012f);
        fo.Mas(plancha, Mat.Metalico("#77767A", .5f), .012f, q => Color.Mezcla("#6C6B70", "#8A6A50", Sm(.55f, .8f, Azar.Ruido(q * 9)) * .7f), .012f);
        foreach (float x in px) foreach (float z in pz) p.Mas(Aro(V(x, .987f, z), V3.UnitY, .068f, .016f), Mat.Metalico("#A6A3A5", .6f), .016f, null, .02f);
        // Borde rojo de aviso con esquinas crema
        Forma marco = Caja(V(0, .93f, 0), V(.985f, .14f, .985f), .016f).Menos(Caja(V(0, .95f, 0), V(.84f, .4f, .7f), .01f)); for (int i = 0; i < 4; i++) marco = marco.Menos(Caja(V((i % 2 * 2 - 1) * .47f, .93f, (i / 2 * 2 - 1) * .442f), V(.22f, .5f, .3f), .002f));
        m.Pieza("Marco").Mas(marco, Piedra("#C23A2C"), .014f, null, .005f);
        for (int i = 0; i < 4; i++) { float sx = i % 2 * 2 - 1, sz = i / 2 * 2 - 1; p.Mas(Sillar(V(sx * .426f, .93f, sz * .392f), V(.134f, .146f, .202f), .02f, i, 0), Piedra("#EBDDBE"), .014f, null, .005f); p.Mas(Elipse(V(sx * .428f, .996f, sz * .428f), V(.025f, .008f, .025f)), Mat.Metalico("#55504E"), .006f, null, .003f); }
        return m;
    }
    [Escultura] static Modelo TrampaPinchos()
    {
        var m = new Modelo("trampa_pinchos") { Tolerancia = .005f }; var p = m.Pieza("Todo"); var rojo = new List<Forma>(); var gualda = new List<Forma>(); var punta = new List<Forma>(); var palo = new List<Forma>();
        for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++)
        {
            float x = px[i], z = pz[j], h = 1f - .05f * ((i + j) % 2); palo.Add(Cilindro(V(x, 0, z), V(x, .3f, z), .03f, .03f, .004f));
            for (int k = 0; k < 4; k++) (k % 2 == 0 ? rojo : gualda).Add(Cilindro(V(x, h - .72f + k * .115f, z), V(x, h - .6f + k * .115f, z), .047f, .037f, .008f));
            // Punta de arpón: cono afilado con dos lengüetas
            punta.Add(Fundir(.012f, Capsula(V(x, h - .27f, z), V(x, h - .003f, z), .033f, .003f), Capsula(V(x - .012f, h - .1f, z), V(x - .05f, h - .2f, z), .014f, .004f), Capsula(V(x + .012f, h - .1f, z), V(x + .05f, h - .2f, z), .014f, .004f)));
        }
        p.Mas(Union(palo.ToArray()), Mat.Madera("#A57442"), .014f, null, .012f); p.Mas(Union(rojo.ToArray()), Mat.Tela("#D22F27"), .013f, null, .012f); p.Mas(Union(gualda.ToArray()), Mat.Tela("#F4BE2C"), .013f, null, .012f); p.Mas(Union(punta.ToArray()), Mat.Metalico("#D5D9DE", .8f), .006f);
        return m;
    }
    [Escultura] static Modelo TrampaMolino()
    {
        var m = new Modelo("trampa_molino") { Tolerancia = .005f }; var p = m.Pieza("Todo"); Color cal = "#F3EDE0";
        float Rad(float y) => .405f - .062f * y;
        p.Mas(Torno(V3.Zero, false, (.40f, .1f), (Rad(.1f), .12f), (Rad(1.62f), 1.62f)).Ruido(.006f, 5f), Mat.Mate(cal), .016f, q => Color.Mezcla(cal, "#CDBFA6", Sm(.55f, .85f, Azar.Ruido(q * V(5, 2, 5))) * .5f + Sm(.45f, .15f, q.Y) * .35f), .0045f);
        // Zócalo añil y base de piedras
        p.Mas(Torno(V3.Zero, false, (.41f, .15f), (.41f, .3f), (.392f, .32f)).Ruido(.003f, 6f), Mat.Mate("#3E6FA8"), .012f);
        for (int i = 0; i < 11; i++) { float a = i * MathF.Tau / 11; p.Mas(Caja(V(0, .08f, .375f), V(.225f, .16f + .02f * R(i, 3), .13f), .03f).Girar(0, a * 180 / MathF.PI, 0), Piedra(Color.Mezcla("#9A9084", "#7F766B", R(i, 5))), .016f, null, .006f); }
        // Tejado cónico de tablillas de madera
        p.Mas(new Forma(q => { float r = MathF.Sqrt(q.X * q.X + q.Z * q.Z), t = (2.25f - q.Y) / .66f, a = MathF.Atan2(q.Z, q.X); float f = (t * 5) - MathF.Floor(t * 5); float rr = .375f * MathF.Pow(Math.Max(t, 0), .92f) + .018f * f - .012f * MathF.Pow(MathF.Abs(MathF.Sin(a * 9 + MathF.Floor(t * 5) * 1.57f)), 8) * (t > .15f ? 1 : 0); return -SMin(-(r - rr) * .75f, -(1.585f - q.Y), .015f); }, V(-.4f, 1.58f, -.4f), V(.4f, 2.25f, .4f)), Mat.Madera("#7A4B2C"), .013f, q => Color.Mezcla("#6A3F25", "#96623A", Azar.Celda(MathF.Atan2(q.Z, q.X) * 9 / MathF.PI, (2.25f - q.Y) / .132f)), .005f);
        p.Mas(Capsula(V(0, 2.17f, 0), V(0, 2.235f, 0), .03f, .018f), Mat.Metalico("#C79A45"), .008f);
        p.Mas(Aro(V(0, 1.6f, 0), V3.UnitY, .325f, .028f), Mat.Madera("#5C3A22"), .012f);
        // Eje de las aspas
        p.Mas(Cilindro(V(-.2f, 1.41f, 0), V(-.56f, 1.41f, 0), .055f, .05f, .012f), Mat.Madera("#6B4326"), .01f); p.Mas(Cilindro(V(-.3f, 1.41f, 0), V(-.37f, 1.41f, 0), .095f, .085f, .015f), Mat.Madera("#8A5A33"), .01f); p.Mas(Elipse(V(-.56f, 1.41f, 0), V(.03f, .042f, .042f)), Mat.Metalico("#6A6668"), .008f);
        // Puerta a los dos lados visibles y ventanucos con marco añil
        foreach (float g in new[] { 0f, 180f })
        {
            p.Mas(Union(Caja(V(0, .33f, .37f), V(.25f, .5f, .1f), .012f), Cilindro(V(0, .58f, .32f), V(0, .58f, .42f), .125f, .125f, .012f)).Girar(0, g, 0), Piedra("#A79A88"), .013f);
            p.Mas(Union(Caja(V(0, .33f, .38f), V(.18f, .46f, .1f), .008f), Cilindro(V(0, .58f, .33f), V(0, .58f, .43f), .09f, .09f, .008f)).Relieve(.006f, q => -.006f * MathF.Pow(MathF.Abs(MathF.Cos(q.X * 52)), 10)).Girar(0, g, 0), Mat.Madera("#2F6A9C"), .007f, null, .003f);
            p.Mas(Bola(V(.055f, .4f, .435f), .013f).Girar(0, g, 0), Mat.Metalico("#D9AC50"), .005f);
        }
        foreach (var (g, y) in new[] { (0f, 1.06f), (90f, .8f), (90f, 1.35f), (180f, 1.06f), (-90f, .85f) })
        {
            float r = Rad(y); p.Mas(Caja(V(0, y, r - .02f), V(.15f, .17f, .06f), .012f).Girar(0, g, 0), Mat.Mate("#3E6FA8"), .01f); p.Mas(Caja(V(0, y, r - .012f), V(.09f, .11f, .06f), .008f).Girar(0, g, 0), Mat.Plastico("#1E2430"), .01f);
            p.Mas(Caja(V(0, y - .095f, r - .005f), V(.18f, .025f, .08f), .008f).Girar(0, g, 0), Piedra("#C9BDA8"), .009f);
        }
        return m;
    }
    [Escultura] static Modelo TrampaAspa()
    {
        var m = new Modelo("trampa_aspa") { Tolerancia = .0035f }; var p = m.Pieza("Todo"); const float yc = .185f; Mat mad = Mat.Madera("#8A5A33"), osc = Mat.Madera("#6B4326");
        p.Mas(Union(Cilindro(V(-1.5f, yc, -.04f), V(0, yc, -.04f), .022f, .042f, .01f), Cilindro(V(0, yc, -.04f), V(1.5f, yc, -.04f), .042f, .022f, .01f)), osc, .012f);
        p.Mas(Caja(V(0, yc, -.03f), V(.3f, .2f, .14f), .03f), mad, .014f); p.Mas(Cilindro(V(0, yc, -.115f), V(0, yc, .055f), .07f, .07f, .015f), Mat.Metalico("#5C585A", .55f), .01f);
        for (int l = -1; l <= 1; l += 2)
        {
            int la = l; foreach (float y in new[] { .016f, .354f }) p.Mas(Caja(V(l * .87f, y, -.02f), V(1.24f, .032f, .032f), .008f), mad, .01f);
            for (int i = 0; i < 6; i++) p.Mas(Caja(V(l * (.27f + i * .236f), yc, -.02f), V(.032f, .365f, .03f), .008f), mad, .01f);
            // Lona hinchada por el viento, atada a los listones
            p.Mas(new Forma(q => { float u = q.X * la; float w = MathF.Abs(MathF.Sin((u - .27f) / .236f * MathF.PI)) * .022f * MathF.Sin(Math.Clamp(q.Y / .37f, 0, 1) * MathF.PI); V3 h = V3.Abs(q - V(la * .87f, yc, .012f + w)) - V(.59f, .15f, .011f); return (V3.Max(h, V3.Zero).Length() + Math.Min(MathF.Max(h.X, MathF.Max(h.Y, h.Z)), 0) - .003f) * .85f; }, V(l > 0 ? .27f : -1.47f, .03f, -.01f), V(l > 0 ? 1.47f : -.27f, .34f, .05f)), Mat.Tela("#EFE3C8"), .009f, q => Color.Mezcla("#F2E8D0", "#C9A578", Sm(.6f, .85f, Azar.Ruido(q * 6)) * .6f), .003f);
            p.Mas(Caja(V(l * 1.42f, yc, .02f), V(.07f, .3f, .03f), .008f), Mat.Tela("#C8392B"), .009f);
        }
        return m;
    }

    // ---------- Plaza del menú ----------
    static float Borde(float a) => 6.72f - .5f * (.5f + .5f * MathF.Sin(a * 3 + 1.2f)) * (.5f + .5f * MathF.Sin(a * 5 + .4f)) + .16f * MathF.Sin(a * 11 + 2) * MathF.Sin(a * 4) + .06f * MathF.Sin(a * 23);
    const float Cesped = 5.78f;
    // Distancia a la piedra más cercana del empedrado (2D) y su color
    static (float d, Color c) Empedrado(float x, float z)
    {
        float r = MathF.Sqrt(x * x + z * z), ax = MathF.Abs(x), az = MathF.Abs(z); const float g = .026f, W = .42f;
        static float Red(float a, float b) => new V2(Math.Max(a, 0), Math.Max(b, 0)).Length() + Math.Min(Math.Max(a, b), 0);
        bool aro = r > 1.86f && r < 2.44f;
        float dAro = Math.Max(1.86f - r, r - 2.44f);
        if (!aro && (ax < W || az < W))
        {
            bool enX = az < W; float u = enX ? x : z, v = enX ? z : x; float L = 1f; int fila = v < 0 ? 0 : 1; float uu = u / L + fila * .5f; int k = (int)MathF.Floor(uu); float fu = (uu - k - .5f) * L, fv = v - (fila - .5f) * W;
            float d = Red(MathF.Abs(fu) - L / 2 + g, MathF.Abs(fv) - W / 2 + g); d = Math.Max(d, -dAro + g); return (d, Color.Mezcla("#E0D5BE", "#CDBFA5", R(k, fila, enX ? 1 : 2)));
        }
        float r0, an; bool ter = aro; if (aro) { an = .29f; r0 = 1.86f + MathF.Floor((r - 1.86f) / an) * an; } else { an = r < 1.86f ? .56f : .84f; float b = r < 1.86f ? 1.86f - 3 * an : 2.44f; r0 = b + MathF.Floor((r - b) / an) * an; }
        float rm = r0 + an / 2; int n = Math.Max(4, (int)MathF.Round(rm * MathF.Tau / (ter ? .5f : 1.02f))); if (n % 2 == 1) n++; int ir = (int)MathF.Floor(rm * 10); float t = (MathF.Atan2(z, x) / MathF.Tau + .5f) * n + (ter ? (ir % 2) * .5f : R(ir, 5)); int it = (int)MathF.Floor(t); float ft = (t - it - .5f) * rm * MathF.Tau / n; it = ((it % n) + n) % n;
        float da = Red(MathF.Abs(r - rm) - an / 2 + g, MathF.Abs(ft) - rm * MathF.Tau / n / 2 + g); if (!ter) da = Math.Max(da, W - Math.Min(ax, az) + g);
        Color c = ter ? ((it + ir) % 2 == 0 ? "#CB6A42" : "#B2532F") : Color.Mezcla(Color.Mezcla("#B9B2A6", "#9C9488", R(it, ir, 1)), "#C9BDA2", R(it, ir, 2) * .5f); return (da, c);
    }
    [Escultura] static Modelo MenuIsla()
    {
        var m = new Modelo("menu_isla") { Tolerancia = .02f, RadioSombra = .35f }; var p = m.Pieza("Todo"); const float D = 4.25f;
        // Panza de roca y tierra
        Forma roca = new(q =>
        {
            float a = MathF.Atan2(q.Z, q.X), r = MathF.Sqrt(q.X * q.X + q.Z * q.Z), k = Math.Clamp((q.Y + D) / D, 0, 1), b = Borde(a) - .12f; float ry = b * MathF.Pow(k, .62f);
            V3 s = V(q.X, q.Y * .7f, q.Z); ry += (Azar.Ruido(s * .85f) - .5f) * 1.5f * (1 - .6f * k) + (Azar.Ruido(s * 2.3f + new V3(9)) - .5f) * .55f + .1f * MathF.Abs(MathF.Sin(q.Y * 4.2f + Azar.Ruido(q * .8f) * 4));
            ry += .35f * MathF.Pow(MathF.Abs(MathF.Sin(a * 6 + q.Y * .3f)), 3) * (1 - k);
            ry *= Sm(0, .1f, k + .02f); return MathF.Max((r - ry) * .5f, q.Y + .06f);
        }, V(-7.1f, -4.6f, -7.1f), V(7.1f, -.05f, 7.1f));
        p.Mas(roca, Piedra("#77706A"), .13f, q => { float t = Sm(-1.35f, -.55f, q.Y + (Azar.Ruido(q * 1.3f) - .5f) * .9f); Color ro = Color.Mezcla("#666059", "#918880", Azar.Ruido(V(q.X * .8f, q.Y * 2.6f, q.Z * .8f))); return Color.Mezcla(ro, Color.Mezcla("#7A4E32", "#9A6A44", Azar.Ruido(q * 2.2f)), t); }, .07f);
        // Cama de mortero y piedras del empedrado: cara superior a y = 0
        Tapa(p, Cilindro(V(0, -.3f, 0), V(0, -.045f, 0), Cesped + .1f, Cesped + .1f, .01f)); m.Pieza("Fondo").Mas(Cilindro(V(0, -.3f, 0), V(0, -.035f, 0), Cesped + .1f, Cesped + .1f, .01f), Piedra("#7E766A"), .06f, null, .03f);
        p.Mas(new Forma(q => { float r = MathF.Sqrt(q.X * q.X + q.Z * q.Z); float d = MathF.Max(Empedrado(q.X, q.Z).d, MathF.Max(r - Cesped - .05f, 1.3f - r)) + .02f; d -= .02f; return MathF.Max(MathF.Max(d, MathF.Max(q.Y, -.12f - q.Y)), .35f * ((d + q.Y) * .7071f + .034f)); }, V(-5.9f, -.12f, -5.9f), V(5.9f, 0f, 5.9f)), Piedra("#B0A89C"), .032f, q => Empedrado(q.X, q.Z).c, .014f);
        // Césped con el borde vencido hacia fuera
        Forma hierba = new(q =>
        {
            float a = MathF.Atan2(q.Z, q.X), r = MathF.Sqrt(q.X * q.X + q.Z * q.Z), b = Borde(a) + .1f; float cae = .3f + .3f * Azar.Ruido(V(MathF.Cos(a) * 9, 1, MathF.Sin(a) * 9)) + .12f * MathF.Sin(a * 31);
            float top = .012f + .02f * Azar.Ruido(q * 2.5f) - .16f * Sm(b - .3f, b + .05f, r); float dr = MathF.Max(r - b, Cesped + .05f * MathF.Sin(a * 37) - r), dy = MathF.Max(q.Y - top, -(cae + .0f) - q.Y + .5f * Sm(b - .1f, b - .7f, r) * cae);
            return -SMin(-dr, -dy, .16f) * .7f;
        }, V(-7.1f, -.75f, -7.1f), V(7.1f, .06f, 7.1f));
        p.Mas(hierba, Mat.Mate("#7DB54A"), .07f, q => Color.Mezcla(Color.Mezcla("#5F9438", "#8CC455", Azar.Ruido(q * 1.6f)), "#4C7A30", Sm(-.1f, -.5f, q.Y)), .036f);
        // Matas de hierba y florecillas cerca del borde
        for (int i = 0; i < 18; i++)
        {
            float a = i * MathF.Tau / 18 + R(i, 1) * .16f, r = Borde(a) - .12f - .3f * R(i, 2); V3 c = V(MathF.Cos(a) * r, -.02f, MathF.Sin(a) * r); var h = new List<Forma>(); for (int k = 0; k < 4; k++) { float b = k * 1.57f + R(i, k); h.Add(Capsula(c, c + V(MathF.Cos(b) * .09f, .13f + .08f * R(i, k, 2), MathF.Sin(b) * .09f), .04f, .01f)); }
            p.Mas(Union(h.ToArray()), Mat.Mate(i % 2 == 0 ? "#6FA542" : "#86BC50"),   .018f, null, .016f);
            if (i % 3 == 0) p.Mas(Elipse(c + V(.08f, .14f, .05f), V(.06f, .04f, .06f)), Mat.Mate(i % 2 == 0 ? "#E5533D" : "#F6D34A"), .015f, null, .008f);
        }
        // Raíces que cuelgan
        for (int i = 0; i < 10; i++)
        {
            float a = i * MathF.Tau / 10 + R(i, 7) * .3f, r = Borde(a) - .35f, L = 1.1f + 1.2f * R(i, 8); V3 P(float rr, float y, float da) => V(MathF.Cos(a + da) * rr, y, MathF.Sin(a + da) * rr);
            p.Mas(Tubo((P(r - .3f, -.35f, 0), .09f), (P(r + .12f, -.75f, .02f), .07f), (P(r - .15f, -.6f - L * .5f, .06f * (R(i, 9) * 2 - 1)), .05f), (P(r - .1f, -.6f - L, .1f * (R(i, 10) * 2 - 1)), .015f)), Mat.Madera("#6B4629"), .035f, null, .032f);
        }
        return m;
    }

    [Escultura] static Modelo MenuFuente()
    {
        var m = new Modelo("menu_fuente") { Tolerancia = .01f, RadioSombra = .25f }; var p = m.Pieza("Todo"); var fo = m.Pieza("Fondo"); Color pie = "#E3DCCF", osc = "#C9C0B0"; Func<V3, Color> vet = q => Color.Mezcla(pie, "#B8AD98", Sm(.5f, .85f, Azar.Ruido(q * 3.2f)) * .6f + Sm(.22f, .0f, q.Y) * .35f);
        // Pilón octogonal de lados abombados
        float Oct(V3 q, float ch) { float d = -9; for (int i = 0; i < 4; i++) { float a = i * MathF.PI / 4; d = MathF.Max(d, MathF.Abs(q.X * MathF.Cos(a) + q.Z * MathF.Sin(a))); } return d * (1 - ch) + ch * MathF.Sqrt(q.X * q.X + q.Z * q.Z); }
        Forma Anillo(float re, float ri, float y0, float y1, float red) => new(q => { float o = Oct(q, .35f), d = MathF.Max(o - re, ri - o) + red, h = MathF.Abs(q.Y - (y0 + y1) / 2) - (y1 - y0) / 2 + red; return new V2(Math.Max(d, 0), Math.Max(h, 0)).Length() + Math.Min(Math.Max(d, h), 0) - red; }, V(-re - .06f, y0, -re - .06f), V(re + .06f, y1, re + .06f));
        fo.Mas(Anillo(1.43f, 1.12f, 0, .12f, .03f), Piedra(osc), .025f, vet, .008f); m.Pieza("Vaso").Mas(Anillo(1.36f, 1.17f, .1f, .54f, .02f), Piedra(pie), .025f, vet, .008f); fo.Mas(Anillo(1.43f, 1.12f, .5f, .625f, .045f), Piedra("#EDE7DA"), .022f, vet, .007f);
        // Rosetón y pilastra en los ocho lados
        for (int i = 0; i < 8; i++)
        {
            float g = i * 45f; p.Mas(Aro(V(0, .31f, 1.372f), V3.UnitZ, .1f, .02f).Girar(0, g, 0), Piedra("#D3CABA"), .012f); p.Mas(Elipse(V(0, .31f, 1.37f), V(.055f, .055f, .035f)).Girar(0, g, 0), i % 2 == 0 ? Mat.Metalico("#B98A3E", .6f) : Piedra("#D3CABA"), .012f);
            p.Mas(Caja(V(0, .32f, 1.4f), V(.13f, .42f, .1f), .025f).Girar(0, g + 22.5f, 0), Piedra("#D8D0C1"), .018f);
        }
        // Agua del pilón con ondas
        p.Mas(new Forma(q => { float r = MathF.Sqrt(q.X * q.X + q.Z * q.Z); return MathF.Max(r - 1.2f, MathF.Abs(q.Y - .4f) - .1f - .009f * MathF.Sin(r * 26) * Sm(1.2f, .6f, r)) * .85f; }, V(-1.2f, .29f, -1.2f), V(1.2f, .52f, 1.2f)), new Mat("#4FB8F0", .85f), .025f, q => { float r = MathF.Sqrt(q.X * q.X + q.Z * q.Z); return Color.Mezcla("#3E9FDC", "#A6E2FA", MathF.Pow(.5f + .5f * MathF.Sin(r * 26), 3) * .7f * Sm(1.25f, .5f, r) + .25f * Azar.Ruido(q * 7)); }, .009f);
        // Columna con basa, anillo y hojas; plato superior y remate
        p.Mas(Torno(V3.Zero, true, (.36f, .3f), (.36f, .52f), (.27f, .6f), (.17f, .72f), (.15f, .95f), (.21f, 1.1f), (.235f, 1.2f), (.19f, 1.32f), (.13f, 1.42f), (.16f, 1.55f), (.3f, 1.64f), (.2f, 1.7f)).Relieve(.014f, q => .013f * MathF.Cos(MathF.Atan2(q.Z, q.X) * 10) * Sm(.7f, .85f, q.Y) * Sm(1.4f, 1.3f, q.Y)), Piedra(pie), .016f, vet, .008f);
        p.Mas(Aro(V(0, .66f, 0), V3.UnitY, .235f, .035f), Piedra(osc), .014f); p.Mas(Aro(V(0, 1.42f, 0), V3.UnitY, .13f, .033f), Piedra(osc), .012f);
        p.Mas(Torno(V3.Zero, true, (.12f, 1.58f), (.34f, 1.63f), (.56f, 1.74f), (.66f, 1.86f), (.63f, 1.885f), (.56f, 1.84f), (.4f, 1.78f), (.15f, 1.76f)).Relieve(.02f, q => .016f * MathF.Cos(MathF.Atan2(q.Z, q.X) * 16) * Sm(1.86f, 1.76f, q.Y) * Sm(.2f, .4f, MathF.Sqrt(q.X * q.X + q.Z * q.Z))), Piedra("#EDE7DA"), .018f, vet, .009f);
        p.Mas(Cilindro(V(0, 1.75f, 0), V(0, 1.852f, 0), .585f, .585f, .005f), new Mat("#69C6F4", .85f), .02f, q => Color.Mezcla("#4FB3EC", "#B2E8FC", Azar.Ruido(q * 8)), .008f);
        p.Mas(Torno(V3.Zero, true, (.16f, 1.8f), (.15f, 1.88f), (.07f, 1.95f), (.085f, 2.03f), (.13f, 2.1f), (.1f, 2.18f), (.045f, 2.22f), (.05f, 2.26f)), Piedra(pie), .011f, vet, .004f);
        p.Mas(Elipse(V(0, 2.28f, 0), V(.055f, .05f, .055f)), Mat.Brilla("#A9E4FF"), .01f);
        // Ocho hilos de agua que caen del plato
        for (int i = 0; i < 8; i++) p.Mas(Tubo((V(0, 1.858f, .56f), .03f), (V(0, 1.885f, .66f), .034f), (V(0, 1.72f, .75f), .026f), (V(0, 1.2f, .84f), .021f), (V(0, .49f, .9f), .028f)).Girar(0, i * 45f + 22.5f, 0), new Mat("#A5DEFA", .9f), .012f, null, .009f);
        for (int i = 0; i < 8; i++) p.Mas(Elipse(V(0, .5f, .9f), V(.1f, .022f, .1f)).Girar(0, i * 45f + 22.5f, 0), Mat.Mate("#E8F8FF"), .016f, null, .006f);
        return m;
    }

    // ---------- Cielo ----------
    [Escultura] static IEnumerable<Modelo> Soles()
    {
        foreach (bool gafas in new[] { false, true })
        {
            var m = new Modelo(gafas ? "sunTrue" : "sunFalse") { Tolerancia = .005f }; var p = m.Pieza("Todo");
            // Rayos: llamas curvas y cortas alternadas, en dos tonos
            foreach (int k in new[] { 0, 1 })
            {
                var f = new List<Forma>(); for (int i = 0; i < 8; i++) { float L = k == 0 ? 1.13f : .98f; f.Add((k == 0 ? Silueta(.07f, .025f, true, (-.15f, .6f), (.15f, .6f), (.13f, .82f), (.04f, .98f), (.05f, L), (-.05f, 1.02f), (-.13f, .85f)) : Silueta(.05f, .02f, true, (-.11f, .6f), (.11f, .6f), (.07f, .84f), (0, L), (-.07f, .84f))).Girar(0, 0, -i * 45 - k * 22.5f)); }
                p.Mas(Union(f.ToArray()), Mat.Brilla(k == 0 ? "#FFB52E" : "#FFD85A"), .016f, q => Color.Mezcla(k == 0 ? "#FF9F1C" : "#FFC63A", k == 0 ? "#FFD04A" : "#FFEB92", Sm(.7f, 1.1f, q.Length())), .006f);
            }
            p.Mas(Elipse(V(0, 0, 0), V(.79f, .79f, .07f)), Mat.Brilla("#FFC23A"), .02f);
            p.Mas(Elipse(V(0, 0, -.02f), V(.72f, .72f, .1f)), Mat.Brilla("#FFE36B"), .02f, q => Color.Mezcla("#FFF0A0", "#FFD24A", Sm(.1f, .72f, (q - V(-.18f, .22f, q.Z)).Length())), .004f);
            float Z(float x, float y) => -.02f - .1f * MathF.Sqrt(Math.Max(0, 1 - (x * x + y * y) / .5184f)); V3 S(float x, float y, float e = 0) => V(x, y, Z(x, y) - e);
            // Mofletes, nariz y sonrisa
            p.Mas(Union(Elipse(S(-.42f, -.13f), V(.13f, .095f, .015f)), Elipse(S(.42f, -.13f), V(.13f, .095f, .015f))), Mat.Brilla("#FF9E5E"), .012f);
            p.Mas(Elipse(S(0, -.06f), V(.085f, .07f, .035f)), Mat.Brilla("#FFB84A"), .012f);
            p.Mas(Tubo((S(-.36f, -.24f), .016f), (S(-.2f, -.38f), .032f), (S(0, -.43f), .038f), (S(.2f, -.38f), .032f), (S(.36f, -.24f), .016f)), Mat.Brilla("#C85A1E"), .011f);
            if (!gafas)
            {
                foreach (int l in new[] { -1, 1 }) { p.Mas(Elipse(S(l * .23f, .17f), V(.075f, .115f, .02f)), Mat.Brilla("#7A3A14"), .01f); p.Mas(Elipse(S(l * .23f - .025f, .215f, .018f), V(.026f, .034f, .012f)), Mat.Brilla("#FFFDEB"), .007f); p.Mas(Tubo((S(l * .34f, .35f), .012f), (S(l * .24f, .4f), .022f), (S(l * .13f, .36f), .012f)), Mat.Brilla("#E08A24"), .009f); }
            }
            else
            {
                p = m.Pieza("Gafas");
                foreach (int l in new[] { -1, 1 })
                {
                    p.Mas(Silueta(.05f, .015f, true, (-.23f, .1f), (.2f, .12f), (.2f, -.02f), (.09f, -.15f), (-.1f, -.15f), (-.22f, -.02f)).Mover(-.27f, .17f, -.13f) is var len && l > 0 ? len.Reflejo() : len, Mat.Plastico("#1C1A22"), .011f);
                    p.Mas(Capsula(V(l * .27f - .1f, .1f, -.158f), V(l * .27f - .02f, .2f, -.158f), .014f), Mat.Plastico("#8FA6C8"), .008f);
                }
                p.Mas(Capsula(V(-.1f, .25f, -.13f), V(.1f, .25f, -.13f), .024f), Mat.Plastico("#1C1A22"), .01f);
                p.Mas(Tubo((V(.46f, .25f, -.12f), .022f), (V(.62f, .27f, -.07f), .02f), (V(.72f, .28f, 0), .018f)).Doble(), Mat.Plastico("#1C1A22"), .01f);
            }
            yield return m;
        }
    }
    [Escultura] static Modelo Luna()
    {
        var m = new Modelo("moon") { Tolerancia = .005f }; var p = m.Pieza("Todo");
        Forma luna = Elipse(V3.Zero, V(.64f, .64f, .1f)).Menos(Cilindro(V(.3f, .13f, -1), V(.3f, .13f, 1), .52f, .52f, .002f), .03f).Mover(.06f, 0, 0); p.Mas(luna, Mat.Brilla("#FFF3C4"), .014f, q => Color.Mezcla("#FFF8DA", "#E8CF8E", Sm(.35f, .75f, (q - V(-.1f, .05f, q.Z)).Length()) * .9f), .003f);
        foreach (var (x, y, r) in new[] { (-.38f, .1f, .065f), (-.28f, -.33f, .085f), (-.05f, -.5f, .045f), (-.24f, .4f, .045f), (-.42f, -.12f, .035f) })
        {
            float k = 1 - ((x - .1f) * (x - .1f) + y * y) / .4096f, z = -.1f * MathF.Sqrt(Math.Max(k, .02f)); p.Mas(Elipse(V(x, y, z), V(r, r * .9f, .012f)), Mat.Brilla("#DDBF7C"), .008f); p.Mas(Elipse(V(x + r * .15f, y - r * .15f, z - .004f), V(r * .72f, r * .64f, .012f)), Mat.Brilla("#EBD59A"), .008f);
        }
        return m;
    }
    [Escultura] static IEnumerable<Modelo> Nubes()
    {
        float[] an = { 1.43f, 1.24f, 1.76f, 1.82f }, al = { .91f, .65f, .91f, .8f };
        for (int v = 0; v < 4; v++)
        {
float A = an[v], H = al[v]; var b = new List<Forma>(); int n = 8 + v % 3;
            for (int i = 0; i < n; i++) { float t = i / (n - 1f) * 2 - 1, r = H * (.36f - .1f * t * t) * (.88f + .24f * R(v, i)); b.Add(Elipse(V(t * (A - r * 1.15f), r * .7f, (R(v, i, 3) - .5f) * .3f), V(r * 1.15f, r, MathF.Min(r * 1.2f, .42f)))); }
            float cx = (R(v, 77) - .5f) * .7f; for (int i = 0; i < 5; i++) { float t = (i - 2) / 2f, r = H * (.33f - .1f * t * t) * (.88f + .22f * R(v, i, 5)); b.Add(Bola(V(cx + t * A * .5f, H * (.98f - .42f * t * t) - r, (R(v, i, 6) - .5f) * .22f), r)); }
            for (int i = 0; i < 6; i++) { float t = i / 5f * 2 - 1, r = H * (.17f + .07f * R(v, i, 8)); b.Add(Bola(V(t * A * .56f, H * (.36f + .16f * R(v, i, 9)), (i % 2 * 2 - 1) * .3f), r)); }
            Forma f = Fundir(.08f, b.ToArray()).Recortar(V3.Zero, -V3.UnitY, .06f);
            var m = new Modelo("cloud" + v) { Tolerancia = .016f, RadioSombra = .1f }; m.Pieza("Todo").Mas(f, Mat.Mate("#FFFFFF"), .04f, q => Color.Mezcla("#D6E2F0", "#FFFFFF", Sm(0, .5f, q.Y / H)), .016f); yield return m;
        }
    }
    [Escultura] static Modelo Ola()
    {
        var m = new Modelo("wavecap") { Tolerancia = .008f, RadioSombra = .04f }; var p = m.Pieza("Todo"); var b = new List<Forma>(); for (int i = 0; i < 7; i++) { float t = i / 3f - 1, r = .078f * (1 - .5f * t * t) + .014f * R(i, 4); b.Add(Bola(V(t * .235f, .035f + r * .72f + .035f * (1 - t * t), (R(i, 5) - .5f) * .05f), r)); }
        p.Mas(Fundir(.03f, b.ToArray()).Recortar(V3.Zero, -V3.UnitY, .02f), Mat.Mate("#FFFFFF"), .016f, null, .006f);
        m.Pieza("Agua").Mas(Elipse(V(0, .015f, 0), V(.3f, .035f, .1f)).Recortar(V3.Zero, -V3.UnitY), Mat.Mate("#D6F0FA"), .014f, null, .006f); return m;
    }
    [Escultura] static Modelo Rayo()
    {
        var m = new Modelo("lightning") { Tolerancia = .01f }; var p = m.Pieza("Todo"); V3[] q = { V(.12f, 3.63f, 0), V(-.05f, 3.15f, 0), V(.13f, 2.95f, 0), V(-.12f, 2.25f, 0), V(.09f, 2.05f, 0), V(-.16f, 1.2f, 0), V(.05f, 1.02f, 0), V(-.04f, 0, 0) };
        Forma Z(float k) { var f = new List<Forma>(); for (int i = 0; i < q.Length - 1; i++) f.Add(Capsula(q[i], q[i + 1], k * (.088f - .008f * i), i == 6 ? .004f : k * (.08f - .008f * i))); f.Add(Capsula(q[3], q[3] + V(-.17f, -.4f, 0), k * .045f, .004f)); f.Add(Capsula(q[4], q[4] + V(.12f, -.3f, 0), k * .045f, k * .03f)); f.Add(Capsula(q[4] + V(.12f, -.3f, 0), q[4] + V(.18f, -.75f, 0), k * .03f, .003f)); f.Add(Capsula(q[2], q[2] + V(.15f, -.3f, 0), k * .04f, .003f)); return Union(f.ToArray()); }
        p.Mas(Z(1), Mat.Brilla("#FFE98A"), .016f); p.Mas(Z(.6f).Mover(0, 0, -.05f), Mat.Brilla("#FFFFF4"), .012f); return m;
    }

    // ---------- Tierra ----------
    [Escultura] static IEnumerable<Modelo> Lomas()
    {
        float[] W = { 4.34f, 4.34f, 4.41f }, H = { 1.4f, 1.12f, 1.96f };
        for (int v = 0; v < 3; v++)
        {
            int s = v; float w = W[v], h = H[v]; float sesgo = (v - 1) * .8f;
            float Cresta(float x) { float t = x / w; float u = t - sesgo * .25f * (1 - t * t); return h * MathF.Pow(Math.Max(1 - u * u, 0), .85f) * (1 + .1f * MathF.Sin(x * 1.9f + s * 2)) / 1.1f; }
            float T(float x, float y) { float c = Cresta(x); float yy = y + .06f * MathF.Sin(x * .9f + s), n = h / 7f; float e = yy / n - MathF.Floor(yy / n); float yq = (MathF.Floor(yy / n) + Sm(.0f, .35f, e)) * n; float k = 1 - MathF.Max(y * .45f + yq * .55f, 0) / Math.Max(c, .001f); return .42f * MathF.Pow(Math.Max(k, 0), .6f) - (k < 0 ? -k * .5f : 0); }
            var m = new Modelo("hill" + v) { Tolerancia = .014f, RadioSombra = .25f }; var p = m.Pieza("Todo");
            p.Mas(new Forma(q => MathF.Max((MathF.Abs(q.Z) - T(q.X, q.Y)) * .5f, MathF.Max(-q.Y, (q.Y - Cresta(q.X)) * .6f)), V(-w, 0, -.42f), V(w, h, .42f)), Mat.Mate("#FFFFFF"), .045f, q => { float n = h / 7f, yy = q.Y + .06f * MathF.Sin(q.X * .9f + s), e = yy / n - MathF.Floor(yy / n); return new Color(1, 1, 1).Por(.97f - .2f * Sm(.34f, .12f, e) + .06f * (Azar.Ruido(q * 1.5f) - .5f)); }, .014f);
            // Hileras de matas y arbolillos en los bancales
            for (int i = 0; i < 16; i++) { float x = (i / 15f * 2 - 1) * w * .8f + (R(s, i) - .5f) * .3f, y = Cresta(x) * (.2f + .72f * R(s, i, 2)), r = .06f + .035f * R(s, i, 3), z = T(x, y); foreach (int l in new[] { -1, 1 }) p.Mas(Elipse(V(x, y + r * .5f, l * (z - .01f)), V(r * 1.2f, r, Math.Min(r, .05f))).Ruido(.01f, 14), Mat.Mate(new Color(1, 1, 1).Por(.66f + .1f * R(i, s))), .028f, null, .013f); }
            yield return m;
        }
    }
    [Escultura] static IEnumerable<Modelo> Montanas()
    {
        float[] W = { 3.36f, 2.96f, 4.56f }, H = { 3.68f, 3.2f, 4.96f };
        (float x, float h, float a)[][] pic = { new[] { (-.1f, 1f, 1.02f), (.42f, .66f, 1.15f), (-.6f, .5f, 1.25f) }, new[] { (.12f, 1f, 1f), (-.42f, .72f, 1.1f), (.66f, .4f, 1.2f) }, new[] { (-.22f, .86f, 1.1f), (.2f, 1f, 1.08f), (.62f, .52f, 1.3f), (-.66f, .46f, 1.3f) } };
        for (int v = 0; v < 3; v++)
        {
            int s = v; float w = W[v], h = H[v]; var pk = pic[v];
            float Cresta(float x) { float m = 0; foreach (var (px, ph, pa) in pk) { float d = MathF.Abs(x / w - px); m = MathF.Max(m, h * ph * (1 - pa * d / MathF.Max(ph, .01f) * (1 - .18f * d))); } float b = Sm(1f, .8f, MathF.Abs(x / w)); return MathF.Max(m * b + (Azar.Ruido(V(x * 2.2f, s * 7, 0)) - .5f) * .42f * b + (Azar.Ruido(V(x * 6, s * 3, 1)) - .5f) * .14f * b, 0) * .97f; }
            // Aristas que bajan desde cada pico
            float Lomo(float x, float y) { float r = 0; for (int i = 0; i < pk.Length; i++) { float dx = x - pk[i].x * w, dy = pk[i].h * h - y; if (dy < 0) continue; float a = dx / (dy + .35f); float n = Azar.Ruido(V(a * 4.2f + i * 13, dy * .55f, s)); r = MathF.Max(r, (1 - MathF.Abs(n * 2 - 1)) * MathF.Exp(-a * a * .6f)); } return r; }
            float T(float x, float y) { float c = Cresta(x), k = 1 - MathF.Max(y, 0) / MathF.Max(c, .001f); return k <= 0 ? k * .6f : MathF.Min(.4f, .28f * MathF.Pow(k, .7f) + .17f * Lomo(x, y) * Sm(0, .12f, k) + .04f * (Azar.Ruido(V(x * 3.5f, y * 3.5f, s)) - .5f) * Sm(0, .1f, k) + .01f); }
            var mo = new Modelo("zm_mountain" + v) { Tolerancia = .013f, RadioSombra = .3f }; var p = mo.Pieza("Todo");
            p.Mas(new Forma(q => MathF.Max((MathF.Abs(q.Z) - T(q.X, q.Y)) * .55f, MathF.Max(-q.Y, (q.Y - Cresta(q.X)) * .3f)), V(-w, 0, -.4f), V(w, h, .4f)), Piedra("#74809A"), .05f, q =>
            {
                float l = Lomo(q.X, q.Y); float nv = q.Y / h + .3f * (Azar.Ruido(V(q.X * 1.7f, q.Y * .8f, s + 4)) - .5f) + .22f * (l - .5f); Color ro = Color.Mezcla("#5B6780", "#8D99AE", l * .8f + .2f * Azar.Ruido(q * 3)); ro = Color.Mezcla("#5F7568", ro, Sm(.04f, .22f, q.Y / h + .1f * Azar.Ruido(q * 2)));
                return Color.Mezcla(ro, Color.Mezcla("#D5E3F2", "#FFFFFF", l), Sm(.5f, .54f, nv));
            }, .0105f);
            yield return mo;
        }
    }
    [Escultura] static IEnumerable<Modelo> Mesas()
    {
        float[] W = { 2.96f, 1.44f, 1.84f }, H = { 2.08f, 1.44f, 2.08f }; string[] banda = { "#B4553A", "#D07F55", "#A54A32", "#E3A673", "#C2653F", "#94402C", "#D98B5B" };
        for (int v = 0; v < 3; v++)
        {
            int s = v; float w = W[v], h = H[v];
            float Col(float x) => (1 - MathF.Abs(Azar.Ruido(V(x * 2.6f + s * 9, .5f, s)) * 2 - 1)) * .6f + .4f * Azar.Ruido(V(x * 7.3f, 2, s));
            float Alto(float x) { float a = h * (.965f + .035f * MathF.Sin(x * 2 + s)); if (s == 0) a -= h * .34f * Sm(.35f, .5f, x / w); if (s == 2) a -= h * .3f * Sm(-.25f, -.42f, x / w); return a; }
            float Media(float y) { float k = y / h; return w * (.80f + .2f * MathF.Pow(Math.Max(1 - k / .42f, 0), 1.3f)); }
            float Estr(float y) => .05f * (Sm(-.35f, .1f, MathF.Sin(y * 9.5f / h * 2 + s)) - .5f) + .016f * MathF.Sin(y * 27 + s);
            float D(V3 q)
            {
                float m = Media(q.Y) - .1f + .12f * (Azar.Ruido(V(q.Y * 1.2f, s, q.X > 0 ? 3 : 8)) - .5f) + Estr(q.Y) * 1.5f, k = Math.Max(1 - q.Y / h / .42f, 0); float z = .25f + .12f * MathF.Pow(k, 1.2f) + (Col(q.X) - .5f) * .3f * (1 - .75f * k) + Estr(q.Y); z = MathF.Min(z, .392f);
                float dx = MathF.Abs(q.X) - m, dz = MathF.Abs(q.Z) - z; const float r = .16f; float a = new V2(Math.Max(dx + r, 0), Math.Max(dz + r, 0)).Length() + Math.Min(Math.Max(dx + r, dz + r), 0) - r;
                return MathF.Max(-SMin(-a, -(q.Y - Alto(q.X)) * .8f, .06f), -q.Y) * .7f;
            }
            var mo = new Modelo("zm_mesa" + v) { Tolerancia = .012f, RadioSombra = .3f }; var p = mo.Pieza("Todo");
            p.Mas(new Forma(D, V(-w, 0, -.4f), V(w, h, .4f)), Piedra("#C2653F"), .035f, q =>
            {
                float y = q.Y + .05f * MathF.Sin(q.X * 1.7f + s); float t = y * 4.6f; int i = (int)MathF.Floor(t); Color a = banda[((i % 7) + 7) % 7], b = banda[(((i + 1) % 7) + 7) % 7]; Color c = Color.Mezcla(a, b, Sm(.7f, 1f, t - i)); if (q.Y > Alto(q.X) - .05f) c = "#E8B27C"; return Color.Mezcla(c, "#CC7C50", .75f * Sm(.36f, .08f, q.Y / h)).Por(.82f + .36f * Col(q.X));
            }, .016f);
            p = mo.Pieza("Rocas"); for (int i = 0; i < 7; i++) { float x = (R(s, i, 1) * 2 - 1) * w * .85f, r = .07f + .07f * R(s, i, 2); int l = i % 2 * 2 - 1; p.Mas(Elipse(V(x, r * .5f, -.31f * (i < 5 ? 1 : -1)), V(r * 1.3f, r, .085f)).Ruido(.02f, 9).Recortar(V3.Zero, -V3.UnitY), Piedra(Color.Mezcla("#B4553A", "#D07F55", R(i, s))), .025f, null, .012f); }
            yield return mo;
        }
    }

    // ---------- Plantas ----------
    // Hoja de palmera: nervio arqueado con foliolos en sierra que cuelgan a los lados
    static Forma Palma(float L, float sube, float cae, float an, int dientes) => new(q =>
    {
        float u = Math.Clamp(q.X / L, 0, 1), av = MathF.Abs(q.Z), y = sube * u - cae * u * u * (1 + .35f * u), up = Math.Clamp((q.X - av * .75f) / L, 0, 1); float di = up * dientes - MathF.Floor(up * dientes);
        float w = an * MathF.Pow(MathF.Sin(Math.Clamp(up * .93f + .06f, 0, 1) * MathF.PI), .55f) * (1f - .52f * di * Sm(.02f, .1f, u)); float g = .027f + .012f * Sm(.03f, 0, av) * (1 - u);
        float dy = MathF.Abs(q.Y - y + av * .55f) - g, d1 = av - w, d2 = MathF.Max(q.X - L, -q.X); return MathF.Max(dy * .62f, MathF.Max(d1 * .5f, d2));
    }, V(-.01f, MathF.Min(0, sube - cae * 1.35f) - an * .6f - .03f, -an), V(L, sube * .7f + .04f, an));
    [Escultura] static IEnumerable<Modelo> Palmeras()
    {
        for (int v = 0; v < 3; v++)
        {
            var m = new Modelo("palm" + v) { Tolerancia = .009f, RadioSombra = .2f }; var p = m.Pieza("Todo"); float cx = (v - 1) * .07f + .02f, top = 1.84f + .03f * v; V3 c = V(cx, top, .02f);
            // Tronco con cicatrices de hojas viejas
            p.Mas(Tubo((V(-cx * .7f, 0, 0), .115f), (V(-cx * 1.2f, .3f, 0), .078f), (V(0, 1f, .01f), .064f), (c, .07f)).Relieve(.016f, q => { float t = q.Y * 13; return .015f * (1 - (t - MathF.Floor(t))); }), Mat.Madera("#9A7448"), .017f, q => { float t = q.Y * 13; return Color.Mezcla("#6E4E2E", "#B48A58", t - MathF.Floor(t)); }, .007f);
            p.Mas(Elipse(c + V(0, -.05f, 0), V(.12f, .13f, .12f)).Ruido(.014f, 16f), Mat.Madera("#8A6238"), .022f);
            int n = 9; for (int i = 0; i < n; i++) { float a = i * 360f / n + v * 17 + 12 * R(v, i); bool alta = i % 3 == 0; float L = (alta ? .72f : .92f) * (.95f + .1f * R(v, i, 2)); p.Mas(Palma(L, alta ? .55f : .3f, alta ? .5f : .62f + .12f * R(v, i, 4), .185f, 6).Girar(0, a, 0).Mover(c.X, c.Y + .03f, c.Z), Mat.Mate("#4F9A48"), .019f, q => { float r = new V2(q.X - c.X, q.Z - c.Z).Length(); return Color.Mezcla(alta ? "#4E9A48" : "#3F8440", "#9CC763", Sm(.2f, .9f, r) * .85f); }, .0145f); }
            for (int i = 0; i < 3; i++) { float g = i * 2.1f + v; V3 d = V(MathF.Cos(g) * .12f, -.13f, MathF.Sin(g) * .12f); p.Mas(Union(Elipse(c + d, V(.05f, .08f, .05f)), Elipse(c + d * 1.15f + V(.02f, -.05f, 0), V(.035f, .05f, .035f))).Ruido(.012f, 28f), Mat.Plastico("#D9852E"), .014f, null, .008f); }
            yield return m;
        }
    }
    [Escultura] static IEnumerable<Modelo> Olivos()
    {
        for (int v = 0; v < 3; v++)
        {
            var m = new Modelo("olive" + v) { Tolerancia = .008f, RadioSombra = .16f }; var p = m.Pieza("Todo"); float g = v * 2.1f + .4f;
            // Tronco viejo, retorcido y abierto en dos
            V3 P(float r, float a, float y) => V(MathF.Cos(g + a) * r, y, MathF.Sin(g + a) * r);
            p.Mas(Fundir(.06f, Tubo((P(.05f, 0, 0), .1f), (P(.05f, .7f, .16f), .065f), (P(.09f, 1.6f, .32f), .05f), (P(.17f, 1.9f, .52f), .032f)), Tubo((P(-.04f, 0, 0), .095f), (P(-.05f, .8f, .15f), .06f), (P(-.1f, 1.5f, .33f), .045f), (P(-.16f, 1.8f, .54f), .03f)), Capsula(P(.12f, .4f, 0), P(.03f, .4f, .09f), .035f, .04f)).Ruido(.012f, 11f, 1.6f, .5f, 1.6f).Recortar(V3.Zero, -V3.UnitY), Mat.Madera("#8A7A64"), .014f, Vario("#8A7A64", .25f, 9f), .006f);
            // Copa plateada en varias masas de hoja menuda
            var b = new List<Forma>(); int n = 8; for (int i = 0; i < n; i++) { float a = i * 2.4f + v, r = i == 0 ? 0 : .13f + .1f * R(v, i), q = .15f + .035f * R(v, i, 2); b.Add(Elipse(V(MathF.Cos(a) * r, .55f + .24f * (i == 0 ? .95f : R(v, i, 3)), MathF.Sin(a) * r), V(q, q * .85f, q))); }
            p.Mas(Fundir(.02f, b.ToArray()).Ruido(.037f, 13f).Ruido(.016f, 28f), Mat.Mate("#8E9C62"), .02f, q => Color.Mezcla(Color.Mezcla("#5C6B40", "#8C9A62", Sm(.42f, .75f, q.Y)), "#C0CB9A", Sm(.52f, .8f, Azar.Ruido(q * 13)) * .75f), .008f);
            yield return m;
        }
    }
    [Escultura] static IEnumerable<Modelo> Pinos()
    {
        for (int v = 0; v < 3; v++)
        {
            int s = v; var m = new Modelo("zm_pine" + v) { Tolerancia = .008f, RadioSombra = .16f }; var p = m.Pieza("Todo"); p.Mas(Cilindro(V(0, 0, 0), V(0, .4f, 0), .075f, .055f, .01f).Ruido(.008f, 14f, 1, .4f, 1), Mat.Madera("#6B4A30"), .015f);
            int n = 5; for (int i = 0; i < n; i++)
            {
                float y0 = .2f + i * .298f, hh = .56f - .045f * i, r0 = .41f * (1 - i * .175f); int pic = 9 - i; float gi = R(s, i) * 6;
                float Rama(V3 q, float mas) { float a = MathF.Atan2(q.Z, q.X), r = MathF.Sqrt(q.X * q.X + q.Z * q.Z), l = .5f + .5f * MathF.Cos(a * pic + gi), t = Math.Clamp(1 - (q.Y - y0) / hh, -.2f, 1.3f); float k = Math.Clamp(r / r0, 0, 1.2f); float rr = r0 * (.12f + .88f * MathF.Pow(Math.Max(t, 0), 1.25f)) * (.8f + .2f * l) + mas; float bajo = y0 + .05f * (1 - l) * k + .12f * (1 - k) ; return -SMin(-(r - rr) * .6f, -MathF.Max(bajo - q.Y, (q.Y - y0 - hh - mas) * .7f), .02f); }
                p.Mas(new Forma(q => Rama(q, 0), V(-r0, y0 - .02f, -r0), V(r0, y0 + hh, r0)).Ruido(.01f, 22f), Mat.Mate("#3F7A4C"), .017f, q => Color.Mezcla("#2C5E3C", "#5E9C62", Sm(.35f, 1f, new V2(q.X, q.Z).Length() / r0)), .0115f);
                // Nieve posada en la parte alta de las ramas
                float cor = y0 + hh * (.24f + .1f * R(s, i, 4)); p.Mas(new Forma(q => { float a = MathF.Atan2(q.Z, q.X); float c = cor + .05f * MathF.Sin(a * 4 + gi) + .035f * MathF.Sin(a * 7 + s); return MathF.Max(Rama(q, .014f), (c - q.Y) * .7f); }, V(-r0, cor - .1f, -r0), V(r0, y0 + hh + .02f, r0)), Mat.Mate("#F2F7FC"), .016f, null, .0115f);
            }
            yield return m;
        }
    }
    [Escultura] static IEnumerable<Modelo> Cactus()
    {
        float[] H = { 1.2f, 1.44f, 1.56f };
        for (int v = 0; v < 3; v++)
        {
            float h = H[v]; var m = new Modelo("zm_cactus" + v) { Tolerancia = .005f, RadioSombra = .14f }; var p = m.Pieza("Todo"); float a1 = h * (.34f + .04f * v), a2 = h * (.5f - .05f * v), t1 = h * .72f, t2 = h * .84f;
            float On(float x) => MathF.Pow(MathF.Abs(MathF.Cos(x)), .7f);
            // Surcos a lo largo de cada tramo
            Forma Tr(V3 a, V3 b, float r, float rb) { V3 u = V3.Normalize(b - a), e1 = MathF.Abs(u.Y) > .7f ? V3.UnitX : V3.UnitY; e1 = V3.Normalize(e1 - u * V3.Dot(e1, u)); V3 e2 = V3.Cross(u, e1); return Capsula(a, b, r, rb).Relieve(.02f, q => { V3 w = q - a; return .016f * On(MathF.Atan2(V3.Dot(w, e2), V3.Dot(w, e1)) * 5) - .008f; }); }
            Forma f = Fundir(.05f, Tr(V(0, 0, 0), V(0, h - .115f, 0), .1f, .098f), Tr(V(-.05f, a1, 0), V(-.25f, a1 + .03f, 0), .06f, .062f), Tr(V(-.268f, a1 + .06f, 0), V(-.268f, t1, 0), .066f, .062f), Tr(V(.05f, a2, 0), V(.25f, a2 + .03f, 0), .056f, .06f), Tr(V(.272f, a2 + .06f, 0), V(.272f, t2 - .05f * v, 0), .063f, .058f)).Recortar(V3.Zero, -V3.UnitY);
            Func<V3, float> sur = q => { float x = q.X < -.19f ? q.X + .268f : q.X > .19f ? q.X - .272f : q.X; return On(MathF.Atan2(x, q.Z) * 5 + (0)); };
            p.Mas(f, Mat.Plastico("#5B9A52") with { Brillo = .25f }, .011f, q => Color.Mezcla("#4A8648", "#84BC68", Sm(.1f, 1f, q.Y / h) * .6f + .3f * Azar.Ruido(q * 5)), .005f);
            void Flor(V3 c, Color col) { p.Mas(Union(Enumerable.Range(0, 5).Select(i => Elipse(c + V(MathF.Cos(i * 1.257f) * .03f, .012f, MathF.Sin(i * 1.257f) * .03f), V(.026f, .02f, .026f))).ToArray()), Mat.Mate(col), .008f, null, .004f); p.Mas(Bola(c + V(0, .028f, 0), .016f), Mat.Mate("#FFD84A"), .007f, null, .004f); }
            Flor(V(0, h - .015f, 0) - V(0, .02f, 0), "#E8508A"); Flor(V(-.268f, t1 + .065f, 0), "#F27BA6"); if (v > 0) Flor(V(.272f, t2 - .05f * v + .06f, 0), "#E8508A");
            // Pinchos claros en las aristas
            var es = new List<Forma>(); for (int i = 0; i < 18; i++) { float a = (i * 2 % 10) * .628f + .314f * 0, y = .15f + (h - .32f) * i / 18f; V3 d = V(MathF.Cos(a), 0, MathF.Sin(a)); es.Add(Capsula(d * .1f + V(0, y, 0), d * .118f + V(0, y + .02f, 0), .008f, .003f)); }
            p.Mas(Union(es.ToArray()), Mat.Mate("#F3E8C2"), .007f, null, .006f);
            yield return m;
        }
    }
}
