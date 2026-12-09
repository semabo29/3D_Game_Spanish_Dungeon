using UnityEngine;

// Modelos voxel de los ambientes nuevos de La Vuelta: Pirineos, Tabernas y Madrid
public static class ZoneModels
{
    private static Color C(string h) => VoxelLib.Hex(h);
    private static Color G(string h) => VoxelModel.Glow(VoxelLib.Hex(h));

    // Montaña con la cima nevada
    public static Mesh Mountain(int variant) => VoxelLib.Cached("zm_mountain" + variant, () =>
    {
        System.Random rng = new System.Random(variant * 13 + 5);
        VoxelModel v = new VoxelModel { jitter = 0.07f };
        int w = 34 + rng.Next(26);
        int h = 18 + rng.Next(14);
        Color rock = C(variant % 2 == 0 ? "#6E7C8E" : "#7D8A99"), rock2 = C("#5B6878"), snow = C("#F4FAFF");
        for (int x = 0; x < w; x++)
        {
            float t = Mathf.Abs((x - w / 2f) / (w / 2f));
            int hh = Mathf.RoundToInt(h * (1f - t) + (float)rng.NextDouble() * 1.5f);
            for (int y = 0; y <= hh; y++)
            {
                bool cap = y > hh - 3 - (int)(h * 0.25f * (1f - t)) && y > h * 0.45f;
                v.Box(x, y, 0, x, y, 4, cap ? snow : ((x + y) % 7 == 0 ? rock2 : rock));
            }
        }
        return v.ToMesh(0.16f);
    });

    public static Mesh Pine(int variant) => VoxelLib.Cached("zm_pine" + variant, () =>
    {
        System.Random rng = new System.Random(variant * 7 + 3);
        VoxelModel v = new VoxelModel();
        Color trunk = C("#5C3B22"), green = C(rng.Next(2) == 0 ? "#2F6B3A" : "#3A7A44"), snow = C("#F4FAFF");
        v.Box(2, 0, 2, 2, 2, 2, trunk);
        int layers = 3 + rng.Next(2);
        for (int i = 0; i < layers; i++)
        {
            int y = 2 + i * 3;
            float r = 3.2f - i * 0.7f;
            v.Cone(2, y, 2, r, 3, green);
            v.Set(2, y + 2, 2 + Mathf.RoundToInt(r) - 1, snow);
            v.Set(2 + Mathf.RoundToInt(r) - 1, y + 1, 2, snow);
        }
        v.Set(2, 2 + layers * 3, 2, snow);
        return v.ToMesh(0.12f);
    });

    public static Mesh Chalet(int variant) => VoxelLib.Cached("zm_chalet" + variant, () =>
    {
        VoxelModel v = new VoxelModel();
        Color wood = C("#7A4E2C"), wood2 = C("#8E5E36"), stone = C("#9A968E"), snow = C("#F4FAFF"), win = G("#FFD27A");
        v.Box(0, 0, 0, 12, 2, 8, stone);
        for (int y = 3; y < 9; y++) v.Box(0, y, 0, 12, y, 8, y % 2 == 0 ? wood : wood2);
        for (int y = 0; y < 6; y++) v.Box(-1 + y, 9 + y, -1, 13 - y, 9 + y, 9, snow);
        v.Box(3, 4, -1, 4, 6, -1, win).Box(8, 4, -1, 9, 6, -1, win);
        v.Box(5, 0, -1, 7, 3, -1, C("#3A2414"));
        v.Box(10, 12, 3, 11, 16, 4, stone);
        return v.ToMesh(0.12f);
    });

    public static Mesh Cactus(int variant) => VoxelLib.Cached("zm_cactus" + variant, () =>
    {
        System.Random rng = new System.Random(variant * 17 + 1);
        VoxelModel v = new VoxelModel();
        Color g = C("#3E8E3B"), g2 = C("#2F7A30"), flower = C("#FF5FA2");
        int h = 8 + rng.Next(5);
        v.Box(2, 0, 2, 3, h, 3, g);
        int a = 3 + rng.Next(3);
        v.Box(0, a, 2, 1, a, 3, g2).Box(0, a, 2, 0, a + 3, 3, g2);
        int b = 4 + rng.Next(3);
        v.Box(4, b, 2, 5, b, 3, g2).Box(5, b, 2, 5, b + 2, 3, g2);
        if (rng.Next(2) == 0) v.Set(2, h + 1, 2, flower);
        return v.ToMesh(0.12f);
    });

