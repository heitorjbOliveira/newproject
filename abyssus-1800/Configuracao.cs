using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AbyssusControle
{
    public static class Configuracao
    {
        const string ChaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Nome = "AbyssusControle";

        public static string Arquivo = Path.Combine(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Nome), "config.txt");

        public static void Salvar(Ajustes a)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Arquivo));
            File.WriteAllLines(Arquivo, new string[] { "dpi=" + a.Dpi, "hz=" + a.Hz, "luz=" + (a.Luz ? 1 : 0) });
        }

        // Devolve null se nada foi salvo ainda. Valores invalidos ficam no padrao.
        public static Ajustes Carregar()
        {
            if (!File.Exists(Arquivo)) return null;
            Ajustes a = new Ajustes();
            foreach (string linha in File.ReadAllLines(Arquivo))
            {
                string[] p = linha.Split('=');
                int v;
                if (p.Length != 2 || !int.TryParse(p[1], out v)) continue;
                if (p[0] == "dpi" && v >= Mouse.DpiMin && v <= Mouse.DpiMax) a.Dpi = v;
                if (p[0] == "hz" && (v == 125 || v == 500 || v == 1000)) a.Hz = v;
                if (p[0] == "luz") a.Luz = v != 0;
            }
            return a;
        }

        public static bool IniciaComWindows
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(ChaveRun))
                    return k != null && k.GetValue(Nome) != null;
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(ChaveRun))
                {
                    if (value) k.SetValue(Nome, "\"" + Application.ExecutablePath + "\" --aplicar");
                    else k.DeleteValue(Nome, false);
                }
            }
        }
    }
}
