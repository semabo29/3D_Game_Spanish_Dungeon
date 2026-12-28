using static Forma;
// Animales y criaturas: toros, gaviotas, palomas, gatos, el Basajaun, la cara del molino, el Oso y el Madroño y el toro de carretera
static class Bichos
{
    const float PI = MathF.PI;
    static float Sua(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }
    static float R1(V3 p, float f) => Azar.Ruido(p * f);
    static Color Mz(Color a, Color b, float t) => Color.Mezcla(a, b, t);
    static Forma E(float x, float y, float z, float rx, float ry, float rz) => Elipse(V(x, y, z), V(rx, ry, rz));

    // Mechones que caen sobre la superficie de una forma, repartidos en vueltas alrededor de un eje vertical
    static Forma Mechones(Forma f, V3 abajo, V3 arriba, int filas, int porFila, float largo, float r, int semilla, Func<V3, bool> vale = null, float vuelo = .16f, float k = .022f)
    {
        var l = new List<Forma>();
        for (int i = 0; i < filas; i++) for (int j = 0; j < porFila; j++)
        {
            float h1 = Azar.Celda(i, j, semilla), h2 = Azar.Celda(i, j, semilla + 50), h3 = Azar.Celda(i, j, semilla + 99), a = (j + (i % 2) * .5f + (h1 - .5f) * .6f) / porFila * 2 * PI;
            V3 e = V3.Lerp(abajo, arriba, filas < 2 ? .5f : (i + (h2 - .5f) * .7f) / (filas - 1)), d = V(MathF.Sin(a), 0, MathF.Cos(a)), p = e + d * 1.2f;
            for (int n = 0; n < 40; n++) { float q = f.D(p); if (q < .001f) break; p -= d * q * .8f; if (V3.Dot(p - e, d) < 0) break; }
            if (f.D(p) > .02f || vale != null && !vale(p)) continue;
            V3 nn = Malla.Grad(f.D, p, .01f), di = V3.Normalize(V((h1 - .5f) * .5f, -1, (h3 - .5f) * .5f) + nn * vuelo * (.6f + h2 * .8f)); float s = .75f + .5f * h3;
            l.Add(Tubo((p - nn * r * .5f, r * s), (p + di * largo * .5f * s + nn * r * .4f, r * .8f * s), (p + di * largo * s + V((h2 - .5f) * .3f, 0, (h1 - .5f) * .3f) * largo, r * .12f)));
        }
        return Fundir(k, l.ToArray());
    }

    // ================= TOROS =================
    [Escultura] static Modelo Toro() => Bovino("toro", V(1, 1, 1), 1f, false);
    [Escultura] static Modelo Morlaco() => Bovino("boss_toro", V(1.55f, 1.13f, 1.74f), 1.48f, true);

