using System.IO;
using System.Reflection;
using UnityEngine;

namespace Oreshnik.EditorTools
{
    /// <summary>
    /// Генерирует иконку приложения «Орешник» (ракета на фоне космоса) в Assets/Icon/*.png
    /// и одновременно перегенерирует спрайты (OreshnikArtGen) с исправленной ориентацией.
    /// Запуск: Unity.exe -batchmode -quit -projectPath ... -executeMethod Oreshnik.EditorTools.OreshnikIconGen.Generate
    /// </summary>
    public static class OreshnikIconGen
    {
        const int BASE = 1024;

        public static void Generate()
        {
            // 1) заново генерируем спрайты героя/дронов/пламени (исправлен вертикальный флип)
            OreshnikArtGen.Generate();

            // 2) рисуем иконку
            Color glow = OreshnikArtGen.THEME_ACCENT[0];
            Color body = OreshnikArtGen.Mix(OreshnikArtGen.Hex(0xE6EEFF), OreshnikArtGen.THEME_ORB[0], 0.12f);

            var heroC = new OreshnikArtGen.VCanvas(256, 368, -64f, -92f, false, 0f, 2f);
            OreshnikArtGen.DrawHero(heroC, body, glow, false);

            var flameC = new OreshnikArtGen.VCanvas(80, 208, -20f, 62f, false, 0f, 2f);
            OreshnikArtGen.DrawFlame(flameC, glow);

            Color[] buf = new Color[BASE * BASE];
            float cx = BASE * 0.5f, cy = BASE * 0.5f;
            Color cCore = OreshnikArtGen.Hex(0x0C1A3E);
            Color cEdge = OreshnikArtGen.Hex(0x04060E);

            // фон: тёмно-синий градиент + голубое свечение за ракетой
            for (int py = 0; py < BASE; py++)
            {
                for (int px = 0; px < BASE; px++)
                {
                    float dx = px + 0.5f - cx, dy = (BASE - 1 - py) + 0.5f - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / (BASE * 0.5f);
                    Color c = Color.Lerp(cCore, cEdge, Mathf.Clamp01(r / 1.05f));
                    float g = Mathf.Clamp01(1f - r / 0.66f);
                    g = g * g * 0.55f;
                    c = Over(c, new Color(0.40f, 0.90f, 1f, g));
                    buf[py * BASE + px] = c;
                }
            }

            // звёзды
            System.Random rnd = new System.Random(20261227);
            for (int i = 0; i < 70; i++)
            {
                int sx = rnd.Next(0, BASE), sy = rnd.Next(0, BASE);
                float sr = 1.2f + (float)rnd.NextDouble() * 2.4f;
                float sa = 0.35f + (float)rnd.NextDouble() * 0.5f;
                int r0 = Mathf.CeilToInt(sr) + 1;
                for (int yy = -r0; yy <= r0; yy++)
                    for (int xx = -r0; xx <= r0; xx++)
                    {
                        int X = sx + xx, Y = sy + yy;
                        if (X < 0 || Y < 0 || X >= BASE || Y >= BASE) continue;
                        float dd = Mathf.Sqrt(xx * xx + yy * yy);
                        float cov = Mathf.Clamp01(sr - dd + 0.5f);
                        if (cov <= 0f) continue;
                        int idx = Y * BASE + X;
                        buf[idx] = Over(buf[idx], new Color(1f, 1f, 1f, sa * cov));
                    }
            }

            // ракета и пламя (координаты арта — как на экране: Y вниз от верха)
            float k = 2.9f;
            float rocketCx = cx;
            float rocketCy = cy - 40f * k;
            for (int py = 0; py < BASE; py++)
            {
                for (int px = 0; px < BASE; px++)
                {
                    float X = px + 0.5f;
                    float Y = (BASE - 1 - py) + 0.5f;
                    float rx = (X - rocketCx) / k;
                    float ry = (Y - rocketCy) / k;
                    int idx = py * BASE + px;
                    if (rx >= -20f && rx <= 20f && ry >= 62f && ry <= 166f)
                    {
                        Color fc = flameC.SampleArt(rx, ry);
                        if (fc.a > 0.001f) buf[idx] = Over(buf[idx], fc);
                    }
                    if (rx >= -64f && rx <= 64f && ry >= -92f && ry <= 92f)
                    {
                        Color hc = heroC.SampleArt(rx, ry);
                        if (hc.a > 0.001f) buf[idx] = Over(buf[idx], hc);
                    }
                }
            }

            // запись PNG разных размеров
            string dir = Path.Combine(Application.dataPath, "Icon");
            Directory.CreateDirectory(dir);
            int[] sizes = { 48, 72, 96, 144, 192, 512 };
            foreach (int s in sizes)
            {
                File.WriteAllBytes(Path.Combine(dir, "icon_" + s + ".png"), DownscaleToPng(buf, BASE, BASE, s));
            }
            string pdir = "C:/Users/4918~1/AppData/Local/Temp/gigatool/sprites_preview";
            Directory.CreateDirectory(pdir);
            File.Copy(Path.Combine(dir, "icon_512.png"), Path.Combine(pdir, "icon_512.png"), true);

            UnityEditor.AssetDatabase.Refresh();
            foreach (int s in sizes)
            {
                string path = "Assets/Icon/icon_" + s + ".png";
                var imp = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
                if (imp != null)
                {
                    imp.textureType = UnityEditor.TextureImporterType.Default;
                    imp.npotScale = UnityEditor.TextureImporterNPOTScale.None;
                    imp.mipmapEnabled = false;
                    imp.alphaIsTransparency = true;
                    imp.isReadable = true;
                    imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
                    imp.SaveAndReimport();
                }
            }

            // диагностика API иконок Unity
            Debug.Log("ORESHNIK_ICON: IconKind=" + string.Join(", ", System.Enum.GetNames(typeof(UnityEditor.IconKind))));
            var props = typeof(UnityEditor.PlayerSettings.Android).GetProperties(BindingFlags.Public | BindingFlags.Static);
            foreach (var p in props)
                if (p.Name.ToLower().Contains("icon")) Debug.Log("ORESHNIK_ICON: Android." + p.Name + " : " + p.PropertyType.Name);
            var meths = typeof(UnityEditor.PlayerSettings).GetMethods(BindingFlags.Public | BindingFlags.Static);
            foreach (var mi in meths)
            {
                if (!mi.Name.Contains("Icon")) continue;
                var pr = mi.GetParameters();
                string sig = mi.Name + "(";
                for (int i = 0; i < pr.Length; i++) sig += (i > 0 ? ", " : "") + pr[i].ParameterType.Name;
                sig += ")";
                Debug.Log("ORESHNIK_ICON: PlayerSettings." + sig);
            }
            Debug.Log("ORESHNIK_ICON: done");
        }

