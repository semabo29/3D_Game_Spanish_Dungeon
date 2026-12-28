using static Forma;

// Sombreros: y = 0 es la frente, donde se encajan; hueco de cabeza de 0.15 de radio
static class Sombreros
{
    static Modelo M(string n, out Pieza p) { var m = new Modelo(n); p = m.Pieza("Todo"); return m; }

    [Escultura] static Modelo Boina()
    {
        var m = M("hat1", out var p); Mat f = Mat.Tela("#20273A");
        p.Mas(Fundir(.03f, Elipse(V(.02f, .085f, -.01f), V(.215f, .055f, .215f)), Cilindro(V(0, .0f, 0), V(0, .08f, 0), .155f, .165f)).Ruido(.005f, 12f), f, .01f);
        p.Mas(Aro(V(0, .008f, 0), V(0, 1, 0), .152f, .011f), Mat.Cuero("#14161E"), .007f); p.Mas(Capsula(V(.02f, .135f, -.01f), V(.027f, .17f, -.013f), .009f, .006f), f, .005f); return m;
    }
    [Escultura] static Modelo Panuelo()
    {
        var m = M("hat2", out var p); Mat r = Mat.Tela("#CE1020");
        p.Mas(Cilindro(V(0, -.02f, 0), V(0, .055f, -.01f), .163f, .16f, .012f).Ruido(.005f, 20f, .4f, 2f, .4f), r, .009f);
        p.Mas(Elipse(V(0, .06f, -.01f), V(.152f, .1f, .152f)).Ruido(.004f, 14f), r, .01f, q => MathF.Sin(q.X * 90) * MathF.Sin(q.Z * 90) > .7f ? "#F6EDE0" : "#CE1020");
        p.Mas(Elipse(V(0, .015f, -.178f), V(.032f, .028f, .026f)), r, .007f);
        foreach (int l in new[] { -1, 1 }) p.Mas(Elipse(V(0, 0, 0), V(.032f, .075f, .01f)).Girar(18, 0, l * 26).Mover(l * .04f, -.055f, -.2f).Ruido(.004f, 24f), r, .008f); return m;
    }
    [Escultura] static Modelo Cordobes()
    {
        var m = M("hat3", out var p); Mat n = new Mat("#1A1A20", .22f, 0, Patron.Tela);
        p.Mas(Torno(V(0, 0, 0), true, (.31f, -.012f), (.335f, .004f), (.32f, .024f), (.17f, .016f), (.02f, .012f)), n, .008f);
        p.Mas(Cilindro(V(0, 0, 0), V(0, .16f, 0), .162f, .152f, .014f), n, .009f); p.Mas(Cilindro(V(0, .014f, 0), V(0, .05f, 0), .167f, .165f, .004f), new Mat("#4A4A58", .5f, 0, Patron.Tela), .007f); return m;
    }
    [Escultura] static Modelo Paja()
    {
        var m = M("hat4", out var p); Color a = "#E4BE62", b = "#BD9038"; Mat t = new Mat(a, .15f, 0, Patron.Tela);
        Color Tr(V3 q) => Color.Mezcla(a, b, .5f + .5f * MathF.Sin(MathF.Sqrt(q.X * q.X + q.Z * q.Z) * 210f + q.Y * 210f));
        p.Mas(Torno(V(0, 0, 0), true, (.3f, -.028f), (.325f, -.024f), (.31f, -.006f), (.2f, .016f), (.02f, .02f)).Ruido(.007f, 9f), t, .008f, Tr);
        p.Mas(Fundir(.03f, Cilindro(V(0, 0, 0), V(0, .13f, 0), .162f, .14f, .045f)).Menos(Capsula(V(0, .165f, -.1f), V(0, .165f, .1f), .035f), .03f), t, .008f, Tr);
        p.Mas(Cilindro(V(0, .012f, 0), V(0, .05f, 0), .168f, .163f, .006f), Mat.Tela("#C8102E"), .007f); return m;
    }
    [Escultura] static Modelo Casco()
    {
        var m = M("hat5", out var p); Mat a = Mat.Plastico("#FFC21A");
        p.Mas(Fundir(.012f, Elipse(V(0, 0, 0), V(.172f, .185f, .19f)), Elipse(V(0, .03f, 0), V(.03f, .172f, .19f)), Elipse(V(.075f, .02f, 0), V(.016f, .152f, .172f)).Doble()).Recortar(V(0, -.005f, 0), V(0, -1, 0)), a, .008f);
        p.Mas(Fundir(.02f, Elipse(V(0, .0f, .01f), V(.193f, .021f, .213f)), Elipse(V(0, .0f, .13f), V(.13f, .021f, .125f))), a, .007f);
        p.Mas(Elipse(V(0, .085f, .172f), V(.032f, .026f, .012f)), Mat.Plastico("#2A62B8"), .005f); return m;
    }
    [Escultura] static Modelo Montera()
    {
        var m = M("hat6", out var p); Mat n = Mat.Pelo("#17151A");
        p.Mas(Fundir(.05f, Cilindro(V(0, -.01f, 0), V(0, .1f, 0), .163f, .145f, .025f), Elipse(V(.2f, .07f, 0), V(.075f, .07f, .068f)).Doble()).Relieve(.008f, q => .005f * MathF.Sin(q.X * 130) * MathF.Sin(q.Y * 130 + q.Z * 130)), n, .0075f, null, .003f);
        p.Mas(Elipse(V(0, .1f, 0), V(.12f, .025f, .12f)), new Mat("#2A2630", .3f, 0, Patron.Tela), .009f); p.Mas(Bola(V(0, .126f, 0), .018f), n, .006f); return m;
    }
    [Escultura] static Modelo Peineta()
    {
        var m = M("hat7", out var p); Mat c = new Mat("#7A3E1C", .8f);
        Forma pe = Silueta(.02f, .005f, true, (-.09f, -.01f), (-.15f, .08f), (-.21f, .19f), (-.15f, .26f), (0, .285f), (.15f, .26f), (.21f, .19f), (.15f, .08f), (.09f, -.01f));
        foreach (float x in new[] { -.12f, -.04f, .04f, .12f }) pe = pe.Menos(Capsula(V(x, .19f, -.1f), V(x, .19f, .1f), .024f)); foreach (float x in new[] { -.07f, 0f, .07f }) pe = pe.Menos(Capsula(V(x, .115f, -.1f), V(x, .115f, .1f), .02f)); for (int i = -3; i <= 3; i++) pe = pe.Menos(Capsula(V(i * .045f, .25f - Math.Abs(i) * .008f, -.1f), V(i * .045f, .25f - Math.Abs(i) * .008f, .1f), .009f));
        p.Mas(pe.Girar(-8, 0, 0).Mover(0, .02f, -.08f), c, .007f, q => Color.Mezcla("#8E4A20", "#3E1C0C", .5f + .5f * MathF.Sin(q.X * 40 + q.Y * 55)));
        p.Mas(Elipse(V(0, -.0f, -.02f), V(.16f, .07f, .165f)).Recortar(V(0, -.03f, 0), V(0, -1, 0)).Recortar(V(0, 0, .09f), V(0, 0, 1)).Ruido(.004f, 20f), new Mat("#1A171C", .15f, 0, Patron.Tela), .009f);
        for (int i = 0; i < 7; i++) p.Mas(Elipse(V(0, 0, 0), V(.024f, .015f, .02f)).Girar(i * 40, i * 51, 0).Mover(.13f + .017f * MathF.Cos(i * .9f), .045f + .014f * MathF.Sin(i * 1.7f), .07f + .017f * MathF.Sin(i * .9f)), Mat.Mate(i % 2 == 0 ? "#D81626" : "#F0303E"), .005f); return m;
    }
    [Escultura] static Modelo Flotador()
    {
        var m = M("hat8", out var p); p.Mas(Aro(V(0, .05f, 0), V(0, 1, 0), .195f, .06f), Mat.Plastico("#FF6FA8"), .008f, q => MathF.Sin(MathF.Atan2(q.Z, q.X) * 4) > 0 ? "#FF6FA8" : "#FFF6F8");
        p.Mas(Fundir(.02f, Elipse(V(0, .115f, .19f), V(.035f, .05f, .035f)), Bola(V(0, .17f, .205f), .042f)), Mat.Plastico("#FFD83A"), .006f); p.Mas(Elipse(V(0, .165f, .252f), V(.022f, .009f, .022f)), Mat.Plastico("#FF8A1A"), .005f);
        foreach (int l in new[] { -1, 1 }) p.Mas(Bola(V(l * .02f, .182f, .24f), .007f), Mat.Plastico("#141414"), .003f); return m;
    }
    [Escultura] static Modelo Corona()
    {
        var m = M("hat9", out var p); Mat o = Mat.Metalico("#F6C03A", .85f);
        Forma an = new Forma(q => { float r = MathF.Sqrt(q.X * q.X + q.Z * q.Z), a = MathF.Atan2(q.Z, q.X); float al = .075f + .075f * MathF.Pow(MathF.Abs(MathF.Cos(a * 4)), 1.6f); return MathF.Max(MathF.Abs(r - .168f - q.Y * .12f) - .008f, MathF.Max(-q.Y, q.Y - al)) * .5f; }, V(-.21f, 0, -.21f), V(.21f, .16f, .21f));
        p.Mas(an, o, .0065f, null, .0015f); p.Mas(Aro(V(0, .01f, 0), V(0, 1, 0), .17f, .015f), o, .007f); p.Mas(Elipse(V(0, .05f, 0), V(.155f, .085f, .155f)).Ruido(.006f, 16f), Mat.Tela("#8E1428"), .01f);
        for (int i = 0; i < 8; i++) { float a = i * MathF.PI / 4; V3 d = V(MathF.Cos(a), 0, MathF.Sin(a)); p.Mas(Bola(d * .188f + V(0, .162f, 0), .015f), o, .005f); p.Mas(Elipse(d * .182f + V(0, .055f, 0), V(.015f, .02f, .015f)), Mat.Brilla(i % 2 == 0 ? "#E8283E" : "#3A8CFF"), .005f); }
        return m;
    }
}
