using static Forma;

// Avisos sobre la cabeza de los enemigos (se ven de cara, centrados en el origen)
static class Efectos
{
    [Escultura] static Modelo Alerta()
    {
        var m = new Modelo("alerta"); var p = m.Pieza("Todo"); Forma f = Union(Capsula(V(0, .2f, 0), V(0, -.02f, 0), .062f, .036f), Bola(V(0, -.165f, 0), .05f));
        p.Mas(f.Escalar(1, 1, .6f), Mat.Brilla("#FF3A2E"), .012f); p.Mas(f.Inflar(.022f).Escalar(1, 1, .3f).Mover(0, 0, 0), Mat.Brilla("#FFF4E6"), .012f); return m;
    }
    [Escultura] static Modelo Duda()
    {
        var m = new Modelo("duda"); var p = m.Pieza("Todo"); Forma f = Union(Tubo((V(-.095f, .13f, 0), .034f), (V(-.05f, .205f, 0), .038f), (V(.045f, .205f, 0), .04f), (V(.085f, .12f, 0), .04f), (V(.02f, .04f, 0), .038f), (V(0, -.05f, 0), .034f)), Bola(V(0, -.165f, 0), .046f));
        p.Mas(f.Escalar(1, 1, .6f), Mat.Brilla("#FFC83A"), .01f); p.Mas(f.Inflar(.022f).Escalar(1, 1, .3f), Mat.Brilla("#4A2E12"), .01f); return m;
    }
}
