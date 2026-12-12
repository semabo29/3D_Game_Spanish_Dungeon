using UnityEngine;
using System.Collections.Generic;

// "La Vuelta a España": el modo principal. Seis zonas de España, cada una con sus niveles,
// su ambiente, su música y su jefe. Cada nivel da de 1 a 3 estrellas según lo rápido que lo
// superes; los récords y las estrellas se guardan.
public static class Campaign
{
    public enum BossKind { None, Morlaco, Gaviota, Gigante, Basajaun, Sheriff, Pedro }

    public class Level
    {
        public string name;
        public string tagline;
        public string map;       // "SalaN" (mapas de la escena) o "Niveles/xxx" (Resources)
        public int theme;        // ambiente: 1-10 salas clásicas, 11 Pirineos, 12 Tabernas, 13 Madrid
        public BossKind boss;
        public float par3;       // segundos para 3 estrellas
        public float par2;       // segundos para 2 estrellas
        public bool crumble = true;
        public bool IsBoss => boss != BossKind.None;
    }

    public class World
    {
        public string name;
        public string region;
        public string blurb;
        public Color color;
        public Color color2;
        public Level[] levels;   // el último es el del jefe
    }

    public static readonly World[] Worlds =
    {
        new World
        {
            name = "Fiestas de España", region = "Pamplona · Sevilla", color = Hex("#E3122B"), color2 = Hex("#FFFFFF"),
            blurb = "Encierros, farolillos y pañuelos rojos. Calentamiento castizo.",
            levels = new[]
            {
                L("San Fermín", "Corre, que vienen los toros", "Sala1", 1, 11, 19, false),
                L("Calle Estafeta", "Ochocientos metros de adrenalina", "Niveles/Estafeta", 1, 14, 19),
                L("La Plaza de Toros", "Ni capote ni muleta: tú y tus puños", "Sala2", 2, 9, 12),
                L("La Feria de Abril", "Rebujito, farolillos y sevillanas", "Sala8", 8, 17, 22),
                B("El Morlaco", "Seiscientos kilos de mala leche", "Niveles/JefeMorlaco", 2, BossKind.Morlaco, 25, 45),
            }
        },
        new World
        {
            name = "Costa de Cemento", region = "Mediterráneo", color = Hex("#1E8FEA"), color2 = Hex("#F2D9A0"),
            blurb = "Sombrillas, chiringuitos y guiris en su punto. Agua, arena y ladrillo.",
            levels = new[]
            {
                L("Las Ramblas", "Vigila la cartera... y el móvil", "Sala3", 3, 10, 14),
                L("Benidorm", "Rascacielos, chanclas y calcetines", "Sala4", 4, 11, 15),
                L("Magaluf", "Lo que pasa en Magaluf, se queda en Magaluf", "Sala7", 7, 11, 15),
                L("Lloret de Mar", "Sangría tibia y guiris a la plancha", "Sala9", 9, 19, 26),
                B("La Gaviota Reina", "Te roba el bocata desde el cielo", "Niveles/JefeGaviota", 4, BossKind.Gaviota, 28, 50),
            }
        },
        new World
        {
            name = "La Mancha", region = "Castilla-La Mancha", color = Hex("#E2C066"), color2 = Hex("#7A4E2C"),
            blurb = "Molinos, carreteras rectas y un sol que no perdona.",
            levels = new[]
            {
                L("Campos de La Mancha", "Esos no son gigantes, son molinos", "Sala5", 5, 10, 14),
                L("La A-7", "Radar a 300 metros. Sonría", "Sala6", 6, 14, 18),
                L("Campo de Criptana", "Aspas, flechas y queso curado", "Niveles/Criptana", 5, 14, 19),
                B("El Gigante de las Aspas", "Don Quijote tenía razón", "Niveles/JefeGigante", 5, BossKind.Gigante, 35, 60),
            }
        },
        new World
        {
            name = "Pirineos Nevados", region = "Aragón · Navarra · Cataluña", color = Hex("#BFE3FF"), color2 = Hex("#2E5E8E"),
            blurb = "Allá arriba, entre las nubes. Nieve, abismos y leyendas.",
            levels = new[]
            {
                L("Valle de Arán", "Abrígate, que refresca", "Niveles/Aran", 11, 13, 18),
                L("Puerto de Montaña", "Cadenas obligatorias", "Niveles/Puerto", 11, 14, 19),
                L("Pico Aneto", "3.404 metros de malas ideas", "Niveles/Aneto", 11, 14, 19),
                B("El Basajaun", "El señor del bosque no quiere turistas", "Niveles/JefeBasajaun", 11, BossKind.Basajaun, 32, 55),
            }
        },
        new World
        {
            name = "Desierto de Tabernas", region = "Almería", color = Hex("#E8813A"), color2 = Hex("#6B2E12"),
            blurb = "Cincuenta grados a la sombra (y no hay sombra). El infierno andaluz.",
            levels = new[]
            {
                L("Poblado del Oeste", "Aquí se rodaban los wésterns", "Niveles/Poblado", 12, 13, 18),
                L("Rambla Seca", "Ni una gota desde 1987", "Niveles/Rambla", 12, 13, 18),
                L("Mar de Plástico", "Tomates de invernadero hasta el horizonte", "Niveles/Plastico", 12, 14, 19),
                B("El Sheriff de Tabernas", "Desenfunda más rápido que Hacienda", "Niveles/JefeSheriff", 12, BossKind.Sheriff, 32, 55),
            }
        },
        new World
        {
            name = "Madrid", region = "Kilómetro cero", color = Hex("#B8402A"), color2 = Hex("#FFC400"),
            blurb = "Atascos, terrazas y el último debate. Todo acaba aquí.",
            levels = new[]
            {
                L("La Gran Vía", "Obras desde tiempos inmemoriales", "Niveles/GranVia", 13, 15, 20),
                L("Carrera de San Jerónimo", "Prohibido el paso sin acreditación", "Niveles/SanJeronimo", 13, 16, 21),
                B("Pedro, el Presidente", "Se abre la sesión. Último debate", "Sala10", 10, BossKind.Pedro, 40, 75),
            }
        },
    };