    static Modelo Bovino(string nombre, V3 s, float k, bool jefe)
    {
        var m = new Modelo(nombre) { Tolerancia = jefe ? .0024f : .0018f, RadioSombra = .16f * k };
        float dz = jefe ? -.05f : -.035f, rs = .012f * (jefe ? 1.2f : .85f);
        V3 P(float x, float y, float z) => V(x, y, z) * s + V(0, 0, dz);
        Forma El(float x, float y, float z, float rx, float ry, float rz) => Elipse(P(x, y, z), V(rx, ry, rz) * s);
        Forma Ca(float x, float y, float z, float x2, float y2, float z2, float a, float b) => Capsula(P(x, y, z), P(x2, y2, z2), a * k, b * k);
        Color bas = jefe ? "#211C1E" : "#54301D", osc = jefe ? "#0F0D0F" : "#1F120D", cla = jefe ? "#3A3436" : "#7A4A2B";
        Color Pelaje(V3 p)
        {
            V3 q = (p - V(0, 0, dz)) / s; float n = R1(q, 9f), n2 = R1(q + V(7, 3, 1), 26f);
            float ne = Math.Clamp(Sua(.42f, .16f, q.Y) + Sua(.27f, .46f, q.Z) * .8f, 0, 1);      // patas y cabeza más negras
            Color c = Mz(bas, cla, Sua(.8f, .93f, q.Y) * Sua(.3f, .1f, q.Z) * .7f + (n - .5f) * .5f); return Mz(c, osc, Math.Clamp(ne * .85f + (n2 - .5f) * .25f, 0, 1));
        }
        var pe = new Mat(bas, jefe ? .24f : .17f, 0, Patron.Pelo); Color cp = jefe ? "#2A2422" : "#1C1512"; var pez = new Mat(cp, .45f);

        // ---- Tronco: costillar, vientre, grupa, morrillo y pecho ----
        var t = m.Pieza("Tronco", P(0, .62f, 0));
        Forma cu = Fundir(.055f * k, El(0, .63f, .11f, .185f, .225f, .25f), El(0, .615f, -.1f, .16f, .175f, .24f), El(0, .69f, -.29f, .15f, .155f, .16f), El(0, .815f, .19f, .115f, .15f, .23f), El(0, .75f, .32f, .12f, .165f, .14f), El(0, .76f, -.04f, .1f, .09f, .22f), El(0, .52f, .27f, .1f, .14f, .12f), Ca(0, .82f, .05f, 0, .8f, -.33f, .045f, .04f));
        cu = Fundir(.048f * k, cu, El(.128f, .67f, .2f, .075f, .16f, .095f).GirarEn(P(.128f, .67f, .2f), -14, 0, 0).Doble(), El(.12f, .665f, -.285f, .078f, .14f, .12f).Doble(), Ca(.1f, .5f, -.2f, .13f, .53f, .06f, .05f, .05f).Doble());
        // Costillas y pliegues del cuello
        cu = cu.Relieve(.008f * k, p => { V3 q = (p - V(0, 0, dz)) / s; float c = MathF.Sin(q.Z * 95f + q.Y * 12f) * Sua(-.2f, -.1f, q.Z) * Sua(.12f, .04f, q.Z) * Sua(.5f, .58f, q.Y) * Sua(.78f, .68f, q.Y) * .0028f; float g = MathF.Sin(q.Z * 120f - q.Y * 40f) * Sua(.27f, .33f, q.Z) * Sua(.86f, .75f, q.Y) * .003f; return (c + g) * k; }).Ruido(.003f * k, 14f);
        t.Mas(cu, pe, rs, Pelaje);
        t.Mas(Fundir(.03f * k, El(0, .56f, .36f, .032f, .15f, .085f), El(0, .47f, .3f, .035f, .08f, .08f)).Ruido(.005f * k, 22f, 1, .5f, 1.6f), pe, rs, Pelaje);

        // ---- Cabeza ----
        var c = m.Pieza("Cabeza", P(0, .76f, .35f), "Tronco");
        Forma ca = Fundir(.04f * k, El(0, .765f, .37f, .105f, .14f, .09f), El(0, .845f, .43f, .088f, .07f, .07f), El(.045f, .73f, .455f, .05f, .085f, .06f).Doble(), Ca(0, .79f, .47f, 0, .645f, .55f, .066f, .054f), Ca(0, .69f, .45f, 0, .595f, .525f, .05f, .04f));
        ca = Fundir(.018f * k, ca, Ca(.045f, .835f, .5f, .092f, .81f, .46f, .02f, .019f).Doble(), Ca(.03f, .74f, .535f, .05f, .66f, .55f, .015f, .016f).Doble());
        ca = ca.Menos(Tubo((P(.07f, .64f, .49f), .006f * k), (P(.052f, .605f, .55f), .006f * k), (P(0, .59f, .59f), .006f * k)).Doble(), .008f * k);
        Color moc = jefe ? "#2E2628" : "#C9AE92";
        c.Mas(ca, pe, rs * .8f, p => { V3 q = (p - V(0, 0, dz)) / s; float d = (q - V(0, .61f, .575f)).Length(); return Mz(Pelaje(p), moc, Sua(.095f, .06f, d) * .85f); });
        c.Mas(Fundir(.02f * k, El(0, .636f, .58f, .05f, .036f, .032f), El(.032f, .628f, .572f, .032f, .034f, .032f).Doble()).Menos(El(.031f, .632f, .606f, .015f, .011f, .018f).Doble(), .008f * k), new Mat(jefe ? "#1A1416" : "#33221F", .8f), .006f * k);
        // Ojos: hundidos bajo el arco, con párpado
        foreach (int l in new[] { -1, 1 })
        {
            V3 o = P(l * .076f, .788f, .487f); float r = .021f * k; V3 mi = V3.Normalize(V(l * .62f, -.05f, .78f));
            if (jefe) { c.Mas(Bola(o, r), Mat.Brilla("#FF2A12"), .006f); c.Mas(Bola(o + mi * r * .55f, r * .56f), Mat.Brilla("#FFC23A"), .005f); c.Mas(Bola(o + mi * r * .85f, r * .32f), new Mat("#160404", .9f), .004f); }
            else { c.Mas(Bola(o, r), new Mat("#8A6A50", .85f), .005f); c.Mas(Bola(o + mi * r * .22f, r * .87f), new Mat("#1E0E08", .95f), .004f); c.Mas(Bola(o + mi * r * .98f + V(0, r * .38f, 0), r * .16f), Mat.Brilla("#FFFFFF"), .002f); }
            c.Mas(Bola(o, r * 1.2f).Menos(Bola(o, r * .98f), .002f).Recortar(o + V(0, r * .3f, 0), V(-l * .55f, -1, -.35f), .003f), pe, .005f * k, p => osc);
            // Oreja: hoja acucharada que cae un poco
            V3 or = P(l * .082f, .85f, .405f), pu = P(l * (jefe ? .155f : .185f), .825f, .375f); Forma oj = Tubo((or, .02f * k), (V3.Lerp(or, pu, .5f) + V(0, .004f, 0), .036f * k), (pu, .008f * k)); V3 me = V3.Lerp(or, pu, .55f);
            c.Mas(oj.Escalar(1, 1, 1).Menos(Tubo((V3.Lerp(or, pu, .2f) + V(0, 0, .026f) * k, .012f * k), (me + V(0, 0, .034f) * k, .027f * k), (V3.Lerp(or, pu, .9f) + V(0, 0, .012f) * k, .005f * k)), .008f), pe, .007f * k, p => Pelaje(p));
            // Cuerno: sale de lado, avanza y sube
            var pts = jefe ? new[] { (P(l * .06f, .885f, .415f), .045f * k), (P(l * .17f, .9f, .42f), .041f * k), (P(l * .31f, .885f, .46f), .034f * k), (P(l * .405f, .93f, .515f), .023f * k), (P(l * .43f, 1.03f, .55f), .004f) }
                           : new[] { (P(l * .06f, .885f, .415f), .038f), (P(l * .15f, .9f, .42f), .034f), (P(l * .255f, .92f, .45f), .028f), (P(l * .31f, 1.0f, .49f), .018f), (P(l * .3f, 1.13f, .5f), .003f) };
            V3 punta = pts[^1].Item1, raiz = pts[0].Item1; float lar = (punta - raiz).Length();
            c.Mas(Tubo(pts).Relieve(.004f, p => { float d = (p - raiz).Length() / lar; return MathF.Sin(d * 60f) * .0016f * k * Sua(.5f, .25f, d); }), new Mat("#E8D9B4", .55f), .0065f * k, p => { float d = (p - raiz).Length() / lar; return Mz(Mz("#8C7758", "#EADDBB", Sua(.2f, .42f, d)), "#241A16", Sua(.68f, .92f, d)); }, .0014f * k);
        }
        // Testuz: rizos entre los cuernos
        var riz = new List<Forma>(); for (int i = 0; i < 13; i++) { float a = i * 2.4f, q = .012f + .0125f * MathF.Sqrt(i) * 1.2f; riz.Add(Ca(MathF.Cos(a) * q * 1.15f, .888f + MathF.Sin(a) * q * .5f, .44f - MathF.Sin(a) * q * .5f, MathF.Cos(a) * q * 1.4f, .85f + MathF.Sin(a) * q * .6f, .493f, .019f, .011f)); }
        c.Mas(Fundir(.008f * k, riz.ToArray()).Ruido(.003f * k, 50f), pe, .007f * k, p => Mz(osc, bas, R1(p, 60f) * .6f));
        c.Mas(Aro(P(0, .585f, .6f), V(0, .35f, 1), .03f * k, .0062f * k), Mat.Metalico(jefe ? "#C9CCD2" : "#E5B844", .85f), .004f * k);

        // ---- Patas ----
        foreach (int l in new[] { -1, 1 })
        {
            string L = l < 0 ? "I" : "D"; float x = .128f, xr = .118f;
            void Pezuna(Pieza e, float px, float z)
            {
                V3 b = P(l * px, 0, z); Forma pz = Fundir(.012f * k, Cilindro(b + V(-.021f, 0, .004f) * k, b + V(-.016f, .064f, -.014f) * k, .036f * k, .026f * k, .008f * k), Cilindro(b + V(.021f, 0, .004f) * k, b + V(.016f, .064f, -.014f) * k, .036f * k, .026f * k, .008f * k));
                e.Mas(pz.Menos(Caja(b + V(0, .02f, .045f) * k, V(.007f, .1f, .07f) * k, .002f), .004f), pez, .0065f * k, p => Mz(cp, "#6B5A48", Sua(.03f, 0, p.Y) * .4f + R1(p, 40f) * .2f));
                e.Mas(Capsula(b + V(-.02f, .058f, -.05f) * k, b + V(-.021f, .045f, -.058f) * k, .011f * k, .008f * k), pez, .006f * k); e.Mas(Capsula(b + V(.02f, .058f, -.05f) * k, b + V(.021f, .045f, -.058f) * k, .011f * k, .008f * k), pez, .006f * k);
            }
            var a = m.Pieza("PataD" + L, P(l * x, .6f, .2f), "Tronco");
            a.Mas(Fundir(.03f * k, El(l * x, .6f, .2f, .07f, .12f, .085f), Ca(l * x, .55f, .19f, l * x, .32f, .2f, .07f, .043f), El(l * (x + .012f), .46f, .2f, .045f, .09f, .055f), Bola(P(l * x, .315f, .203f), .045f * k)), pe, rs * .85f, Pelaje);
            var b = m.Pieza("CanaD" + L, P(l * x, .315f, .2f), "PataD" + L);
            b.Mas(Fundir(.018f * k, Bola(P(l * x, .315f, .203f), .045f * k), Ca(l * x, .3f, .206f, l * x, .11f, .192f, .034f, .029f), Ca(l * x, .28f, .185f, l * x, .1f, .175f, .018f, .017f), Bola(P(l * x, .095f, .192f), .037f * k), Ca(l * x, .09f, .195f, l * x, .05f, .21f, .033f, .036f)), pe, rs * .8f, Pelaje);
            Pezuna(b, x, .213f);
            var d = m.Pieza("PataT" + L, P(l * xr, .64f, -.28f), "Tronco");
            d.Mas(Fundir(.035f * k, El(l * xr, .575f, -.28f, .066f, .15f, .108f), El(l * xr, .48f, -.245f, .058f, .09f, .085f), Ca(l * xr, .46f, -.27f, l * xr, .3f, -.365f, .06f, .036f), Bola(P(l * xr, .3f, -.36f), .041f * k)), pe, rs * .85f, Pelaje);
            var g = m.Pieza("CanaT" + L, P(l * xr, .3f, -.36f), "PataT" + L);
            g.Mas(Fundir(.018f * k, Bola(P(l * xr, .3f, -.36f), .041f * k), Ca(l * xr, .325f, -.395f, l * xr, .26f, -.378f, .018f, .02f), Ca(l * xr, .29f, -.36f, l * xr, .11f, -.348f, .034f, .029f), Bola(P(l * xr, .095f, -.35f), .037f * k), Ca(l * xr, .09f, -.345f, l * xr, .05f, -.33f, .033f, .036f)), pe, rs * .8f, Pelaje);
            Pezuna(g, xr, -.327f);
        }
        // ---- Cola con borla ----
        var co = m.Pieza("Cola", P(0, .775f, -.42f), "Tronco");
        co.Mas(Tubo((P(0, .775f, -.405f), .034f * k), (P(0, .765f, -.46f), .024f * k), (P(.01f, .62f, -.49f), .015f * k), (P(.018f, .45f, -.475f), .011f * k)), pe, .008f * k, Pelaje);
        var bor = new List<Forma>(); for (int i = 0; i < 7; i++) { float an = i * 2 * PI / 7; bor.Add(Tubo((P(.018f, .47f, -.475f), .01f * k), (P(.018f + MathF.Cos(an) * .02f, .39f, -.475f + MathF.Sin(an) * .018f), .015f * k), (P(.02f + MathF.Cos(an + .5f) * .012f, .28f + .025f * Azar.Celda(i), -.47f + MathF.Sin(an + .5f) * .01f), .003f * k))); }
        co.Mas(Fundir(.01f * k, bor.ToArray()), pe, .008f * k, p => osc);
        if (!jefe) return m;

        // ---- El Morlaco: banderillas, cicatrices y divisa ----
        string[][] cols = { new[] { "#D6202B", "#F4C020" }, new[] { "#1F7FD0", "#F2EFE6" }, new[] { "#2F9E44", "#F4C020" }, new[] { "#D6202B", "#F2EFE6" }, new[] { "#E8602A", "#7A2FA0" } };
        for (int i = 0; i < 5; i++)
        {
            int l = i % 2 == 0 ? -1 : 1; V3 a = P(l * (.05f + .015f * (i % 3)), .945f - .012f * i, .27f - i * .062f), di = V3.Normalize(V(l * (.75f + .12f * i), .5f, -.75f - .1f * i)), b = a + di * .36f;
            t.Mas(Capsula(a - di * .06f, b, .0085f), Mat.Madera("#E3D2A8"), .006f);
            string c1 = cols[i][0], c2 = cols[i][1]; float Fr(V3 p) { float d = V3.Dot(p - a, di) * 26f; return d - MathF.Floor(d); }
            t.Mas(Cilindro(a + di * .1f, a + di * .355f, .0175f, .0175f, .006f).Relieve(.009f, p => (1f - Fr(p)) * .008f), Mat.Tela(c1), .006f, p => ((int)MathF.Floor(V3.Dot(p - a, di) * 26f) & 1) == 0 ? c1 : c2, .0022f);
        }
        // Cicatrices: surco rosado con puntos
        void Cicatriz(Pieza pz, Forma so, params (float x, float y, float z)[] g)
        {
            var pp = g.Select(q => { V3 p = P(q.x, q.y, q.z); for (int i = 0; i < 12; i++) p -= Malla.Grad(so.D, p, .01f) * so.D(p) * .9f; return p; }).ToArray();
            pz.Mas(Tubo(pp.Select((p, i) => (p, i == 0 || i == pp.Length - 1 ? .005f : .0125f)).ToArray()), new Mat("#A8645C", .4f, 0, Patron.Piel), .006f, p => Mz("#B8766A", "#7A3A36", R1(p, 60f)));
            for (int i = 0; i < pp.Length - 1; i++) { V3 q = (pp[i] + pp[i + 1]) * .5f, u = V3.Normalize(pp[i + 1] - pp[i]), n = Malla.Grad(so.D, q, .01f), w = V3.Cross(u, n); pz.Mas(Capsula(q - w * .034f, q + w * .034f, .006f), new Mat("#A8645C", .3f), .004f); }
        }
        Cicatriz(t, cu, (-.2f, .72f, .0f), (-.2f, .67f, -.05f), (-.2f, .63f, -.07f), (-.2f, .58f, -.12f)); Cicatriz(t, cu, (.2f, .74f, .12f), (.2f, .66f, .1f), (.2f, .58f, .05f), (.2f, .53f, .04f)); Cicatriz(t, cu, (-.2f, .74f, -.3f), (-.2f, .7f, -.24f), (-.2f, .68f, -.2f));
        Cicatriz(c, ca, (.02f, .83f, .56f), (-.005f, .775f, .56f), (-.035f, .72f, .57f));
        return m;
    }

    // ================= GAVIOTAS =================
    static readonly Color Bl = "#F3F1EA", Gri = "#9AA6B4", Neg = "#23242A", Pico = "#F2B21E", Pata = "#EE9A5A";

