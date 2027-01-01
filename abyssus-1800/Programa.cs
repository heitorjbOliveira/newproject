using System;
using System.IO;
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
            AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) { MostrarErro(e.ExceptionObject); };
            Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { MostrarErro(e.Exception); };
            try { AbrirJanela(); return 0; }
            catch (Exception e) { MostrarErro(e); return 1; }
        }

        static void AbrirJanela()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Janela(CanalHid.Conectar));
        }

        // Nunca fechar em silencio: grava erro.txt ao lado do programa e mostra na tela.
        static void MostrarErro(object erro)
        {
            try { File.WriteAllText(Path.Combine(Application.StartupPath, "erro.txt"), erro.ToString()); }
            catch (Exception) { }
            MessageBox.Show("Deu erro. Aperte Ctrl+C para copiar e cole na conversa:\n\n" + erro, "Abyssus 1800");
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
