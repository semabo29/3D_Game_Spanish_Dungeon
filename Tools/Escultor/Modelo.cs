using System.Globalization;

// Detalle fino que dibuja el sombreador del juego sobre la superficie
public enum Patron { Liso = 0, Tela = 1, Piel = 2, Pelo = 3, Piedra = 4, Madera = 5, Ventana = 6, Cuero = 7 }

public readonly record struct Color(float R, float G, float B)
{
    public static Color Hex(string h) { h = h.TrimStart('#'); int v = int.Parse(h, NumberStyles.HexNumber); return new((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); }
    public static implicit operator Color(string h) => Hex(h);
    public static Color Mezcla(Color a, Color b, float t) { t = Math.Clamp(t, 0f, 1f); return new(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t); }
    public Color Por(float k) => new(Math.Clamp(R * k, 0, 1), Math.Clamp(G * k, 0, 1), Math.Clamp(B * k, 0, 1));
}

// Material: color, brillo (0 mate - 1 espejo), metal (0-1), patrón y si emite luz
public readonly record struct Mat(Color C, float Brillo = 0.2f, float Metal = 0f, Patron P = Patron.Liso, bool Luz = false)
{
    public static Mat Piel(Color c) => new(c, 0.38f, 0f, Patron.Piel);
    public static Mat Tela(Color c) => new(c, 0.08f, 0f, Patron.Tela);
    public static Mat Cuero(Color c) => new(c, 0.45f, 0f, Patron.Cuero);
    public static Mat Pelo(Color c) => new(c, 0.3f, 0f, Patron.Pelo);
    public static Mat Plastico(Color c) => new(c, 0.6f);
    public static Mat Mate(Color c) => new(c, 0.05f);
    public static Mat Metalico(Color c, float brillo = 0.7f) => new(c, brillo, 1f);
    public static Mat Piedra(Color c) => new(c, 0.1f, 0f, Patron.Piedra);
    public static Mat Madera(Color c) => new(c, 0.2f, 0f, Patron.Madera);
    public static Mat Brilla(Color c) => new(c, 0f, 0f, Patron.Liso, true);
    // Cristal de edificio: de noche el juego enciende algunos solo (una capa por ventana, para que cada una vaya por su cuenta)
    public static Mat Ventana(Color c) => new(c, 0.8f, 0f, Patron.Ventana);
}

public sealed class Capa { public Forma F; public Mat M; public float Res, Tol; public Func<V3, Color> Pinta; }

// Trozo articulado: gira alrededor de su pivote (en coordenadas del modelo en reposo)
public sealed class Pieza
{
    public string Nombre, Padre; public V3 Pivote; public readonly List<Capa> Capas = new();
    // res = tamaño del detalle (0.012 cuerpo, 0.005 ojos y dedos; 0 = automático). pinta = color según el punto
    public Pieza Mas(Forma f, Mat m, float res = 0f, Func<V3, Color> pinta = null, float tol = 0f) { Capas.Add(new Capa { F = f, M = m, Res = res, Pinta = pinta, Tol = tol }); return this; }
}

public sealed class Modelo
{
    public string Nombre; public readonly List<Pieza> Piezas = new();
    // Error máximo al simplificar la malla: súbelo en lo que se ve de lejos (0.004-0.01) para ahorrar triángulos
    public float Tolerancia = 0.002f;
    // Radio de la sombra de contacto que se hornea en los rincones
    public float RadioSombra = 0.18f;
    public Modelo(string nombre) { Nombre = nombre; }
    public Pieza Pieza(string nombre, V3 pivote = default, string padre = "") { var p = new Pieza { Nombre = nombre, Pivote = pivote, Padre = padre }; Piezas.Add(p); return p; }
}

// Marca los métodos que devuelven un Modelo (sin argumentos) o una lista de modelos
[AttributeUsage(AttributeTargets.Method)] public sealed class EsculturaAttribute : Attribute { }