    [Escultura] static Modelo GaviotaReina()
    {
        var m = new Modelo("boss_gaviota") { Tolerancia = .0022f }; var bl = Mat.Pelo(Bl);
        Color Blanco(V3 p) => Mz(Mz(Bl, "#C9CDD6", Sua(.55f, .25f, p.Y) * .35f), "#DAD6CC", R1(p, 14f) * .5f);
        var t = m.Pieza("Tronco", V(0, .5f, 0));
        Forma cu = Fundir(.11f, E(0, .6f, .0f, .325f, .335f, .4f), E(0, .62f, .2f, .27f, .29f, .24f), E(0, .66f, -.36f, .19f, .17f, .26f), Capsula(V(0, .85f, .24f), V(0, 1.0f, .33f), .17f, .125f));
        // Plumas en escamas suaves por el pecho
        Forma plu = cu.Relieve(.008f, p => { float a = MathF.Atan2(p.X, p.Z + .1f) * 5f, f = p.Y * 10f; float ff = MathF.Floor(f), u = a + (((int)ff & 1) == 0 ? .5f : 0f); float du = u - MathF.Floor(u) - .5f, dv = f - ff; float g = dv - du * du * 1.7f; g -= MathF.Floor(g); return (1f - g) * Sua(0, .22f, g) * .012f * Sua(.3f, .4f, p.Y) * Sua(1f, .85f, p.Y); });
        t.Mas(plu, bl, .0115f, Blanco, .003f);
        // Cola en abanico
        var col = new List<Forma>(); for (int i = -3; i <= 3; i++) { float a = i * .13f; V3 b = V(MathF.Sin(a) * .5f, .69f - MathF.Abs(i) * .008f, -.36f - MathF.Cos(a) * .44f); col.Add(Capsula(V(i * .02f, .7f, -.45f), b, .04f, .045f)); }
        t.Mas(Fundir(.01f, col.ToArray()).Escalar(1, .42f, 1).Mover(0, .405f, 0), bl, .01f, p => Mz(Blanco(p), Neg, Sua(-.7f, -.74f, p.Z) * .9f));
        // Manto de terciopelo con ribete de armiño
        Color roj = "#A5121F"; Forma env = cu.Inflar(.036f), man = Fundir(.06f, env, E(0, .77f, -.5f, .25f, .1f, .22f)).Menos(cu.Inflar(.006f), .004f).Relieve(.012f, p => MathF.Sin(p.X * 42f) * .009f * Sua(-.05f, -.45f, p.Z)).Recortar(V(0, .845f, 0), V(0, -1, .13f), .01f).Recortar(V(0, 1, .23f), V(0, .25f, 1), .01f);
        t.Mas(man, new Mat(roj, .25f, 0, Patron.Tela), .011f, p => Mz(roj, "#5E0A16", R1(p, 11f) * .5f + Sua(.02f, -.02f, MathF.Sin(p.X * 42f)) * .3f), .0032f);
        Color Armino(V3 p) { V3 q = p * 13f; float x = q.X - MathF.Floor(q.X) - .5f, y = q.Z + q.Y - MathF.Floor(q.Z + q.Y) - .5f; return x * x * 3 + y * y < .055f ? "#1A1618" : Mz("#FAF6EC", "#DDD6C8", R1(p, 30f)); }
        Forma bor = Fundir(.06f, env, E(0, .77f, -.5f, .25f, .1f, .22f)).Inflar(.014f).Menos(cu, .004f).Recortar(V(0, .825f, 0), V(0, -1, .13f), .015f).Recortar(V(0, .872f, 0), V(0, 1, -.13f), .015f).Recortar(V(0, 1, .23f), V(0, .25f, 1), .01f);
        t.Mas(bor.Ruido(.004f, 45f), Mat.Pelo("#FAF6EC"), .01f, Armino, .003f);
        t.Mas(Aro(V(0, 0, 0), V(0, 1, 0), .165f, .052f).Escalar(1.05f, .9f, 1).Girar(28, 0, 0).Mover(0, .925f, .26f).Ruido(.007f, 32f), Mat.Pelo("#FAF6EC"), .009f, Armino);
        // Collar y medallón
        t.Mas(Tubo((V(-.15f, .87f, .39f), .012f), (V(-.09f, .79f, .455f), .013f), (V(0, .75f, .475f), .013f), (V(.09f, .79f, .455f), .013f), (V(.15f, .87f, .39f), .012f)).Relieve(.004f, p => MathF.Sin(p.X * 170f) * .004f), Mat.Metalico("#F0C040", .85f), .005f);
        t.Mas(Cilindro(V(0, .7f, .455f), V(0, .705f, .497f), .058f, .052f, .008f), Mat.Metalico("#F0C040", .85f), .006f); t.Mas(E(0, .703f, .497f, .028f, .028f, .014f), new Mat("#1C5FC4", .95f), .005f);

        // ---- Cabeza ----
        var c = m.Pieza("Cabeza", V(0, .96f, .29f), "Tronco");
        Forma ca = Fundir(.07f, E(0, 1.08f, .36f, .165f, .15f, .175f), Capsula(V(0, .96f, .29f), V(0, 1.05f, .34f), .13f, .14f), E(.085f, 1.05f, .44f, .07f, .065f, .08f).Doble());
        c.Mas(ca, bl, .01f, p => Mz(Blanco(p), "#B8BFCB", Sua(1.12f, 1.2f, p.Y) * .4f));
        Forma pi = Tubo((V(0, 1.072f, .47f), .07f), (V(0, 1.078f, .6f), .056f), (V(0, 1.062f, .72f), .045f), (V(0, 1.02f, .795f), .03f), (V(0, .955f, .805f), .008f)).Escalar(.78f, 1, 1);
        c.Mas(pi.Menos(Capsula(V(.04f, 1.09f, .6f), V(.04f, 1.085f, .65f), .008f).Doble(), .005f), new Mat(Pico, .6f), .007f, p => Mz(Mz(Pico, "#E07818", Sua(.6f, .8f, p.Z) * .7f), "#FFE08A", Sua(1.1f, 1.13f, p.Y) * .4f));
        c.Mas(Tubo((V(0, 1.015f, .47f), .052f), (V(0, .995f, .6f), .038f), (V(0, .985f, .7f), .03f), (V(0, .98f, .755f), .009f)).Escalar(.8f, 1, 1), new Mat(Pico, .55f), .007f, p => Mz(Mz(Pico, "#C87414", .35f), "#D31F2A", Sua(.055f, .035f, (p - V(0, .96f, .69f)).Length())));
        foreach (int l in new[] { -1, 1 })
        {
            V3 o = V(l * .105f, 1.105f, .475f), mi = V3.Normalize(V(l * .55f, -.02f, .84f)); float r = .042f;
            c.Mas(Bola(o, r * 1.13f).Recortar(o + mi * r * .5f, mi, .006f), new Mat("#D8402A", .5f), .006f); c.Mas(Bola(o, r), new Mat("#FFE25A", .9f), .0055f); c.Mas(Bola(o + mi * r * .62f, r * .5f), new Mat("#0C0A0A", .95f), .0045f); c.Mas(Bola(o + mi * r * 1.0f + V(-.008f, .016f, 0), r * .15f), Mat.Brilla("#FFFFFF"), .003f);
            c.Mas(Tubo((V(l * .035f, 1.118f, .545f), .02f), (V(l * .1f, 1.147f, .515f), .024f), (V(l * .16f, 1.175f, .43f), .012f)).Ruido(.004f, 40f), Mat.Pelo("#5A5E68"), .007f);
        }
        // Corona ladeada
        Forma Cor(Forma f) => f.Girar(-7, 0, -7).Mover(0, 1.195f, .325f); var oro = Mat.Metalico("#F5C23C", .85f);
        Forma aro = Cilindro(V(0, 0, 0), V(0, .075f, 0), .125f, .135f, .006f).Menos(Cilindro(V(0, -.05f, 0), V(0, .3f, 0), .108f, .12f, .002f), .003f); var pun = new List<Forma> { aro, Aro(V(0, .006f, 0), V(0, 1, 0), .124f, .013f), Aro(V(0, .072f, 0), V(0, 1, 0), .13f, .01f) }; var per = new List<Forma>();
        for (int i = 0; i < 8; i++) { float a = i * PI / 4; V3 d = V(MathF.Sin(a), 0, MathF.Cos(a)); float al = i % 2 == 0 ? .175f : .135f; pun.Add(Capsula(d * .127f + V(0, .06f, 0), d * .15f + V(0, al, 0), .03f, .008f)); per.Add(Bola(d * .152f + V(0, al + .012f, 0), i % 2 == 0 ? .019f : .015f)); }
        c.Mas(Cor(Fundir(.012f, pun.ToArray())), oro, .006f); c.Mas(Cor(Union(per.ToArray())), new Mat("#FFF6E6", .9f), .006f);
        c.Mas(Cor(E(0, .05f, 0, .112f, .07f, .112f)), new Mat("#9E1020", .2f, 0, Patron.Tela), .009f);
        for (int i = 0; i < 8; i++) { float a = i * PI / 4; V3 d = V(MathF.Sin(a), 0, MathF.Cos(a)); c.Mas(Cor(Bola(d * .137f + V(0, .04f, 0), i % 2 == 0 ? .019f : .014f)), i == 0 ? Mat.Brilla("#FF2440") : new Mat(i % 2 == 0 ? "#D01030" : "#1E70D0", .95f), .005f); }

        // ---- Patas ----
        foreach (int l in new[] { -1, 1 })
        {
            string L = l < 0 ? "I" : "D"; float x = l * .15f; var p = m.Pieza("Pierna" + L, V(x, .37f, .0f), "Tronco");
            p.Mas(Fundir(.03f, E(x, .37f, .0f, .1f, .115f, .11f), E(x, .28f, .005f, .065f, .06f, .065f)).Ruido(.004f, 28f), bl, .01f, Blanco); p.Mas(Capsula(V(x, .28f, 0), V(x, .19f, .01f), .034f, .033f), new Mat(Pata, .45f), .008f);
            var e = m.Pieza("Espinilla" + L, V(x, .19f, .01f), "Pierna" + L); Forma Pal(float g, float y) => Silueta(g, g * .45f, false, (-.028f, -.04f), (.028f, -.04f), (.1f, .14f), (.055f, .135f), (.0f, .178f), (-.055f, .135f), (-.1f, .14f)).Girar(90, 0, 0).Mover(x, y, .03f);
            e.Mas(Fundir(.02f, Bola(V(x, .19f, .01f), .036f), Capsula(V(x, .19f, .01f), V(x, .035f, .0f), .03f, .027f), Pal(.018f, .013f), Capsula(V(x, .022f, .0f), V(x - .092f, .016f, .165f), .021f, .014f), Capsula(V(x, .022f, .0f), V(x + .092f, .016f, .165f), .021f, .014f), Capsula(V(x, .024f, .0f), V(x, .016f, .2f), .021f, .015f), Capsula(V(x, .03f, -.01f), V(x, .012f, -.06f), .016f, .009f)).Recortar(V(0, .001f, 0), V(0, -1, 0), .003f).Relieve(.003f, q => q.Y > .05f ? MathF.Sin(q.Y * 190f) * .0014f : 0f), new Mat(Pata, .45f), .0075f, q => Mz(Pata, "#D87838", R1(q, 25f) * .7f));
            foreach (float u in new[] { -.092f, 0f, .092f }) e.Mas(Capsula(V(x + u, .018f, u == 0 ? .2f : .165f), V(x + u * 1.08f, .008f, u == 0 ? .225f : .188f), .009f, .003f), new Mat("#3A2A22", .6f), .004f);
        }
        return m;
    }

