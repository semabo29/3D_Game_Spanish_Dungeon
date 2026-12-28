using static Forma;

static class Gente
{
    // ---------- Carteristas: tres raterillos de chándal ----------
    [Escultura] static IEnumerable<Modelo> Carteristas()
    {
        // 0: chándal azul de los noventa, tupé engominado y perilla
        {
            Color piel = "#D7A27C", azul = "#23407E";
            var h = new Humano { Detalle = .0032f, Alto = 1.58f, Barriga = .12f, Musculo = .3f, Piel = piel, Torso = Mat.Tela(azul), Pantalon = Mat.Tela(azul), Zapato = Mat.Cuero("#E8E6E0"), Nariz = 1.1f, Mandibula = .9f, Ceno = .8f, Ceja = "#1C130D" };
            h.PintaCara = Ropa.Barba(h, piel, "#5A4436", .35f); var m = h.Crear("carterista0"); float s = h.S; var t = h["Tronco"]; var c = h["Cabeza"];
            Ropa.RayasChandal(h, "#F2F2EE"); Ropa.Zapatillas(h, "#E8E6E0", "#C8102E"); Cremallera(h, "#F2F2EE");
            t.Mas(Ropa.Parche(h.FormaTorso, .005f, 1, (-.3f, 1.16f), (.3f, 1.16f), (.3f, 1.115f), (-.3f, 1.115f)), Mat.Tela("#C8102E"), .009f);
            c.Mas(Fundir(.03f, Ropa.Melena(h, .035f, -.02f, -.45f), Tubo((h.EnCabeza(-.4f, .82f, .55f), .035f), (h.EnCabeza(0, 1.02f, .72f), .045f), (h.EnCabeza(.42f, .86f, .55f), .034f))).Ruido(.006f, 34f, 1.4f, .5f, .5f), Mat.Pelo("#17100B"), .0075f);
            c.Mas(Fundir(.01f, Elipse(h.EnCabeza(0, -.84f, .68f), V(.2f, .15f, .08f) * h.R), Capsula(h.EnCabeza(-.2f, -.4f, .84f), h.EnCabeza(.2f, -.4f, .84f), .035f * h.R)).Ruido(.003f, 60f), Mat.Pelo("#17100B"), .005f);
            Cadena(h); yield return m;
        }
        // 1: sudadera con capucha puesta, braga de cuello y riñonera
        {
            Color piel = "#C98F68", gris = "#4C5A4A";
            var h = new Humano { Detalle = .0032f, Alto = 1.55f, Barriga = .2f, Musculo = .2f, Piel = piel, Torso = Mat.Tela(gris), Pantalon = Mat.Tela("#2A2C33"), Zapato = Mat.Cuero("#B33A2A"), Nariz = 1f, Ceno = .7f, Ceja = "#2A1A10", Sonrisa = false };
            h.PintaCara = Ropa.Barba(h, piel, "#5A4234", .25f); var m = h.Crear("carterista1"); float s = h.S; var t = h["Tronco"]; var c = h["Cabeza"];
            Ropa.Zapatillas(h, "#B33A2A", "#F2F2EE");
            Forma cap = Elipse(h.EnCabeza(0, .06f, -.12f), V(1.2f, 1.26f, 1.22f) * h.R).Menos(Elipse(h.EnCabeza(0, .0f, -.05f), V(1.06f, 1.1f, 1.08f) * h.R)).Menos(Elipse(h.EnCabeza(0, -.1f, 1.0f), V(.76f, .92f, .8f) * h.R), .05f * h.R).Recortar(h.EnCabeza(0, -.98f, 0), V(0, -1, .1f));
            c.Mas(cap.Ruido(.005f, 14f), Mat.Tela(gris), .009f); c.Mas(Ropa.Melena(h, .02f, .02f, -.1f), Mat.Pelo("#3A2414"), .008f);
            t.Mas(Aro(V(0, 1.285f * s, -.012f * s), V(0, 1, .12f), .085f * s, .036f * s).Ruido(.005f, 18f), Mat.Tela("#3E4A3D"), .009f);
            foreach (int l in new[] { -1, 1 }) t.Mas(Tubo((V(l * .04f, 1.25f, .1f) * s, .007f), (V(l * .042f, 1.17f, .135f) * s, .006f), (V(l * .038f, 1.09f, .15f) * s, .007f)), Mat.Tela("#E8E4D8"), .005f);
            t.Mas(Ropa.Parche(h.FormaTorso, .012f, 1, (-.11f, .84f), (.11f, .84f), (.075f, .97f), (-.075f, .97f)), Mat.Tela("#435041"), .009f);
            Rinonera(h, "#C8642A"); yield return m;
        }
        // 2: chaleco acolchado, camiseta a rayas y flequillo rubio
        {
            Color piel = "#E3B48E", roj = "#B8322A";
            var h = new Humano { Detalle = .0032f, Alto = 1.6f, Barriga = .05f, Musculo = .15f, Piel = piel, Torso = Mat.Tela("#EDE8DA"), Manga = Mat.Tela("#EDE8DA"), Pantalon = Mat.Tela("#4A6288"), Zapato = Mat.Cuero("#33363C"), Nariz = 1.2f, Mandibula = .85f, Ceno = .6f, Ceja = "#8A6230", Ojos = "#4A7A8A" };
            var m = h.Crear("carterista2"); float s = h.S; var t = h["Tronco"]; var c = h["Cabeza"]; Ropa.Zapatillas(h, "#33363C", "#F2F2EE");
            foreach (string L in new[] { "I", "D" }) { V3 a = L == "I" ? h.CodoI : h.CodoD, b = L == "I" ? h.ManoI : h.ManoD, ho = V((L == "I" ? -1 : 1) * h.XHombro, h.YHombro - .02f * s, 0); for (int i = 0; i < 3; i++) { h["Antebrazo" + L].Mas(Aro(V3.Lerp(a, b, .22f + i * .27f), b - a, (.056f - i * .0055f) * s, .008f), Mat.Tela("#2A3A5E"), .006f); h["Brazo" + L].Mas(Aro(V3.Lerp(ho, a, .32f + i * .25f), a - ho, (.0665f - i * .003f) * s, .008f), Mat.Tela("#2A3A5E"), .006f); } }
            // Chaleco con canalones de plumas
            Forma ch = h.FormaTorso.Inflar(.03f).Relieve(.014f, p => .012f * MathF.Abs(MathF.Sin(p.Y * 46f))).Menos(h.FormaTorso.Inflar(.002f)).Menos(Silueta(1, .003f, false, (-.05f, 1.32f), (.05f, 1.32f), (.03f, .7f), (-.03f, .7f)).Mover(0, 0, .52f), .008f).Menos(Cilindro(V(.13f, 1.16f, 0) * s, V(.4f, 1.19f, 0) * s, .098f * s).Doble(), .01f);
            t.Mas(ch, new Mat(roj, .35f), .01f, null, .0028f); t.Mas(Aro(V(0, 1.27f, -.01f) * s, V(0, 1, .2f), .085f * s, .03f * s).Menos(Silueta(1, .003f, false, (-.05f, 1.4f), (.05f, 1.4f), (.03f, .7f), (-.03f, .7f)).Mover(0, 0, .52f)), new Mat(roj, .35f), .009f);
            for (int i = 0; i < 4; i++) t.Mas(Ropa.Parche(h.FormaTorso, .004f, 1, (-.06f, .86f + i * .1f), (.06f, .86f + i * .1f), (.06f, .9f + i * .1f), (-.06f, .9f + i * .1f)), Mat.Tela("#2A3A5E"), .008f);
            Forma pe = Ropa.Melena(h, .06f, .06f, -.5f); var me = new List<Forma> { pe }; for (int i = 0; i < 5; i++) { float x = -.5f + i * .25f; me.Add(Tubo((h.EnCabeza(x * .7f, .95f, .35f), .035f), (h.EnCabeza(x, .72f, .78f), .03f), (h.EnCabeza(x + .12f, .4f, .94f - Math.Abs(x) * .3f), .008f))); }
            c.Mas(Fundir(.02f, me.ToArray()).Ruido(.005f, 38f, 1.3f, .4f, .6f), Mat.Pelo("#C99A4A"), .0075f);
            yield return m;
        }
    }
    static void Cremallera(Humano h, Color c)
    {
        var t = h["Tronco"]; float s = h.S;
        t.Mas(Ropa.Parche(h.FormaTorso, .006f, 1, (-.007f, 1.27f), (.007f, 1.27f), (.007f, .8f), (-.007f, .8f)), Mat.Metalico("#C8CCD2"), .006f);
        t.Mas(Aro(V(0, 1.265f * s, -.004f * s), V(0, 1, .25f), .078f * s, .024f * s), h.Torso, .008f);
        t.Mas(Aro(V(0, .8f * s, .01f * s), V(0, 1, 0), (.168f + .02f * h.Barriga) * s, .02f * s).Escalar(1, 1, .84f), h.Torso, .01f);
    }
    static void Cadena(Humano h)
    {
        float s = h.S; h["Tronco"].Mas(Tubo((V(-.085f, 1.275f, .03f) * s, .008f), (V(-.05f, 1.2f, .122f) * s, .008f), (V(0, 1.165f, .142f) * s, .009f), (V(.05f, 1.2f, .122f) * s, .008f), (V(.085f, 1.275f, .03f) * s, .008f)), Mat.Metalico("#F0C040", .85f), .005f);
    }
    static void Rinonera(Humano h, Color c)
    {
        float s = h.S; var t = h["Tronco"];
        t.Mas(Aro(V(0, .82f * s, .004f), V(.12f, 1, 0), .178f * s, .014f * s).Escalar(1, 1, .84f), Mat.Tela("#1E1E22"), .007f);
        t.Mas(Elipse(V(.03f, .815f, .165f) * s, V(.095f, .055f, .05f) * s), new Mat(c, .3f, 0, Patron.Tela), .008f);
        t.Mas(Tubo((V(-.04f, .835f, .2f) * s, .005f), (V(.03f, .84f, .216f) * s, .005f), (V(.1f, .835f, .2f) * s, .005f)), Mat.Metalico("#D8DCE2"), .004f);
    }

