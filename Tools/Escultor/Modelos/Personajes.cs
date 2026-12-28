using static Forma;
static class Personajes
{
    // El protagonista: detective castizo venido a menos. Gabardina, camiseta interior, cadena de oro, bigote y cortinilla
    [Escultura] static Modelo Torrento()
    {
        Color piel = "#D59C74", barba = "#6E5140", pelo = "#2B1C12", gab = "#9A6B3C";
        var h = new Humano { Alto = 1.62f, Barriga = 1f, Musculo = .25f, Piel = piel, Labios = "#A85A4C", Torso = Mat.Tela("#EDE6D2"), Manga = Mat.Tela(gab), Pantalon = Mat.Tela("#4A4038"), Zapato = Mat.Cuero("#5A2E18"), Nariz = 1.25f, Papada = .8f, Mandibula = 1.12f, Edad = .7f, Ceja = pelo, Ceno = .55f };
        h.PintaCara = p => { V3 q = (p - h.Cab) / h.R; float b = Math.Clamp((-.3f - q.Y) * 5f, 0, 1) * Math.Clamp((q.Z + .15f) * 5f, 0, 1); float na = MathF.Exp(-(q.X * q.X * 22 + (q.Y + .24f) * (q.Y + .24f) * 20)) * (q.Z > .8f ? 1 : 0), me = MathF.Exp(-((MathF.Abs(q.X) - .5f) * (MathF.Abs(q.X) - .5f) * 14 + (q.Y + .2f) * (q.Y + .2f) * 14)) * (q.Z > .2f ? 1 : 0); return Color.Mezcla(Color.Mezcla(piel, "#C04A38", na * .5f + me * .3f), barba, b * .45f); };
        var m = h.Crear("torrento"); float s = h.S, R = h.R; V3 C(float x, float y, float z) => h.EnCabeza(x, y, z);
        var t = h["Tronco"]; var c = h["Cabeza"];
        // Gabardina abierta que no abrocha ni a tiros, con solapas anchas
        Ropa.Chaqueta(h, Mat.Tela(gab), Mat.Tela("#B0804A"), 0, 0, .54f, new[] { (-.075f, 1.36f), (.075f, 1.36f), (.1f, 1.2f), (.115f, 1.0f), (.12f, .86f), (.085f, .72f), (.05f, .4f), (-.05f, .4f), (-.085f, .72f), (-.12f, .86f), (-.115f, 1.0f), (-.1f, 1.2f) },
            new[] { (.072f, 1.3f), (.15f, 1.27f), (.175f, 1.17f), (.145f, 1.145f), (.155f, 1.11f), (.118f, .93f), (.1f, 1.18f) });
        // Cinturón con hebilla y lamparón de aceite en la camiseta
        t.Mas(Aro(V(0, .815f, .012f), V(0, 1, -.05f), .176f, .019f).Recortar(V(0, 0, .1f), V(0, 0, -1)).Recortar(V(.13f, 0, 0), V(1, 0, 0)).Recortar(V(-.13f, 0, 0), V(-1, 0, 0)), Mat.Cuero("#1E120A"), .008f);
        t.Mas(Caja(V(0, .812f, .215f), V(.06f, .045f, .016f), .007f).Menos(Caja(V(0, .812f, .222f), V(.036f, .022f, .02f), .003f)), Mat.Metalico("#D9B24A"), .004f);
        // Cadena de oro sobre el pecho
        t.Mas(Tubo((V(-.075f, 1.27f, .06f), .008f), (V(-.05f, 1.18f, .128f), .008f), (V(0, 1.135f, .152f), .009f), (V(.05f, 1.18f, .128f), .008f), (V(.075f, 1.27f, .06f), .008f)).Relieve(.003f, p => MathF.Sin((p.X * 1.0f + p.Y) * 190f) * .0025f), Mat.Metalico("#F0C040", .85f), .004f);
        t.Mas(Elipse(V(0, 1.115f, .162f), V(.02f, .024f, .007f)), Mat.Metalico("#F0C040", .85f), .004f);
        // Pelo ralo: corona a los lados y cortinilla que no engaña a nadie
        Forma casco = Elipse(C(0, .14f, -.1f), V(.915f, .99f, 1.0f) * R).Ruido(.006f, 26f, 1, .5f, 1);
        c.Mas(casco.Menos(Elipse(C(0, .75f, .5f), V(.72f, .72f, 1.1f) * R), .02f).Menos(Elipse(C(0, -.62f, .62f), V(1.4f, .88f, .8f) * R), .02f).Recortar(C(0, -.42f, 0), V(0, -1, .3f), .01f), Mat.Pelo(pelo), .007f);
        for (int i = 0; i < 6; i++) { float z = .42f - i * .19f; c.Mas(Tubo((C(-.82f, .5f, z - .12f), .016f), (C(-.45f, .9f, z - .02f), .015f), (C(.05f, 1.05f - Math.Abs(z) * .13f, z), .013f), (C(.52f, .85f, z - .06f), .009f)).Ruido(.003f, 40f), Mat.Pelo(pelo), .006f); }
        // Patillas y bigote
        c.Mas(Capsula(C(.83f, .1f, .16f), C(.72f, -.3f, .3f), .03f, .02f).Ruido(.004f, 50f).Doble(), Mat.Pelo(pelo), .006f);
        c.Mas(Tubo((C(0, -.39f, 1.0f), .021f), (C(-.14f, -.42f, .96f), .026f), (C(-.31f, -.5f, .78f), .012f)).Ruido(.004f, 45f).Doble(), Mat.Pelo(pelo), .0055f);
        // Palillo en la boca
        c.Mas(Capsula(C(.12f, -.53f, .86f), C(.3f, -.6f, 1.3f), .0055f, .003f), Mat.Madera("#E8C890"), .003f);
        return m;
    }
}