    // Ala izquierda: raíz en +x, punta negra en -x
    [Escultura] static Modelo GaviotaAla()
    {
        var m = new Modelo("boss_gaviota_ala") { Tolerancia = .0022f }; var a = m.Pieza("Todo"); var l = new List<Forma>(); float Y(float x) => .034f + .012f * MathF.Cos(x * 2.4f);
        Forma Plu(V3 p, V3 q, float r, float r2) { V3 M = (p + q) * .5f; return Capsula(p, q, r, r2).Mover(-M).Escalar(1, .24f, 1).Mover(M); }
        for (int i = 0; i < 8; i++) { float u = i / 7f, x = -.14f - u * .2f; l.Add(Plu(V(x, .03f + .001f * i, .12f + u * .08f), V(-.17f - .345f * MathF.Pow(u, .75f), .02f + .0022f * i, -.2f + .37f * u * u), .036f, .024f)); }
        Forma prim = Fundir(.004f, l.ToArray()); l.Clear();
        for (int i = 0; i < 9; i++) { float x = .5f - i * .077f; l.Add(Plu(V(x, .03f + .0008f * i, .08f), V(x + .012f, .019f + .001f * i, -.262f + .009f * i), .046f, .04f)); }
        Forma sec = Fundir(.004f, l.ToArray()); l.Clear();
        for (int i = 0; i < 10; i++) { float x = .5f - i * .078f; l.Add(Plu(V(x, .044f, .14f + .06f * Sua(.5f, -.2f, x)), V(x + .01f, .036f, -.08f + .012f * i), .045f, .038f)); }
        Forma cob = Fundir(.005f, l.ToArray()); l.Clear();
        for (int i = 0; i < 13; i++) { float x = .52f - i * .068f; l.Add(Plu(V(x, .054f, .2f), V(x + .008f, .05f, .045f + .009f * i), .04f, .032f)); }
        Forma cob2 = Fundir(.006f, l.ToArray());
        a.Mas(prim, Mat.Pelo(Neg), .0075f, p => { float e = Azar.Ruido(p * 30f); Color c = Mz(Neg, "#3E414C", e * .6f); c = Mz(c, Gri, Sua(-.33f, -.2f, p.X) * Sua(-.1f, .1f, p.Z)); return Mz(c, "#F4F2EC", Sua(-.468f, -.49f, p.X)); });
        a.Mas(sec, Mat.Pelo(Gri), .0085f, p => Mz(Mz("#8592A2", "#6A7788", R1(p, 25f) * .8f), "#F6F4EE", Sua(-.18f, -.235f, p.Z - Math.Max(0, .5f - p.X) * .1f)));
        a.Mas(cob, Mat.Pelo(Gri), .0085f, p => Mz("#8D9AAA", "#74818F", R1(p, 22f) * .8f)); a.Mas(cob2, Mat.Pelo("#AEB8C4"), .0085f, p => Mz("#AEB8C4", "#96A3B1", R1(p, 22f)));
        // Hueso del ala: borde de ataque blanco
        a.Mas(Tubo((V(.52f, .042f, .19f), .036f), (V(.3f, .044f, .235f), .036f), (V(.02f, .044f, .275f), .036f), (V(-.2f, .042f, .27f), .03f), (V(-.4f, .036f, .225f), .016f), (V(-.5f, .032f, .185f), .007f)), Mat.Pelo(Bl), .0085f, p => Mz(Mz(Bl, "#C4CCD6", R1(p, 20f) * .6f), Neg, Sua(-.26f, -.36f, p.X)));
        return m;
    }

    // Ladrona en vuelo: alas en M, pico entreabierto
    [Escultura] static Modelo Gaviota()
    {
        var m = new Modelo("gaviota") { Tolerancia = .0018f, RadioSombra = .08f }; var g = m.Pieza("Todo"); var bl = Mat.Pelo(Bl); Color B(V3 p) => Mz(Bl, "#C2C9D4", Sua(.0f, -.07f, p.Y) * .7f);
        g.Mas(Fundir(.04f, E(0, -.015f, .02f, .062f, .062f, .15f), E(0, -.005f, -.13f, .038f, .034f, .1f), Capsula(V(0, .0f, .12f), V(0, .025f, .205f), .05f, .042f), E(0, .034f, .235f, .044f, .042f, .052f)), bl, .007f, B);
        g.Mas(Silueta(.014f, .006f, false, (-.025f, -.17f), (.025f, -.17f), (.075f, -.335f), (.038f, -.345f), (0, -.35f), (-.038f, -.345f), (-.075f, -.335f)).Girar(90, 0, 0), bl, .006f, B);
        var pi = new Mat(Pico, .6f);
        g.Mas(Tubo((V(0, .035f, .265f), .022f), (V(0, .036f, .31f), .0165f), (V(0, .026f, .342f), .011f), (V(0, .01f, .348f), .003f)).Escalar(.8f, 1, 1), pi, .0045f);
        g.Mas(Tubo((V(0, .014f, .265f), .016f), (V(0, .004f, .305f), .0115f), (V(0, -.004f, .33f), .004f)).Escalar(.85f, 1, 1), pi, .0045f, p => Mz(Pico, "#D31F2A", Sua(.022f, .014f, (p - V(0, -.008f, .313f)).Length())));
        foreach (int l in new[] { -1, 1 }) { V3 o = V(l * .034f, .046f, .256f); g.Mas(Bola(o, .0125f), new Mat("#FFE25A", .9f), .003f); g.Mas(Bola(o + V(l * .006f, 0, .004f), .008f), new Mat("#0C0A0A", .95f), .0025f); g.Mas(Tubo((V(l * .018f, .054f, .288f), .006f), (V(l * .038f, .064f, .262f), .0075f), (V(l * .044f, .068f, .235f), .004f)), Mat.Pelo("#6A6E78"), .0035f); }
        // Patas recogidas
        g.Mas(Union(Capsula(V(.022f, -.06f, -.06f), V(.02f, -.055f, -.17f), .008f, .006f), Capsula(V(.02f, -.055f, -.17f), V(.024f, -.052f, -.215f), .013f, .007f)).Doble(), new Mat(Pata, .45f), .0045f);
        // Alas
        float H(float x) { x = Math.Abs(x); return .02f + .05f * Sua(.02f, .17f, x) - .06f * Sua(.2f, .43f, x); }
        Forma pl = Silueta(.016f, .006f, false, (.0f, .085f), (.07f, .1f), (.15f, .13f), (.2f, .13f), (.29f, .09f), (.37f, .03f), (.43f, -.045f), (.425f, -.055f), (.385f, -.03f), (.395f, -.065f), (.385f, -.07f), (.345f, -.035f), (.35f, -.075f), (.337f, -.078f), (.3f, -.045f), (.3f, -.085f), (.285f, -.086f), (.25f, -.06f), (.24f, -.088f), (.2f, -.075f), (.15f, -.09f), (.1f, -.095f), (.05f, -.105f), (0, -.1f)).Girar(90, 0, 0);
        pl = Fundir(.02f, pl, Tubo((V(0, .0f, .06f), .018f), (V(.08f, 0, .085f), .0155f), (V(.17f, 0, .113f), .0135f), (V(.29f, 0, .076f), .0085f), (V(.36f, 0, .026f), .004f)));
        Forma ala = new Forma(p => pl.D(V(p.X, p.Y - H(p.X), p.Z)) * .85f, V(-.0f, -.04f, -.12f), V(.44f, .1f, .15f)).Doble();
        g.Mas(ala, Mat.Pelo(Gri), .005f, p =>
        {
            float x = Math.Abs(p.X), pun = Sua(.27f, .32f, x + (p.Z < 0 ? .03f : 0)); Color c = p.Y < H(x) - .003f ? Mz(Bl, "#CBD2DC", .5f) : Mz(Gri, "#7F8C9C", R1(p, 40f) * .6f + (MathF.Sin(x * 190f) > .4f && p.Z < .02f ? .35f : 0));
            c = Mz(c, "#F6F4EE", Sua(-.055f, -.08f, p.Z) * (1 - pun)); c = Mz(c, Neg, pun); return x > .385f && p.Z < -.03f ? Mz(c, "#F6F4EE", .8f) : c;
        }, .0016f);
        return m;
    }

    // Bandada de fondo: silueta en vuelo, plana en x,y
    [Escultura] static Modelo Pajaro()
    {
        var m = new Modelo("bird") { Tolerancia = .004f }; Color c = "#2B2B33"; Forma ala = Tubo((V(.0f, -.095f, 0), .026f), (V(.055f, .02f, .0f), .027f), (V(.115f, .078f, -.005f), .021f), (V(.215f, .125f, -.02f), .009f)).Escalar(1, 1, .8f);
        m.Pieza("Todo").Mas(Fundir(.03f, ala.Doble(), E(0, -.105f, .0f, .032f, .034f, .05f)), Mat.Mate(c), .011f, p => Mz(c, "#4A4A56", Sua(0, .12f, p.Y) * .5f)); return m;
    }

    // ================= PALOMAS =================  (miran hacia -z, como las de cubos)
    [Escultura] static IEnumerable<Modelo> Palomas() { for (int v = 0; v < 3; v++) yield return Paloma(v); }
    static Modelo Paloma(int v)
    {
        var m = new Modelo("paloma" + v) { Tolerancia = .0021f, RadioSombra = .06f }; var g = m.Pieza("Todo");
        Color cu = new Color[] { "#8791A0", "#EFECE4", "#9A6A48" }[v], al = new Color[] { "#A7B0BC", "#F6F3EC", "#B98A62" }[v], os = new Color[] { "#4A5262", "#C9C4BA", "#5E3A26" }[v], ba = new Color[] { "#2A2E38", "#D8D2C6", "#4A2C1E" }[v];
        void Pon(Forma f, Mat ma, float res, Func<V3, Color> pi = null, float tol = 0) => g.Mas(new Forma(p => f.D(V(-p.X / 1.2f, p.Y, -p.Z)), V(-f.Max.X * 1.2f, f.Min.Y, -f.Max.Z), V(-f.Min.X * 1.2f, f.Max.Y, -f.Min.Z)), ma, res, pi == null ? null : p => pi(V(-p.X / 1.2f, p.Y, -p.Z)), tol);
        Color C(V3 p)
        {
            float cue = Sua(.17f, .205f, p.Y + p.Z * .15f) * Sua(.272f, .245f, p.Y) * Sua(.03f, .075f, p.Z), n = R1(p, 35f); Color iri = Mz("#2F8F6E", "#7E4C9C", Sua(.35f, .65f, .5f + .5f * MathF.Sin(p.Y * 75f + p.X * 25f + p.Z * 20f)));
            Color c = Mz(cu, os, Sua(.24f, .28f, p.Y) * (v == 1 ? .1f : .55f) + (n - .5f) * .25f); return Mz(c, iri, cue * (v == 1 ? .22f : .8f));
        }
        Pon(Fundir(.035f, E(0, .15f, -.02f, .074f, .074f, .12f), E(0, .162f, .055f, .07f, .078f, .075f), E(0, .158f, -.12f, .042f, .036f, .07f), Capsula(V(0, .2f, .085f), V(0, .262f, .122f), .046f, .031f), E(0, .28f, .143f, .034f, .034f, .042f)), Mat.Pelo(cu), .006f, C);
        // Cola
        Pon(Silueta(.013f, .005f, false, (-.028f, -.12f), (.028f, -.12f), (.05f, -.235f), (.024f, -.245f), (0, -.249f), (-.024f, -.245f), (-.05f, -.235f)).Girar(90, 0, 0).Mover(0, .152f, 0).GirarEn(V(0, .152f, -.12f), -4, 0, 0), Mat.Pelo(os), .005f, p => Mz(Mz(cu, os, .4f), ba, Sua(-.205f, -.218f, p.Z)));
        // Alas plegadas con dos barras
        Forma ala = Fundir(.02f, E(.06f, .17f, .01f, .024f, .054f, .075f), E(.053f, .172f, -.07f, .024f, .044f, .095f), Capsula(V(.036f, .178f, -.12f), V(.01f, .168f, -.215f), .022f, .007f)).GirarEn(V(.06f, .17f, 0), 5, 0, 0);
        Pon(ala.Doble(), Mat.Pelo(al), .005f, p => { float z = p.Z + (p.Y - .16f) * .55f; float b = Math.Max(Sua(.0115f, .0055f, Math.Abs(z + .045f)), Sua(.0125f, .0065f, Math.Abs(z + .09f))) * Sua(.2f, .19f, p.Y); return Mz(Mz(Mz(al, cu, R1(p, 40f) * .6f), ba, Sua(-.125f, -.16f, p.Z) * .9f), ba, b); }, .0009f);
        // Pico con cera blanca, ojos naranjas
        Pon(Tubo((V(0, .277f, .178f), .0125f), (V(0, .273f, .2f), .009f), (V(0, .262f, .218f), .003f)), new Mat(v == 1 ? "#D8A090" : "#3A3436", .5f), .003f); Pon(E(.005f, .285f, .188f, .007f, .006f, .009f).Doble(), new Mat("#EDE8E0", .2f), .003f);
        foreach (int l in new[] { -1, 1 }) { V3 o = V(l * .0275f, .287f, .156f); Pon(Bola(o, .0105f), new Mat("#F0641E", .9f), .0025f); Pon(Bola(o + V(l * .0055f, .0005f, .002f), .0066f), new Mat("#0A0808", .95f), .002f); }
        // Patas coral
        var pat = new List<Forma>(); foreach (int l in new[] { -1, 1 }) { float x = l * .032f; pat.Add(Capsula(V(x, .09f, .015f), V(x, .012f, .02f), .0085f, .0065f)); foreach (float a in new[] { -.55f, 0f, .55f, PI }) pat.Add(Capsula(V(x, .009f, .02f), V(x + MathF.Sin(a) * .042f, .0055f, .02f + MathF.Cos(a) * (a > 3 ? .025f : .044f)), .0075f, .005f)); }
        Pon(Fundir(.006f, pat.ToArray()), new Mat("#D8604A", .4f), .004f);
        return m;
    }