    // ---------- Guiris ----------
    [Escultura] static IEnumerable<Modelo> Guiris() { for (int v = 0; v < 3; v++) yield return Guiri(v); }
    static Modelo Guiri(int v)
    {
        // Quemados por el sol: rojo gamba en nariz, frente y hombros, y la marca blanca de las gafas
        Color piel = v == 1 ? "#E98F78" : v == 2 ? "#EFA088" : "#EC8A74", pelo = v == 0 ? "#E0B050" : v == 1 ? "#C8702E" : "#E8D8A8";
        var h = new Humano { Detalle = .0032f, Alto = v == 1 ? 1.7f : 1.62f, Barriga = v == 0 ? .95f : v == 1 ? .35f : .6f, Musculo = v == 1 ? .4f : .15f, Piel = piel, Labios = "#C0605A", Ojos = "#4A8AC0", MangaCorta = true, PantalonCorto = true, Nariz = 1.1f, Ceno = 0f, Ceja = pelo.Por(.8f), Zapato = Mat.Tela("#F2F0EA"),
            Torso = Mat.Tela(v == 0 ? "#2E9AA8" : v == 1 ? "#F2EFE6" : "#E8C23A"), Pantalon = Mat.Tela(v == 0 ? "#D8C8A0" : v == 1 ? "#3A6AB0" : "#4E9A5A"), Papada = v == 0 ? .6f : .1f };
        h.PintaCara = p => { V3 q = (p - h.Cab) / h.R; float na = MathF.Exp(-(q.X * q.X * 14 + (q.Y + .2f) * (q.Y + .2f) * 14)) * (q.Z > .6f ? 1 : 0), fr = Math.Clamp((q.Y - .35f) * 3, 0, 1), me = MathF.Exp(-((MathF.Abs(q.X) - .5f) * (MathF.Abs(q.X) - .5f) * 14 + (q.Y + .25f) * (q.Y + .25f) * 14)) * (q.Z > .2f ? 1 : 0), ga = MathF.Exp(-((MathF.Abs(q.X) - .34f) * (MathF.Abs(q.X) - .34f) * 24 + q.Y * q.Y * 24)) * (q.Z > .4f ? 1 : 0); return Color.Mezcla(Color.Mezcla(piel, "#D8402E", na * .6f + fr * .3f + me * .4f), "#F6CDB8", ga * .8f); };
        var m = h.Crear("guiri" + v); float s = h.S; var t = h["Tronco"]; var c = h["Cabeza"];
        // Calcetines blancos con sandalias
        foreach (int l in new[] { -1, 1 })
        {
            var e = h["Espinilla" + (l < 0 ? "I" : "D")]; float x = l * h.XCadera * 1.1f;
            e.Mas(Capsula(V(x, .1f, -.012f) * 1f + V(0, 0, 0), V(x * .985f, .235f * s, -.004f * s), .054f * s, .062f * s).Ruido(.003f, 26f, .4f, 2f, .4f), Mat.Tela("#F6F4EE"), .008f);
            e.Mas(Tubo((V(x - .058f * s, .03f, .12f * s), .013f), (V(x, .112f * s, .1f * s), .013f), (V(x + .058f * s, .03f, .12f * s), .013f)), Mat.Cuero("#6A4526"), .006f);
            e.Mas(Tubo((V(x - .05f * s, .04f, -.02f * s), .012f), (V(x, .13f * s, .045f * s), .013f), (V(x + .05f * s, .04f, -.02f * s), .012f)), Mat.Cuero("#6A4526"), .006f);
        }
        // Estampado: flores en la hawaiana, sol en la camiseta, cámara al cuello
        if (v != 1) { for (int i = 0; i < 16; i++) { float x = -.15f + (i % 4) * .1f + (i / 4 % 2) * .04f, y = .87f + (i / 4) * .1f; string cf = v == 0 ? (i % 2 == 0 ? "#FFE08A" : "#FF7A6A") : (i % 2 == 0 ? "#E84A3A" : "#F6F2E8"); var pts = Enumerable.Range(0, 10).Select(k => (x + MathF.Cos(k * .628f) * (k % 2 == 0 ? .032f : .017f), y + MathF.Sin(k * .628f) * (k % 2 == 0 ? .032f : .017f))).ToArray(); t.Mas(Ropa.Parche(h.FormaTorso, .003f, i % 3 == 2 ? -1 : 1, pts), Mat.Tela(cf), .006f); } t.Mas(Ropa.Parche(h.FormaTorso, .005f, 1, (-.05f, 1.31f), (.05f, 1.31f), (0, 1.13f)), Mat.Piel(piel.Por(.95f)), .007f); foreach (int l in new[] { -1, 1 }) t.Mas(Ropa.Parche(h.FormaTorso, .014f, 1, l > 0 ? new[] { (.04f, 1.3f), (.1f, 1.27f), (.075f, 1.16f), (.012f, 1.12f) } : Ropa.Espejo((.04f, 1.3f), (.1f, 1.27f), (.075f, 1.16f), (.012f, 1.12f))), h.Torso, .008f); }
        else
        {
            t.Mas(Ropa.Parche(h.FormaTorso, .004f, 1, Enumerable.Range(0, 16).Select(k => (MathF.Cos(k * .3927f) * .055f, 1.08f + MathF.Sin(k * .3927f) * .055f)).ToArray()), Mat.Tela("#F0B52A"), .007f);
            for (int k = 0; k < 8; k++) { float a = k * .785f; float ca = MathF.Cos(a), sa = MathF.Sin(a); t.Mas(Ropa.Parche(h.FormaTorso, .004f, 1, (ca * .068f - sa * .012f, 1.08f + sa * .068f + ca * .012f), (ca * .068f + sa * .012f, 1.08f + sa * .068f - ca * .012f), (ca * .1f, 1.08f + sa * .1f)), Mat.Tela("#E8602A"), .005f); }
            // Mochila
            t.Mas(Caja(V(0, 1.05f, -.2f) * s, V(.27f, .36f, .15f) * s, .06f).Ruido(.006f, 12f), Mat.Tela("#D8502E"), .011f); t.Mas(Caja(V(0, .97f, -.285f) * s, V(.19f, .15f, .06f) * s, .025f), Mat.Tela("#B83E22"), .01f);
            foreach (int l in new[] { -1, 1 }) t.Mas(Tubo((V(l * .11f, 1.2f, -.14f) * s, .018f), (V(l * .125f, 1.275f, -.01f) * s, .018f), (V(l * .13f, 1.17f, .115f) * s, .018f), (V(l * .16f, .98f, .1f) * s, .016f), (V(l * .17f, .92f, -.06f) * s, .014f)), Mat.Tela("#8E2E18"), .009f);
        }
        float pz = v == 0 ? .268f : v == 1 ? .19f : .22f, py = v == 0 ? 1.0f : 1.0f;
        if (v != 1)
        {
            t.Mas(Caja(V(0, py, pz) * s, V(.13f, .085f, .05f) * s, .014f), Mat.Plastico("#26262A"), .006f); t.Mas(Caja(V(0, py + .05f, pz) * s, V(.05f, .025f, .04f) * s, .006f), Mat.Plastico("#3A3A40"), .005f);
            t.Mas(Cilindro(V(0, py, pz + .02f) * s, V(0, py, pz + .075f) * s, .034f * s), Mat.Metalico("#8A8E96"), .005f); t.Mas(Elipse(V(0, py, pz + .074f) * s, V(.026f, .026f, .008f) * s), new Mat("#2A4A7A", .95f), .004f);
            foreach (int l in new[] { -1, 1 }) t.Mas(Tubo((V(l * .06f, py + .03f, pz) * s, .007f), (V(l * .085f, 1.14f, .15f) * s, .007f), (V(l * .085f, 1.265f, .05f) * s, .007f), (V(l * .07f, 1.31f, -.05f) * s, .007f)), Mat.Cuero("#2A1A12"), .005f);
        }
        // Pelo y gafas de sol en la frente
        c.Mas((v == 0 ? Ropa.Melena(h, .03f, .1f, -.45f) : Ropa.Melena(h, .08f, .0f, -.62f)).Ruido(.007f, 30f, 1.2f, .5f, .8f), Mat.Pelo(pelo), .0075f);
        if (v == 2) c.Mas(Fundir(.015f, Tubo((h.EnCabeza(-.6f, -.45f, .62f), .02f), (h.EnCabeza(-.25f, -.86f, .72f), .035f), (h.EnCabeza(.25f, -.86f, .72f), .035f), (h.EnCabeza(.6f, -.45f, .62f), .02f)), Capsula(h.EnCabeza(-.22f, -.4f, .86f), h.EnCabeza(.22f, -.4f, .86f), .05f * h.R)).Ruido(.005f, 45f), Mat.Pelo(pelo), .006f);
        foreach (int l in new[] { -1, 1 }) { c.Mas(Elipse(h.EnCabeza(l * .34f, .62f, .8f), V(.27f, .2f, .07f) * h.R).GirarEn(h.EnCabeza(l * .34f, .62f, .8f), -28, l * 18, 0), new Mat("#141418", .95f), .005f); c.Mas(Capsula(h.EnCabeza(l * .58f, .62f, .68f), h.EnCabeza(l * .9f, .3f, -.02f), .035f * h.R), Mat.Plastico(v == 2 ? "#E84A9A" : "#D8402E"), .005f); }
        c.Mas(Capsula(h.EnCabeza(-.12f, .64f, .87f), h.EnCabeza(.12f, .64f, .87f), .04f * h.R), Mat.Plastico(v == 2 ? "#E84A9A" : "#D8402E"), .005f);
        return m;
    }