        static Color Over(Color d, Color c)
        {
            float a = c.a;
            if (a <= 0.0005f) return d;
            float outA = a + d.a * (1f - a);
            if (outA <= 0.0001f) return new Color(0, 0, 0, 0);
            float wd = d.a * (1f - a);
            return new Color((c.r * a + d.r * wd) / outA, (c.g * a + d.g * wd) / outA, (c.b * a + d.b * wd) / outA, outA);
        }

        static byte[] DownscaleToPng(Color[] src, int sw, int sh, int size)
        {
            float[] r = new float[size * size], g = new float[size * size], b = new float[size * size], a = new float[size * size];
            float[] w = new float[size * size];
            for (int sy = 0; sy < sh; sy++)
            {
                int dy = Mathf.Min(size - 1, sy * size / sh);
                for (int sx = 0; sx < sw; sx++)
                {
                    int dx = Mathf.Min(size - 1, sx * size / sw);
                    int di = dy * size + dx;
                    Color c = src[sy * sw + sx];
                    r[di] += c.r * c.a; g[di] += c.g * c.a; b[di] += c.b * c.a; a[di] += c.a; w[di] += 1f;
                }
            }
            Color[] dst = new Color[size * size];
            for (int i = 0; i < dst.Length; i++)
            {
                float wt = Mathf.Max(1f, w[i]);
                float al = a[i] / wt;
                if (a[i] > 0.0001f) dst[i] = new Color(r[i] / a[i], g[i] / a[i], b[i] / a[i], al);
                else dst[i] = new Color(0, 0, 0, 0);
            }
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.SetPixels(dst);
            t.Apply();
            byte[] png = t.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(t);
            return png;
        }
    }
}