    // ================= GATOS =================
    [Escultura] static IEnumerable<Modelo> Gatos() { for (int v = 0; v < 3; v++) yield return Gato(v); }
    static Modelo Gato(int v)
    {
        var m = new Modelo("gato" + v) { Tolerancia = .0024f, RadioSombra = .08f }; var g = m.Pieza("Todo");
        Color ba = new Color[] { "#9A958C", "#26242A", "#E08A3A" }[v], ra = new Color[] { "#3E3A36", "#131216", "#A84E18" }[v], cl = new Color[] { "#E9E4DA", "#36333A", "#FBE7CC" }[v];
        Color Pel(V3 p)
        {
            float n = R1(p, 30f), on = (n - .5f) * 1.2f; Color c = Mz(ba, cl, (n - .5f) * .3f); if (v == 1) return Mz(ba, cl, n * .6f);
            float y = p.Y, raya = 0;
            if (p.Z > .13f && y > .24f) { raya = Sua(.25f, .75f, MathF.Sin(Math.Abs(p.X) * 210f + 1.4f)) * Sua(.325f, .345f, y) * Sua(.27f, .2f, p.Z); raya = Math.Max(raya, Sua(.2f, .7f, MathF.Sin(y * 190f + Math.Abs(p.X) * 60f)) * Sua(.038f, .05f, Math.Abs(p.X)) * Sua(.25f, .22f, p.Z) * .8f); }
            else if (p.Z < -.2f && y > .25f) raya = Sua(.0f, .5f, MathF.Sin(y * 125f));
            else if (y < .13f) raya = Sua(.2f, .7f, MathF.Sin(y * 160f)) * .8f * Sua(.03f, .05f, y);
            else raya = Math.Max(Sua(.15f, .7f, MathF.Sin(p.Z * 105f + on * 1.6f + (y - .2f) * 9f)) * Sua(.14f, .19f, y), Sua(.012f, .007f, Math.Abs(p.X)) * Sua(.22f, .24f, y));
            c = Mz(c, ra, raya * .85f);
            float bla = Math.Max(Math.Max(Sua(.034f, .022f, y), Sua(.05f, .02f, (p - V(0, .285f, .272f)).Length())), Math.Max(Sua(.09f, .05f, (p - V(0, .19f, .19f)).Length()), Sua(.165f, .14f, y) * Sua(.045f, .03f, Math.Abs(p.X)))); return Mz(c, cl, bla);
        }
        var pe = Mat.Pelo(ba);
        var cuerpo = new List<Forma> { E(0, .205f, .085f, .058f, .072f, .08f), E(0, .2f, -.03f, .056f, .062f, .12f), E(0, .205f, -.135f, .062f, .072f, .08f), Capsula(V(0, .235f, .12f), V(0, .285f, .165f), .052f, .05f) };
        foreach (int l in new[] { -1, 1 })
        {
            float pz = l > 0 ? .015f : -.012f;   // un paso a medias, para que no parezca una mesa
            cuerpo.Add(Capsula(V(l * .038f, .2f, .1f), V(l * .04f, .09f, .1f + pz), .036f, .023f)); cuerpo.Add(Capsula(V(l * .04f, .09f, .1f + pz), V(l * .04f, .022f, .102f + pz), .022f, .02f)); cuerpo.Add(E(l * .04f, .017f, .115f + pz, .024f, .018f, .031f));
            cuerpo.Add(E(l * .043f, .175f, -.135f, .032f, .062f, .055f)); cuerpo.Add(Capsula(V(l * .046f, .13f, -.12f - pz), V(l * .046f, .085f, -.175f - pz), .028f, .019f)); cuerpo.Add(Capsula(V(l * .046f, .085f, -.175f - pz), V(l * .046f, .022f, -.16f - pz), .019f, .018f)); cuerpo.Add(E(l * .046f, .017f, -.145f - pz, .023f, .018f, .032f));
        }
        g.Mas(Fundir(.028f, cuerpo.ToArray()).Recortar(V(0, .001f, 0), V(0, -1, 0), .003f), pe, .006f, Pel);
        g.Mas(Tubo((V(0, .235f, -.185f), .026f), (V(0, .275f, -.235f), .021f), (V(0, .35f, -.255f), .019f), (V(.006f, .42f, -.245f), .019f), (V(.012f, .463f, -.215f), .014f)), pe, .006f, Pel);
        // Cabeza
        Forma ca = Fundir(.022f, E(0, .322f, .195f, .07f, .06f, .062f), E(.034f, .302f, .222f, .034f, .032f, .032f).Doble(), E(.014f, .292f, .254f, .019f, .0155f, .017f).Doble(), E(0, .282f, .243f, .018f, .014f, .018f), Capsula(V(0, .325f, .247f), V(0, .306f, .262f), .012f, .01f));
        g.Mas(ca, pe, .005f, Pel);
        foreach (int l in new[] { -1, 1 })
        {
            Forma or = Capsula(V(l * .042f, .355f, .195f), V(l * .058f, .41f, .19f), .028f, .004f); g.Mas(or.Menos(Capsula(V(l * .044f, .355f, .222f), V(l * .058f, .402f, .2f), .02f, .003f), .004f), pe, .0045f, p => v == 1 ? ba : Mz(ba, ra, Sua(.385f, .405f, p.Y))); g.Mas(Capsula(V(l * .044f, .355f, .2f), V(l * .057f, .395f, .193f), .018f, .004f), new Mat("#D98E88", .2f), .0045f);
            V3 o = V(l * .031f, .324f, .2425f), mi = V3.Normalize(V(l * .3f, 0, 1)); float r = .0182f; Color oj = new Color[] { "#9CCB4A", "#FFC52E", "#7CC46A" }[v];
            g.Mas(Bola(o, r * 1.09f).Recortar(o + mi * r * .35f, mi, .002f), new Mat("#15100E", .5f), .003f); g.Mas(Bola(o, r), new Mat(oj, .95f), .003f, p => Mz(oj, "#F4F0A0", Sua(.01f, .002f, (p - o - mi * r).Length()) * .5f));
            g.Mas(Elipse(o + mi * r * .62f, V(.005f, .0125f, .0105f)), new Mat("#060505", .95f), .0022f); g.Mas(Bola(o + mi * r * .98f + V(.004f, .006f, 0), .0026f), Mat.Brilla("#FFFFFF"), .0014f);
            for (int i = 0; i < 3; i++) g.Mas(Capsula(V(l * .022f, .294f - i * .004f, .262f), V(l * (.093f - i * .004f), .306f - i * .013f, .25f), .0013f, .0008f), new Mat(v == 1 ? "#B8B4B8" : "#FFFFFF", .3f), .0014f);
        }
        g.Mas(Fundir(.004f, E(0, .3055f, .2725f, .0085f, .0055f, .006f), E(0, .301f, .2725f, .004f, .005f, .004f)), new Mat(v == 1 ? "#4A3438" : "#D8757A", .6f), .0022f);
        // Muesca en la oreja no: collar con cascabel solo el naranja, que tiene casa
        if (v == 2) { g.Mas(Aro(V(0, .262f, .148f), V(0, .75f, .66f), .053f, .0085f), Mat.Cuero("#1E6FB8"), .004f); g.Mas(Bola(V(0, .222f, .199f), .0125f), Mat.Metalico("#F0C040", .85f), .0035f); }
        return m;
    }