    // ---------- El Presidente: político de guiñol, inventado de arriba abajo ----------
    [Escultura] static Modelo Presidente()
    {
        Color piel = "#DDA27E", tr = "#26304E";
        var h = new Humano { Alto = 1.66f, Barriga = .7f, Musculo = .3f, Hombros = 1.1f, TamCabeza = 1.1f, Piel = piel, Torso = Mat.Tela("#F4F2EC"), Manga = Mat.Tela(tr), Pantalon = Mat.Tela(tr), Zapato = Mat.Cuero("#141012"), Nariz = 1.45f, Mandibula = 1.25f, Papada = 1f, Edad = 1f, Ceno = .5f, Ceja = "#B8B4AC", Ojos = "#5A6A4A" };
        var m = h.Crear("presidente"); float s = h.S; var t = h["Tronco"]; var c = h["Cabeza"];
        Ropa.Chaqueta(h, Mat.Tela(tr), Mat.Tela(tr.Por(1.35f)), 0, 0, .62f, new[] { (-.075f, 1.36f), (.075f, 1.36f), (.085f, 1.24f), (.012f, .9f), (.04f, .5f), (-.04f, .5f), (-.012f, .9f), (-.085f, 1.24f) }, new[] { (.07f, 1.29f), (.14f, 1.26f), (.15f, 1.17f), (.125f, 1.15f), (.13f, 1.12f), (.012f, .92f), (.082f, 1.2f) });
        // Corbata de seda y banda institucional
        t.Mas(Ropa.Parche(h.FormaTorso, .012f, 1, (-.022f, 1.25f), (.022f, 1.25f), (.04f, .97f), (0, .89f), (-.04f, .97f)), new Mat("#B8182A", .4f, 0, Patron.Tela), .007f, p => MathF.Sin((p.X + p.Y) * 130f) > .55f ? "#F0C040" : "#B8182A");
        t.Mas(Elipse(V(0, 1.262f, .098f) * s, V(.03f, .024f, .02f) * s), new Mat("#B8182A", .4f, 0, Patron.Tela), .006f);
        foreach (int l in new[] { -1, 1 }) t.Mas(Caja(V(0, 0, 0), V(.075f, .035f, .016f) * s, .007f).Girar(-20, l * 30, l * -38).Mover(V(l * .042f, 1.285f, .083f) * s), Mat.Tela("#FFFFFF"), .006f);
        // Insignia, pañuelo y clavel
        t.Mas(Ropa.Parche(h.FormaTorso, .034f, 1, (-.16f, 1.12f), (-.1f, 1.12f), (-.105f, 1.155f), (-.12f, 1.135f), (-.135f, 1.165f), (-.155f, 1.14f)), Mat.Tela("#F4F2EC"), .006f);
        foreach (int i in new[] { 0, 1, 2, 3, 4 }) t.Mas(Bola(V(.118f + .018f * MathF.Cos(i * 1.257f), 1.16f + .018f * MathF.Sin(i * 1.257f), .158f) * s, .014f * s), Mat.Mate("#D8202E"), .005f);
        for (int i = 0; i < 2; i++) t.Mas(Elipse(V(.022f, .87f - i * .1f, .243f - i * .02f) * s, V(.014f, .014f, .008f) * s), Mat.Plastico("#0E1220"), .004f);
        foreach (string L in new[] { "I", "D" }) { V3 a = L == "I" ? h.CodoI : h.CodoD, b = L == "I" ? h.ManoI : h.ManoD; h["Antebrazo" + L].Mas(Cilindro(V3.Lerp(a, b, 1f), V3.Lerp(a, b, 1.13f), .046f * s, .047f * s), Mat.Tela("#F6F4EE"), .007f); }
        // Pelo cano ahuecado con la raya al lado
        var mech = new List<Forma> { Ropa.Melena(h, .12f, -.06f, -.5f) }; for (int i = 0; i < 4; i++) { float z = .6f - i * .34f; mech.Add(Tubo((h.EnCabeza(-.5f, .82f, z), .03f), (h.EnCabeza(-.05f, 1.12f - Math.Abs(z) * .12f, z + .08f), .045f), (h.EnCabeza(.55f, .92f - Math.Abs(z) * .1f, z), .042f), (h.EnCabeza(.88f, .5f, z - .12f), .022f))); }
        c.Mas(Fundir(.05f, mech.ToArray()).Ruido(.004f, 30f, .4f, .8f, 1.6f), Mat.Pelo("#D4D0C8"), .0075f);
        return m;
    }

