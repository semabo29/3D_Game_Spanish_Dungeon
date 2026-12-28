using static Forma;

// Ropa que comparten los personajes
static class Ropa
{
    // Trozo de tela pegado al cuerpo por delante (lado = 1) o por detrás (-1), con la forma del dibujo (x, y)
    public static Forma Parche(Forma cuerpo, float sale, float lado, params (float x, float y)[] dibujo)
        => cuerpo.Inflar(sale).Menos(cuerpo.Inflar(-.01f), .001f).Corte(Silueta(1f, .003f, false, dibujo).Mover(0, 0, .52f * lado), .006f);
    public static (float, float)[] Espejo(params (float x, float y)[] d) => d.Select(q => (-q.x, q.y)).Reverse().ToArray();

    // Chaqueta abierta sobre la camisa: hueco en V, faldón y solapas
    public static void Chaqueta(Humano h, Mat tela, Mat solapa, float fondo, float abre, float largo, (float x, float y)[] v, (float x, float y)[] sol)
    {
        float s = h.S; var t = h["Tronco"];
        Forma fal = Cilindro(V(0, largo, -.004f) * s, V(0, .92f, .008f) * s, (.2f + .02f * h.Barriga) * s, (.19f + .02f * h.Barriga) * s, .03f).Escalar(1, 1, .84f);
        Forma fuera = Fundir(.08f * s, h.FormaTorso.Inflar(.028f * s), fal).Ruido(.004f, 9f, 1.2f, .7f, 1.2f);
        Forma ch = fuera.Menos(h.FormaTorso.Inflar(.003f), .003f).Menos(Cilindro(V(0, largo - .1f, 0) * s, V(0, .78f, .004f) * s, .165f * s, .16f * s, .02f).Escalar(1, 1, .82f), .008f)
            .Menos(Silueta(1f, .003f, false, v.Select(q => (q.x * s, q.y * s)).ToArray()).Mover(0, 0, .52f), .008f);
        t.Mas(ch, tela, .011f, null, .003f);
        var a = sol.Select(q => (q.x * s, q.y * s)).ToArray();
        t.Mas(Parche(fuera, .012f * s, 1, a), solapa, .008f); t.Mas(Parche(fuera, .012f * s, 1, Espejo(a)), solapa, .008f);
        // Vuelta del cuello por detrás
        t.Mas(Tubo((V(-.085f, 1.27f, .05f) * s, .02f * s), (V(-.08f, 1.3f, -.04f) * s, .03f * s), (V(0, 1.31f, -.08f) * s, .032f * s), (V(.08f, 1.3f, -.04f) * s, .03f * s), (V(.085f, 1.27f, .05f) * s, .02f * s)), solapa, .009f);
    }
    public static void Zapatillas(Humano h, Color c, Color raya)
    {
        foreach (string L in new[] { "I", "D" })
        {
            float s = h.S, x = (L == "I" ? -1 : 1) * h.XCadera * 1.1f; var e = h["Espinilla" + L];
            e.Mas(Fundir(.03f, Elipse(V(x, .024f * s, .11f * s), V(.066f, .034f, .108f) * s), Elipse(V(x, .024f * s, -.022f * s), V(.06f, .034f, .076f) * s)).Recortar(V(0, .042f * s, 0), V(0, 1, 0)).Recortar(V(0, .002f, 0), V(0, -1, 0)), Mat.Mate("#F2F0EA"), .008f);
            for (int i = 0; i < 3; i++) e.Mas(Capsula(V(x - .028f * s, (.098f - i * .011f) * s, (.075f + i * .024f) * s), V(x + .028f * s, (.098f - i * .011f) * s, (.075f + i * .024f) * s), .0055f * s), Mat.Mate(raya), .004f);
        }
    }
    // Raya vertical en mangas y perneras de chándal
    public static void RayasChandal(Humano h, Color c)
    {
        float s = h.S;
        foreach (int l in new[] { -1, 1 })
        {
            string L = l < 0 ? "I" : "D"; V3 ho = V(l * h.XHombro, h.YHombro - .02f * s, 0), co = l < 0 ? h.CodoI : h.CodoD, ma = l < 0 ? h.ManoI : h.ManoD; float ra = (.066f + .022f * h.Musculo) * s;
            V3 f = V(l, .15f, 0);
            foreach (float z in new[] { -.014f, .014f })
            {
                h["Brazo" + L].Mas(Capsula(ho + f * ra * .98f + V(0, 0, z), co + f * ra * .84f + V(0, 0, z), .009f * s), Mat.Tela(c), .007f);
                h["Antebrazo" + L].Mas(Capsula(co + f * ra * .84f + V(0, 0, z), V3.Lerp(co, ma, .85f) + f * ra * .64f + V(0, 0, z), .009f * s), Mat.Tela(c), .007f);
                V3 ca = V(l * h.XCadera, h.YCadera - .05f * s, .004f), ro = V(l * h.XCadera * 1.06f, h.YRodilla, .012f * s), to = V(l * h.XCadera * 1.1f, .12f * s, -.008f * s);
                h["Pierna" + L].Mas(Capsula(ca + V(l * .086f * s, 0, z), ro + V(l * .062f * s, 0, z), .009f * s), Mat.Tela(c), .007f);
                h["Espinilla" + L].Mas(Capsula(ro + V(l * .066f * s, 0, z), to + V(l * .062f * s, 0, z), .009f * s), Mat.Tela(c), .007f);
            }
        }
    }
    public static Func<V3, Color> Barba(Humano h, Color piel, Color barba, float fuerza) => p =>
    {
        V3 q = (p - h.Cab) / h.R; float b = Math.Clamp((-.32f - q.Y) * 5f, 0, 1) * Math.Clamp((q.Z + .15f) * 5f, 0, 1);
        float me = MathF.Exp(-((MathF.Abs(q.X) - .5f) * (MathF.Abs(q.X) - .5f) * 14 + (q.Y + .2f) * (q.Y + .2f) * 14)) * (q.Z > .2f ? 1 : 0), na = MathF.Exp(-(q.X * q.X * 24 + (q.Y + .24f) * (q.Y + .24f) * 22)) * (q.Z > .8f ? 1 : 0);
        return Color.Mezcla(Color.Mezcla(piel, "#C8503C", me * .22f + na * .25f), barba, b * fuerza);
    };
    // Casco de pelo recortado por la cara
    public static Forma Melena(Humano h, float grosor, float frente, float nuca)
        => Elipse(h.EnCabeza(0, .13f, -.09f), V(.9f + grosor, .99f + grosor, .99f + grosor) * h.R)
           .Menos(Elipse(h.EnCabeza(0, -.42f + frente, .86f), V(.78f, .92f, .82f) * h.R), .03f * h.R)
           .Menos(Elipse(h.EnCabeza(0, -.75f, .25f), V(1.3f, .72f, .62f) * h.R), .03f * h.R).Recortar(h.EnCabeza(0, nuca, 0), V(0, -1, .25f), .01f);
}