    // ================= BASAJAUN =================
    [Escultura] static Modelo Basajaun()
    {
        Color pel = "#6A472B", os = "#3A2516", cl = "#94693F", piel = "#B98660", can = "#A89A84", mus = "#5E7F34"; var pe = new Mat(pel, .12f, 0, Patron.Pelo);
        var h = new Humano { Alto = 1.76f, Barriga = .55f, Musculo = 1f, Hombros = 1.38f, TamCabeza = 1.16f, Piel = piel, Labios = "#8E4E3E", Ojos = "#D89A20", Ceja = "#4A3220", Ceno = 1f, Nariz = 1.6f, Mandibula = 1.15f, Sonrisa = false, Edad = 1f, Torso = pe, Manga = pe, Pantalon = pe };
        var m = h.Crear("boss_basajaun"); m.Tolerancia = .0056f; float s = h.S, R = h.R; V3 C(float x, float y, float z) => h.EnCabeza(x, y, z);
        Color Pel(V3 p) { float n = Azar.Ruido(V(p.X * 38, p.Y * 6, p.Z * 38)), n2 = R1(p, 4.5f); Color c = Mz(Mz(os, pel, n * 1.5f), cl, Sua(.55f, .9f, n) * .6f); float mu = Sua(.62f, .78f, n2) * Sua(.8f, 1.3f, p.Y); return Mz(c, mus, mu * .22f); }
        Forma Peludo(Forma f, float a) => f.Relieve(a, p => (Azar.Ruido(V(p.X * 30, p.Y * 7, p.Z * 30)) - .35f) * a);
        var t = h["Tronco"]; t.Capas.Clear(); float yH = h.YHombro, yC = h.YCadera;
        Forma tor = Fundir(.08f, h.FormaTorso, E(0, 1.2f, .02f, .32f, .22f, .2f), E(0, .92f, .03f, .25f, .22f, .2f), Capsula(V(-.24f, yH - .01f, 0), V(.24f, yH - .01f, 0), .1f), Capsula(V(0, yH, -.02f), V(0, h.YCuello + .04f, 0), .13f, .1f));
        t.Mas(Fundir(.02f, Peludo(tor, .02f), Mechones(tor, V(0, .82f, 0), V(0, 1.36f, 0), 5, 12, .25f, .042f, 1, p => !(p.Z > .1f && Math.Abs(p.X) < .12f && p.Y > .95f))), pe, .0125f, Pel);
        // ---- Cabeza: melena y barba enmarañadas ----
        var c = h["Cabeza"]; Forma cr = E(C(0, .16f, -.12f).X, C(0, .16f, -.12f).Y, C(0, .16f, -.12f).Z, 1.02f * R, 1.02f * R, 1.02f * R);
        Forma cara = Fundir(.04f, Elipse(C(0, -.12f, .98f), V(.6f, .42f, .7f) * R), Elipse(C(0, -.02f, .9f), V(.72f, .3f, .5f) * R)); bool Fuera(V3 p) => cara.D(p) > .008f;
        Forma mel = Fundir(.02f, Peludo(cr, .014f), Mechones(cr, C(0, -.55f, -.12f), C(0, .85f, -.12f), 4, 12, .26f, .042f, 7, p => Fuera(p) && Fuera(p - V(0, .1f, 0)), .28f), Mechones(cr, C(0, .1f, -.12f), C(0, .5f, -.12f), 2, 11, .4f, .044f, 17, p => p.Z < h.Cab.Z + .02f, .22f)).Menos(cara, .02f);
        c.Mas(mel, pe, .0105f, p => { Color x = Pel(p); return Mz(x, cl, Sua(.1f, .9f, (p.Y - h.Cab.Y) / R) * .35f); });
        // Barba canosa hasta la barriga
        Forma mento = Fundir(.06f, Elipse(C(0, -.78f, .5f), V(.62f, .42f, .46f) * R), Elipse(C(0, -1.5f, .62f), V(.52f, .9f, .32f) * R)); var ba = new List<Forma> { Peludo(mento, .012f) };
        for (int i = 0; i < 26; i++)
        {
            float u = (i % 13) / 12f * 2 - 1, f = i / 13, h1 = Azar.Celda(i, 3, 9), h2 = Azar.Celda(i, 5, 2); float x = u * (.78f - .12f * f), y = -.4f - .5f * (1 - u * u) - .5f * f, z = .4f + .52f * (1 - u * u) + .06f * f, la = (1.2f + .9f * (1 - u * u) + h1 * .5f);
            ba.Add(Tubo((C(x, y, z), .15f * R), (C(x * .85f + (h2 - .5f) * .2f, y - la * .5f, z + .12f), .15f * R), (C(x * .5f + (h1 - .5f) * .35f, y - la, z + .02f + h2 * .12f), .02f * R)));
        }
        Forma barba = Fundir(.012f, ba.ToArray()).Menos(Elipse(C(0, -.52f, 1.05f), V(.3f, .1f, .3f) * R), .015f);
        Color Bar(V3 p) { float n = Azar.Ruido(V(p.X * 55, p.Y * 8, p.Z * 55)); return Mz(Mz(Mz("#5E4C3A", can, n * 1.5f), "#D8CDB8", Sua(.6f, .9f, n) * .8f), mus, Sua(.66f, .8f, R1(p, 7f)) * .25f); }
        c.Mas(barba, Mat.Pelo(can), .0095f, Bar);
        c.Mas(Union(Enumerable.Range(0, 5).Select(i => Tubo((C(.03f + i * .05f, -.36f - i * .02f, 1.0f - i * .03f), .06f * R), (C(.26f + i * .05f, -.5f - i * .05f, .93f - i * .04f), .085f * R), (C(.5f + i * .06f, -.95f - i * .1f, .8f - i * .05f), .015f * R))).ToArray()).Doble(), Mat.Pelo(can), .007f, Bar);
        // Cejas de matorral y ojos encendidos
        foreach (int l in new[] { -1, 1 })
        {
            for (int i = 0; i < 6; i++) { float u = i / 5f; c.Mas(Tubo((C(l * (.1f + u * .42f), .17f + .1f * u, .97f - u * .22f), .05f * R), (C(l * (.16f + u * .5f), .25f + .13f * u, 1.08f - u * .24f), .06f * R), (C(l * (.3f + u * .58f), .24f + .16f * u, 1.06f - u * .28f), .012f * R)), Mat.Pelo("#5A4028"), .007f, null, .004f); }
            V3 o = C(l * .31f, -.01f, .69f), mi = V3.Normalize(V(-l * .12f, -.05f, 1)); float re = .175f * R; c.Mas(Bola(o + mi * re * .62f, re * .56f), Mat.Brilla("#FFC83A"), .005f); c.Mas(Bola(o + mi * re * .92f, re * .32f), new Mat("#1A0C04", .9f), .004f);
        }
        // Hojas: enredadas en la melena, los hombros y la barba
        void Hoja(Pieza pz, V3 q, float a, float b, float ta, Color co) => pz.Mas(Silueta(.008f, .003f, true, (0, -ta), (ta * .42f, -ta * .3f), (ta * .32f, ta * .45f), (0, ta), (-ta * .32f, ta * .45f), (-ta * .42f, -ta * .3f)).Relieve(.003f, p => -.003f * Sua(.004f, 0, Math.Abs(p.X))).Girar(a, b, a * .7f).Mover(q), new Mat(co, .3f), .0055f, p => Mz(co, "#2E4A1C", R1(p, 35f) * .6f), .003f);
        Color[] hj = { "#5E8E2E", "#7DA23A", "#C07A28", "#4A7A30", "#A8461E" };
        for (int i = 0; i < 9; i++) { float a = i * 2.4f; V3 d = V(MathF.Sin(a) * .9f, .45f + .5f * Azar.Celda(i), MathF.Cos(a) * .75f - .15f); Hoja(c, h.Cab + V3.Normalize(d) * R * 1.24f, 40 + i * 37, i * 67, .042f, hj[i % 5]); }
        Hoja(c, C(.25f, -1.5f, 1.08f), 20, 15, .036f, hj[0]); Hoja(c, C(-.3f, -1.15f, 1.08f), -25, -20, .034f, hj[2]);
        for (int i = 0; i < 8; i++) { int l = i % 2 * 2 - 1; Hoja(t, V(l * (.2f + .035f * (i / 2)), yH + .125f - .012f * i, -.08f + .05f * (i / 2)), 60 + i * 25, i * 50, .042f, hj[(i + 1) % 5]); }
        // Musgo en los hombros
        t.Mas(Fundir(.02f, E(.27f, yH + .055f, -.02f, .1f, .06f, .1f), E(-.24f, yH + .07f, -.03f, .09f, .05f, .09f), E(-.06f, yH + .02f, -.17f, .1f, .08f, .05f)).Ruido(.014f, 42f), new Mat(mus, .05f, 0, Patron.Pelo), .0105f, p => Mz("#48682A", "#86A844", R1(p, 38f)));

        // ---- Brazos y piernas de tronco de árbol ----
        foreach (int l in new[] { -1, 1 })
        {
            string L = l < 0 ? "I" : "D"; var b = h["Brazo" + L]; var a = h["Antebrazo" + L]; V3 ho = b.Pivote, co = a.Pivote, mu = l < 0 ? h.ManoI : h.ManoD, dir = V3.Normalize(mu - co);
            Forma br = Fundir(.05f, Bola(ho, .125f), Capsula(ho, co, .115f, .09f), Elipse(V3.Lerp(ho, co, .5f) + V(0, 0, .02f), V(.105f, .13f, .105f))), an = Fundir(.04f, Bola(co, .092f), Capsula(co, mu, .092f, .068f), Elipse(V3.Lerp(co, mu, .35f), V(.09f, .1f, .09f)));
            b.Capas.Clear(); b.Mas(Fundir(.018f, Peludo(br, .016f), Mechones(br, V(ho.X, co.Y + .03f, ho.Z), V(ho.X, ho.Y + .05f, ho.Z), 3, 8, .2f, .038f, 30 + l)), pe, .0125f, Pel);
            a.Capas.Clear(); a.Mas(Fundir(.018f, Peludo(an, .014f), Mechones(an, V3.Lerp(mu, co, .12f), co, 3, 8, .15f, .032f, 40 + l)), pe, .0115f, Pel);
            V3 pa = mu + dir * .075f; Forma man; float g = 1.55f;
            if (l < 0) { var tmp = new Pieza(); Humano.Mano(tmp, mu, dir, l, s * g, Mat.Piel(piel), piel); man = tmp.Capas[0].F; }
            else
            {
                // Puño cerrado alrededor del bastón (que pasa vertical por delante de la palma)
                pa = mu + dir * .055f; V3 ej = pa + V(-.012f, -.012f, .045f); var d = new List<Forma> { Elipse(pa, V(.058f, .07f, .062f)), Capsula(mu - dir * .02f, pa, .05f) };
                for (int i = 0; i < 4; i++) { float y = .045f - i * .031f; d.Add(Tubo((ej + V(.05f, y, -.03f), .021f), (ej + V(.052f, y, .025f), .021f), (ej + V(.01f, y, .05f), .02f), (ej + V(-.032f, y, .03f), .017f))); }
                d.Add(Tubo((ej + V(-.045f, .03f, -.03f), .024f), (ej + V(-.045f, .052f, .02f), .022f), (ej + V(-.005f, .062f, .048f), .018f))); man = Fundir(.012f, d.ToArray());
                // Bastón nudoso de roble con brote
                V3 X(float dx, float y, float dz) => V(ej.X + dx, y, ej.Z + dz);
                Forma pal = Fundir(.02f, Tubo((X(.012f, .03f, .012f), .02f), (X(-.012f, .35f, .0f), .027f), (X(.012f, .62f, .005f), .028f), (X(0, ej.Y, 0), .028f), (X(.01f, 1.15f, .012f), .031f), (X(-.012f, 1.4f, .0f), .036f), (X(.02f, 1.56f, .0f), .044f)), Bola(X(-.012f, 1.4f, .02f), .046f), Bola(X(.02f, .4f, .01f), .034f), Tubo((X(.01f, 1.5f, 0), .036f), (X(.075f, 1.62f, .01f), .028f), (X(.06f, 1.71f, .02f), .017f), (X(.01f, 1.7f, .02f), .008f)), Tubo((X(.0f, 1.5f, 0), .032f), (X(-.06f, 1.6f, -.01f), .022f), (X(-.075f, 1.69f, .0f), .009f)));
                Color ma = "#6E4A2C"; a.Mas(pal.Relieve(.007f, p => (Azar.Ruido(V(p.X * 60, p.Y * 9, p.Z * 60)) - .5f) * .012f), Mat.Madera(ma), .009f, p => Mz(Mz("#3E2616", "#8E6238", Azar.Ruido(V(p.X * 60, p.Y * 9, p.Z * 60))), mus, Sua(.6f, .75f, R1(p, 9f)) * .3f), .004f);
                Hoja(a, X(.1f, 1.7f, .03f), 20, 30, .046f, hj[0]); Hoja(a, X(.03f, 1.75f, .03f), -20, -30, .042f, hj[1]); Hoja(a, X(-.1f, 1.71f, .02f), 35, -40, .042f, hj[3]); Hoja(a, X(.1f, 1.6f, .04f), 80, 10, .038f, hj[1]); Hoja(a, X(-.06f, 1.45f, .04f), 110, 20, .036f, hj[2]);
            }
            a.Mas(man, new Mat(piel, .3f, 0, Patron.Piel), .0085f, p => Mz(piel, "#7E5238", R1(p, 26f) * .7f));

            var p1 = h["Pierna" + L]; var e = h["Espinilla" + L]; V3 ca = p1.Pivote, ro = e.Pivote; float px = ro.X + l * .035f;
            Forma mus1 = Fundir(.05f, Bola(ca, .13f), Capsula(ca, ro, .135f, .1f)), ge = Fundir(.04f, Bola(ro, .102f), Capsula(ro, V(px, .11f, -.01f), .1f, .078f), E(px, .3f, -.03f, .1f, .13f, .1f));
            p1.Capas.Clear(); p1.Mas(Fundir(.018f, Peludo(mus1, .016f), Mechones(mus1, V(ca.X, ro.Y + .05f, 0), V(ca.X, ca.Y, 0), 3, 8, .2f, .038f, 60 + l)), pe, .0125f, Pel);
            e.Capas.Clear(); e.Mas(Fundir(.018f, Peludo(ge, .014f), Mechones(ge, V(px, .22f, 0), V(ro.X, ro.Y, 0), 3, 9, .16f, .035f, 70 + l)).Recortar(V(0, .008f, 0), V(0, -1, 0), .004f), pe, .0125f, Pel);
            var pie = new List<Forma> { E(px, .055f, .06f, .078f, .058f, .14f), E(px, .055f, -.04f, .065f, .058f, .07f) }; for (int i = 0; i < 5; i++) pie.Add(E(px - l * (.058f - i * .028f), .033f, .185f - i * i * .004f, i == 0 ? .023f : .0175f, i == 0 ? .028f : .022f, i == 0 ? .036f : .029f));
            e.Mas(Fundir(.012f, pie.ToArray()).Recortar(V(0, .002f, 0), V(0, -1, 0), .004f), new Mat(piel, .25f, 0, Patron.Piel), .0085f, p => Mz(Mz(piel, "#6E4630", R1(p, 24f) * .8f), os, Sua(.06f, .1f, p.Y) * .7f));
        }
        return m;
    }