    // ---------- Jefe: el Sheriff de Tabernas ----------
    [Escultura] static Modelo Sheriff()
    {
        Color piel = "#C68A62", pelo = "#4A2E1C", cu = "#6B4022"; float alto = 1.66f;
        var h = new Humano { Alto = alto, Barriga = .75f, Musculo = .7f, Hombros = 1.12f, TamCabeza = 1.08f, Piel = piel, Torso = Mat.Tela("#B9A27A"), Pantalon = Mat.Tela("#45587A"), Zapato = Mat.Cuero("#4A2A16"), Nariz = 1.4f, Mandibula = 1.3f, Edad = .9f, Ceno = 1f, Ceja = pelo, Sonrisa = false };
        h.PintaCara = Ropa.Barba(h, piel, "#5A4030", .5f); var m = h.Crear("boss_sheriff"); float s = h.S; var t = h["Tronco"]; var c = h["Cabeza"];
        // Chaleco de cuero, estrella, pañuelo y cinturón con cartuchera
        Ropa.Chaqueta(h, Mat.Cuero(cu), Mat.Cuero(cu.Por(1.25f)), 0, 0, .74f, new[] { (-.08f, 1.36f), (.08f, 1.36f), (.1f, 1.15f), (.07f, .9f), (.11f, .6f), (-.11f, .6f), (-.07f, .9f), (-.1f, 1.15f) }, new[] { (.078f, 1.3f), (.13f, 1.27f), (.15f, 1.12f), (.1f, 1.02f) });
        t.Mas(Estrella(.068f, .03f, 5, .02f).Mover(V(-.115f, 1.1f, .185f) * s), Mat.Metalico("#F2C84A", .85f), .005f); t.Mas(Bola(V(-.115f, 1.1f, .194f) * s, .016f), Mat.Metalico("#FFE08A", .85f), .004f);
        t.Mas(Fundir(.02f, Aro(V(0, 1.275f, .0f) * s, V(0, 1, .2f), .082f * s, .03f * s), Elipse(V(0, 1.215f, .115f) * s, V(.075f, .06f, .028f) * s)).Ruido(.004f, 24f), Mat.Tela("#B8202A"), .008f, p => MathF.Sin(p.X * 170) * MathF.Sin(p.Y * 170) > .6f ? "#F2E8D8" : "#B8202A");
        t.Mas(Aro(V(0, .8f, .006f) * s, V(.12f, 1, 0), .196f * s, .022f * s).Escalar(1, 1, .88f), Mat.Cuero("#3A2212"), .008f); t.Mas(Caja(V(0, .8f, .2f) * s, V(.085f, .06f, .022f) * s, .014f), Mat.Metalico("#D9B24A"), .005f);
        for (int i = 0; i < 6; i++) { float a = -1.0f + i * .17f - .35f; t.Mas(Capsula(V(MathF.Sin(a) * .212f, .79f, MathF.Cos(a) * .186f) * s, V(MathF.Sin(a) * .212f, .82f, MathF.Cos(a) * .186f) * s, .008f), Mat.Metalico("#E0B050"), .004f); }
        h["PiernaD"].Mas(Fundir(.02f, Capsula(V(.2f, .77f, .01f) * s, V(.205f, .58f, .02f) * s, .042f * s, .03f * s)), Mat.Cuero("#3A2212"), .008f);
        h["PiernaD"].Mas(Fundir(.01f, Capsula(V(.215f, .8f, .02f) * s, V(.218f, .84f, -.035f) * s, .017f * s, .021f * s)), Mat.Madera("#8A5A30"), .006f);
        // Botas altas con espuelas y muñequeras
        foreach (int l in new[] { -1, 1 })
        {
            string L = l < 0 ? "I" : "D"; float x = l * h.XCadera * 1.1f; var e = h["Espinilla" + L];
            e.Mas(Capsula(V(x, .1f * s, -.01f * s), V(x * .985f, .3f * s, -.004f * s), .066f * s, .08f * s).Recortar(V(0, .32f * s, 0), V(0, 1, -.35f)), Mat.Cuero("#4A2A16"), .009f);
            e.Mas(Estrella(.034f, .016f, 8, .008f).Girar(0, 90, 0).Mover(x, .085f * s, -.12f * s), Mat.Metalico("#C8CCD2", .85f), .004f);
            V3 a = l < 0 ? h.CodoI : h.CodoD, b = l < 0 ? h.ManoI : h.ManoD; h["Antebrazo" + L].Mas(Capsula(V3.Lerp(a, b, .62f), V3.Lerp(a, b, .95f), .066f * s, .062f * s), Mat.Cuero(cu), .008f);
        }
        // Bigotón de herradura y patillas
        c.Mas(Tubo((h.EnCabeza(0, -.36f, 1.02f), .026f), (h.EnCabeza(.2f, -.4f, .96f), .034f), (h.EnCabeza(.42f, -.58f, .76f), .026f), (h.EnCabeza(.44f, -.9f, .62f), .018f), (h.EnCabeza(.47f, -1.05f, .62f), .008f)).Doble().Ruido(.005f, 45f), Mat.Pelo(pelo), .006f);
        c.Mas(Ropa.Melena(h, .03f, 0, -.55f).Ruido(.005f, 30f), Mat.Pelo(pelo), .008f);
        // Sombrero de ala ancha abarquillada
        V3 k = h.EnCabeza(0, .42f, -.04f); float rr = h.R;
        Forma ala = new Forma(p => { V3 q = p - k; float d = MathF.Sqrt(q.X * q.X + q.Z * q.Z * .82f), a = q.X * q.X; float y = q.Y - a * 1.35f + q.Z * q.Z * .35f; return MathF.Max(MathF.Abs(y) - .013f, d - .33f) * .6f; }, k + V(-.36f, -.1f, -.4f), k + V(.36f, .22f, .4f));
        Forma copa = Fundir(.03f, Cilindro(k + V(0, -.01f, 0), k + V(0, .15f, 0), rr * 1.08f, rr * .86f, .05f)).Menos(Capsula(k + V(0, .185f, -.16f), k + V(0, .17f, .16f), .05f), .04f).Menos(Bola(k + V(.17f, .13f, .1f), .07f).Doble(), .03f);
        c.Mas(ala, Mat.Cuero("#A9804E"), .01f); c.Mas(copa, Mat.Cuero("#A9804E"), .009f); c.Mas(Cilindro(k + V(0, .005f, 0), k + V(0, .042f, 0), rr * 1.1f, rr * 1.07f, .008f), Mat.Cuero("#3A2212"), .007f);
        return m;
    }
    public static Forma Estrella(float r, float ri, int n, float g) => Silueta(g, .003f, false, Enumerable.Range(0, n * 2).Select(i => { float a = MathF.PI * i / n + MathF.PI / 2, q = i % 2 == 0 ? r : ri; return (MathF.Cos(a) * q, MathF.Sin(a) * q); }).ToArray());

