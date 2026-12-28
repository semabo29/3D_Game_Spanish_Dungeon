using static Forma;

// Cuerpo humano articulado de base. Mide "Alto" con los pies en y = 0 y mira hacia +z; I = su izquierda en pantalla = -x.
// Devuelve el modelo con las piezas que el juego sabe animar: Tronco, Cabeza, BrazoI/D, AntebrazoI/D, PiernaI/D, EspinillaI/D.
// Después de Crear() se le añaden detalles a cada pieza con m["Cabeza"].Mas(...)
public sealed class Humano
{
    public float Alto = 1.62f, Barriga = 0.3f, Musculo = 0.3f, Hombros = 1f, TamCabeza = 1f, Edad = 0.3f;
    public float Detalle = 0.002f;               // tolerancia al simplificar: los enemigos se ven más pequeños
    public Color Piel = "#D8A480", Labios = "#B5665A", Ojos = "#4A3420", Ceja = "#2A1D14";
    public Mat Torso = Mat.Tela("#6B4A2E"), Manga = default, Pantalon = Mat.Tela("#3A3F4A"), Zapato = Mat.Cuero("#2A1B12");
    public bool MangaCorta, PantalonCorto, Chaqueta, Sonrisa = true;
    public float Nariz = 1f, Mandibula = 1f, Papada = 0f, Ceno = 0.4f;
    public Func<V3, Color> PintaCara;          // barba de tres días, rubor... (por defecto, rubor suave)

    // Medidas ya calculadas, para colocar detalles
    public float S, YCadera, YRodilla, YHombro, YCuello, XHombro, XCadera;
    public V3 Cab;                              // centro del cráneo
    public float R;                             // radio de la cabeza
    public V3 CodoI, CodoD, ManoI, ManoD;
    public Forma FormaTorso, FormaCabeza;