    // ================= CARA DEL MOLINO =================
    [Escultura] static Modelo CaraGigante()
    {
        var m = new Modelo("boss_cara_gigante") { Tolerancia = .0032f, RadioSombra = .12f }; var g = m.Pieza("Todo"); Color cal = "#EFE9DC"; var ca = Mat.Piedra(cal);
        Color Cal(V3 p) => Mz(Mz(cal, "#CFC4AF", R1(p, 7f) * .7f), "#B08F6A", Sua(.68f, .85f, R1(p + V(3, 1, 8), 12f)) * .5f);
        // Relieve de cal: ceño, narizota, pómulos y barbilla que salen de la pared
        Forma car = Fundir(.07f, E(0, .47f, -.27f, .51f, .41f, .27f), Tubo((V(-.42f, .72f, -.02f), .05f), (V(-.2f, .67f, .02f), .06f), (V(0, .62f, .015f), .05f), (V(.2f, .67f, .02f), .06f), (V(.42f, .72f, -.02f), .05f)), E(.3f, .33f, -.03f, .13f, .09f, .09f).Doble(), E(0, .075f, -.03f, .15f, .07f, .08f));
        car = Fundir(.035f, car, Capsula(V(0, .62f, .02f), V(0, .42f, .07f), .045f, .072f), E(.062f, .39f, .045f, .045f, .04f, .05f).Doble()).Menos(E(.24f, .54f, .06f, .125f, .085f, .09f).Doble(), .03f).Menos(E(0, .185f, .06f, .2f, .055f, .1f), .02f).Menos(E(.042f, .36f, .1f, .018f, .014f, .03f).Doble(), .01f);
        g.Mas(car.Recortar(V(0, 0, -.27f), V(0, 0, -1), .002f).Ruido(.005f, 13f), ca, .011f, Cal);
        // Arrugas del entrecejo
        foreach (int l in new[] { -1, 1 })
        {
            V3 o = V(l * .235f, .53f, -.01f); float r = .092f; Forma ojo = Elipse(o, V(r * 1.15f, r, r * .85f));
            g.Mas(ojo, new Mat("#F7F1E2", .85f), .009f, p => Mz("#F7F1E2", "#C8584A", Sua(.55f, .8f, R1(V(p.X * 5f, p.Y, 0), 24f)) * Sua(.045f, .1f, (p - o - V(-l * .02f, 0, .07f)).Length()) * .7f));
            V3 ir = o + V(-l * .024f, -.012f, .052f); g.Mas(E(ir.X, ir.Y, ir.Z, .043f, .043f, .034f), new Mat("#C27A1C", .9f), .006f); g.Mas(E(ir.X - l * .002f, ir.Y, ir.Z + .017f, .023f, .023f, .02f), new Mat("#0E0A08", .95f), .005f); g.Mas(Bola(ir + V(.014f, .016f, .034f), .0075f), Mat.Brilla("#FFFFFF"), .003f);
            Forma par = Elipse(o, V(r * 1.32f, r * 1.2f, r * 1.08f)); g.Mas(par.Recortar(o + V(0, .022f, 0), V(-l * .42f, -1, -.12f), .008f), ca, .0085f, Cal); g.Mas(par.Recortar(o - V(0, .055f, 0), V(l * .1f, 1, -.1f), .008f), ca, .0085f, p => Cal(p).Por(.93f));
            // Ceja de esparto, inclinada de mala uva
            var ce = new List<Forma>(); for (int i = 0; i < 9; i++) { float u = i / 8f; V3 b = V(l * (.075f + u * .4f), .655f + .145f * u - .05f * u * u, .055f - .05f * u); ce.Add(Tubo((b, .03f), (b + V(l * .05f, .035f, .012f), .031f), (b + V(l * .1f, .075f + .02f * u, -.008f), .007f))); }
            g.Mas(Fundir(.01f, ce.ToArray()), Mat.Pelo("#43301F"), .009f, p => Mz("#2C1D12", "#6B4C2E", Azar.Ruido(V(p.X * 25, p.Y * 60, p.Z * 40))));
            // Bigote quijotesco con la punta rizada
            var bi = new List<Forma>(); for (int i = 0; i < 4; i++) bi.Add(Tubo((V(l * .012f, .315f - i * .012f, .075f), .022f), (V(l * .14f, .3f - i * .017f, .078f), .03f), (V(l * .3f, .235f - i * .012f, .05f), .024f), (V(l * .43f, .235f + i * .004f, .025f), .016f), (V(l * (.505f + .008f * i), .3f + .012f * i, .012f), .009f), (V(l * .49f, .35f + .006f * i, .012f), .003f)));
            g.Mas(Fundir(.012f, bi.ToArray()), Mat.Pelo("#4A3522"), .009f, p => Mz("#332215", "#7A5836", Azar.Ruido(V(p.X * 14, p.Y * 70, p.Z * 40))));
            g.Mas(Tubo((V(l * .03f, .7f, .055f), .003f), (V(l * .022f, .65f, .075f), .008f), (V(l * .034f, .61f, .07f), .003f)), Mat.Piedra("#A89A84"), .005f);
        }
        // Boca torcida hacia abajo con dientes de teja
        g.Mas(E(0, .17f, .0f, .2f, .062f, .035f), new Mat("#4A1412", .4f), .009f);
        for (int i = -3; i <= 3; i++) { float x = i * .05f; g.Mas(Caja(V(x, .198f - .003f * i * i, .035f), V(.045f, .05f, .03f), .011f), new Mat(i == 1 ? "#C8A24A" : "#E8DCBC", i == 1 ? .85f : .5f, i == 1 ? 1 : 0), .006f); }
        for (int i = -2; i <= 2; i++) { float x = i * .055f; g.Mas(Caja(V(x, .135f + .003f * i * i, .03f), V(.048f, .04f, .03f), .011f), new Mat("#DCCDA8", .5f), .006f); }
        g.Mas(Tubo((V(-.215f, .09f, -.02f), .012f), (V(-.12f, .108f, .036f), .025f), (V(0, .116f, .05f), .031f), (V(.12f, .108f, .036f), .025f), (V(.215f, .09f, -.02f), .012f)), Mat.Piedra("#D2AE94"), .008f, p => Mz("#D9B69C", "#B98A72", R1(p, 14f)));
        // Perilla
        g.Mas(Fundir(.01f, Enumerable.Range(-2, 5).Select(i => Tubo((V(i * .018f, .085f, .045f), .02f), (V(i * .016f, .045f, .058f), .022f), (V(i * .006f, .006f, .045f), .006f))).ToArray()), Mat.Pelo("#4A3522"), .008f, p => Mz("#332215", "#7A5836", Azar.Ruido(V(p.X * 60, p.Y * 14, p.Z * 40))));
        return m;
    }