    // ---------- Fantasma del récord: sábana, capucha vacía y vela (se pinta sin luces, así que las sombras van en el color) ----------
    [Escultura] static Modelo Fantasma()
    {
        var m = new Modelo("fantasma_record"); var p = m.Pieza("Todo");
        Forma sab = Torno(V(0, 0, 0), true, (.2f, .02f), (.21f, .14f), (.17f, .34f), (.15f, .47f), (.165f, .58f), (.13f, .71f), (.02f, .775f));
        sab = sab.Relieve(.03f, q => { float a = MathF.Atan2(q.Z, q.X); return MathF.Sin(a * 9f) * .016f * Math.Clamp((.45f - q.Y) * 3f, 0, 1); }).Menos(Elipse(V(0, .585f, .15f), V(.092f, .115f, .1f)), .02f);
        Color S(V3 q) { float a = MathF.Atan2(q.Z, q.X); float f = .5f + .5f * MathF.Sin(a * 9f); return Color.Mezcla(Color.Mezcla("#A9B8DC", "#F6FAFF", .35f + .65f * f), "#F6FAFF", Math.Clamp((q.Y - .3f) * 3f, 0, 1)); }
        p.Mas(sab, Mat.Mate("#F6FAFF"), .009f, S, .003f); p.Mas(Elipse(V(0, .58f, .09f), V(.1f, .12f, .07f)), Mat.Mate("#28304E"), .009f);
        foreach (int l in new[] { -1, 1 }) p.Mas(Elipse(V(l * .036f, .6f, .152f), V(.017f, .024f, .012f)), Mat.Brilla("#CFEBFF"), .005f);
        p.Mas(Fundir(.03f, Capsula(V(.12f, .42f, .03f), V(.2f, .38f, .14f), .06f, .045f)), Mat.Mate("#E4ECFA"), .009f);
        p.Mas(Cilindro(V(.205f, .36f, .165f), V(.205f, .58f, .165f), .02f, .018f), Mat.Mate("#FFF4D8"), .006f); p.Mas(Elipse(V(.205f, .625f, .165f), V(.017f, .042f, .017f)), Mat.Brilla("#FFC040"), .005f);
        return m;
    }
}
