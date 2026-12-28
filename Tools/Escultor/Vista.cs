using System.Buffers.Binary; using System.IO.Compression; using System.Numerics;

// Foto del modelo sin abrir Unity: vista de juego, de frente, de lado y de espaldas; y una fila con pose de andar si está articulado
public static class Vista
{
    const int L = 420, S = 2;
    public static void Foto(string ruta, List<(Pieza p, Malla m)> ms, float gradosJuego = 45f)
    {
        bool rig = ms.Any(m => m.p.Nombre.StartsWith("Pierna") || m.p.Nombre.StartsWith("Pata"));
        V3 mn = new(1e9f), mx = new(-1e9f); foreach (var (_, m) in ms) foreach (V3 v in m.P) { mn = V3.Min(mn, v); mx = V3.Max(mx, v); }
        V3 c = (mn + mx) * 0.5f; float r = 0f; foreach (var (_, m) in ms) foreach (V3 v in m.P) r = Math.Max(r, (v - c).Length()); r *= 1.04f;
        var vistas = new (float yaw, float pitch, bool pose, float zoom, V3 cen)[] { (180 + 40, 35, false, 1, c), (180, 6, false, 1, c), (270, 6, false, 1, c), (0, 12, false, 1, c) }.ToList();
        if (rig) { V3 cab = c; float rc = r * 0.35f; foreach (var (p, m) in ms) if (p.Nombre == "Cabeza" && m.P.Count > 0) { V3 a = m.P.Aggregate(V3.Min), b = m.P.Aggregate(V3.Max); cab = (a + b) * 0.5f; rc = (b - a).Length() * 0.55f; } vistas.Add((180 + 40, 35, true, 1, c)); vistas.Add((270, 6, true, 1, c)); vistas.Add((180 + 25, 8, false, r / rc, cab)); vistas.Add((270, 8, false, r / rc, cab)); }
        int filas = (vistas.Count + 3) / 4; byte[] img = new byte[L * 4 * L * filas * 3];
        Parallel.For(0, vistas.Count, i => Pintar(img, L * 4, (i % 4) * L, (i / 4) * L, ms, vistas[i].cen, r / vistas[i].zoom, vistas[i].yaw, vistas[i].pitch, vistas[i].pose));
        Png(ruta, img, L * 4, L * filas);
    }

    static float Angulo(string n) => n switch { "PiernaI" or "PataDI" or "PataTD" => -28, "PiernaD" or "PataDD" or "PataTI" => 28, "BrazoI" => 32, "BrazoD" => -32, "EspinillaI" => 12, "EspinillaD" => 40, "AntebrazoI" => -25, "AntebrazoD" => -40, "CanaDI" or "CanaTD" => 10, "CanaDD" or "CanaTI" => 30, _ => 0 };

    static Matrix4x4 Mat(Pieza p, List<(Pieza p, Malla m)> ms)
    {
        Matrix4x4 m = Matrix4x4.CreateTranslation(-p.Pivote) * Matrix4x4.CreateRotationX(Angulo(p.Nombre) * MathF.PI / 180f) * Matrix4x4.CreateTranslation(p.Pivote);
        Pieza pa = ms.Select(x => x.p).FirstOrDefault(x => x.Nombre == p.Padre); return pa == null ? m : m * Mat(pa, ms);
    }

