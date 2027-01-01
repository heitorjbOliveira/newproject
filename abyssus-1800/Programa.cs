using System;
using System.Threading;
using System.Windows.Forms;

namespace AbyssusControle
{
    static class Programa
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--aplicar") return AplicarSalvos();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Janela(CanalHid.Conectar));
            return 0;
        }

        // Usado na inicializacao do Windows: espera o mouse aparecer, aplica e sai.
        static int AplicarSalvos()
        {
            for (int i = 0; i < 15; i++)
            {
                try
                {
                    Ajustes a = Configuracao.Carregar();
                    if (a == null) return 0;
                    using (Mouse m = CanalHid.Conectar())
                        if (m != null) { m.Aplicar(a); return 0; }
                }
                catch (Exception) { } // sem janela aqui; tenta de novo
                Thread.Sleep(1000);
            }
            return 1;
        }
    }
}
