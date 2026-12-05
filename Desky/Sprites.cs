using System;
using System.IO;
using System.Windows.Media.Imaging;
using System.Resources;

namespace Desky
{
    internal static class Sprites
    {
        // ─── Sprites de reposo / sueño ────────────────────────────
        private static BitmapImage? _ekoStand;
        public static BitmapImage EkoStand => _ekoStand ??= Load("Eko_stand");

        private static BitmapImage? _ekoLame;
        public static BitmapImage EkoLame => _ekoLame ??= Load("Eko_lame");

        private static BitmapImage? _ekoRasca;
        public static BitmapImage EkoRasca => _ekoRasca ??= Load("Eko_rasca");

        private static BitmapImage? _ekoRasca2;
        public static BitmapImage EkoRasca2 => _ekoRasca2 ??= Load("Eko_rasca2");

        private static BitmapImage? _ekoBostezo;
        public static BitmapImage EkoBostezo => _ekoBostezo ??= Load("Eko_bostezo");

        private static BitmapImage? _nekoDormido1;
        public static BitmapImage NekoDormido1 => _nekoDormido1 ??= Load("Neko_dormido1");

        private static BitmapImage? _nekoDormido2;
        public static BitmapImage NekoDormido2 => _nekoDormido2 ??= Load("Neko_dormido2");

        // ─── Movimiento arriba ────────────────────────────────────
        private static BitmapImage? _movSup1;
        public static BitmapImage MovSup1 => _movSup1 ??= Load("MovSup1");

        private static BitmapImage? _movSup2;
        public static BitmapImage MovSup2 => _movSup2 ??= Load("MovSup2");

        // ─── Movimiento abajo ─────────────────────────────────────
        private static BitmapImage? _movInf1;
        public static BitmapImage MovInf1 => _movInf1 ??= Load("MovInf1");

        private static BitmapImage? _movInf2;
        public static BitmapImage MovInf2 => _movInf2 ??= Load("MovInf2");

        // ─── Movimiento izquierda ─────────────────────────────────
        private static BitmapImage? _movIsq1;
        public static BitmapImage MovIsq1 => _movIsq1 ??= Load("MovIsq1");

        private static BitmapImage? _movIsq2;
        public static BitmapImage MovIsq2 => _movIsq2 ??= Load("MovIsq2");

        // ─── Movimiento derecha ───────────────────────────────────
        private static BitmapImage? _movDer1;
        public static BitmapImage MovDer1 => _movDer1 ??= Load("MovDer1");

        private static BitmapImage? _movDer2;
        public static BitmapImage MovDer2 => _movDer2 ??= Load("MovDer2");

        // ─── Movimiento diagonal arriba-izquierda ─────────────────
        private static BitmapImage? _movSupIsq1;
        public static BitmapImage MovSupIsq1 => _movSupIsq1 ??= Load("MovSupIsq1");

        private static BitmapImage? _movSupIsq2;
        public static BitmapImage MovSupIsq2 => _movSupIsq2 ??= Load("MovSupIsq2");

        // ─── Movimiento diagonal arriba-derecha ───────────────────
        private static BitmapImage? _movSupDer1;
        public static BitmapImage MovSupDer1 => _movSupDer1 ??= Load("MovSupDer1");

        private static BitmapImage? _movSupDer2;
        public static BitmapImage MovSupDer2 => _movSupDer2 ??= Load("MovSupDer2");

        // ─── Movimiento diagonal abajo-izquierda ──────────────────
        private static BitmapImage? _movInfIsq1;
        public static BitmapImage MovInfIsq1 => _movInfIsq1 ??= Load("MovInfIsq1");

        private static BitmapImage? _movInfIsq2;
        public static BitmapImage MovInfIsq2 => _movInfIsq2 ??= Load("MovInfIsq2");

        // ─── Movimiento diagonal abajo-derecha ────────────────────
        private static BitmapImage? _movInfDer1;
        public static BitmapImage MovInfDer1 => _movInfDer1 ??= Load("MovInfDer1");

        private static BitmapImage? _movInfDer2;
        public static BitmapImage MovInfDer2 => _movInfDer2 ??= Load("MovInfDer2");

        // ─── Cargador interno ─────────────────────────────────────
        private static BitmapImage Load(string name)
        {
            // WPF normaliza los recursos a minúsculas internamente,
            // así que buscamos el nombre real dentro del assembly
            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            string resourceName = assembly.GetName().Name + ".g.resources";

            using var stream = assembly.GetManifestResourceStream(resourceName);
            using var reader = new System.Resources.ResourceReader(stream!);

            // Busca el recurso ignorando mayúsculas/minúsculas
            string target = $"Resources/{name.ToLower()}.png";
            string? foundKey = null;

            foreach (System.Collections.DictionaryEntry entry in reader)
            {
                if (string.Equals(entry.Key.ToString(), target, StringComparison.OrdinalIgnoreCase))
                {
                    foundKey = entry.Key.ToString();
                    break;
                }
            }

            if (foundKey == null)
                throw new IOException($"No se encontró el recurso: {name}.png");

            var uri = new Uri($"pack://application:,,,/{foundKey}");
            var img = new BitmapImage();
            img.BeginInit();
            img.UriSource = uri;
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();
            img.Freeze();
            return img;
        }

        public static void DebugListResources()
        {
            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            string resourceName = assembly.GetName().Name + ".g.resources";

            using var stream = assembly.GetManifestResourceStream(resourceName);
            using var reader = new System.Resources.ResourceReader(stream!);

            foreach (System.Collections.DictionaryEntry entry in reader)
            {
                System.Diagnostics.Debug.WriteLine($"RECURSO: '{entry.Key}'");
            }
        }


    }


}