    static void Pintar(byte[] img, int W, int ox, int oy, List<(Pieza p, Malla m)> ms, V3 cen, float r, float yaw, float pitch, bool pose)
    {
        int n = L * S; float[] z = new float[n * n]; Array.Fill(z, float.MaxValue); V3[] c = new V3[n * n]; for (int i = 0; i < c.Length; i++) c[i] = V3.Lerp(new V3(.50f, .55f, .60f), new V3(.36f, .40f, .45f), i / (float)c.Length);
        Quaternion q = Quaternion.CreateFromYawPitchRoll(yaw * MathF.PI / 180f, pitch * MathF.PI / 180f, 0); V3 f = V3.Transform(V3.UnitZ, q), u = V3.Transform(V3.UnitY, q), d = V3.Transform(V3.UnitX, q);
        V3 sol = V3.Normalize(-f * 0.55f + u * 0.75f - d * 0.45f);
        foreach (var (p, m) in ms)
        {
            Matrix4x4 mt = pose ? Mat(p, ms) : Matrix4x4.Identity; V3[] s = new V3[m.P.Count], nn = new V3[m.P.Count];
            for (int i = 0; i < s.Length; i++) { V3 w = V3.Transform(m.P[i], mt) - cen; nn[i] = V3.TransformNormal(m.N[i], mt); s[i] = new((V3.Dot(w, d) / r * 0.5f + 0.5f) * n, (0.5f - V3.Dot(w, u) / r * 0.5f) * n, V3.Dot(w, f)); }
            for (int t = 0; t < m.T.Count; t += 3)
            {
                int a = m.T[t], b = m.T[t + 1], g = m.T[t + 2]; V3 A = s[a], B = s[b], G = s[g]; float ar = (B.X - A.X) * (G.Y - A.Y) - (B.Y - A.Y) * (G.X - A.X); if (ar <= 1e-6f) continue;
                int x0 = Math.Max(0, (int)Math.Min(A.X, Math.Min(B.X, G.X))), x1 = Math.Min(n - 1, (int)Math.Max(A.X, Math.Max(B.X, G.X)) + 1), y0 = Math.Max(0, (int)Math.Min(A.Y, Math.Min(B.Y, G.Y))), y1 = Math.Min(n - 1, (int)Math.Max(A.Y, Math.Max(B.Y, G.Y)) + 1);
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float px = x + .5f, py = y + .5f, wb = ((px - A.X) * (G.Y - A.Y) - (py - A.Y) * (G.X - A.X)) / ar, wg = ((B.X - A.X) * (py - A.Y) - (B.Y - A.Y) * (px - A.X)) / ar, wa = 1 - wb - wg; if (wa < 0 || wb < 0 || wg < 0) continue;
                    float dz = wa * A.Z + wb * B.Z + wg * G.Z; int k = y * n + x; if (dz >= z[k]) continue; z[k] = dz;
                    V3 N = V3.Normalize(nn[a] * wa + nn[b] * wb + nn[g] * wg); Color ca = m.C[a], cb = m.C[b], cg = m.C[g]; V3 al = new(ca.R * wa + cb.R * wb + cg.R * wg, ca.G * wa + cb.G * wb + cg.G * wg, ca.B * wa + cb.B * wb + cg.B * wg); al *= al;
                    if (m.Luz[a] > .5f) { c[k] = al * 1.3f; continue; }
                    var X = m.X[a]; float ao = 1 - (m.X[a].sombra * wa + m.X[b].sombra * wb + m.X[g].sombra * wg), nl = Math.Max(0, V3.Dot(N, sol)), metal = X.patron == 6 ? 0 : X.metal; V3 h = V3.Normalize(sol - f); float e = MathF.Exp(X.brillo * 7f + 1f), sp = MathF.Pow(Math.Max(0, V3.Dot(N, h)), e) * X.brillo * (e + 8) / 40f, fr = MathF.Pow(1 - Math.Clamp(-V3.Dot(N, f), 0, 1), 4);
                    V3 amb = V3.Lerp(new V3(.22f, .20f, .19f), new V3(.42f, .47f, .56f), N.Y * .5f + .5f); V3 refl = V3.Reflect(f, N); V3 cielo = V3.Lerp(new V3(.12f, .11f, .10f), new V3(.75f, .82f, .95f), Math.Clamp(refl.Y * 1.5f + .5f, 0, 1));
                    c[k] = al * (1 - metal * .75f) * (amb * ao + new V3(1.05f, 1f, .92f) * nl * (.45f + .55f * ao)) + (metal > 0 ? al * cielo * ao * metal : cielo * fr * .25f * X.brillo * ao) + (metal > 0 ? al : V3.One) * sp * ao;
                }
            }
        }
        for (int y = 0; y < L; y++) for (int x = 0; x < L; x++) { V3 s = V3.Zero; for (int j = 0; j < S; j++) for (int i = 0; i < S; i++) s += V3.Clamp(c[(y * S + j) * n + x * S + i], V3.Zero, V3.One); s /= S * S; int o = ((oy + y) * W + ox + x) * 3; img[o] = (byte)(MathF.Sqrt(s.X) * 255); img[o + 1] = (byte)(MathF.Sqrt(s.Y) * 255); img[o + 2] = (byte)(MathF.Sqrt(s.Z) * 255); }
    }

    static void Png(string ruta, byte[] rgb, int w, int h)
    {
        using var ms = new MemoryStream(); using (var zl = new ZLibStream(ms, CompressionLevel.Fastest, true)) for (int y = 0; y < h; y++) { zl.WriteByte(0); zl.Write(rgb, y * w * 3, w * 3); }
        using var fs = new MemoryStream(); fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Trozo(string t, byte[] d) { byte[] b = new byte[d.Length + 4]; System.Text.Encoding.ASCII.GetBytes(t, b); d.CopyTo(b, 4); Span<byte> i = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(i, d.Length); fs.Write(i); fs.Write(b); uint c = 0xffffffff; foreach (byte x in b) { c ^= x; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1; } BinaryPrimitives.WriteUInt32BigEndian(i, ~c); fs.Write(i); }
        byte[] ih = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(ih, w); BinaryPrimitives.WriteInt32BigEndian(ih.AsSpan(4), h); ih[8] = 8; ih[9] = 2; Trozo("IHDR", ih); Trozo("IDAT", ms.ToArray()); Trozo("IEND", Array.Empty<byte>());
        // Si un visor tiene abierta la foto anterior, se guarda al lado con otro número
        for (int k = 1; k < 50; k++) try { string r = k == 1 ? ruta : ruta.Replace(".png", $"_{k}.png"); File.WriteAllBytes(r, fs.ToArray()); if (k > 1) Console.WriteLine("  foto en " + Path.GetFileName(r)); break; } catch (Exception) { }
    }
}