    private static Level L(string name, string tag, string map, int theme, float p3, float p2, bool crumble = true)
        => new Level { name = name, tagline = tag, map = map, theme = theme, par3 = p3, par2 = p2, crumble = crumble };
    private static Level B(string name, string tag, string map, int theme, BossKind boss, float p3, float p2)
        => new Level { name = name, tagline = tag, map = map, theme = theme, boss = boss, par3 = p3, par2 = p2, crumble = false };

    private static Color Hex(string h) => VoxelLib.Hex(h);

    // ---------- Partida en curso ----------

    public static bool Active;        // true: jugando un nivel de la Vuelta; false: ruta clásica
    public static int WorldIndex;
    public static int LevelIndex;
    public static bool ReturnToMap;   // al volver al menú, abrir directamente el mapa

    public static World CurrentWorld => Worlds[Mathf.Clamp(WorldIndex, 0, Worlds.Length - 1)];
    public static Level Current => CurrentWorld.levels[Mathf.Clamp(LevelIndex, 0, CurrentWorld.levels.Length - 1)];
    public static string Code(int w, int l) => (w + 1) + "-" + (Worlds[w].levels[l].IsBoss ? "J" : (l + 1).ToString());
    public static string CurrentCode => Code(WorldIndex, LevelIndex);

    public static void Start(int world, int level)
    {
        Active = true;
        WorldIndex = world;
        LevelIndex = level;
        ReturnToMap = true;
    }

    public static void StartClassic()
    {
        Active = false;
        ReturnToMap = false;
    }

    // Siguiente nivel desbloqueado tras el actual (o -1,-1 si era el último)
    public static bool Next(out int w, out int l)
    {
        w = WorldIndex; l = LevelIndex + 1;
        if (l >= Worlds[w].levels.Length) { w++; l = 0; }
        if (w >= Worlds.Length) { w = -1; l = -1; return false; }
        return IsUnlocked(w, l);
    }

    // ---------- Progreso guardado ----------