    public Modelo Crear(string nombre)
    {
        float s = S = Alto / 1.62f, g = Barriga, mu = Musculo; var m = new Modelo(nombre) { Tolerancia = Detalle }; if (Manga.C == default) Manga = Torso;
        YCadera = .78f * s; YRodilla = .42f * s; YHombro = 1.2f * s; YCuello = 1.305f * s; XHombro = (.205f + .03f * mu) * Hombros * s; XCadera = .088f * s; R = .158f * s * TamCabeza; Cab = V(0, YCuello + R * 1.12f, .012f * s);
        var piel = Mat.Piel(Piel);

        // ---- Tronco ----
        var tr = m.Pieza("Tronco", V(0, YCadera, 0));
        Forma pecho = Elipse(V(0, 1.07f * s, 0), V((.175f + .03f * mu) * Hombros, .2f, .118f + .02f * mu) * s), cadera = Elipse(V(0, .82f * s, 0), V(.158f + .02f * g, .12f, .118f + .015f * g) * s);
        Forma panza = Elipse(V(0, .92f * s, (.03f + .055f * g) * s), V(.15f + .06f * g, .15f + .02f * g, .105f + .095f * g) * s), clav = Capsula(V(-XHombro * .92f, YHombro - .02f * s, -.005f), V(XHombro * .92f, YHombro - .02f * s, -.005f), .07f * s);
        Forma tra = Capsula(V(0, 1.17f * s, -.02f * s), V(0, YCuello, -.005f * s), .1f * s, .062f * s);
        FormaTorso = Fundir(.09f * s, pecho, panza, clav, tra, cadera).Recortar(V(0, .775f * s, 0), V(0, -1, 0), .03f).Ruido(.0045f * s, 9f, 1f, 1.9f, 1f);
        tr.Mas(FormaTorso, Torso, .012f);
        tr.Mas(Fundir(.05f * s, Elipse(V(0, .775f * s, .004f), V(.166f + .018f * g, .085f, .124f + .03f * g) * s), Capsula(V(-XCadera, .74f * s, 0), V(XCadera, .74f * s, 0), .083f * s)), Pantalon, .012f);
        tr.Mas(Capsula(V(0, YHombro, -.012f * s), V(0, YCuello + .05f * s, .004f * s), .064f * s, .057f * s), piel, .01f);

        // ---- Cabeza ----
        var c = m.Pieza("Cabeza", V(0, YCuello, 0), "Tronco"); float r = R; V3 C(float x, float y, float z) => Cab + V(x, y, z) * r; float mj = Mandibula;
        Forma craneo = Elipse(C(0, .12f, -.06f), V(.86f, .96f, .98f) * r), cara = Elipse(C(0, -.28f, .22f), V(.68f, .74f, .72f) * r), menton = Elipse(C(0, -.83f * (.9f + .1f * mj), .48f), V(.27f * mj, .2f, .24f) * r);
        Forma quij = Capsula(C(-.5f * mj, -.5f, .08f), C(-.2f * mj, -.8f, .46f), .2f * r, .17f * r).Doble(), pomulo = Elipse(C(.43f, -.14f, .56f), V(.24f, .2f, .2f) * r).Doble();
        Forma arco = Capsula(C(.14f, .17f, .82f), C(.52f, .2f, .62f), .1f * r, .09f * r).Doble();
        Forma nz = Fundir(.09f * r, Capsula(C(0, .1f, .86f), C(0, -.23f, .86f + .24f * Nariz), .072f * r, .115f * r * (.7f + .3f * Nariz)), Bola(C(.115f * Nariz, -.27f, .9f + .1f * Nariz), .085f * r * (.6f + .4f * Nariz)).Doble());
        var partes = new List<Forma> { craneo, cara, menton, quij, pomulo, arco }; if (Papada > 0) partes.Add(Elipse(C(0, -.86f, .2f), V(.4f, .22f + .08f * Papada, .36f) * r));
        Forma cr = Fundir(.24f * r, partes.ToArray()); foreach (float x in new[] { -.32f, .32f }) cr = cr.Menos(Elipse(C(x, -.0f, .93f), V(.2f, .14f, .17f) * r), .1f * r);
        cr = Fundir(.12f * r, cr, nz);
        // Boca: labios carnosos y comisuras
        float so = Sonrisa ? .07f : -.03f; cr = cr.Menos(Tubo((C(-.25f, -.53f + so, .74f), .028f * r), (C(0, -.55f, .92f), .034f * r), (C(.25f, -.53f + so, .74f), .028f * r)), .04f * r);
        FormaCabeza = cr;
        Color rub = Color.Mezcla(Piel, "#C8503C", .35f), osc = Piel.Por(.8f);
        Color CaraBase(V3 p) { V3 q = (p - Cab) / r; float mej = MathF.Exp(-((MathF.Abs(q.X) - .5f) * (MathF.Abs(q.X) - .5f) * 14 + (q.Y + .22f) * (q.Y + .22f) * 14)) * (q.Z > .2f ? 1 : 0), na = MathF.Exp(-(q.X * q.X * 26 + (q.Y + .24f) * (q.Y + .24f) * 22)) * (q.Z > .8f ? 1 : 0); float cu = MathF.Exp(-((MathF.Abs(q.X) - .32f) * (MathF.Abs(q.X) - .32f) * 30 + (q.Y + .1f) * (q.Y + .1f) * 60)) * (q.Z > .4f ? 1 : 0) * (.3f + Edad); return Color.Mezcla(Color.Mezcla(Piel, rub, (mej * .55f + na * .5f)), osc, cu * .7f); }
        c.Mas(cr, piel, .0075f, PintaCara ?? CaraBase, .001f);
        // Orejas
        c.Mas(Fundir(.03f * r, Elipse(C(.87f, -.06f, -.04f), V(.085f, .25f, .17f) * r).Menos(Elipse(C(.97f, -.03f, .02f), V(.07f, .15f, .09f) * r), .04f * r), Bola(C(.84f, -.27f, .02f), .075f * r)).GirarEn(C(.86f, 0, 0), 0, -14, 0).Doble(), piel, .006f, p => Color.Mezcla(Piel, rub, .4f));
        // Ojos: globo, iris, pupila, brillo y párpados
        foreach (float x in new[] { -.31f, .31f })
        {
            V3 o = C(x, -.01f, .69f); float re = .175f * r; c.Mas(Bola(o, re), new Mat("#F4F0E8", .85f), .005f);
            V3 mir = V3.Normalize(V(-x * .12f, -.05f, 1)); c.Mas(Bola(o + mir * re * .56f, re * .56f), new Mat(Ojos, .9f), .004f); c.Mas(Bola(o + mir * re * .78f, re * .385f), new Mat("#0B0808", .95f), .0035f);
            c.Mas(Bola(o + mir * re * 1.1f + V(.035f, .05f, 0) * r, re * .1f), Mat.Brilla("#FFFFFF"), .002f);
            c.Mas(Bola(o, re * 1.13f).Menos(Bola(o, re * .98f), .002f).Recortar(o + V(0, re * (.42f - .22f * Ceno), 0), V(x * Ceno * 1.1f, -1f, -.45f), .003f), piel, .005f, p => Piel.Por(.9f));
            c.Mas(Bola(o, re * 1.1f).Menos(Bola(o, re * .98f), .002f).Recortar(o - V(0, re * .5f, 0), V(0, 1f, -.3f), .003f), piel, .005f, p => Piel.Por(.9f));
            float si = Math.Sign(x); c.Mas(Tubo((C(x - si * .2f, .2f - .08f * Ceno, .945f), .05f * r), (C(x + si * .02f, .285f, .9f), .066f * r), (C(x + si * .25f, .21f + .03f * Ceno, .735f), .036f * r)).Ruido(.004f, 60f), Mat.Pelo(Ceja), .0055f);
        }
        c.Mas(Fundir(.03f * r, Tubo((C(-.21f, -.505f + so, .77f), .025f * r), (C(-.07f, -.485f, .9f), .05f * r), (C(.07f, -.485f, .9f), .05f * r), (C(.21f, -.505f + so, .77f), .025f * r))), new Mat(Labios, .45f, 0, Patron.Piel), .005f);
        c.Mas(Tubo((C(-.19f, -.56f + so * .9f, .76f), .025f * r), (C(0, -.605f, .885f), .062f * r), (C(.19f, -.56f + so * .9f, .76f), .025f * r)), new Mat(Labios, .5f, 0, Patron.Piel), .005f);

        // ---- Brazos ----
        foreach (int l in new[] { -1, 1 })
        {
            string L = l < 0 ? "I" : "D"; V3 ho = V(l * XHombro, YHombro - .02f * s, 0), co = ho + V(l * .055f, -.25f, -.015f) * s, mu2 = co + V(l * .012f, -.225f, .05f) * s; float ra = (.066f + .022f * mu) * s;
            if (l < 0) { CodoI = co; ManoI = mu2; } else { CodoD = co; ManoD = mu2; }
            var b = m.Pieza("Brazo" + L, ho, "Tronco"); Forma br = Fundir(.03f * s, Capsula(ho, co, ra * 1.04f, ra * .86f), Bola(ho + V(-l * .016f, -.004f, 0) * s, ra * 1.08f), Elipse((ho + co) * .5f + V(0, 0, .014f) * s, V(.055f + .02f * mu, .09f, .055f + .022f * mu) * s));
            if (MangaCorta) { V3 cor = V3.Lerp(ho, co, .62f), di = V3.Normalize(co - ho); b.Mas(br.Inflar(.013f * s).Recortar(cor, di, .006f).Ruido(.003f, 14f), Manga, .01f); b.Mas(br, piel, .01f); } else b.Mas(br.Ruido(.0045f * s, 13f, 1, 1.8f, 1), Manga, .01f);
            var a = m.Pieza("Antebrazo" + L, co, "Brazo" + L); Forma an = Fundir(.02f * s, Capsula(co, mu2, ra * .87f, ra * .6f), Bola(co, ra * .87f));
            if (MangaCorta) a.Mas(an, piel, .01f); else { a.Mas(an.Ruido(.004f * s, 14f, 1, 1.8f, 1), Manga, .01f); a.Mas(Cilindro(V3.Lerp(co, mu2, .9f), V3.Lerp(co, mu2, 1.06f), ra * .72f, ra * .74f, .008f), Manga, .008f); }
            Mano(a, mu2, V3.Normalize(mu2 - co), l, s, piel, Piel);
        }

        // ---- Piernas ----
        foreach (int l in new[] { -1, 1 })
        {
            string L = l < 0 ? "I" : "D"; V3 ca = V(l * XCadera, YCadera - .02f * s, 0), ro = V(l * XCadera * 1.06f, YRodilla, .012f * s), to = V(l * XCadera * 1.1f, .085f * s, -.012f * s); float an = PantalonCorto ? 1.16f : 1f;
            var p = m.Pieza("Pierna" + L, ca, "Tronco"); Forma mus = Fundir(.03f * s, Capsula(ca, ro, (.09f + .012f * g) * s, .064f * s), Elipse(ca + V(0, -.07f, .012f) * s, V(.088f, .12f, .098f) * s));
            if (PantalonCorto) { p.Mas(mus.Inflar(.016f * s).Recortar(V3.Lerp(ca, ro, .74f), V(0, -1, 0), .008f).Ruido(.004f, 12f), Pantalon, .011f); p.Mas(mus, piel, .011f); } else p.Mas(mus.Ruido(.004f * s, 11f, 1, 1.8f, 1), Pantalon, .011f);
            var e = m.Pieza("Espinilla" + L, ro, "Pierna" + L); Forma gem = Fundir(.03f * s, Capsula(ro, to, .066f * s, .045f * s), Elipse(V3.Lerp(ro, to, .3f) + V(0, 0, -.022f) * s, V(.055f, .1f, .056f) * s), Bola(ro, .067f * s));
            if (PantalonCorto) e.Mas(gem, piel, .01f); else { e.Mas(gem.Inflar(.006f * s).Ruido(.0045f * s, 13f, 1, 2f, 1), Pantalon, .011f); e.Mas(Capsula(V3.Lerp(ro, to, .72f), to + V(0, .005f, .008f) * s, .06f * s, .069f * s).Recortar(to + V(0, -.012f, 0) * s, V(0, -1, 0), .012f).Ruido(.004f, 16f), Pantalon, .01f); }
            // Zapato con suela y tacón
            V3 pie = V(to.X, 0, 0); Forma za = Fundir(.05f * s, Elipse(pie + V(l * .004f, .052f, .115f) * s, V(.056f, .046f, .09f) * s), Elipse(pie + V(0, .058f, -.022f) * s, V(.049f, .056f, .064f) * s), Capsula(pie + V(0, .062f, 0) * s, pie + V(0, .1f, -.012f) * s, .05f * s)).Recortar(V(0, .018f * s, 0), V(0, -1, 0), .004f);
            e.Mas(za, Zapato, .008f); e.Mas(Fundir(.04f * s, Elipse(pie + V(l * .004f, .014f, .112f) * s, V(.062f, .03f, .1f) * s), Elipse(pie + V(0, .014f, -.022f) * s, V(.055f, .03f, .07f) * s)).Recortar(V(0, .024f * s, 0), V(0, 1, 0), .004f).Recortar(V(0, .001f, 0), V(0, -1, 0), .004f), Mat.Mate("#1A1512"), .008f);
        }
        piezas = m; return m;
    }
    Modelo piezas;
    public Pieza this[string n] => piezas.Piezas.First(p => p.Nombre == n);

