// Protocolo USB do Razer Abyssus 1800 (1532:0020).
// Comandos conforme documentados pelo projeto OpenRazer (https://openrazer.github.io).
using System;
using System.Threading;

namespace AbyssusControle
{
    public class ErroMouse : Exception
    {
        public ErroMouse(string mensagem) : base(mensagem) { }
    }

    // Canal por onde os relatorios de 90 bytes vao e voltam.
    public interface ICanal : IDisposable
    {
        bool Enviar(byte[] relatorio);
        bool Receber(byte[] relatorio);
    }

    public class Ajustes
    {
        public int Dpi = 1800;
        public int Hz = 1000;
        public bool Luz = true;
    }

    public class Mouse : IDisposable
    {
        public const int Tamanho = 90;
        public const int DpiMin = 100;
        public const int DpiMax = 1800;
        const int EscalaDpi = 6750; // o byte 255 equivale a 6750 DPI

        const byte Ocupado = 1, Sucesso = 2, NaoSuportado = 5;
        const byte Guardar = 1, LedLogo = 4;

        readonly ICanal canal;
        public string UltimaResposta = "(nenhuma)";

        public Mouse(ICanal canal) { this.canal = canal; }
        public void Dispose() { canal.Dispose(); }

        public static byte[] Montar(byte transacao, byte classe, byte comando, params byte[] args)
        {
            byte[] r = new byte[Tamanho];
            r[1] = transacao;
            r[5] = (byte)args.Length;
            r[6] = classe;
            r[7] = comando;
            Array.Copy(args, 0, r, 8, args.Length);
            for (int i = 2; i < 88; i++) r[88] ^= r[i];
            return r;
        }

        public static byte DpiParaByte(int dpi)
        {
            dpi = Math.Max(DpiMin, Math.Min(DpiMax, dpi));
            return (byte)Math.Round(dpi * 255.0 / EscalaDpi);
        }

        // Arredonda para o multiplo de 50 mais proximo, que e o passo da tela.
        public static int ByteParaDpi(byte b)
        {
            return (int)Math.Round(b * (double)EscalaDpi / 255 / 50) * 50;
        }

        byte[] Executar(byte[] pedido)
        {
            for (int tentativa = 0; tentativa < 4; tentativa++)
            {
                if (!canal.Enviar(pedido)) { Thread.Sleep(10); continue; }
                for (int leitura = 0; leitura < 4; leitura++)
                {
                    Thread.Sleep(10);
                    byte[] r = new byte[Tamanho];
                    if (!canal.Receber(r)) continue;
                    UltimaResposta = BitConverter.ToString(r, 0, 16);
                    if (r[6] != pedido[6] || r[7] != pedido[7]) continue;
                    if (r[0] == NaoSuportado) throw new ErroMouse("O mouse não aceita esse comando.");
                    if (r[0] == Sucesso) return r;
                    // "Ocupado" vale como sucesso para gravar; para ler, esperamos os dados.
                    if (r[0] == Ocupado && (pedido[7] & 0x80) == 0) return r;
                }
            }
            throw new ErroMouse("O mouse não respondeu.");
        }

        public int LerDpi()
        {
            return ByteParaDpi(Executar(Montar(0xFF, 4, 0x81, 0, 0, 0))[8]);
        }

        public void GravarDpi(int dpi)
        {
            byte b = DpiParaByte(dpi);
            Executar(Montar(0xFF, 4, 0x01, b, b, 0));
        }

        public int LerHz()
        {
            byte b = Executar(Montar(0xFF, 0, 0x85, 0))[8];
            if (b == 1) return 1000;
            if (b == 2) return 500;
            if (b == 8) return 125;
            throw new ErroMouse("Taxa de resposta desconhecida: " + b);
        }

        public void GravarHz(int hz)
        {
            byte b;
            if (hz == 1000) b = 1;
            else if (hz == 500) b = 2;
            else if (hz == 125) b = 8;
            else throw new ArgumentException("hz");
            Executar(Montar(0xFF, 0, 0x05, b));
        }

        public bool LerLuz()
        {
            return Executar(Montar(0x3F, 3, 0x80, Guardar, LedLogo, 0))[10] != 0;
        }

        public void GravarLuz(bool ligada)
        {
            Executar(Montar(0x3F, 3, 0x00, Guardar, LedLogo, (byte)(ligada ? 1 : 0)));
        }

        public void Aplicar(Ajustes a)
        {
            GravarDpi(a.Dpi);
            GravarHz(a.Hz);
            GravarLuz(a.Luz);
        }
    }
}