    // ================= EL OSO Y EL MADROÑO =================  (se mira desde -z)
    [Escultura] static Modelo OsoMadrono()
    {
        var m = new Modelo("zm_oso") { Tolerancia = .006f, RadioSombra = .12f }; var g = m.Pieza("Todo"); Color br = "#7A5230", pa = "#4E8A74";
        Color Br(V3 p) { float n = R1(p, 6f), n2 = R1(p + V(5, 5, 5), 16f); return Mz(Mz("#4E3220", br, n * 1.5f), pa, Sua(.58f, .85f, n2 * .6f + R1(p, 3f) * .5f) * .75f); }
        var bro = new Mat(br, .55f, .75f); var gra = Mat.Piedra("#A9A49B"); Color Gr(V3 p) => Mz("#8E8A84", "#C6C0B4", .5f * R1(p, 5f) + .5f * R1(p, 40f));
        // Pedestal escalonado con placa
        g.Mas(Caja(V(0, .05f, 0), V(1.32f, .1f, 1.06f), .015f), gra, .03f, Gr); g.Mas(Caja(V(0, .25f, 0), V(1.14f, .32f, .88f), .02f), gra, .03f, Gr); g.Mas(Caja(V(0, .435f, 0), V(1.24f, .09f, .98f), .025f), gra, .03f, Gr);
        g.Mas(Caja(V(0, .25f, -.445f), V(.5f, .17f, .025f), .008f), Mat.Metalico("#B08A3E", .6f), .012f);
        // Peñasco de bronce
        g.Mas(Fundir(.08f, E(-.2f, .5f, 0, .36f, .07f, .27f), E(.24f, .5f, 0, .24f, .1f, .22f)).Recortar(V(0, .47f, 0), V(0, -1, 0)).Ruido(.02f, 8f), bro, .022f, Br);
        // Tronco del madroño y ramas
        g.Mas(Fundir(.06f, Tubo((V(.3f, .5f, 0), .13f), (V(.25f, .8f, .01f), .085f), (V(.27f, 1.3f, -.01f), .075f), (V(.2f, 1.75f, 0), .075f), (V(.16f, 2.2f, 0), .07f)), Capsula(V(.21f, 1.7f, 0), V(-.12f, 2.15f, -.05f), .055f, .035f), Capsula(V(.2f, 1.75f, 0), V(.45f, 2.15f, .05f), .055f, .035f)).Relieve(.02f, p => (Azar.Ruido(V(p.X * 22, p.Y * 5, p.Z * 22)) - .5f) * .03f), bro, .02f, Br);
        // Copa a pellas
        var co = new List<Forma>(); (float, float, float, float)[] cp = { (.12f, 2.5f, 0, .36f), (-.18f, 2.38f, -.08f, .23f), (.42f, 2.36f, -.04f, .23f), (.1f, 2.77f, .02f, .24f), (-.1f, 2.62f, .16f, .24f), (.34f, 2.6f, .16f, .23f), (.05f, 2.36f, -.25f, .23f), (.3f, 2.52f, -.24f, .22f), (.12f, 2.3f, .25f, .22f), (-.08f, 2.64f, -.2f, .21f) }; foreach (var (x, y, z, r) in cp) co.Add(Bola(V(x, y, z), r));
        g.Mas(Fundir(.04f, co.ToArray()).Ruido(.035f, 11f).Ruido(.012f, 26f), new Mat("#4A7A52", .35f, .35f), .024f, p => Mz(Mz("#2A4A30", "#5E9A62", R1(p, 13f) * 1.2f), "#7FB090", Sua(2.55f, 2.9f, p.Y) * .35f), .008f);
        for (int i = 0; i < 16; i++) { float a = i * 2.4f, y = 1 - 2 * (i + .5f) / 16; float q = MathF.Sqrt(1 - y * y); V3 d = V(MathF.Cos(a) * q, y * .8f, MathF.Sin(a) * q), p = V(.12f, 2.5f, 0) + d * .8f; var f = Fundir(.04f, co.ToArray()); for (int n = 0; n < 30; n++) p -= d * f.D(p) * .8f; g.Mas(Bola(p + d * .012f, .042f), new Mat("#C8342A", .6f), .014f, null, .006f); }
        // El oso: de pie, apoyado en el tronco y con el hocico en las hojas
        g.Mas(Fundir(.075f, E(-.32f, .84f, 0, .19f, .2f, .2f), Capsula(V(-.3f, .95f, 0), V(-.17f, 1.36f, 0), .2f, .165f), E(-.2f, 1.18f, 0, .19f, .24f, .2f), Capsula(V(-.15f, 1.42f, 0), V(-.08f, 1.6f, 0), .14f, .11f), E(-.06f, 1.69f, 0, .125f, .115f, .115f), Capsula(V(-.01f, 1.71f, 0), V(.09f, 1.8f, 0), .068f, .048f), E(-.5f, .8f, 0, .05f, .05f, .05f)).Relieve(.02f, p => (Azar.Ruido(V(p.X * 24, p.Y * 9, p.Z * 24)) - .5f) * .024f), bro, .02f, Br);
        foreach (int l in new[] { -1, 1 })
        {
            g.Mas(Fundir(.05f, E(-.29f, .8f, l * .13f, .14f, .17f, .1f), Capsula(V(-.24f, .74f, l * .14f), V(-.29f, .58f, l * .15f), .095f, .075f), E(-.2f, .555f, l * .15f, .13f, .05f, .075f)).Ruido(.008f, 14f), bro, .02f, Br);
            g.Mas(Fundir(.04f, Capsula(V(-.15f, 1.36f, l * .12f), V(.04f, 1.27f + l * .06f, l * .17f), .095f, .072f), Capsula(V(.04f, 1.27f + l * .06f, l * .17f), V(.21f, 1.45f + l * .09f, l * .1f), .072f, .06f), E(.235f, 1.48f + l * .09f, l * .085f, .06f, .065f, .05f)).Ruido(.008f, 14f), bro, .02f, Br);
            g.Mas(E(-.11f, 1.79f, l * .085f, .04f, .048f, .03f), bro, .013f, Br); g.Mas(Bola(V(.022f, 1.755f, l * .067f), .016f), new Mat("#120C08", .9f), .007f);
        }
        g.Mas(E(.125f, 1.83f, 0, .026f, .024f, .03f), new Mat("#1E140E", .8f), .01f);
        return m;
    }

    // ================= TORO DE CARRETERA =================  (se mira desde -z; la cabeza a la izquierda, escarbando para embestir)
    [Escultura] static Modelo ToroCarretera()
    {
        var m = new Modelo("bull_sil") { Tolerancia = .005f, RadioSombra = .1f }; var g = m.Pieza("Todo"); const float G = .1f, z0 = -.05f; Color ne = "#121214";
        Forma S(params (float, float)[] p) => Silueta(G, .012f, true, p).Mover(0, 0, z0); Forma T(params (V3, float)[] p) { var f = Tubo(p); return new Forma(q => { float d = f.D(V(q.X, q.Y, 0)), w = Math.Abs(q.Z - z0) - G * .5f; return Math.Max(d, w); }, V(f.Min.X, f.Min.Y, z0 - G * .5f), V(f.Max.X, f.Max.Y, z0 + G * .5f)); }
        Forma cu = S((-1.6f, .5f), (-1.71f, .56f), (-1.73f, .68f), (-1.64f, .82f), (-1.55f, 1.0f), (-1.42f, 1.13f), (-1.25f, 1.22f), (-1.0f, 1.44f), (-.72f, 1.57f), (-.45f, 1.53f), (-.1f, 1.38f), (.35f, 1.31f), (.8f, 1.33f), (1.12f, 1.37f), (1.36f, 1.27f), (1.47f, 1.06f), (1.42f, .84f), (1.22f, .7f), (.92f, .66f), (.6f, .66f), (.2f, .56f), (-.25f, .5f), (-.6f, .48f), (-.92f, .54f), (-1.12f, .66f), (-1.28f, .68f), (-1.42f, .58f), (-1.5f, .5f));
        Forma pd = S((-.88f, .75f), (-.8f, .5f), (-.74f, .3f), (-.77f, .12f), (-.86f, .03f), (-.86f, .0f), (-.63f, .0f), (-.62f, .1f), (-.6f, .3f), (-.54f, .5f), (-.38f, .75f)), pl = S((-1.0f, .85f), (-1.12f, .6f), (-1.3f, .44f), (-1.31f, .35f), (-1.2f, .24f), (-1.07f, .13f), (-.98f, .06f), (-.9f, .16f), (-1.0f, .24f), (-1.13f, .37f), (-1.0f, .47f), (-.72f, .6f), (-.6f, .85f));
        Forma pt = S((.95f, .95f), (1.1f, .68f), (1.24f, .52f), (1.22f, .3f), (1.18f, .12f), (1.1f, .03f), (1.1f, .0f), (1.33f, .0f), (1.34f, .12f), (1.37f, .3f), (1.42f, .52f), (1.47f, .8f), (1.4f, 1.0f)), pu = S((.5f, .85f), (.64f, .62f), (.72f, .48f), (.66f, .28f), (.58f, .12f), (.49f, .03f), (.49f, .0f), (.71f, .0f), (.73f, .11f), (.81f, .28f), (.89f, .46f), (1.02f, .62f), (1.1f, .85f));
        Forma cue = Union(T((V(-1.45f, 1.02f, 0), .06f), (V(-1.62f, 1.05f, 0), .052f), (V(-1.76f, 1.14f, 0), .038f), (V(-1.82f, 1.32f, 0), .01f)), T((V(-1.36f, 1.12f, 0), .055f), (V(-1.47f, 1.22f, 0), .046f), (V(-1.56f, 1.36f, 0), .032f), (V(-1.55f, 1.52f, 0), .009f)), T((V(-1.32f, 1.1f, 0), .03f), (V(-1.2f, 1.08f, 0), .045f), (V(-1.1f, 1.02f, 0), .01f)));
        Forma col = Union(T((V(1.3f, 1.25f, 0), .05f), (V(1.5f, 1.38f, 0), .036f), (V(1.6f, 1.56f, 0), .03f), (V(1.72f, 1.68f, 0), .03f)), T((V(1.7f, 1.67f, 0), .03f), (V(1.8f, 1.7f, 0), .058f), (V(1.87f, 1.58f, 0), .045f), (V(1.91f, 1.42f, 0), .008f)));
        g.Mas(Union(Fundir(.05f, cu, pd, pl, pt, pu), cue, col), new Mat(ne, .3f), .02f, null, .004f);
        // Andamio de acero por detrás
        var ac = new Mat("#6E6A66", .4f, .6f); var an = new List<Forma>(); foreach (float x in new[] { -.7f, .15f, 1.0f }) { an.Add(Capsula(V(x, .02f, .06f), V(x, 1.25f, .06f), .022f)); an.Add(Caja(V(x, .02f, .06f), V(.16f, .04f, .12f), .008f)); }
        an.Add(Capsula(V(-.95f, 1.1f, .06f), V(1.2f, 1.1f, .06f), .02f)); an.Add(Capsula(V(-.7f, .08f, .06f), V(.15f, 1.1f, .06f), .016f)); an.Add(Capsula(V(1.0f, .08f, .06f), V(.15f, 1.1f, .06f), .016f)); g.Mas(Union(an.ToArray()), ac, .014f, p => Mz("#7A7672", "#8A4A24", Sua(.5f, .8f, R1(p, 6f)) * .8f), .006f);
        return m;
    }
}