    // Punto de la cabeza en radios desde el centro del cráneo (x derecha, y arriba, z delante)
    public V3 EnCabeza(float x, float y, float z) => Cab + V(x, y, z) * R;

    public static void Mano(Pieza a, V3 mun, V3 dir, int l, float s, Mat piel, Color cp)
    {
        V3 fr = V3.UnitZ, la = V3.Normalize(V3.Cross(dir, fr)) * -l; V3 pa = mun + dir * .06f * s;   // palma hacia el cuerpo
        var d = new List<Forma> { Elipse(pa, V(.03f, .046f, .042f) * s), Capsula(mun - dir * .02f * s, pa, .031f * s, .033f * s) };
        for (int i = 0; i < 4; i++) { float z = (.031f - i * .0205f) * s, lar = (i == 0 ? .9f : i == 3 ? .74f : 1f) * s; V3 k = pa + dir * .03f * s + V(0, 0, z); V3 n = k + dir * .034f * lar + V(-l * .008f, 0, .002f) * s; d.Add(Capsula(k, n, .0135f * s, .0125f * s)); d.Add(Capsula(n, n + dir * .024f * lar + V(-l * .016f, 0, 0) * s, .0125f * s, .0105f * s)); }
        V3 pu = pa + V(-l * .008f, .012f, .034f) * s; d.Add(Capsula(pu, pu + dir * .03f * s + V(-l * .01f, 0, .022f) * s, .0155f * s, .012f * s));
        a.Mas(Fundir(.012f * s, d.ToArray()), piel, .0055f, p => Color.Mezcla(cp, "#C8503C", .12f));
    }
}
