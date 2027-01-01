// Testa o protocolo com um mouse simulado. "--tela" abre a janela ligada ao simulador.
using System;
using System.IO;
using System.Windows.Forms;
using AbyssusControle;

class MouseFalso : ICanal
{
    public byte Dpi = 68, Hz = 1, Led = 1, StatusForcado = 0;
    public int FalhasEnvio = 0, RespostasVelhas = 0, Envios = 0;
    byte[] resposta = new byte[90];

    public bool Enviar(byte[] r)
    {
        Envios++;
        if (FalhasEnvio > 0) { FalhasEnvio--; return false; }
        byte crc = 0;
        for (int i = 2; i < 88; i++) crc ^= r[i];
        if (r.Length != 90 || crc != r[88]) throw new Exception("relatorio invalido");
        resposta = (byte[])r.Clone();
        resposta[0] = StatusForcado != 0 ? StatusForcado : (byte)2;
        switch (r[6] << 8 | r[7])
        {
            case 0x0401: Dpi = r[8]; break;
            case 0x0481: resposta[8] = resposta[9] = Dpi; break;
            case 0x0005: Hz = r[8]; break;
            case 0x0085: resposta[8] = Hz; break;
            case 0x0300: if (r[8] != 1 || r[9] != 4) throw new Exception("led"); Led = r[10]; break;
            case 0x0380: resposta[10] = Led; break;
            default: resposta[0] = 5; break;
        }
        return true;
    }
    public bool Receber(byte[] r)
    {
        if (RespostasVelhas > 0) { RespostasVelhas--; r[0] = 2; r[6] = 0x77; return true; }
        resposta.CopyTo(r, 0);
        return true;
    }
    public void Dispose() { }
}

static class Testes
{
    static int erros;
    static void Igual(object esperado, object obtido, string nome)
    {
        bool ok = esperado.Equals(obtido);
        if (!ok) erros++;
        Console.WriteLine((ok ? "ok    " : "FALHA ") + nome + (ok ? "" : ": esperado " + esperado + ", obtido " + obtido));
    }
    static bool Falha(Action a)
    {
        try { a(); return false; } catch (ErroMouse) { return true; }
    }

    [STAThread]
    static int Main(string[] args)
    {
        Configuracao.Arquivo = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "config.txt");
        if (args.Length > 0) { Application.Run(new Janela(() => args[0] == "--sem" ? null : new Mouse(new MouseFalso()))); return 0; }

        byte[] r = Mouse.Montar(0xFF, 4, 1, 68, 68, 0);
        Igual("00-FF-00-00-00-03-04-01-44-44-00", BitConverter.ToString(r, 0, 11), "bytes do comando de DPI");
        Igual((byte)0x06, r[88], "checksum");
        Igual((byte)17, Mouse.DpiParaByte(450), "450 DPI");
        Igual((byte)34, Mouse.DpiParaByte(900), "900 DPI");
        Igual((byte)68, Mouse.DpiParaByte(1800), "1800 DPI");
        bool volta = true;
        for (int d = 100; d <= 1800; d += 50) volta &= Mouse.ByteParaDpi(Mouse.DpiParaByte(d)) == d;
        Igual(true, volta, "todos os passos de DPI vao e voltam");

        MouseFalso f = new MouseFalso();
        Mouse m = new Mouse(f);
        foreach (int hz in new int[] { 125, 500, 1000 }) { m.GravarHz(hz); Igual(hz, m.LerHz(), hz + " Hz"); }
        m.Aplicar(new Ajustes { Dpi = 900, Hz = 500, Luz = false });
        Igual("900/500/False", m.LerDpi() + "/" + m.LerHz() + "/" + m.LerLuz(), "aplicar tudo");

        f.FalhasEnvio = 2; f.RespostasVelhas = 2;
        Igual(900, m.LerDpi(), "tenta de novo apos falha e resposta antiga");
        f.StatusForcado = 1;
        Igual(false, Falha(() => m.GravarDpi(450)), "ocupado vale ao gravar");
        Igual(true, Falha(() => m.LerDpi()), "ocupado nao vale ao ler");
        f.StatusForcado = 5; f.Envios = 0;
        Igual(true, Falha(() => m.GravarDpi(450)), "nao suportado vira erro");
        Igual(1, f.Envios, "nao suportado nao repete");
        f.StatusForcado = 0; f.FalhasEnvio = 99;
        Igual(true, Falha(() => m.LerHz()), "mouse removido vira erro");

        Igual(true, Configuracao.Carregar() == null, "sem configuracao salva");
        Configuracao.Salvar(new Ajustes { Dpi = 450, Hz = 125, Luz = false });
        Ajustes a = Configuracao.Carregar();
        Igual("450/125/False", a.Dpi + "/" + a.Hz + "/" + a.Luz, "salvar e carregar");
        File.WriteAllText(Configuracao.Arquivo, "dpi=99999\nhz=7\nlixo");
        a = Configuracao.Carregar();
        Igual("1800/1000", a.Dpi + "/" + a.Hz, "arquivo estragado usa o padrao");
        Directory.Delete(Path.GetDirectoryName(Configuracao.Arquivo), true);
        Console.WriteLine(erros == 0 ? "TUDO CERTO" : erros + " falha(s)");
        return erros;
    }
}