    // Meseta de roca roja (como en las películas del Oeste)
    public static Mesh Mesa(int variant) => VoxelLib.Cached("zm_mesa" + variant, () =>
    {
        System.Random rng = new System.Random(variant * 29 + 6);
        VoxelModel v = new VoxelModel { jitter = 0.07f };
        int w = 20 + rng.Next(20);
        int h = 8 + rng.Next(8);
        Color[] layers = { C("#B5552F"), C("#C8643C"), C("#D98A4E"), C("#A8482A") };
        for (int x = 0; x < w; x++)
        {
            int edge = Mathf.Min(x, w - 1 - x);
            int hh = edge < 3 ? h - (3 - edge) * 3 : h;
            for (int y = 0; y <= hh; y++) v.Box(x, y, 0, x, y, 4, layers[(y / 2) % layers.Length]);
        }
        return v.ToMesh(0.16f);
    });

    public static Mesh Saloon(int variant) => VoxelLib.Cached("zm_saloon" + variant, () =>
    {
        VoxelModel v = new VoxelModel();
        Color wood = C(variant % 2 == 0 ? "#9A6A3C" : "#8A5A2B"), dark = C("#5A3A1A"), sign = C("#F2D9A0");
        v.Box(0, 0, 0, 14, 10, 8, wood);
        v.Box(0, 11, 0, 14, 14, 0, wood);
        v.Box(2, 11, -1, 12, 13, -1, sign);
        v.Text(variant % 2 == 0 ? "BAR" : "SALOON", 3, 11, -2, 1, dark);
        v.Box(5, 0, -1, 8, 5, -1, dark);
        v.Box(0, 6, -3, 14, 6, -1, dark);
        v.Box(0, 0, -3, 0, 5, -3, dark).Box(14, 0, -3, 14, 5, -3, dark);
        v.Box(2, 7, -1, 3, 9, -1, C("#2A3040")).Box(11, 7, -1, 12, 9, -1, C("#2A3040"));
        return v.ToMesh(0.12f);
    });

    // Edificio de la Gran Vía con cúpula y letrero luminoso
    public static Mesh GranViaBuilding(int variant, bool night) => VoxelLib.Cached("zm_granvia" + variant + night, () =>
    {
        System.Random rng = new System.Random(variant * 41 + 2);
        VoxelModel v = new VoxelModel();
        Color wall = C(rng.Next(3) == 0 ? "#E8DCC8" : rng.Next(2) == 0 ? "#D9C6A5" : "#C9B8A0");
        Color win = night ? G("#FFE29A") : C("#4A5A70"), roof = C("#4A4A52"), gold = C("#C9A227");
        int w = 10 + rng.Next(4), h = 22 + rng.Next(10);
        v.Box(0, 0, 0, w, h, 6, wall);
        for (int y = 3; y < h - 1; y += 3)
            for (int x = 1; x < w; x += 2) v.Set(x, y, -1, win).Set(x, y + 1, -1, win);
        if (variant % 3 == 0)
        {
            v.CylinderY(w / 2f, h + 1, 3, 3.5f, 4, roof);
            v.Cone(w / 2f, h + 5, 3, 3f, 3, roof);
            v.Set(Mathf.RoundToInt(w / 2f), h + 8, 3, gold);
        }
        else v.Box(0, h + 1, 0, w, h + 1, 6, roof);
        if (variant % 2 == 1) v.Box(1, h - 6, -2, w - 1, h - 4, -2, night ? G("#FF4F6D") : C("#E3122B"));
        return v.ToMesh(0.12f);
    });

    public static Mesh OsoMadrono() => VoxelLib.Cached("zm_oso", () =>
    {
        VoxelModel v = new VoxelModel();
        Color bronze = C("#6B4A2B"), tree = C("#2F6B3A"), fruit = C("#E3122B"), stone = C("#B8B2A6");
        v.Box(0, 0, 0, 10, 3, 6, stone);
        v.Box(6, 4, 2, 7, 18, 3, bronze);
        v.Sphere(6.5f, 20, 2.5f, 4.5f, tree);
        v.Set(4, 21, 0, fruit).Set(8, 19, 0, fruit).Set(6, 23, 1, fruit).Set(9, 22, 2, fruit);
        // Oso de pie
        v.Box(2, 4, 2, 5, 10, 4, bronze);
        v.Box(2, 11, 2, 5, 13, 4, bronze);
        v.Set(2, 14, 3, bronze).Set(5, 14, 3, bronze);
        v.Box(5, 9, 3, 6, 10, 3, bronze);
        return v.ToMesh(0.12f);
    });
}
