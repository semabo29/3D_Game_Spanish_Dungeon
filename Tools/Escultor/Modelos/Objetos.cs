using static Forma;
// Premios, trastos, rompibles y decoración de sala
static class Objetos
{
    const float PI = MathF.PI;
    static float Sin(float a) => MathF.Sin(a);
    static float Cos(float a) => MathF.Cos(a);

    // ---------- Ayudas ----------
    // Texto que se lee mirando desde delante (+z)
    static Forma Letrero(string t, float alto, float grosor) => Texto(t, alto, grosor).Girar(0, 180, 0);
    // Lo mismo por delante y por detrás
    static Forma Dos(Forma f) => Union(f, f.Girar(0, 180, 0));
    // A los cuatro lados
    static Forma Cuatro(Forma f) => Union(f, f.Girar(0, 90, 0), f.Girar(0, 180, 0), f.Girar(0, 270, 0));
    // Color con manchas suaves
    static Func<V3, Color> Vetas(Color a, Color b, float frec, float ex = 1, float ey = 1, float ez = 1) => p => Color.Mezcla(a, b, Azar.Ruido(V(p.X * ex + 7.3f, p.Y * ey + 3.1f, p.Z * ez + 5.7f) * frec));
    // Enrolla una forma plana (x,y con grosor en z) alrededor de un cilindro vertical de radio R, mirando a +z
    static Forma Enrollar(Forma f, float R) => f.Deformar(p => { float r = MathF.Sqrt(p.X * p.X + p.Z * p.Z); return V(-MathF.Atan2(p.X, p.Z) * R, p.Y, r - R); },
        V(-R - .02f, f.Min.Y, -R - .02f), V(R + .02f, f.Max.Y, R + .02f), .8f);
    // Placa lisa con un temblor mínimo: evita que al simplificar se queden solo las esquinas (y se borren por estar tapadas)
    static Forma Placa(Forma f, float frec = 16f) => f.Ruido(.003f, frec);
    // Radio de una forma alrededor del eje vertical, a la altura y
    static float Radio(Forma f, float y) { float r = .4f; for (int i = 0; i < 60; i++) r -= f.D(V(r, y, 0)) * .7f; return r; }
    // Quita lo que asoma por encima del plano, solo donde lim(p) < 0
    static Forma Lonja(Forma f, V3 q, V3 n, Func<V3, float> lim, float k) { n = V3.Normalize(n); return f.Menos(Medida(p => Math.Max(-V3.Dot(p - q, n), lim(p)), f.Min - new V3(.1f), f.Max + new V3(.1f)), k); }
    static Forma Medida(Func<V3, float> d, V3 mn, V3 mx) => new(d, mn, mx);
    static V3 Interp(V3 a, V3 b, V3 c, V3 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    static V3 Esfera(int i, int n) { float y = 1 - 2 * (i + .5f) / n, r = MathF.Sqrt(1 - y * y), a = i * 2.39996f; return V(r * Cos(a), y, r * Sin(a)); }

    // ---------- Premios ----------
    [Escultura] static Modelo Bocadillo()
    {
        var m = new Modelo("bocadillo") { Tolerancia = .0026f, RadioSombra = .1f }; var t = m.Pieza("Todo");
        Color corteza = "#C47B32", clara = "#EBC384", miga = "#F6E6BE";
        float Tajo(V3 p) { float d = 9f; for (int i = 0; i < 4; i++) { float cx = -.27f + i * .18f, u = (p.X - cx) - p.Z * .55f; d = MathF.Min(d, MathF.Abs(u) + Math.Max(0, MathF.Abs(p.Z) - .1f) * 1.4f); } return d; }
        Forma bar = Fundir(.06f, Capsula(V(-.28f, 0, 0), V(.28f, 0, 0), .2f, .2f).Escalar(1, .8f, 1.06f), Elipse(V(0, 0, 0), V(.48f, .13f, .17f)));
        Forma arriba = bar.Mover(0, .2f, 0).Recortar(V(0, .215f, 0), V(0, -1, 0), .02f).Relieve(.02f, p => { float s = Tajo(p); return p.Y > .25f ? .012f * MathF.Exp(-s * s * 900) - .010f * MathF.Exp(-(s - .045f) * (s - .045f) * 3000) : 0; });
        t.Mas(arriba, new Mat(corteza, .35f), .012f, p => { float s = Tajo(p); return Color.Mezcla(Color.Mezcla(corteza, "#A05A20", Math.Clamp((p.Y - .28f) * 5f, 0, .6f)), clara, p.Y > .25f ? MathF.Exp(-s * s * 700) : Math.Clamp((.25f - p.Y) * 9f, 0, .7f)); });
        t.Mas(bar.Escalar(1, .9f, 1).Mover(0, .142f, 0).Recortar(V(0, .125f, 0), V(0, 1, 0), .02f), new Mat("#D08A3E", .3f), .013f);
        t.Mas(bar.Inflar(-.03f).Mover(0, .17f, 0).Corte(Caja(V(0, .17f, 0), V(1, .10f, .5f), .01f)), Mat.Mate(miga), .014f);
        // Lechuga rizada y calamares a la romana
        t.Mas(Medida(p => { float b = bar.D(V(p.X, 0, p.Z)), u = p.X * 40 + p.Z * 23; float y = .147f + .013f * Sin(u) * Math.Clamp(1 + b * 14, 0, 1); return Math.Max(MathF.Abs(p.Y - y) - .009f, b - .012f - .014f * Sin(u * .7f + 1)) * .7f; }, V(-.52f, .11f, -.26f), V(.52f, .18f, .26f)), new Mat("#6FA53A", .3f), .0085f, null, .004f);
        for (int i = 0; i < 12; i++)
        {
            float l = i % 2 == 0 ? 1 : -1, x = -.385f + i * .07f, z = l * (.165f + .01f * (i % 3)) * (MathF.Abs(x) > .33f ? .62f : 1);
            t.Mas(Aro(V(0, 0, 0), V(0, 1, 0), .056f, .026f).Escalar(1.1f, 1, 1).Ruido(.004f, 35f).Girar(l * 14, i * 37, 0).Mover(x, .19f + .006f * (i % 2), z), new Mat("#E2A03C", .3f), .0085f, Vetas("#E9AE4C", "#C67E28", 12), .0048f);
        }
        return m;
    }

    // Churro: tubo de sección estriada por una curva plana (normal N)
    static Forma Churro(float r, V3 N, params V3[] pts)
    {
        var l = new List<V3>(); for (int i = 0; i < pts.Length - 1; i++) for (int k = 0; k < 6; k++) l.Add(Interp(pts[Math.Max(i - 1, 0)], pts[i], pts[i + 1], pts[Math.Min(i + 2, pts.Length - 1)], k / 6f)); l.Add(pts[^1]);
        V3[] q = l.ToArray(); N = V3.Normalize(N);
        return new(p =>
        {
            float best = 1e9f; V3 w = default, tt = default;
            for (int i = 0; i < q.Length - 1; i++) { V3 e = q[i + 1] - q[i]; float h = Math.Clamp(V3.Dot(p - q[i], e) / e.LengthSquared(), 0, 1); V3 v = p - q[i] - e * h; float d = v.LengthSquared(); if (d < best) { best = d; w = v; tt = e; } }
            float a = MathF.Atan2(V3.Dot(w, N), V3.Dot(w, V3.Normalize(V3.Cross(tt, N)))); return (MathF.Sqrt(best) - r * (1 + .17f * Cos(a * 6))) * .85f;
        }, q.Aggregate(V3.Min) - new V3(r * 1.2f), q.Aggregate(V3.Max) + new V3(r * 1.2f));
    }

    [Escultura] static Modelo Churros()
    {
        var m = new Modelo("churros") { Tolerancia = .0026f, RadioSombra = .12f }; var t = m.Pieza("Todo"); V3 c = V(-.05f, 0, 0);
        Mat loza = new("#F6F3EA", .75f), azul = new("#2C62A6", .7f);
        Forma taza = Torno(c, true, (.12f, 0), (.15f, .012f), (.155f, .035f), (.2f, .1f), (.232f, .2f), (.235f, .3f), (.24f, .37f)).Menos(Torno(c, true, (.06f, .05f), (.17f, .1f), (.205f, .2f), (.212f, .3f), (.216f, .4f)), .012f);
        t.Mas(Union(taza, Tubo((V(.16f, .31f, 0), .024f), (V(.27f, .31f, 0), .024f), (V(.3f, .22f, 0), .023f), (V(.23f, .12f, 0), .022f), (V(.13f, .12f, 0), .024f))), loza, .011f);
        t.Mas(Torno(c, false, (.02f, .195f), (.2385f, .195f), (.2405f, .25f), (.02f, .25f)), azul, .011f); t.Mas(Aro(V(-.05f, .365f, 0), V(0, 1, 0), .229f, .013f), azul, .008f);
        t.Mas(Cilindro(V(-.05f, .2f, 0), V(-.05f, .325f, 0), .2f, .213f, .01f).Relieve(.012f, p => p.Y > .3f ? .006f * Sin((p - c).Length() * 60) : 0), new Mat("#3A1B0D", .85f), .012f);
        Func<V3, Color> dorado = p => Color.Mezcla(Color.Mezcla("#D98F38", "#B96E22", Azar.Ruido(p * 14)), "#FFF6E0", Math.Clamp((Azar.Ruido(p * 22) - .6f) * 3f, 0, .8f));
        Mat masa = new("#D9963F", .15f);
        t.Mas(Churro(.04f, V(-.2f, .1f, 1), V(-.13f, .22f, .02f), V(-.2f, .5f, .03f), V(-.255f, .72f, .04f), V(-.2f, .87f, .05f), V(-.1f, .84f, .06f), V(-.07f, .66f, .06f), V(-.1f, .45f, .05f), V(-.1f, .22f, .04f)), masa, .009f, dorado, .0046f);
        t.Mas(Churro(.043f, V(0, 0, 1), V(-.02f, .22f, -.06f), V(.05f, .55f, -.1f), V(.07f, .9f, -.15f)), masa, .009f, dorado, .0046f);
        t.Mas(Churro(.043f, V(0, 0, 1), V(.02f, .22f, .05f), V(.13f, .5f, .1f), V(.26f, .74f, .15f)), masa, .009f, dorado, .0046f);
        return m;
    }

    // Tela plisada de abanico en el plano x,y, abierta hacia +y desde el origen
    static Forma Plisado(float r0, float r1, float A, int n, float amp, float g, float puntilla = 0) { float pen = amp * 2 * n / (A * r1), inc = MathF.Sqrt(1 + pen * pen); return new(p =>
    {
        float r = MathF.Sqrt(p.X * p.X + p.Y * p.Y), a = MathF.Atan2(p.X, p.Y), u = (a / A * .5f + .5f) * n, f = u - MathF.Floor(u);
        float z = amp * (MathF.Abs(f * 2 - 1) * 2 - 1) * r / r1, R1 = r1 + puntilla * (MathF.Abs(Sin(PI * u)) - .5f);
        return Math.Max((MathF.Abs(p.Z - z) - g * .5f) / inc, Math.Max(Math.Max(r - R1, r0 - r), (MathF.Abs(a) - A) * r));
    }, V(-r1 * Sin(A) - .02f, r0 * Cos(A) - .02f, -amp - g), V(r1 * Sin(A) + .02f, r1 + puntilla + .01f, amp + g)); }

    static void Abanico(Pieza t, Func<Forma, Forma> T, float R, float gr, int n, Color tela, Color orla, Color palo, Color punto, float res, float tol)
    {
        float A = 48.5f * PI / 180;
        t.Mas(T(Plisado(R * .484f, R * .932f, A, n, gr * .45f, gr * .5f)), new Mat(tela, .2f, 0, Patron.Tela), res, p => Color.Mezcla(tela, tela.Por(.72f), Azar.Ruido(p * (9 / R)) * .8f), tol * .95f);
        t.Mas(T(Plisado(R * .93f, R * .985f, A, n, gr * .45f, gr * .8f, R * .03f)), new Mat(orla, .3f, 0, Patron.Tela), res, null, tol);
        t.Mas(T(Plisado(R * .455f, R * .485f, A, n, gr * .45f, gr * .8f)), new Mat(orla, .3f), res, null, tol);
        var d = new List<Forma>(); foreach (var (r, k, tam) in new[] { (.57f, 4, .034f), (.7f, 5, .04f), (.84f, 6, .046f) }) for (int i = 0; i < k; i++) { float a = A * 1.76f * ((i + .5f) / k - .5f); d.Add(Cilindro(V(Sin(a) * r * R, Cos(a) * r * R, -.1f), V(Sin(a) * r * R, Cos(a) * r * R, .1f), tam * R)); }
        t.Mas(T(Plisado(R * .47f, R * .94f, A, n, gr * .45f, gr * .74f).Corte(Union(d.ToArray()), .001f)), new Mat(punto, .15f, 0, Patron.Tela), res, null, tol);
        var v = new List<Forma>(); int nv = n / 2 + 1; for (int i = 0; i < nv; i++) { float a = -A + 2 * A * i / (nv - 1); bool guarda = i == 0 || i == nv - 1; v.Add(Capsula(V(0, 0, 0), V(0, R * (guarda ? .95f : .5f), 0), R * .02f, R * (guarda ? .026f : .03f)).Escalar(1, 1, gr * .4f / (R * .03f) * (guarda ? 1.9f : 1)).Girar(0, 0, -a * 180 / PI).Mover(0, 0, guarda ? 0 : gr * .25f * (i % 2 == 0 ? 1 : -1))); }
        t.Mas(T(Union(v.ToArray())), new Mat(palo, .45f, 0, Patron.Madera), res, null, tol * 1.3f);
        t.Mas(T(Cilindro(V(0, 0, -gr * .95f), V(0, 0, gr * .95f), R * .036f, R * .036f, gr * .2f)), Mat.Metalico("#E8C04A"), res * .8f, null, tol);
    }

    [Escultura] static Modelo Abanico()
    {
        var m = new Modelo("abanico") { RadioSombra = .06f }; var t = m.Pieza("Todo");
        Abanico(t, f => f.Mover(0, .045f, 0), .72f, .032f, 14, "#C8202E", "#F2C75A", "#4A2817", "#FFF4E2", .0068f, .0036f);
        // Borlita
        t.Mas(Tubo((V(0, .04f, .03f), .006f), (V(.07f, .09f, .05f), .006f), (V(.13f, .06f, .045f), .006f)), Mat.Tela("#F2C75A"), .005f);
        t.Mas(Fundir(.01f, Bola(V(.13f, .06f, .045f), .015f), Capsula(V(.133f, .045f, .045f), V(.137f, .02f, .045f), .012f, .018f)), Mat.Tela("#C8202E"), .006f);
        return m;
    }

    static Forma Cojin(float a, float b, float H, float mas) => new(p =>
    {
        float v0 = Math.Clamp(p.Z / b, -1, 1), u0 = Math.Clamp(p.X / a, -1, 1), ae = a * (1 - .05f * (1 - v0 * v0)), be = b * (1 - .09f * (1 - u0 * u0)), u = MathF.Abs(p.X) / ae, v = MathF.Abs(p.Z) / be;
        float h = .012f + H * MathF.Pow(Math.Max(0, 1 - MathF.Pow(u, 2.6f)), .55f) * MathF.Pow(Math.Max(0, 1 - MathF.Pow(v, 2.6f)), .55f); h -= .035f * MathF.Exp(-(p.X * p.X * 30 + p.Z * p.Z * 40)) * (p.Y > 0 ? 1 : 0);
        h += .006f * Sin(MathF.Atan2(p.Z, p.X) * 14) * Math.Clamp((u * u + v * v - .5f) * 1.6f, 0, 1) * Math.Clamp((1.02f - Math.Max(u, v)) * 5, 0, 1);
        return Math.Max((MathF.Abs(p.Y) - h) * .55f, Math.Max((u - 1) * ae, (v - 1) * be)) - mas;
    }, V(-a - mas, -H - .03f, -b - mas), V(a + mas, H + .03f, b + mas));

    [Escultura] static Modelo Almohada()
    {
        var m = new Modelo("almohada") { Tolerancia = .0028f, RadioSombra = .14f }; var t = m.Pieza("Todo"); Forma c = Cojin(.46f, .26f, .19f, 0).Mover(0, .2f, 0);
        t.Mas(c, Mat.Tela("#EEF3FA"), .012f, null, .0016f);
        var fr = new List<Forma>(); for (int i = 0; i < 7; i++) fr.Add(Caja(V(-.36f + i * .12f, .2f, 0), V(.042f, .5f, .6f), .002f));
        t.Mas(Cojin(.46f, .26f, .19f, .006f).Mover(0, .2f, 0).Corte(Union(fr.ToArray()), .001f), Mat.Tela("#6E9BD8"), .009f, null, .0027f);
        var bor = new List<(V3, float)>(); foreach (var (x, z) in new[] { (-1f, -1f), (-.5f, -.93f), (0, -.91f), (.5f, -.93f), (1, -1), (.965f, -.5f), (.95f, 0), (.965f, .5f), (1, 1), (.5f, .93f), (0, .91f), (-.5f, .93f), (-1, 1), (-.965f, .5f), (-.95f, 0), (-.965f, -.5f), (-1, -1) }) bor.Add((V(x * .46f, .2f, z * .26f), .013f));
        t.Mas(Tubo(bor.ToArray()), Mat.Tela("#FFFFFF"), .009f);
        // Gorro de dormir, por supuesto
        t.Mas(Fundir(.06f, Bola(V(-.02f, .4f, 0), .108f), Bola(V(0, .47f, 0), .088f), Capsula(V(.01f, .49f, 0), V(.09f, .535f, .02f), .07f, .048f), Capsula(V(.09f, .535f, .02f), V(.19f, .5f, .06f), .046f, .032f), Capsula(V(.19f, .5f, .06f), V(.25f, .41f, .1f), .031f, .022f)), Mat.Tela("#D99A2B"), .0105f, p => MathF.Sin(p.X * 62 + p.Y * 20) > .35f ? "#F3DFAE" : "#D99A2B");
        t.Mas(Aro(V(-.02f, .395f, 0), V(-.05f, 1, 0), .108f, .03f), Mat.Tela("#F7EBCB"), .01f);
        t.Mas(Bola(V(.255f, .395f, .105f), .042f).Ruido(.006f, 40f), Mat.Tela("#FBF7EE"), .01f);
        return m;
    }

    [Escultura] static Modelo Jamon()
    {
        var m = new Modelo("jamon") { Tolerancia = .0026f }; var t = m.Pieza("Todo"); Mat mad = Mat.Madera("#9A6436"), hie = Mat.Metalico("#A9ADB2");
        Forma pata = Fundir(.12f, Elipse(V(.2f, .37f, 0), V(.29f, .2f, .175f)), Elipse(V(-.03f, .43f, 0), V(.2f, .125f, .105f)), Capsula(V(-.12f, .47f, 0), V(-.36f, .57f, 0), .068f, .046f), Elipse(V(-.4f, .585f, 0), V(.055f, .056f, .052f))).Ruido(.006f, 9f);
        V3 n = V(.1f, 1, .3f), q = V(.16f, .475f, .02f);
        t.Mas(Lonja(pata, q, n, p => -.1f - p.X, .02f), new Mat("#A3602C", .5f, 0, Patron.Cuero), .012f, p => Color.Mezcla(Color.Mezcla("#B06A30", "#7C4119", Azar.Ruido(p * 9)), "#E0B878", Math.Clamp((-p.X - .12f) * 5, 0, .75f)));
        t.Mas(pata.Inflar(-.01f).Recortar(q + V3.Normalize(n) * .004f, n, .003f).Recortar(V(-.095f, 0, 0), V(-1, 0, 0), .02f), new Mat("#F4DDB4", .5f), .01f);
        t.Mas(pata.Inflar(-.036f).Recortar(q + V3.Normalize(n) * .008f, n, .003f).Recortar(V(-.06f, 0, 0), V(-1, 0, 0), .03f), new Mat("#A92A2E", .55f), .01f, p => Color.Mezcla(Color.Mezcla("#B2282E", "#86191F", Azar.Ruido(p * 13)), "#F0BFA6", Math.Clamp((MathF.Abs(Sin(p.X * 34 + p.Z * 22 + 4 * Azar.Ruido(p * 8))) - .9f) * 8, 0, .7f)));
        t.Mas(Capsula(V(-.43f, .6f, 0), V(-.5f, .66f, 0), .05f, .035f).Escalar(1, 1, 1.05f).Menos(Caja(V(-.53f, .67f, 0), V(.12f, .1f, .012f), .004f), .01f), new Mat("#1E1613", .55f), .008f);
        // Jamonero
        t.Mas(Caja(V(0, .03f, 0), V(1.02f, .06f, .4f), .02f), mad, .014f, Vetas("#A9713F", "#84512A", 5, 1, 1, 7)); t.Mas(Cuatro4(.44f, .15f, .02f), new Mat("#2A2420", .3f), .012f);
        t.Mas(Union(Caja(V(-.36f, .27f, 0), V(.07f, .46f, .12f), .016f), Caja(V(-.36f, .1f, 0), V(.13f, .1f, .17f), .02f)), mad, .012f, Vetas("#A9713F", "#84512A", 5, 5, 1, 5));
        t.Mas(Union(Aro(V(-.35f, .565f, 0), V(1, -.4f, 0), .064f, .013f), Capsula(V(-.35f, .565f, .06f), V(-.35f, .565f, .15f), .011f), Capsula(V(-.35f, .53f, .15f), V(-.35f, .6f, .15f), .011f), Cilindro(V(-.355f, .47f, 0), V(-.35f, .51f, 0), .02f)), hie, .007f);
        t.Mas(Fundir(.03f, Caja(V(.24f, .1f, 0), V(.14f, .1f, .24f), .02f), Caja(V(.24f, .16f, 0), V(.09f, .12f, .15f), .02f)), mad, .013f, Vetas("#A9713F", "#84512A", 5, 5, 1, 1));
        // Cuchillo jamonero
        t.Mas(Silueta(.006f, .002f, false, (-.2f, -.012f), (.17f, -.012f), (.2f, .003f), (.17f, .014f), (-.2f, .014f)).Girar(90, 0, 0).Mover(-.02f, .066f, .155f), Mat.Metalico("#D5DADF", .9f), .006f);
        t.Mas(Capsula(V(-.22f, .072f, .155f), V(-.33f, .072f, .155f), .017f, .02f).Escalar(1, 1, 1), new Mat("#231A16", .5f), .007f);
        return m;
    }
    static Forma Cuatro4(float x, float z, float r) => Union(Cilindro(V(x, -.0f, z), V(x, .03f, z), r), Cilindro(V(-x, 0, z), V(-x, .03f, z), r), Cilindro(V(x, 0, -z), V(x, .03f, -z), r), Cilindro(V(-x, 0, -z), V(-x, .03f, -z), r));

    [Escultura] static Modelo JamonBellota()
    {
        var m = new Modelo("jamon_bellota") { Tolerancia = .0026f }; var t = m.Pieza("Todo");
        Forma pata = Fundir(.14f, Elipse(V(.0f, -.36f, 0), V(.265f, .32f, .215f)), Elipse(V(.01f, -.05f, 0), V(.15f, .24f, .13f)), Capsula(V(.01f, .05f, 0), V(-.01f, .38f, 0), .08f, .052f), Elipse(V(-.01f, .42f, 0), V(.062f, .06f, .058f))).Ruido(.006f, 8f);
        V3 n = V(.0f, .18f, 1), q = V(0, -.34f, .125f);
        t.Mas(Lonja(pata, q, n, p => p.Y - .0f, .02f), new Mat("#8E4E22", .55f, 0, Patron.Cuero), .013f, p => Color.Mezcla(Color.Mezcla("#9C5826", "#5F2E12", Azar.Ruido(p * 7)), "#D9AE6C", Math.Clamp((p.Y - .02f) * 3f, 0, .7f)));
        t.Mas(pata.Inflar(-.01f).Recortar(q + V3.Normalize(n) * .004f, n, .003f).Recortar(V(0, -.005f, 0), V(0, 1, 0), .02f), new Mat("#F6E2BC", .5f), .011f);
        t.Mas(pata.Inflar(-.042f).Recortar(q + V3.Normalize(n) * .009f, n, .003f).Recortar(V(0, -.045f, 0), V(0, 1, 0), .03f), new Mat("#A0252A", .6f), .011f, p => Color.Mezcla(Color.Mezcla("#B3282E", "#7E151B", Azar.Ruido(p * 10)), "#F0BFA6", Math.Clamp((MathF.Abs(Sin(p.Y * 30 + p.X * 24 + 4 * Azar.Ruido(p * 7))) - .9f) * 8, 0, .7f)));
        // Pezuña negra, cuerda y vitola dorada
        t.Mas(Capsula(V(-.012f, .46f, 0), V(-.03f, .54f, .0f), .05f, .036f).Menos(Caja(V(-.03f, .56f, 0), V(.012f, .1f, .2f), .004f), .012f), new Mat("#15100E", .6f), .008f);
        t.Mas(Union(Aro(V(-.006f, .345f, 0), V(.1f, 1, 0), Radio(pata, .345f) + .004f, .013f), Aro(V(-.004f, .322f, 0), V(-.08f, 1, .1f), Radio(pata, .322f) + .004f, .013f), Tubo((V(.05f, .34f, .0f), .011f), (V(.09f, .46f, 0), .011f), (V(.05f, .6f, 0), .011f), (V(.0f, .665f, 0), .011f), (V(-.07f, .6f, 0), .011f), (V(-.11f, .46f, 0), .011f), (V(-.055f, .34f, 0), .011f))), Mat.Tela("#DDBB66"), .007f);
        t.Mas(Cilindro(V(.006f, .13f, 0), V(-.0f, .215f, 0), Radio(pata, .13f) + .012f, Radio(pata, .215f) + .012f, .006f).Relieve(.004f, p => MathF.Abs(p.Y - .172f) > .03f ? .004f : 0), Mat.Metalico("#F0C24A", .75f), .009f);
        // Bellota de adorno con su hoja
        t.Mas(Elipse(V(.0f, .165f, Radio(pata, .165f) + .012f), V(.025f, .033f, .025f)), new Mat("#A8702E", .7f), .006f); t.Mas(Elipse(V(.0f, .185f, Radio(pata, .165f) + .012f), V(.031f, .017f, .031f)).Ruido(.003f, 90), Mat.Madera("#5E3A1C"), .006f);
        return m;
    }

    // ---------- Trastos ----------
    [Escultura] static Modelo Lata()
    {
        var m = new Modelo("trasto_lata") { Tolerancia = .0016f, RadioSombra = .05f }; var t = m.Pieza("Todo"); const float R = .082f;
        t.Mas(Torno(V(0, 0, 0), false, (.05f, .012f), (.058f, 0), (.066f, .004f), (.08f, .032f), (R, .045f), (R, .275f), (.079f, .29f), (.066f, .315f), (.064f, .32f)), new Mat("#C71F2D", .75f, .35f), .0065f);
        t.Mas(Torno(V(0, 0, 0), false, (.05f, .09f), (R + .003f, .09f), (R + .003f, .2f), (.05f, .2f)), new Mat("#F4C52E", .7f, .3f), .0065f);
        t.Mas(Enrollar(Texto("OLE", .062f, .0115f).Escalar(1.2f, 1, .8f), R + .003f).Mover(0, .145f, 0), new Mat("#B3141F", .5f), .004f); t.Mas(Enrollar(Texto("OLE", .062f, .0115f).Escalar(1.2f, 1, .8f), R + .003f).Girar(0, 180, 0).Mover(0, .145f, 0), new Mat("#B3141F", .5f), .004f);
        t.Mas(Union(Aro(V(0, .32f, 0), V(0, 1, 0), .063f, .006f), Cilindro(V(0, .3f, 0), V(0, .314f, 0), .063f), Elipse(V(0, .3175f, .006f), V(.018f, .006f, .028f)).Menos(Cilindro(V(0, .3f, .016f), V(0, .33f, .016f), .008f)), Aro(V(0, .012f, 0), V(0, 1, 0), .055f, .006f)), Mat.Metalico("#D2D6DB", .85f), .0045f, null, .0028f);
        t.Mas(Elipse(V(0, .315f, -.034f), V(.02f, .0025f, .016f)), new Mat("#1A1410", .2f), .004f);
        return m;
    }

    // Balón clásico de 12 pentágonos y 20 hexágonos, con costuras hundidas
    [Escultura] static Modelo Balon()
    {
        var m = new Modelo("trasto_balon") { Tolerancia = .0021f, RadioSombra = .03f }; var t = m.Pieza("Todo"); float g = 1.618034f; var pe = new List<V3>(); var he = new List<V3>();
        foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f }) { pe.Add(V(0, a, b * g)); pe.Add(V(a, b * g, 0)); pe.Add(V(b * g, 0, a)); he.Add(V(a / g, 0, b * g)); he.Add(V(0, b * g, a / g)); he.Add(V(b * g, a / g, 0)); foreach (float c in new[] { -1f, 1f }) he.Add(V(a, b, c)); }
        V3[] P = pe.Select(v => V3.Normalize(v) / 2.32744f * 2.29f).ToArray(), H = he.Select(v => V3.Normalize(v) / 2.26728f * 2.29f).ToArray();
        (float p, float h, float h2) Cara(V3 p) { V3 n = V3.Normalize(p + new V3(1e-6f)); float x = -9, y = -9, z = -9; foreach (V3 v in P) x = Math.Max(x, V3.Dot(n, v)); foreach (V3 v in H) { float d = V3.Dot(n, v); if (d > y) { z = y; y = d; } else if (d > z) z = d; } return (x, y, z); }
        float Costura(V3 p) { var c = Cara(p); float s = Math.Min(MathF.Abs(c.p - c.h), Math.Max(c.p, c.h) - Math.Max(Math.Min(c.p, c.h), c.p > c.h ? c.h : c.h2)); return -.0055f * MathF.Exp(-s * s * 2200); }
        Forma bola = Bola(V(0, 0, 0), .178f).Relieve(.006f, Costura);
        t.Mas(bola, Mat.Cuero("#EFE6D2"), .0085f, p => Color.Mezcla("#F1E9D6", "#CDB995", Math.Clamp((Azar.Ruido(p * 14) - .45f) * 1.2f, 0, .6f)), .0026f);
        t.Mas(Bola(V(0, 0, 0), .1808f).Corte(Medida(p => { var c = Cara(p); return (c.h - c.p) * .17f + .0022f; }, new V3(-.18f), new V3(.18f)), .002f), Mat.Cuero("#40261A"), .0075f);
        return m;
    }

    [Escultura] static Modelo Botella()
    {
        var m = new Modelo("trasto_botella") { Tolerancia = .0015f, RadioSombra = .05f }; var t = m.Pieza("Todo");
        t.Mas(Torno(V(0, 0, 0), true, (.04f, .012f), (.056f, 0), (.064f, .012f), (.065f, .06f), (.065f, .2f), (.062f, .24f), (.036f, .3f), (.0235f, .335f), (.022f, .4f), (.0265f, .405f), (.0265f, .418f), (.02f, .422f)), new Mat("#1F6B36", .95f), .006f, p => Color.Mezcla("#17552A", "#3C9A50", Math.Clamp((p.Y - .1f) * 2.4f, 0, 1)));
        t.Mas(Torno(V(0, 0, 0), false, (.03f, .075f), (.0678f, .075f), (.0678f, .195f), (.03f, .195f)), Mat.Mate("#F1E3BF"), .006f); t.Mas(Torno(V(0, 0, 0), false, (.03f, .083f), (.0702f, .083f), (.0702f, .1f), (.03f, .1f)), Mat.Mate("#A8202C"), .006f);
        t.Mas(Enrollar(Texto("VINO", .036f, .009f), .068f).Mover(0, .15f, 0), Mat.Mate("#7A1520"), .003f); t.Mas(Enrollar(Texto("VINO", .036f, .009f), .068f).Girar(0, 180, 0).Mover(0, .15f, 0), Mat.Mate("#7A1520"), .003f);
        t.Mas(Torno(V(0, 0, 0), false, (.02f, .33f), (.0265f, .33f), (.0245f, .398f), (.02f, .398f)), Mat.Metalico("#C9A03A", .6f), .005f); t.Mas(Cilindro(V(0, .41f, 0), V(0, .442f, 0), .018f, .0195f, .004f), Mat.Madera("#C99B62"), .005f);
        return m;
    }

    [Escultura] static Modelo Sandia()
    {
        var m = new Modelo("trasto_sandia") { Tolerancia = .0024f, RadioSombra = .08f }; var t = m.Pieza("Todo"); Forma e = Elipse(V(0, 0, 0), V(.215f, .178f, .272f));
        t.Mas(e, new Mat("#7DB648", .6f), .013f, Vetas("#8CC152", "#5E9C3A", 9));
        Forma raya(float mas) => Medida(p => { float a = MathF.Atan2(p.Y / .178f, p.X / .215f), z = p.Z / .272f, r = MathF.Sqrt(Math.Max(0, 1 - z * z)); float w = a * 9 / (2 * PI) + .13f * Sin(z * 13) + .05f * Sin(z * 24 + 2); float f = MathF.Abs(w - MathF.Round(w)); return Math.Max((f - .19f - mas + .05f * Sin(z * 26 + 1)) * .13f * (r + .15f), .0f + (MathF.Abs(z) - .97f) * .1f); }, new V3(-.3f), new V3(.3f));
        t.Mas(e.Inflar(.005f).Corte(raya(.0f), .0015f), new Mat("#1F5A2A", .6f), .009f, null, .0042f);
        t.Mas(Tubo((V(0, 0, -.262f), .014f), (V(0, .015f, -.285f), .010f), (V(.018f, .035f, -.298f), .009f)), Mat.Madera("#7C6A3A"), .006f); t.Mas(Elipse(V(0, 0, .268f), V(.014f, .012f, .008f)), Mat.Madera("#8A7A48"), .005f);
        return m;
    }

    [Escultura] static Modelo AbanicoTirado()
    {
        var m = new Modelo("trasto_abanico") { RadioSombra = .04f }; var t = m.Pieza("Todo");
        Abanico(t, f => f.Girar(90, 0, 0).Mover(0, .018f, -.13f), .245f, .019f, 9, "#C8202E", "#F2C021", "#5C3B22", "#FFD84A", .0036f, .002f); return m;
    }

    // ---------- Rompibles ----------
    [Escultura] static IEnumerable<Modelo> Macetas()
    {
        var flores = new (Color a, Color b)[] { ("#D81E2C", "#F0483C"), ("#EE5C96", "#FFA3C6"), ("#F3EEEA", "#FFFFFF") };
        for (int v = 0; v < 3; v++)
        {
            var m = new Modelo("maceta" + v) { Tolerancia = .0034f, RadioSombra = .16f }; var t = m.Pieza("Todo"); V3 o = V(0, 0, 0); float gi = v * 1.3f;
            Forma tiesto = Torno(o, false, (.15f, 0), (.165f, .008f), (.222f, .3f), (.212f, .315f), (.25f, .32f), (.258f, .332f), (.262f, .4f), (.252f, .41f), (.225f, .41f), (.215f, .37f)).Ruido(.003f, 14f);
            t.Mas(tiesto, Mat.Piedra("#C0603A"), .0125f, p => Color.Mezcla(Color.Mezcla("#C96A40", "#A84D2A", Azar.Ruido(p * 7)), "#E3B595", Math.Clamp((Azar.Ruido(p * 5 + V(v * 9, 0, 0)) - .62f) * 2.2f + Math.Clamp((.05f - p.Y) * 5, 0, .3f), 0, .55f)));
            if (v == 1) t.Mas(Torno(o, false, (.1f, .13f), (.1965f, .13f), (.2105f, .21f), (.1f, .21f)), new Mat("#F2EADB", .35f), .012f);
            if (v == 2) t.Mas(Torno(o, false, (.1f, .345f), (.267f, .345f), (.2685f, .385f), (.1f, .385f)).Menos(Cilindro(V(0, .3f, 0), V(0, .5f, 0), .24f)), new Mat("#2F66A8", .4f), .012f);
            if (v == 1) for (int i = 0; i < 9; i++) t.Mas(Bola(o, .024f).Escalar(1, 1, .3f).Mover(0, .17f, .203f).Girar(0, i * 40, 0), new Mat("#2F66A8", .4f), .006f, null, .003f);
            t.Mas(Cilindro(V(0, .3f, 0), V(0, .375f, 0), .222f), Mat.Piedra("#3E281A"), .016f);
            // Mata, hojas redondas y cabezas de flor
            t.Mas(Elipse(V(0, .53f, 0), V(.185f, .17f, .185f)).Ruido(.035f, 13f), new Mat("#2A5E27", .25f), .02f, Vetas("#245423", "#3C7A30", 9), .006f);
            var hojas = new List<Forma>[] { new(), new() };
            for (int i = 0; i < 22; i++)
            {
                V3 d = Esfera(i, 25); d = V(d.X * Cos(gi) - d.Z * Sin(gi), d.Y, d.X * Sin(gi) + d.Z * Cos(gi)); if (d.Y < -.62f) continue; float az = Azar.Celda(i, v, 5), r = .06f + .018f * az; V3 c = V(0, .52f, 0) + d * V(.205f, .19f, .205f) * (.95f + .12f * az); if (c.Y < .43f) c.Y = .43f + .02f * az;
                V3 n = V3.Normalize(d * .8f + V(0, .65f, 0) + V(az - .5f, 0, Azar.Celda(i, v, 9) - .5f) * .7f);
                // hoja: casquete cóncavo con borde ondulado
                V3 u = V3.Normalize(V3.Cross(n, V(.3f, .1f, 1))), w = V3.Cross(n, u); hojas[i % 2].Add(Medida(p => { V3 q = p - c; float y = V3.Dot(q, n), a = V3.Dot(q, u), b = V3.Dot(q, w), l = MathF.Sqrt(a * a + b * b), an = MathF.Atan2(b, a); float R = r * (1 + .07f * Cos(an * 7) - .45f * MathF.Exp(-(PI - MathF.Abs(an)) * (PI - MathF.Abs(an)) * 9)); return Math.Max(MathF.Abs(y - l * l * 3.2f + .004f) - .0085f, l - R) * .75f; }, c - new V3(r + .02f), c + new V3(r + .02f)));
            }
            t.Mas(Union(hojas[0].ToArray()), new Mat("#4E9A3E", .35f), .0085f, null, .0072f); t.Mas(Union(hojas[1].ToArray()), new Mat("#397F33", .35f), .0085f, null, .0072f);
            var cab = new List<Forma>(); var tal = new List<Forma>();
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2 * PI / 6 + gi, R = i == 6 ? .02f : .155f + .035f * Azar.Celda(i, v, 2), y = i == 6 ? .83f : .68f + .11f * Azar.Celda(i, v, 3), r = .07f + .012f * Azar.Celda(i, v, 4); V3 c = V(Cos(a) * R, y, Sin(a) * R);
                tal.Add(Capsula(V(Cos(a) * R * .4f, .5f, Sin(a) * R * .4f), c, .009f)); int np = 13; V3[] fl = Enumerable.Range(0, np).Select(k => Esfera(k, np)).ToArray();
                cab.Add(Elipse(c, V(r, r * .8f, r)).Relieve(.02f, p => { V3 q = V3.Normalize(p - c); float b = -1; foreach (V3 f in fl) b = Math.Max(b, V3.Dot(q, f)); return (b - .88f) * .15f; }));
            }
            t.Mas(Union(tal.ToArray()), new Mat("#5C9A45", .3f), .007f); var (ca, cb) = flores[v];
            t.Mas(Union(cab.ToArray()), new Mat(ca, .25f), .0095f, p => Color.Mezcla(ca, cb, Azar.Ruido(p * 9)), .0085f);
            yield return m;
        }
    }

    [Escultura] static Modelo Botijo()
    {
        var m = new Modelo("botijo") { Tolerancia = .003f }; var t = m.Pieza("Todo"); V3 o = V(0, 0, 0);
        Forma cuerpo = Fundir(.05f, Torno(o, true, (.17f, 0), (.185f, .012f), (.18f, .05f), (.25f, .14f), (.31f, .27f), (.305f, .4f), (.225f, .52f), (.12f, .585f), (.06f, .61f)),
            Capsula(V(.17f, .49f, 0), V(.38f, .7f, 0), .062f, .032f), Capsula(V(-.16f, .5f, 0), V(-.26f, .67f, 0), .065f, .06f), Cilindro(V(-.258f, .655f, 0), V(-.282f, .705f, 0), .075f, .088f, .012f),
            Tubo((V(-.14f, .56f, 0), .036f), (V(-.115f, .76f, 0), .034f), (V(.0f, .87f, 0), .036f), (V(.12f, .77f, 0), .034f), (V(.15f, .53f, 0), .038f)));
        cuerpo = cuerpo.Menos(Capsula(V(-.24f, .61f, 0), V(-.3f, .76f, 0), .045f, .06f), .01f).Menos(Capsula(V(.33f, .65f, 0), V(.43f, .75f, 0), .013f, .016f), .006f).Relieve(.006f, p => p.Y > .1f && p.Y < .5f && MathF.Abs(p.Y - .33f) > .11f ? .0022f * Sin(p.Y * 95) : 0);
        t.Mas(cuerpo, Mat.Piedra("#E9D3B0"), .013f, p => { float hum = Math.Clamp((.3f - p.Y + .14f * (Azar.Ruido(p * 6) - .5f)) * 4f, 0, 1); return Color.Mezcla(Color.Mezcla("#F0DFC2", "#DDBF94", Azar.Ruido(p * 5)), "#B98A5E", hum * .65f); });
        // Bandas de almagre
        t.Mas(Torno(o, true, (.2f, .32f), (.319f, .322f), (.321f, .345f), (.3185f, .37f), (.2f, .372f)), Mat.Piedra("#A2482A"), .012f); t.Mas(Torno(o, false, (.2f, .4f), (.3125f, .4f), (.307f, .42f), (.2f, .418f)), Mat.Piedra("#A2482A"), .01f);
        var ond = new List<(V3, float)>(); for (int i = 0; i <= 32; i++) { float a = i * PI / 16, y = .24f + (i % 2 == 0 ? .03f : -.02f), r = .35f; for (int k = 0; k < 40; k++) r -= cuerpo.D(V(Cos(a) * r, y, Sin(a) * r)) * .8f; ond.Add((V(Cos(a) * r, y, Sin(a) * r), .0105f)); }
        t.Mas(Tubo(ond.ToArray()), Mat.Piedra("#A2482A"), .009f, null, .0045f);
        return m;
    }

    static Forma Hoja(float largo, float ancho, float g = .008f) => new(p => { float u = Math.Clamp(p.Z / largo, 0, 1), w = ancho * MathF.Pow(Math.Max(0, Sin(PI * MathF.Pow(u, .8f))), .8f) + .002f; float y = p.Y - .25f * ancho * Sin(u * PI) + MathF.Abs(p.X) * -.35f; return Math.Max(Math.Max(MathF.Abs(y) - g * .5f, MathF.Abs(p.X) - w), Math.Max(-p.Z, p.Z - largo)) * .7f; }, V(-ancho - .01f, -ancho, -.005f), V(ancho + .01f, ancho, largo + .005f));

    [Escultura] static Modelo CajaNaranjas()
    {
        var m = new Modelo("caja_naranjas") { Tolerancia = .0036f, RadioSombra = .13f }; var t = m.Pieza("Todo"); Func<V3, Color> vx = Vetas("#D3A266", "#AF7A42", 6, 1, 6, 6), vz = Vetas("#D3A266", "#AF7A42", 6, 6, 6, 1);
        float[] ys = { .085f, .245f, .385f }, hs = { .13f, .12f, .09f }; var lx = new List<Forma>(); var lz = new List<Forma>();
        for (int i = 0; i < 3; i++) { lx.Add(Dos(Caja(V(0, ys[i], .3f), V(.76f, hs[i], .026f), .007f).Girar(0, i == 1 ? .8f : -.5f, 0))); lz.Add(Dos(Caja(V(.37f, ys[i], 0), V(.026f, hs[i], .59f), .007f))); }
        t.Mas(Union(lx.ToArray()), Mat.Madera("#C4935A"), .011f, vx); t.Mas(Union(lz.ToArray()), Mat.Madera("#C4935A"), .011f, vz);
        t.Mas(Union(Caja(V(.335f, .22f, .265f), V(.05f, .44f, .05f), .01f), Caja(V(-.335f, .22f, .265f), V(.05f, .44f, .05f), .01f), Caja(V(.335f, .22f, -.265f), V(.05f, .44f, .05f), .01f), Caja(V(-.335f, .22f, -.265f), V(.05f, .44f, .05f), .01f)), Mat.Madera("#97663A"), .013f);
        t.Mas(Caja(V(0, .16f, 0), V(.68f, .3f, .53f), .01f), Mat.Madera("#4A2C18"), .03f);
        t.Mas(Dos(Letrero("NARANJAS", .072f, .013f).Mover(0, .245f, .315f)), Mat.Mate("#2F6B34"), .0055f, null, .005f);
        // Naranjas en montón
        var na = new List<Forma>(); var no = new List<V3>(); foreach (var (x, y, z) in new[] { (-.255f, .385f, -.17f), (-.085f, .38f, -.18f), (.09f, .39f, -.17f), (.26f, .38f, -.175f), (-.26f, .38f, .0f), (.265f, .385f, .005f), (-.25f, .39f, .175f), (-.08f, .38f, .18f), (.095f, .385f, .175f), (.26f, .39f, .17f), (-.13f, .46f, -.02f), (.04f, .475f, .03f), (.14f, .44f, -.07f) }) { na.Add(Bola(V(x, y, z), .088f)); no.Add(V(x, y, z)); }
        t.Mas(Union(na.ToArray()), new Mat("#F28A1C", .5f), .013f, Vetas("#F79A2A", "#E36F0E", 3), .008f); int k = 0;
        foreach (V3 c in no) if (k++ % 3 != 1) t.Mas(Elipse(c + V(.02f, .085f, .015f * (k % 3 - 1)), V(.012f, .008f, .012f)), new Mat("#4C7A2C", .2f), .006f, null, .004f);
        t.Mas(Union(Hoja(.12f, .035f).Girar(-15, 50, 0).Mover(.05f, .565f, .03f), Hoja(.11f, .034f).Girar(10, 200, 0).Mover(.04f, .562f, .02f), Hoja(.11f, .034f).Girar(-5, -60, 10).Mover(-.12f, .545f, -.02f), Hoja(.1f, .03f).Girar(5, 120, 0).Mover(.27f, .47f, .16f)), new Mat("#3F8A35", .45f), .007f);
        return m;
    }

    [Escultura] static Modelo Naranja()
    {
        var m = new Modelo("naranja") { Tolerancia = .0022f, RadioSombra = .05f }; var t = m.Pieza("Todo"); Forma b = Elipse(V(0, -.012f, 0), V(.135f, .128f, .135f)).Menos(Bola(V(0, .165f, 0), .055f), .03f);
        t.Mas(b.Ruido(.0015f, 60f), new Mat("#F28A1C", .5f), .009f, p => Color.Mezcla(Color.Mezcla("#F79A2A", "#E8760F", Azar.Ruido(p * 12)), "#C6B030", Math.Clamp((p.Y - .085f) * 14, 0, .55f)));
        t.Mas(Union(Capsula(V(0, .09f, 0), V(.006f, .14f, .004f), .009f, .007f), Cilindro(V(0, .1f, 0), V(0, .112f, 0), .024f, .018f, .004f)), Mat.Madera("#5E7A34"), .005f); t.Mas(Union(Hoja(.12f, .036f, .007f).Girar(-12, 55, 0).Mover(0, .118f, 0), Hoja(.08f, .025f, .007f).Girar(-20, 215, 0).Mover(0, .115f, 0)), new Mat("#3F8A35", .5f), .005f);
        return m;
    }

    // ---------- Hacienda, salida y jefes ----------
    [Escultura] static Modelo Sello()
    {
        var m = new Modelo("sello") { Tolerancia = .003f }; var t = m.Pieza("Todo"); V3 o = V(0, 0, 0);
        t.Mas(Caja(V(0, .055f, 0), V(.7f, .11f, .7f), .022f), new Mat("#B81D2C", .3f), .016f); t.Mas(Caja(V(0, .012f, 0), V(.62f, .024f, .62f), .006f), new Mat("#6E0C18", .7f), .014f);
        t.Mas(Fundir(.03f, Caja(V(0, .19f, 0), V(.64f, .18f, .64f), .03f), Caja(V(0, .285f, 0), V(.5f, .05f, .5f), .022f)), new Mat("#7A4A24", .55f, 0, Patron.Madera), .015f, Vetas("#8A5529", "#5E3517", 4, 1, 5, 5));
        t.Mas(Torno(o, true, (.17f, .29f), (.165f, .32f), (.1f, .345f), (.066f, .4f), (.056f, .47f), (.066f, .54f), (.12f, .59f), (.155f, .66f), (.15f, .73f), (.1f, .785f), (.04f, .8f)), new Mat("#9C6431", .65f, 0, Patron.Madera), .012f, Vetas("#AF7339", "#7C4A20", 5, 4, 1, 4));
        t.Mas(Union(Aro(V(0, .325f, 0), V(0, 1, 0), .155f, .016f), Aro(V(0, .575f, 0), V(0, 1, 0), .105f, .014f), Torno(o, true, (.06f, .79f), (.062f, .805f), (.045f, .825f), (.02f, .84f))), Mat.Metalico("#E6B93E", .8f), .009f);
        Forma placa = Caja(V(0, .19f, .322f), V(.58f, .12f, .014f), .006f); t.Mas(Cuatro(placa), Mat.Metalico("#E6B93E", .7f), .011f);
        t.Mas(Cuatro(Letrero("HACIENDA", .07f, .014f).Mover(0, .19f, .331f)), Mat.Mate("#4A1210"), .0055f, null, .0045f);
        return m;
    }

    [Escultura] static Modelo Flecha()
    {
        var m = new Modelo("exit_arrow") { Tolerancia = .0024f, RadioSombra = .05f }; var t = m.Pieza("Todo"); (float, float)[] f = { (-.145f, .615f), (.145f, .615f), (.145f, .32f), (.3f, .32f), (0, .02f), (-.3f, .32f), (-.145f, .32f) };
        Forma fl = Silueta(.1f, .012f, false, f); t.Mas(Placa(fl.Inflar(-.008f), 30f), new Mat("#12934A", .5f), .0095f, null, .0009f);
        var b = new List<Forma>(); for (int i = 0; i < f.Length; i++) { var (x, y) = f[i]; var (u, w) = f[(i + 1) % f.Length]; b.Add(Capsula(V(x, y, 0), V(u, w, 0), .024f)); }
        t.Mas(Fundir(.01f, b.ToArray()).Escalar(1, 1, 2.4f), Mat.Brilla("#4DFF86"), .01f);
        // Flecha de oro en relieve por las dos caras
        (float, float)[] g = { (-.07f, .55f), (.07f, .55f), (.07f, .26f), (.165f, .26f), (0, .095f), (-.165f, .26f), (-.07f, .26f) };
        t.Mas(Silueta(.13f, .016f, false, g), Mat.Metalico("#F5C945", .85f), .009f); return m;
    }

    [Escultura] static Modelo BolaNieve()
    {
        var m = new Modelo("boss_bola_nieve") { Tolerancia = .0055f, RadioSombra = .16f }; var t = m.Pieza("Todo"); V3 o = V(0, 0, 0);
        Forma nieve = Bola(o, .468f).Ruido(.03f, 5f).Ruido(.009f, 19f); t.Mas(nieve, new Mat("#F2F6FB", .3f, 0, Patron.Piedra), .022f, p => Color.Mezcla("#FBFDFF", "#BFD3EA", Math.Clamp((.485f - p.Length()) * 13, 0, .9f)));
        for (int i = 0; i < 7; i++) { V3 d = Esfera(i * 3 + 1, 22); t.Mas(Elipse(o, V(.07f, .05f, .06f) * (.7f + .6f * Azar.Celda(i, 3))).Ruido(.012f, 18f).Girar(i * 40, i * 70, 0).Mover(d * .455f), Mat.Piedra(i % 2 == 0 ? "#6C6A68" : "#8A7C6C"), .013f); }
        var ra = new List<Forma>(); for (int i = 0; i < 5; i++) { V3 d = Esfera(i * 4 + 2, 21), s = V3.Normalize(V3.Cross(d, V(.2f, 1, .4f))); V3 a = d * .4f - s * .1f, b = d * .5f + s * .08f, c = d * .53f + s * .2f; ra.Add(Capsula(a, b, .019f, .014f)); ra.Add(Capsula(b, c, .014f, .008f)); ra.Add(Capsula(b, b + d * .05f - s * .02f + V3.Cross(d, s) * .07f, .01f, .006f)); }
        t.Mas(Union(ra.ToArray()), Mat.Madera("#5A3A22"), .009f, null, .004f);
        t.Mas(Union(Hoja(.13f, .035f).Girar(-50, 30, 0).Mover(.2f, .4f, .12f), Hoja(.12f, .03f).Girar(20, 160, 30).Mover(-.35f, .25f, .22f)), new Mat("#2F6B3A", .3f), .009f); return m;
    }

    [Escultura] static Modelo Estrellita()
    {
        var m = new Modelo("boss_estrellita") { Tolerancia = .0014f }; var p5 = new (float, float)[10]; for (int i = 0; i < 10; i++) { float a = i * PI / 5, r = i % 2 == 0 ? .094f : .044f; p5[i] = (Sin(a) * r, Cos(a) * r - .004f); }
        Forma pl = Silueta(.2f, .012f, false, p5);
        m.Pieza("Todo").Mas(Medida(p => { float d = pl.D(V(p.X, p.Y, 0)), h = Math.Clamp(-d * .75f + .006f, 0, .03f); return Math.Max(d, MathF.Abs(p.Z) - h) * .75f; }, V(-.095f, -.095f, -.032f), V(.095f, .095f, .032f)), Mat.Brilla("#FFD640"), .005f, p => Color.Mezcla("#FFB01E", "#FFF3A0", MathF.Abs(p.Z) * 34)); return m;
    }

    [Escultura] static Modelo Trozo()
    {
        var m = new Modelo("trozo") { Tolerancia = .034f, RadioSombra = .05f }; Forma f = Caja(V(0, 0, 0), V(1, 1, 1), .05f);
        foreach (V3 n in new[] { V(1, 1, .7f), V(-1, .8f, 1), V(1, -.7f, -1), V(-.8f, -1, .6f), V(-1, 1, -.7f), V(.9f, -.9f, 1), V(.2f, 1, -.9f) }) { V3 u = V3.Normalize(n); f = f.Recortar(u * (.56f + .06f * Azar.Celda(n.X * 9, n.Y * 9, n.Z * 9)), u, .05f); }
        m.Pieza("Todo").Mas(f.Ruido(.035f, 2.6f), Mat.Mate("#FFFFFF"), .06f); return m;
    }

    // ---------- Decoración de sala ----------
    [Escultura] static Modelo PuestoLoteria()
    {
        var m = new Modelo("puesto_loteria") { Tolerancia = .0045f }; var t = m.Pieza("Todo"); Color verde = "#1E6B40"; Mat pin = new(verde, .4f), osc = new("#14492C", .4f), oro = Mat.Metalico("#E9BE48", .7f), crema = new("#F3E6C6", .3f);
        t.Mas(Caja(V(0, .03f, 0), V(1.08f, .06f, 1.06f), .015f), Mat.Piedra("#8B8780"), .025f, Vetas("#99958D", "#77736C", 5));
        t.Mas(Caja(V(0, .1f, -.05f), V(.9f, .1f, .84f), .02f), osc, .02f);
        Forma hueco = Caja(V(0, .82f, .4f), V(.68f, .42f, .24f), .02f);
        t.Mas(Caja(V(0, .62f, -.06f), V(.84f, 1.08f, .78f), .035f).Menos(hueco, .01f).Menos(Cuarteron(0, .33f, .6f, .3f).Mover(0, 0, .33f), .01f).Menos(Union(Cuarteron(0, .33f, .52f, .3f).Mover(0, 0, .42f).Girar(0, 90, 0), Cuarteron(0, .33f, .52f, .3f).Mover(0, 0, .42f).Girar(0, -90, 0)).Mover(0, 0, -.06f), .01f), pin, .014f, p => Color.Mezcla(verde, "#2C8452", Azar.Ruido(p * 3) * .5f));
        // Interior cálido, cristales laterales y décimos colgados
        t.Mas(Placa(Caja(V(0, .82f, .295f), V(.7f, .44f, .02f), .004f)), Mat.Madera("#8A5A30"), .013f, null, .0012f);
        t.Mas(Placa(Union(Caja(V(.418f, .84f, -.06f), V(.03f, .34f, .46f), .004f), Caja(V(-.418f, .84f, -.06f), V(.03f, .34f, .46f), .004f))), new Mat("#8FC0D4", .95f), .012f, null, .0012f);
        foreach (float s in new[] { 1f, -1f }) t.Mas(Marco(.46f, .34f, .03f).Girar(0, 90, 0).Mover(s * .425f, .84f, -.06f), crema, .012f);
        t.Mas(Marco(.68f, .42f, .036f).Mover(0, .82f, .335f), crema, .012f);
        Color[] cs = { "#F7E9C8", "#F4B9C0", "#BFE0F0", "#F8E07A", "#CDE8B5" };
        for (int f = 0; f < 3; f++) { t.Mas(Capsula(V(-.32f, .975f - f * .125f, .32f), V(.32f, .975f - f * .125f, .32f), .004f), Mat.Tela("#4A3420"), .004f); for (int i = 0; i < 5; i++) { float x = -.25f + i * .125f, y = .93f - f * .125f; t.Mas(Caja(V(0, 0, 0), V(.1f, .072f, .01f), .003f).Girar(6, 0, (i * 7 + f * 3) % 5 - 2).Mover(x, y, .326f), Mat.Mate(cs[(i + f * 2) % 5]), .007f); t.Mas(Caja(V(x, y + .012f, .333f), V(.07f, .016f, .006f), .002f), Mat.Mate(i % 2 == 0 ? "#B3202C" : "#1F4F92"), .005f); } }
        // Mostrador con bombo pequeño y toldo a rayas
        t.Mas(Caja(V(0, .58f, .4f), V(.88f, .045f, .24f), .014f), new Mat("#9C6431", .55f, 0, Patron.Madera), .014f, Vetas("#AF7339", "#7C4A20", 5, 1, 5, 5));
        t.Mas(Union(Bola(V(.24f, .7f, .42f), .075f).Relieve(.004f, p => Sin(MathF.Atan2(p.Y - .7f, p.Z - .42f) * 8) > .6f ? .004f : 0), Capsula(V(.14f, .7f, .42f), V(.34f, .7f, .42f), .008f), Capsula(V(.15f, .6f, .42f), V(.15f, .7f, .42f), .009f), Capsula(V(.33f, .6f, .42f), V(.33f, .7f, .42f), .009f)), oro, .0075f, null, .0022f);
        Forma toldo(float g) => Medida(p => { float u = (p.Z - .3f) / .24f, y = 1.13f - u * .12f - (u > .97f ? 0 : 0), b = .012f * MathF.Abs(Sin(p.X * PI / .11f)); float lona = MathF.Abs(p.Y - y) * .9f - .01f - g, vol = Math.Max(MathF.Abs(p.Z - .535f) - .01f - g, Math.Max(p.Y - 1.015f, .955f - b - g - p.Y + .012f)); return Math.Max(Math.Min(Math.Max(lona, p.Z - .54f), vol), Math.Max(MathF.Abs(p.X) - .44f - g, .3f - p.Z)); }, V(-.45f, .93f, .28f), V(.45f, 1.16f, .56f));
        t.Mas(toldo(0), Mat.Tela("#F3E8CF"), .011f); var ry = new List<Forma>(); for (int i = -2; i <= 2; i++) ry.Add(Caja(V(i * .22f * .8f, 1.05f, .4f), V(.088f, .5f, .5f), .002f));
        t.Mas(toldo(.005f).Corte(Union(ry.ToArray()), .001f), Mat.Tela("#B3202C"), .011f);
        // Cornisa, tejadillo y rótulo
        t.Mas(Fundir(.02f, Caja(V(0, 1.18f, -.06f), V(.94f, .06f, .88f), .02f), Caja(V(0, 1.215f, -.06f), V(.86f, .05f, .8f), .02f)), crema, .016f);
        t.Mas(Medida(p => { float k = Math.Clamp((p.Y - 1.22f) / .13f, 0, 1), w = .4f * MathF.Sqrt(1 - k * k * .93f); V2 q = new(MathF.Abs(p.X) - w, MathF.Abs(p.Z + .08f) - w * .92f); return Math.Max(Math.Max(q.X, q.Y) * .6f, Math.Max(p.Y - 1.35f, 1.22f - p.Y)); }, V(-.42f, 1.2f, -.48f), V(.42f, 1.36f, .32f)), osc, .018f);
        t.Mas(Caja(V(0, 1.4f, .33f), V(1.02f, .26f, .07f), .03f), new Mat("#7E1420", .45f), .014f); t.Mas(Marco(1.0f, .24f, .022f).Mover(0, 1.4f, .366f), oro, .009f);
        t.Mas(Letrero("LOTERIA", .15f, .032f).Escalar(1.06f, 1, .8f).Mover(0, 1.4f, .372f), Mat.Brilla("#FFD75A"), .008f); t.Mas(Letrero("LOTERIA", .15f, .032f).Escalar(1.06f, 1, .8f).Girar(0, 180, 0).Mover(0, 1.4f, .29f), oro, .008f);
        t.Mas(Union(Capsula(V(-.4f, 1.2f, .3f), V(-.4f, 1.35f, .32f), .016f), Capsula(V(.4f, 1.2f, .3f), V(.4f, 1.35f, .32f), .016f)), oro, .011f);
        // Puerta trasera
        t.Mas(Caja(V(0, .58f, -.452f), V(.44f, .86f, .02f), .008f).Menos(Caja(V(0, .8f, -.47f), V(.3f, .3f, .03f), .01f)).Menos(Caja(V(0, .36f, -.47f), V(.3f, .3f, .03f), .01f)), osc, .012f); t.Mas(Bola(V(.17f, .58f, -.475f), .022f), oro, .009f);
        return m;
    }
    static Forma Cuarteron(float x, float y, float w, float h) => Caja(V(x, y, 0), V(w, h, .05f), .006f);
    static Forma Marco(float w, float h, float g) => Union(Caja(V(0, h / 2, 0), V(w + g, g, g), g * .3f), Caja(V(0, -h / 2, 0), V(w + g, g, g), g * .3f), Caja(V(w / 2, 0, 0), V(g, h + g, g), g * .3f), Caja(V(-w / 2, 0, 0), V(g, h + g, g), g * .3f));

    [Escultura] static Modelo MesaMitin()
    {
        var m = new Modelo("mesa_mitin") { Tolerancia = .0042f }; var t = m.Pieza("Todo"); Color rojo = "#B71F2B"; Mat negro = new("#1E1E22", .5f), blanco = new("#F6F1E6", .3f);
        t.Mas(Caja(V(0, .035f, 0), V(.9f, .07f, 1.04f), .02f), Mat.Tela("#5B5D66"), .02f); t.Mas(Marco(.86f, .06f, .02f).Mover(0, .035f, .51f), Mat.Metalico("#B9BDC4"), .012f);
        // Mesa con faldón de tela
        t.Mas(Caja(V(0, .39f, .1f), V(.8f, .66f, .66f), .035f).Relieve(.03f, p => { float a = MathF.Abs(p.X) > MathF.Abs(p.Z - .1f) * 1.2f ? p.Z : p.X; return .02f * Math.Clamp((.62f - p.Y) * 1.8f, 0, 1) * (.5f + .5f * Sin(a * 46)) * (MathF.Abs(p.X) < .3f && p.Z > .3f ? .25f : 1); }), Mat.Tela(rojo), .014f, p => Color.Mezcla(rojo, "#8C121E", Math.Clamp((.45f - p.Y) * 1.4f, 0, .7f)));
        t.Mas(Caja(V(0, .725f, .1f), V(.86f, .035f, .72f), .013f), new Mat("#F1ECE2", .6f), .014f);
        t.Mas(Letrero("VOTA", .175f, .036f).Mover(0, .49f, .438f), blanco, .009f);
        // Megáfono pintado bajo el lema
        t.Mas(Union(Cilindro(V(.13f, .27f, .455f), V(-.1f, .3f, .455f), .025f, .085f, .008f), Capsula(V(.11f, .27f, .455f), V(.09f, .19f, .455f), .016f), Capsula(V(-.15f, .3f, .455f), V(-.21f, .31f, .455f), .01f), Capsula(V(-.145f, .35f, .455f), V(-.2f, .385f, .455f), .01f), Capsula(V(-.145f, .25f, .455f), V(-.2f, .225f, .455f), .01f)).Mover(0, -.29f, -.455f).Escalar(.85f, .85f, .3f).Mover(0, .25f, .444f), blanco, .009f);
        // Banderines por el borde
        Color[] cs = { "#F5C93C", "#F6F1E6", "#2E72B5" }; t.Mas(Tubo((V(-.43f, .7f, .47f), .006f), (V(0, .665f, .485f), .006f), (V(.43f, .7f, .47f), .006f)), blanco, .006f);
        for (int i = 0; i < 9; i++) { float x = -.36f + i * .09f, y = .697f - .032f * (1 - x * x / .18f); t.Mas(Silueta(.01f, .003f, false, (-.038f, 0), (.038f, 0), (0, -.075f)).Girar(-8, 0, 0).Mover(x, y, .488f), Mat.Tela(cs[i % 3]), .007f); }
        // Micrófonos de flexo
        foreach (var (x, a, c) in new[] { (0f, .985f, "#D23B3B"), (.15f, .93f, "#2E72B5"), (-.15f, .93f, "#F0A828") })
        {
            t.Mas(Union(Cilindro(V(x, .74f, .22f), V(x, .762f, .22f), .045f, .035f), Tubo((V(x, .75f, .22f), .009f), (V(x, a - .1f, .23f), .008f), (V(x * .93f, a - .055f, .17f), .008f))), negro, .008f);
            t.Mas(Capsula(V(x * .93f, a - .055f, .17f), V(x * .88f, a - .028f, .115f), .022f, .028f).Ruido(.002f, 80f), new Mat("#3A3C42", .3f, .3f), .008f); t.Mas(Aro(V(x * .925f, a - .052f, .162f), V(-x * .4f, .45f, -.9f), .023f, .009f), Mat.Plastico(c), .007f);
        }
        // Papeles, vaso y botella de agua
        t.Mas(Union(Caja(V(0, 0, 0), V(.19f, .02f, .14f), .004f).Girar(0, 12, 0).Mover(-.02f, .75f, -.06f), Caja(V(0, 0, 0), V(.19f, .016f, .14f), .003f).Girar(0, -9, 0).Mover(.015f, .764f, -.05f)), Mat.Mate("#FBF8F0"), .006f, null, .0018f);
        t.Mas(Torno(V(.3f, .742f, -.05f), true, (.035f, 0), (.042f, .01f), (.042f, .09f), (.036f, .125f), (.016f, .155f), (.016f, .165f)), new Mat("#BFE2EE", .95f), .009f); t.Mas(Union(Cilindro(V(.3f, .9f, -.05f), V(.3f, .925f, -.05f), .021f), Cilindro(V(.3f, .775f, -.05f), V(.3f, .815f, -.05f), .044f)), Mat.Plastico("#2E72B5"), .008f);
        // Banderas en las esquinas de atrás
        foreach (float s in new[] { 1f, -1f }) { t.Mas(Union(Capsula(V(s * .38f, .05f, -.4f), V(s * .38f, .98f, -.4f), .012f), Cilindro(V(s * .38f, .06f, -.4f), V(s * .38f, .1f, -.4f), .06f, .04f)), Mat.Metalico("#D9B24A"), .01f); t.Mas(Bola(V(s * .38f, .985f, -.4f), .02f), Mat.Metalico("#D9B24A"), .008f); float ss = s; t.Mas(Medida(p => { float u = (p.Z + .4f); return Math.Max(MathF.Abs(p.X - ss * .38f - .022f * Sin(u * 24) * Math.Clamp(u * 9, 0, 1)) - .007f, Math.Max(MathF.Abs(p.Y - .84f + u * .12f) - .1f, Math.Max(-u, u - .3f))) * .85f; }, V(ss * .38f - .035f, .68f, -.41f), V(ss * .38f + .035f, .96f, -.09f)), Mat.Tela(s > 0 ? "#F5C93C" : "#F6F1E6"), .009f); }
        return m;
    }

    [Escultura] static Modelo CochePolicia()
    {
        var m = new Modelo("coche_policia") { Tolerancia = .0044f }; var t = m.Pieza("Todo"); Color azul = "#1D4C9E"; Mat chapa = new(azul, .75f), blanco = new("#F4F5F6", .75f), cromo = Mat.Metalico("#C9CED4", .85f), goma = new("#1B1B1D", .25f), vidrio = new("#1D2A38", .95f);
        Forma bajo = Fundir(.1f, Caja(V(0, .36f, 0), V(.92f, .3f, 1.12f), .13f), Caja(V(0, .47f, .0f), V(.84f, .2f, .98f), .09f));
        Forma arcos = Union(new[] { .36f, -.36f }.Select(z => Cilindro(V(-.6f, .19f, z), V(.6f, .19f, z), .185f)).ToArray());
        t.Mas(bajo.Menos(arcos, .015f), chapa, .014f);
        // Aletas redondeadas sobre las ruedas
        t.Mas(Union(new[] { .36f, -.36f }.Select(z => Medida(p => { V2 q = new(p.Y - .19f, p.Z - z); return new V2(q.Length() - .2f, Math.Max(0, MathF.Abs(MathF.Abs(p.X) - .43f) - .035f)).Length() - .024f; }, V(-.5f, .17f, z - .23f), V(.5f, .43f, z + .23f))).ToArray()).Recortar(V(0, .17f, 0), V(0, -1, 0)), chapa, .012f);
        Forma cab = Medida(p => { float k = (p.Y - .55f) / .42f; V3 q = V(p.X / (1 - .17f * k), p.Y, (p.Z + .05f + .02f * k) / (1 - .2f * k)); return Caja(V(0, .72f, 0), V(.8f, .52f, .8f), .13f).D(q) * .8f; }, V(-.44f, .44f, -.52f), V(.44f, .99f, .42f));
        t.Mas(cab, blanco, .014f);
        // Lunas
        Forma luna = cab.Inflar(.005f); Forma franja = Caja(V(0, .755f, 0), V(2, .24f, 2), .03f);
        t.Mas(luna.Corte(Caja(V(0, .755f, .4f), V(.6f, .24f, .5f), .05f), .004f), vidrio, .011f); t.Mas(luna.Corte(Caja(V(0, .755f, -.5f), V(.56f, .22f, .5f), .05f), .004f), vidrio, .011f);
        t.Mas(luna.Corte(Union(Caja(V(0, .755f, .115f), V(2, .22f, .26f), .04f), Caja(V(0, .755f, -.2f), V(2, .22f, .26f), .04f)), .004f), vidrio, .011f);
        // Puertas blancas con letrero, franja amarilla
        t.Mas(bajo.Inflar(.006f).Corte(Caja(V(0, .39f, 0), V(2, .22f, .84f), .03f), .003f).Menos(arcos.Inflar(.03f), .004f).Menos(Caja(V(0, .4f, 0), V(.7f, 1, 2)), .004f), blanco, .013f);
        t.Mas(Union(Texto("POLICIA", .092f, .02f).Girar(0, -90, 0).Mover(.464f, .438f, 0), Texto("POLICIA", .092f, .02f).Girar(0, 90, 0).Mover(-.464f, .438f, 0)), new Mat("#12306B", .4f), .006f, null, .003f);
        t.Mas(Letrero("POLICIA", .085f, .018f).Girar(-72, 0, 0).Mover(0, .575f, .44f), Mat.Plastico("#F4F5F6"), .006f, null, .003f);
        // Ruedas
        foreach (float x in new[] { .4f, -.4f }) foreach (float z in new[] { .36f, -.36f }) { float s = MathF.Sign(x); t.Mas(Fundir(.01f, Aro(V(x, .165f, z), V(1, 0, 0), .115f, .05f), Cilindro(V(x - .055f, .165f, z), V(x + .055f, .165f, z), .15f, .15f, .02f)).Menos(Cilindro(V(x + s * .04f, .165f, z), V(x + s * .1f, .165f, z), .095f), .006f), goma, .012f); t.Mas(Fundir(.012f, Cilindro(V(x + s * .02f, .165f, z), V(x + s * .048f, .165f, z), .094f), Elipse(V(x + s * .05f, .165f, z), V(.02f, .045f, .045f))), cromo, .009f); }
        // Morro: faros, calandra, parachoques, matrículas
        t.Mas(Union(Elipse(V(.29f, .43f, .53f), V(.085f, .085f, .045f)), Elipse(V(-.29f, .43f, .53f), V(.085f, .085f, .045f))), cromo, .01f); t.Mas(Union(Elipse(V(.29f, .43f, .555f), V(.065f, .065f, .035f)), Elipse(V(-.29f, .43f, .555f), V(.065f, .065f, .035f))), Mat.Brilla("#FFF2C4"), .01f);
        var cal = new List<Forma>(); for (int i = 0; i < 4; i++) cal.Add(Capsula(V(-.13f, .37f + i * .036f, .56f), V(.13f, .37f + i * .036f, .56f), .009f)); t.Mas(Union(cal.ToArray()), cromo, .008f); t.Mas(Caja(V(0, .425f, .545f), V(.3f, .15f, .03f), .013f), goma, .012f);
        foreach (float s in new[] { 1f, -1f }) t.Mas(Tubo((V(-.44f, .25f, s * .5f), .032f), (V(-.3f, .25f, s * .575f), .034f), (V(.3f, .25f, s * .575f), .034f), (V(.44f, .25f, s * .5f), .032f)), cromo, .012f);
        t.Mas(Dos(Caja(V(0, .25f, .61f), V(.21f, .07f, .016f), .005f)), new Mat("#F8F8F4", .4f), .01f); t.Mas(Dos(Letrero("091", .046f, .009f).Escalar(1.15f, 1, 1).Mover(0, .25f, .619f)), goma, .0036f, null, .0022f);
        t.Mas(Union(Elipse(V(.33f, .43f, -.545f), V(.06f, .045f, .03f)), Elipse(V(-.33f, .43f, -.545f), V(.06f, .045f, .03f))), Mat.Brilla("#FF3B2E"), .009f);
        // Retrovisores y sirenas
        t.Mas(Fundir(.015f, Capsula(V(.4f, .62f, .24f), V(.5f, .645f, .25f), .012f), Elipse(V(.53f, .66f, .25f), V(.045f, .05f, .032f))).Doble(), chapa, .009f);
        t.Mas(Union(Caja(V(0, .985f, -.07f), V(.54f, .035f, .14f), .012f), Capsula(V(.2f, .93f, -.07f), V(.2f, .99f, -.07f), .02f).Doble()), cromo, .012f);
        t.Mas(Capsula(V(.1f, 1.02f, -.07f), V(.21f, 1.02f, -.07f), .052f), Mat.Brilla("#2F7BFF"), .011f, p => Color.Mezcla("#2F7BFF", "#BFE0FF", Math.Clamp((p.Y - 1.03f) * 22, 0, .8f))); t.Mas(Capsula(V(-.1f, 1.02f, -.07f), V(-.21f, 1.02f, -.07f), .052f), Mat.Brilla("#FF3333"), .011f, p => Color.Mezcla("#FF3333", "#FFC9B8", Math.Clamp((p.Y - 1.03f) * 22, 0, .8f)));
        t.Mas(Bola(V(0, 1.02f, -.07f), .035f), cromo, .01f);
        return m;
    }

    [Escultura] static Modelo BocaIncendios()
    {
        var m = new Modelo("boca_incendios") { Tolerancia = .0032f }; var t = m.Pieza("Todo"); V3 o = V(0, 0, 0); Color r = "#C01F22"; Mat rojo = new(r, .6f), hie = Mat.Metalico("#8D9298", .6f), oro = Mat.Metalico("#D8A93A", .65f);
        t.Mas(Caja(V(0, .03f, 0), V(.84f, .06f, .84f), .018f), Mat.Piedra("#8E8A83"), .02f, Vetas("#9C988F", "#77736C", 6));
        t.Mas(Fundir(.02f, Torno(o, true, (.235f, .05f), (.24f, .07f), (.235f, .1f), (.175f, .115f), (.162f, .15f), (.158f, .4f), (.16f, .62f), (.17f, .66f)), Torno(o, true, (.205f, .67f), (.21f, .69f), (.208f, .72f), (.18f, .735f)), Torno(o, true, (.18f, .72f), (.178f, .78f), (.15f, .87f), (.09f, .95f), (.05f, .97f)),
            Cilindro(V(-.27f, .54f, 0), V(.27f, .54f, 0), .085f, .085f, .015f), Cilindro(V(0, .47f, .1f), V(0, .47f, .26f), .115f, .11f, .015f)), rojo, .0135f, p => Color.Mezcla(Color.Mezcla(r, "#8E1216", Math.Clamp((.3f - p.Y) * 2, 0, .6f)), "#DB3A34", Azar.Ruido(p * 6) * .4f));
        // Nervios de la caperuza
        var ne = new List<Forma>(); for (int i = 0; i < 8; i++) { float a = i * PI / 4; ne.Add(Tubo((V(Cos(a) * .183f, .75f, Sin(a) * .183f), .012f), (V(Cos(a) * .155f, .87f, Sin(a) * .155f), .012f), (V(Cos(a) * .07f, .965f, Sin(a) * .07f), .01f))); }
        t.Mas(Union(ne.ToArray()), rojo, .01f);
        // Tapones y tuerca
        Forma tapon(V3 a, V3 e, float R) => Union(Cilindro(a, a + e * .05f, R, R, .012f), Cilindro(a + e * .045f, a + e * .075f, R * .75f, R * .6f, .01f), Medida(p => { V3 q = p - (a + e * .095f); float y = V3.Dot(q, e); q -= e * y; V3 u = V3.Normalize(V3.Cross(e, V(.1f, 1, .1f))), w = V3.Cross(e, u); float h = 0; for (int k = 0; k < 5; k++) h = Math.Max(h, V3.Dot(q, u * Cos(k * 2 * PI / 5) + w * Sin(k * 2 * PI / 5))); return Math.Max(h - R * .3f, MathF.Abs(y) - .025f); }, a + e * .095f - new V3(.05f), a + e * .095f + new V3(.05f)));
        t.Mas(Union(tapon(V(.265f, .54f, 0), V(1, 0, 0), .098f), tapon(V(-.265f, .54f, 0), V(-1, 0, 0), .098f), tapon(V(0, .47f, .25f), V(0, 0, 1), .128f)), oro, .011f);
        t.Mas(Union(Cilindro(V(0, .96f, 0), V(0, 1.0f, 0), .06f, .055f, .01f), Cilindro(V(0, .99f, 0), V(0, 1.09f, 0), .038f, .033f, .008f)), oro, .01f);
        // Pernos de las bridas
        var pe = new List<Forma>(); for (int i = 0; i < 8; i++) { float a = i * PI / 4 + PI / 8; pe.Add(Cilindro(V(Cos(a) * .208f, .09f, Sin(a) * .208f), V(Cos(a) * .208f, .122f, Sin(a) * .208f), .02f, .017f, .005f)); pe.Add(Cilindro(V(Cos(a) * .19f, .725f, Sin(a) * .19f), V(Cos(a) * .19f, .748f, Sin(a) * .19f), .016f, .014f, .004f)); }
        t.Mas(Union(pe.ToArray()), hie, .01f, null, .0045f);
        // Cadena de eslabones del tapón grande al cuerpo
        var ca = new List<Forma>(); V3[] cu = { V(.09f, .37f, .29f), V(.13f, .27f, .27f), V(.17f, .23f, .21f), V(.2f, .28f, .14f), V(.2f, .4f, .08f), V(.17f, .47f, .05f) };
        for (int i = 0; i < cu.Length - 1; i++) for (int k = 0; k < 2; k++) { V3 a = V3.Lerp(cu[i], cu[i + 1], k / 2f), b = V3.Lerp(cu[i], cu[i + 1], (k + 1) / 2f), e = V3.Normalize(b - a), l = V3.Normalize(V3.Cross(e, (i * 2 + k) % 2 == 0 ? V(0, 1, .3f) : V(1, .3f, 0))) * .015f; a -= e * .012f; b += e * .012f; ca.Add(Capsula(a + l, b + l, .007f)); ca.Add(Capsula(a - l, b - l, .007f)); ca.Add(Capsula(a - l, a + l, .007f)); ca.Add(Capsula(b - l, b + l, .007f)); }
        t.Mas(Union(ca.ToArray()), hie, .0065f, null, .004f); return m;
    }

    // Un botellín tumbado con el cuello partido: tumbado se reconoce la botella entera desde la cámara del juego
    [Escultura] static Modelo CervezaRota()
    {
        var m = new Modelo("cerveza_rota") { Tolerancia = .002f, RadioSombra = .06f }; var t = m.Pieza("Todo"); Mat vid = new("#8A4A14", .95f), pap = Mat.Mate("#F6ECCF"), rojo = Mat.Mate("#B3202C"), oro = Mat.Metalico("#E2B23C", .7f);
        Color a = "#6B340E", b = "#B86A20"; const float R = .06f;
        // Charco de cerveza con su corona de espuma
        float Borde(float g) => .165f + .02f * Sin(g * 3 + 1) + .012f * Sin(g * 5 + .4f);
        t.Mas(Medida(p => { float g = MathF.Atan2(p.Z, p.X), r = MathF.Sqrt(p.X * p.X + p.Z * p.Z); V2 q = new((r - Borde(g)) * .85f + .006f, Math.Abs(p.Y) - .006f); return Math.Min(Math.Max(q.X, q.Y), 0) + V2.Max(q, V2.Zero).Length() - .006f; }, V(-.21f, -.014f, -.21f), V(.21f, .014f, .21f)), new Mat("#E9A32B", .95f), .006f);
        // Espuma a pegotes, no una hilera
        var es = new List<Forma>(); foreach (var (g0, n) in new[] { (.5f, 7), (2.5f, 8), (4.1f, 5) }) for (int i = 0; i < n; i++) { float g = g0 + (i - n / 2f) * .13f, r = Borde(g) - .012f - .035f * Azar.Celda(i, n), k = .014f + .016f * Azar.Celda(i, n + 7); es.Add(Elipse(V(MathF.Cos(g) * r, .011f, MathF.Sin(g) * r), V(k * 1.2f, k * .55f, k * 1.2f))); }
        t.Mas(Fundir(.01f, es.ToArray()), new Mat("#FFF8E6", .35f), .006f);
        // El botellín, de pie en el taller y luego tumbado; el corte va por debajo de la boca
        Forma Tumba(Forma f) => f.Girar(90, 0, 0).Mover(0, R + .006f, -.17f).Girar(0, 32, 0);
        float Filo(V3 p) { float g = MathF.Atan2(p.Z, p.X); return .272f + .013f * Sin(g * 3 + 1) + .007f * Sin(g * 5); }
        Forma casco = Torno(V(0, 0, 0), true, (.04f, .008f), (.05f, 0), (R, .012f), (R, .165f), (.056f, .195f), (.042f, .23f), (.031f, .262f), (.027f, .31f)).Menos(Medida(p => (Filo(p) - p.Y) * .7f, new V3(-.3f), new V3(.4f)), .002f).Menos(Torno(V(0, 0, 0), true, (.0f, .2f), (.026f, .22f), (.021f, .26f), (.019f, .33f)), .002f);
        t.Mas(Tumba(casco), vid, .0055f, p => Color.Mezcla(a, b, Math.Clamp(p.Y * 6.5f, 0, 1)));
        t.Mas(Tumba(Torno(V(0, 0, 0), false, (.04f, .04f), (R + .003f, .04f), (R + .003f, .145f), (.04f, .145f))), pap, .0055f);
        foreach (float y in new[] { .044f, .131f }) t.Mas(Tumba(Torno(V(0, 0, 0), false, (.04f, y), (R + .0055f, y), (R + .0055f, y + .01f), (.04f, y + .01f))), rojo, .0045f);
        for (int k = 0; k < 2; k++) t.Mas(Tumba(Enrollar(Texto("OLE", .046f, .011f), R + .003f).Girar(0, k * 180, 0).Mover(0, .093f, 0)), rojo, .0035f);
        // Cuello partido, con su collarín y la chapa puesta
        Forma Cae(Forma f) => f.Girar(90, 0, 0).Mover(0, .032f, -.05f).Girar(0, 118, 0).Mover(.03f, 0, .145f);
        t.Mas(Cae(Torno(V(0, 0, 0), true, (.03f, -.02f), (.027f, .03f), (.0225f, .085f), (.022f, .1f), (.026f, .104f), (.026f, .116f)).Menos(Medida(p => (p.Y - .004f - .01f * Sin(MathF.Atan2(p.Z, p.X) * 5)) * .7f, new V3(-.2f), new V3(.2f)), .002f).Menos(Capsula(V(0, -.02f, 0), V(0, .04f, 0), .02f, .014f), .002f)), vid, .0045f, p => Color.Mezcla(a, b, Math.Clamp(p.Y * 15f, 0, 1)));
        t.Mas(Cae(Torno(V(0, 0, 0), false, (.012f, .045f), (.0285f, .045f), (.0255f, .08f), (.012f, .08f))), pap, .005f);
        t.Mas(Cae(Cilindro(V(0, .106f, 0), V(0, .13f, 0), .031f, .026f, .005f).Relieve(.003f, p => .002f * Sin(MathF.Atan2(p.Z, p.X) * 12))), oro, .0045f);
        // Cristales gordos, de los que se ven y se esquivan
        var cr = new List<Forma>(); foreach (var (x, z, k, g) in new[] { (-.075f, .125f, .036f, 20f), (-.12f, .05f, .028f, 130f), (.115f, -.075f, .034f, 250f), (.15f, .02f, .024f, 70f) }) cr.Add(Silueta(.012f, .002f, false, (-k * .8f, -k * .5f), (k * .7f, -k * .7f), (k * .25f, k)).Girar(58, g, 0).Mover(x, .026f, z));
        t.Mas(Union(cr.ToArray()), new Mat("#C9822C", .95f), .0045f); return m;
    }

    [Escultura] static Modelo Moneda()
    {
        var m = new Modelo("moneda") { Tolerancia = .0026f, RadioSombra = .035f }; var t = m.Pieza("Todo"); Mat oro = Mat.Metalico("#F2BE3A", .8f); const float R = .255f; const int N = 28;
        // Disco con canto estriado y listel
        t.Mas(Medida(p => { float r = MathF.Sqrt(p.X * p.X + p.Y * p.Y), a = MathF.Atan2(p.Y, p.X), e = r - (R + .0055f * Cos(a * N) * Math.Clamp((.026f - MathF.Abs(p.Z)) * 150, 0, 1)); float h = r > .212f ? .03f : .0205f; h = .0205f + (.03f - .0205f) * Math.Clamp((r - .205f) / .012f, 0, 1); V2 q = new(e + .006f, MathF.Abs(p.Z) - h + .006f); return Math.Min(Math.Max(q.X, q.Y), 0) + V2.Max(q, V2.Zero).Length() - .006f; }, V(-.262f, -.262f, -.031f), V(.262f, .262f, .031f)), oro, .0068f, p => Color.Mezcla("#E0A028", "#F7CB4A", Math.Clamp((MathF.Abs(p.Z) - .012f) * 60, 0, 1)), .0031f);
        Forma euro = Letrero("€", .15f, .024f).Escalar(1.15f, 1, 1).Mover(0, .012f, .021f);
        euro = Fundir(.004f, Medida(p => { V2 q = new(-p.X + .012f - .012f, p.Y - .012f); float a = MathF.Atan2(q.Y, q.X); float cl = Math.Clamp(a, -PI, PI); V2 c = MathF.Abs(a) > .72f ? Vector2N(q) * .07f : new V2(Cos(.72f), Sin(.72f) * MathF.Sign(q.Y)) * .07f; return new V3(q.X - c.X, q.Y - c.Y, p.Z - .021f).Length() - .0145f; }, V(-.09f, -.075f, 0), V(.09f, .1f, .04f)), Capsula(V(.09f, .03f, .021f), V(-.02f, .03f, .021f), .011f), Capsula(V(.09f, -.006f, .021f), V(-.015f, -.006f, .021f), .011f));
        t.Mas(Dos(euro), Mat.Metalico("#FFDA6B", .9f), .0065f, null, .005f);
        var ho = new List<Forma>(); for (int i = 0; i < 4; i++) foreach (float s in new[] { 1f, -1f }) { float a = -PI / 2 + s * (.34f + i * .5f); ho.Add(Elipse(V(0, 0, 0), V(.047f, .02f, .01f)).Girar(0, 0, (a + s * (PI / 2 - .5f)) * 180 / PI).Mover(Cos(a) * .165f, Sin(a) * .165f, .021f)); }
        t.Mas(Dos(Union(ho.ToArray())), Mat.Metalico("#FFDA6B", .85f), .0068f, null, .006f); return m;
    }
    static V2 Vector2N(V2 q) { float l = q.Length(); return l < 1e-6f ? new V2(1, 0) : q / l; }

    [Escultura] static Modelo Multa()
    {
        var m = new Modelo("multa") { Tolerancia = .0018f, RadioSombra = .04f }; var t = m.Pieza("Todo");
        // Todo se dibuja en plano (x,y) y luego se ondula y se inclina como un papel al vuelo
        Forma V0(Forma f) => f.Deformar(p => V(p.X, p.Y, p.Z - .026f * Sin(p.Y * 21 + p.X * 5) - .35f * p.X * p.X), f.Min - V(.005f, .005f, .04f), f.Max + V(.005f, .005f, .05f), .8f).Girar(-38, 0, 7);
        t.Mas(V0(Caja(V(0, 0, 0), V(.27f, .33f, .014f), .004f).Recortar(V(-.105f, -.135f, 0), V(-1, -1, 0), .002f)), Mat.Mate("#FBF6E6"), .007f);
        t.Mas(V0(Caja(V(0, .118f, 0), V(.262f, .082f, .022f), .003f)), Mat.Mate("#C4202B"), .006f, null, .0014f);
        t.Mas(V0(Dos(Letrero("MULTA", .052f, .0095f).Escalar(1.05f, 1, 1).Mover(0, .118f, .0115f))), Mat.Mate("#FFFFFF"), .0034f, null, .0024f);
        var li = new List<Forma>(); for (int i = 0; i < 4; i++) li.Add(Capsula(V(.105f, .048f - i * .032f, .007f), V(i == 3 ? .03f : i == 1 ? -.07f : -.1f, .048f - i * .032f, .007f), .0048f)); t.Mas(V0(Dos(Union(li.ToArray()))), Mat.Mate("#5A5F6B"), .004f, null, .0028f);
        Forma se = Union(Aro(V(0, 0, 0), V(0, 0, 1), .046f, .0065f), Capsula(V(-.024f, -.02f, 0), V(.024f, .02f, 0), .0075f), Capsula(V(-.024f, .02f, 0), V(.024f, -.02f, 0), .0075f)).Girar(0, 0, 12).Mover(-.052f, -.09f, .008f);
        t.Mas(V0(Dos(se)), Mat.Mate("#D3202C"), .0045f, null, .0028f); return m;
    }

    [Escultura] static Modelo Radar()
    {
        var m = new Modelo("radar") { Tolerancia = .0036f }; var t = m.Pieza("Todo"); Mat gris = new("#7E858C", .45f, .2f), osc = new("#2A2D32", .45f), hie = Mat.Metalico("#8D9298", .6f), am = new("#F3C21C", .45f);
        // Trípode con zapatas
        var pa = new List<Forma>(); var za = new List<Forma>(); foreach (float a in new[] { 0f, 120f, 240f }) { V3 d = V(Sin(a * PI / 180), 0, Cos(a * PI / 180)); pa.Add(Capsula(d * .07f + V(0, .36f, 0), d * .34f + V(0, .04f, 0), .036f, .026f)); pa.Add(Capsula(V(0, .17f, 0), d * .23f + V(0, .175f, 0), .014f)); za.Add(Cilindro(d * .35f, d * .35f + V(0, .035f, 0), .06f, .045f, .01f)); }
        pa.Add(Cilindro(V(0, .14f, 0), V(0, .42f, 0), .045f)); t.Mas(Union(pa.ToArray()), hie, .012f); t.Mas(Union(za.ToArray()), osc, .012f);
        // Cajón
        t.Mas(Caja(V(0, .6f, -.03f), V(.68f, .44f, .7f), .05f), gris, .016f, Vetas("#8B9299", "#6B7178", 4));
        t.Mas(Caja(V(0, .835f, .0f), V(.76f, .045f, .86f), .018f).GirarEn(V(0, .835f, 0), 3, 0, 0), new Mat("#565C63", .5f, .2f), .016f);
        Forma marco = Caja(V(0, .6f, .33f), V(.64f, .4f, .05f), .02f).Menos(Caja(V(0, .6f, .37f), V(.46f, .24f, .1f), .02f), .006f); t.Mas(Placa(marco, 34f), am, .009f, null, .0009f);
        var ra = new List<Forma>(); for (int i = -5; i <= 5; i++) ra.Add(Caja(V(0, 0, 0), V(.055f, 1.2f, .3f), .001f).Girar(0, 0, 40).Mover(i * .144f, .6f, .33f));
        t.Mas(Caja(V(0, .6f, .33f), V(.65f, .41f, .06f), .021f).Menos(Caja(V(0, .6f, .37f), V(.45f, .23f, .12f), .02f), .006f).Corte(Union(ra.ToArray()), .001f), new Mat("#1C1C1E", .45f), .011f); t.Mas(Placa(Caja(V(0, .6f, .322f), V(.48f, .26f, .03f), .006f)), osc, .011f, null, .0012f);
        // Objetivo grande y flash
        t.Mas(Union(Cilindro(V(.08f, .6f, .3f), V(.08f, .6f, .44f), .108f, .102f, .012f), Aro(V(.08f, .6f, .435f), V(0, 0, 1), .092f, .016f)), osc, .01f); t.Mas(Aro(V(.08f, .6f, .4f), V(0, 0, 1), .106f, .009f), hie, .007f);
        t.Mas(Elipse(V(.08f, .6f, .425f), V(.082f, .082f, .032f)), Mat.Brilla("#FF4A32"), .009f, p => { float d = (p - V(.08f, .6f, p.Z)).Length() / .082f, b = (p - V(.055f, .63f, p.Z)).Length(); return b < .018f ? "#FFF2E0" : Color.Mezcla("#FFB03A", "#C0161A", d * 1.15f); });
        t.Mas(Caja(V(-.13f, .645f, .345f), V(.12f, .09f, .03f), .01f), Mat.Brilla("#FFF6D8"), .01f); t.Mas(Marco(.12f, .09f, .014f).Mover(-.13f, .645f, .355f), hie, .008f); t.Mas(Union(Bola(V(-.17f, .54f, .34f), .016f), Bola(V(-.13f, .54f, .34f), .016f)), Mat.Brilla("#5CFF6A"), .007f); t.Mas(Bola(V(-.09f, .54f, .34f), .016f), Mat.Brilla("#FF3B2E"), .007f);
        // Rótulo a los lados, rejilla y antena
        t.Mas(Union(Texto("RADAR", .11f, .02f).Girar(0, -90, 0).Mover(.342f, .62f, -.03f), Texto("RADAR", .11f, .02f).Girar(0, 90, 0).Mover(-.342f, .62f, -.03f)), am, .0065f, null, .0035f);
        var re = new List<Forma>(); for (int i = 0; i < 5; i++) re.Add(Capsula(V(-.2f, .5f + i * .05f, -.38f), V(.2f, .5f + i * .05f, -.38f), .011f)); t.Mas(Union(re.ToArray()), osc, .009f);
        return m;
    }

    // Farola de hierro: base labrada, fuste estriado y farol de cristal en forma de cáliz
    static Modelo Farola(string n, float y0, float y1, float alto, float rb, float w0, float w1, Color hierro)
    {
        var m = new Modelo(n) { Tolerancia = .0032f, RadioSombra = .1f }; var t = m.Pieza("Todo"); V3 o = V(0, 0, 0); float cu = y0 - .05f; Mat fe = new(hierro, .5f, .45f), oro = Mat.Metalico("#B8923C", .6f); Color claro = Color.Mezcla(hierro, "#6F8A7C", .35f);
        Func<V3, Color> pat = p => Color.Mezcla(hierro, claro, Math.Clamp(Azar.Ruido(p * 9) * 1.3f - .3f, 0, 1));
        // Pie octogonal
        t.Mas(Medida(p => { float a = MathF.Atan2(p.X, p.Z), s = PI / 4, k = Cos(a - MathF.Round(a / s) * s), r = MathF.Sqrt(p.X * p.X + p.Z * p.Z) * k; float R = p.Y < .055f ? rb : p.Y < .075f ? rb - (p.Y - .055f) * 1.1f : rb * .86f - (p.Y - .075f) * .16f; return Math.Max(r - R, p.Y - .2f) * .75f; }, V(-rb * 1.1f, 0, -rb * 1.1f), V(rb * 1.1f, .21f, rb * 1.1f)).Recortar(V(0, 0, 0), V(0, -1, 0)), fe, .009f, pat);
        t.Mas(Torno(o, true, (rb * .8f, .19f), (rb * .84f, .21f), (rb * .74f, .235f), (rb * .5f, .26f), (rb * .42f, .3f), (rb * .56f, .34f), (rb * .6f, .37f), (rb * .4f, .41f), (rb * .33f, .43f)), fe, .009f, pat);
        // Hojas de acanto en el arranque
        var ac = new List<Forma>(); for (int i = 0; i < 8; i++) { float a = i * PI / 4; V3 d = V(Cos(a), 0, Sin(a)); ac.Add(Tubo((d * rb * .36f + V(0, .42f, 0), .017f), (d * rb * .4f + V(0, .48f, 0), .016f), (d * rb * .47f + V(0, .52f, 0), .009f))); } t.Mas(Union(ac.ToArray()), fe, .008f, pat, .004f);
        // Fuste con acanaladuras
        float f0 = rb * .29f, f1 = rb * .21f; t.Mas(Medida(p => { float k = (p.Y - .42f) / (cu - .42f), r = MathF.Sqrt(p.X * p.X + p.Z * p.Z), a = MathF.Atan2(p.X, p.Z); return Math.Max(r - (f0 + (f1 - f0) * k) + .0045f * (.5f - .5f * Cos(a * 8)), Math.Max(.4f - p.Y, p.Y - cu)) * .9f; }, V(-f0, .4f, -f0), V(f0, cu, f0)), fe, .0075f, pat);
        float ym = .42f + (cu - .42f) * .55f; t.Mas(Union(Torno(V(0, ym, 0), true, (f0 * .8f, -.03f), (f0 * 1.25f, -.018f), (f0 * 1.05f, -.008f), (f0 * 1.45f, .004f), (f0 * 1.05f, .016f), (f0 * .8f, .03f)), Torno(V(0, cu, 0), true, (f1, -.09f), (f1 * 1.5f, -.075f), (f1 * 1.1f, -.055f), (f1 * 1.2f, -.03f), (w0 * .8f, .0f), (w0 * .9f, .02f), (w0 * .6f, .03f))), oro, .008f);
        // Volutas que abrazan el farol
        var vo = new List<Forma>(); for (int i = 0; i < 4; i++) { float a = i * PI / 2; V3 d = V(Cos(a), 0, Sin(a)); vo.Add(Tubo((d * f1 + V(0, cu - .13f, 0), .009f), (d * (w0 * .95f) + V(0, cu - .12f, 0), .009f), (d * (w0 * 1.25f) + V(0, cu - .06f, 0), .008f), (d * (w0 * .85f) + V(0, cu - .035f, 0), .008f))); } t.Mas(Union(vo.ToArray()), fe, .007f, pat);
        // Cristal y armazón
        float W(float y) => w0 + (w1 - w0) * (y - y0) / (y1 - y0); Color cal = "#FFC861", cen = "#FFF0BE"; float ymed = (y0 + y1) * .5f;
        t.Mas(Placa(Medida(p => Math.Max((Math.Max(MathF.Abs(p.X), MathF.Abs(p.Z)) - W(p.Y) + .003f) * .95f, MathF.Abs(p.Y - ymed) - (y1 - y0) * .5f), V(-w1, y0, -w1), V(w1, y1, w1))), Mat.Brilla(cal), .0105f, p => { float d = new V2(Math.Min(MathF.Abs(p.X), MathF.Abs(p.Z)) / w1, (p.Y - ymed) / (y1 - y0) * 1.5f).Length(); return Color.Mezcla(cen, cal, d * 1.25f); }, .0012f);
        var ar = new List<Forma>(); for (int i = 0; i < 4; i++) { float a = i * PI / 2; V3 e(float w, float y, int k) { int sx = k is 0 or 3 ? 1 : -1, sz = k < 2 ? 1 : -1; return V(sx * w, y, sz * w); } int j = (i + 1) % 4; ar.Add(Capsula(e(w0, y0, i), e(w1, y1, i), .011f)); ar.Add(Capsula(e(w0, y0, i), e(w0, y0, j), .013f)); ar.Add(Capsula(e(w1, y1, i), e(w1, y1, j), .014f)); V3 mb = (e(w0, y0, i) + e(w0, y0, j)) / 2, mt = (e(w1, y1, i) + e(w1, y1, j)) / 2; ar.Add(Capsula(mb, mt, .009f)); }
        t.Mas(Union(ar.ToArray()), fe, .008f, pat); float al = alto - y1;
        // Tejadillo con chimenea y remate
        t.Mas(Medida(p => { float k = Math.Clamp((p.Y - y1) / (al * .5f), 0, 1), w = (w1 + .022f) * (1 - .68f * MathF.Pow(k, .75f)); return Math.Max((Math.Max(MathF.Abs(p.X), MathF.Abs(p.Z)) - w) * .6f, Math.Max(y1 - p.Y, p.Y - y1 - al * .5f)) - .004f; }, V(-w1 - .03f, y1 - .005f, -w1 - .03f), V(w1 + .03f, y1 + al * .52f, w1 + .03f)), fe, .009f, pat);
        t.Mas(Torno(V(0, y1 + al * .48f, 0), true, (w1 * .3f, 0), (w1 * .42f, al * .06f), (w1 * .25f, al * .14f), (w1 * .12f, al * .2f), (w1 * .2f, al * .3f), (w1 * .1f, al * .4f), (.004f, al * .52f)), oro, .007f);
        t.Mas(Union(Enumerable.Range(0, 4).Select(i => Bola(V((i < 2 ? 1 : -1) * (w1 + .008f), y1 + .022f, (i % 2 == 0 ? 1 : -1) * (w1 + .008f)), .016f)).ToArray()), oro, .008f); return m;
    }
    [Escultura] static Modelo Fernandina() => Farola("farola_fernandina", 1.2f, 1.5f, 1.7f, .175f, .085f, .135f, "#22332B");
    [Escultura] static Modelo FarolaMenu() => Farola("menu_farola", 1.76f, 2.02f, 2.18f, .18f, .09f, .14f, "#2B2C31");

    // ---------- Guirnaldas (blancas: se tiñen por código) ----------
    [Escultura] static Modelo Banderin()
    {
        var m = new Modelo("banderin") { Tolerancia = .003f, RadioSombra = .03f }; var t = m.Pieza("Todo");
        Forma tela = Silueta(.02f, .006f, false, (-.125f, .285f), (.125f, .285f), (0, .004f)).Deformar(p => V(p.X, p.Y, p.Z - .016f * Sin(p.X * 22) * Math.Clamp((.3f - p.Y) * 8, 0, 1) - .012f * Sin(p.Y * 14)), V(-.13f, 0, -.036f), V(.13f, .29f, .036f), .85f);
        t.Mas(tela, Mat.Tela("#FFFFFF"), .0065f, p => Color.Mezcla("#FFFFFF", "#D8D8D8", Math.Clamp(-Sin(p.X * 22) * .7f, 0, 1))); t.Mas(Capsula(V(-.122f, .286f, 0), V(.122f, .286f, 0), .012f), Mat.Tela("#E8E8E8"), .008f); return m;
    }

    [Escultura] static Modelo Farolillo()
    {
        var m = new Modelo("farolillo") { Tolerancia = .0032f }; var t = m.Pieza("Todo"); const int N = 7; const float A = .125f; float O(float y) => Cos((y - .18f) / (2 * A) * 2 * PI * N + PI * ((N + 1) % 2));
        t.Mas(Medida(p => { float u = Math.Clamp((p.Y - .18f) / .155f, -1, 1), R = .148f * MathF.Sqrt(1 - u * u) + .009f * O(p.Y); return Math.Max((MathF.Sqrt(p.X * p.X + p.Z * p.Z) - R) * .6f, MathF.Abs(p.Y - .18f) - .128f); }, V(-.158f, .05f, -.158f), V(.158f, .31f, .158f)), Mat.Brilla("#FFFFFF"), .0065f, p => Color.Mezcla("#B4B4B4", "#FFFFFF", O(p.Y) * .5f + .6f), .0062f);
        t.Mas(Union(Cilindro(V(0, .3f, 0), V(0, .328f, 0), .082f, .07f, .006f), Cilindro(V(0, .034f, 0), V(0, .06f, 0), .066f, .082f, .006f)), new Mat("#4A4A4A", .4f), .009f); t.Mas(Aro(V(0, .338f, 0), V(1, 0, 0), .02f, .005f), Mat.Metalico("#9A9A9A"), .0045f); t.Mas(Capsula(V(0, .036f, 0), V(0, .006f, 0), .006f, .012f), Mat.Tela("#D8D8D8"), .006f); return m;
    }
}