    private static string Key(int w, int l) => "SD_LV_" + w + "_" + l;

    public static int Stars(int w, int l) => PlayerPrefs.GetInt(Key(w, l) + "_stars", 0);
    public static float BestTime(int w, int l) => PlayerPrefs.GetFloat(Key(w, l) + "_time", 0f);
    public static bool Completed(int w, int l) => Stars(w, l) > 0;

    public static int StarsFor(Level lv, float time) => time <= lv.par3 ? 3 : time <= lv.par2 ? 2 : 1;

    // Guarda el resultado; devuelve true si es nuevo récord de tiempo
    public static bool Save(int w, int l, float time, int stars)
    {
        float best = BestTime(w, l);
        bool record = best <= 0f || time < best;
        if (record) PlayerPrefs.SetFloat(Key(w, l) + "_time", time);
        if (stars > Stars(w, l)) PlayerPrefs.SetInt(Key(w, l) + "_stars", stars);
        PlayerPrefs.Save();
        return record;
    }

    public static bool IsWorldUnlocked(int w)
    {
        if (MapGenerator.DevMode) return true;
        if (w <= 0) return true;
        World prev = Worlds[w - 1];
        return Completed(w - 1, prev.levels.Length - 1);
    }

    public static bool IsUnlocked(int w, int l)
    {
        if (w < 0 || w >= Worlds.Length || l < 0 || l >= Worlds[w].levels.Length) return false;
        if (!IsWorldUnlocked(w)) return false;
        if (MapGenerator.DevMode || l == 0) return true;
        // El jefe pide haber superado todos los niveles de la zona
        if (Worlds[w].levels[l].IsBoss)
        {
            for (int i = 0; i < l; i++) if (!Completed(w, i)) return false;
            return true;
        }
        return Completed(w, l - 1);
    }

    // Medalla Induráin: un tiempo secreto aún más exigente que las 3 estrellas (se revela al sacarlas)
    public static float IndurainTime(Level lv) => Mathf.Max(1f, Mathf.Round(lv.par3 * 0.8f * 2f) / 2f);
    public static bool HasIndurain(int w, int l) => PlayerPrefs.GetInt(Key(w, l) + "_indurain", 0) == 1;
    public static void SaveIndurain(int w, int l) { PlayerPrefs.SetInt(Key(w, l) + "_indurain", 1); PlayerPrefs.Save(); }

    // Jamones de bellota escondidos (uno por nivel normal)
    public static bool HasJamon(int w, int l) => PlayerPrefs.GetInt(Key(w, l) + "_jamon", 0) == 1;
    public static void SaveJamon(int w, int l) { PlayerPrefs.SetInt(Key(w, l) + "_jamon", 1); PlayerPrefs.Save(); }

    public static int WorldJamones(int w)
    {
        int n = 0;
        for (int l = 0; l < Worlds[w].levels.Length; l++) if (HasJamon(w, l)) n++;
        return n;
    }

    public static int WorldJamonSlots(int w)
    {
        int n = 0;
        foreach (Level lv in Worlds[w].levels) if (!lv.IsBoss) n++;
        return n;
    }

    public static int TotalJamones()
    {
        int n = 0;
        for (int w = 0; w < Worlds.Length; w++) n += WorldJamones(w);
        return n;
    }

    public static int MaxJamones()
    {
        int n = 0;
        for (int w = 0; w < Worlds.Length; w++) n += WorldJamonSlots(w);
        return n;
    }

    public static int WorldStars(int w)
    {
        int s = 0;
        for (int l = 0; l < Worlds[w].levels.Length; l++) s += Stars(w, l);
        return s;
    }

    public static int TotalStars()
    {
        int s = 0;
        for (int w = 0; w < Worlds.Length; w++) s += WorldStars(w);
        return s;
    }

    public static int MaxStars()
    {
        int s = 0;
        foreach (World w in Worlds) s += w.levels.Length * 3;
        return s;
    }

    public static string FormatTime(float t)
    {
        if (t <= 0f) return "--:--";
        int m = Mathf.FloorToInt(t / 60f);
        float s = t - m * 60f;
        return m + ":" + s.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
