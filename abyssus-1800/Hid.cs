// Acesso ao mouse pela API HID do Windows. Nao instala nem troca nenhum driver.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace AbyssusControle
{
    public class CanalHid : ICanal
    {
        const ushort Razer = 0x1532, Abyssus1800 = 0x0020;
        const int TamanhoFeature = Mouse.Tamanho + 1; // +1 do numero do relatorio

        readonly SafeFileHandle alca;
        CanalHid(SafeFileHandle alca) { this.alca = alca; }

        public bool Enviar(byte[] relatorio)
        {
            byte[] b = new byte[TamanhoFeature];
            Array.Copy(relatorio, 0, b, 1, Mouse.Tamanho);
            return HidD_SetFeature(alca, b, b.Length);
        }

        public bool Receber(byte[] relatorio)
        {
            byte[] b = new byte[TamanhoFeature];
            if (!HidD_GetFeature(alca, b, b.Length)) return false;
            Array.Copy(b, 1, relatorio, 0, Mouse.Tamanho);
            return true;
        }

        public void Dispose() { alca.Dispose(); }

        // Devolve null se o mouse nao estiver conectado.
        public static Mouse Conectar()
        {
            ErroMouse erro = null;
            foreach (string caminho in Caminhos())
            {
                SafeFileHandle h = Abrir(caminho);
                if (h == null) continue;
                Info info = Ler(h);
                if (info == null || info.Vid != Razer || info.Pid != Abyssus1800 || info.Feature != TamanhoFeature)
                {
                    h.Dispose();
                    continue;
                }
                Mouse m = new Mouse(new CanalHid(h));
                try { m.LerHz(); return m; }
                catch (ErroMouse e)
                {
                    erro = new ErroMouse(e.Message + " Última resposta: " + m.UltimaResposta);
                    m.Dispose();
                }
            }
            if (erro != null) throw erro;
            return null;
        }

        // Lista os aparelhos Razer, sem numero de serie nem caminho.
        public static string Diagnostico()
        {
            StringBuilder s = new StringBuilder();
            foreach (string caminho in Caminhos())
            {
                if (caminho.IndexOf("vid_1532", StringComparison.OrdinalIgnoreCase) < 0) continue;
                using (SafeFileHandle h = Abrir(caminho))
                {
                    if (h == null) { s.AppendLine("Razer: sem acesso"); continue; }
                    Info i = Ler(h);
                    if (i == null) { s.AppendLine("Razer: sem dados"); continue; }
                    s.AppendFormat("Razer {0:X4}:{1:X4} uso {2:X}/{3:X} feature {4}", i.Vid, i.Pid, i.Pagina, i.Uso, i.Feature);
                    s.AppendLine();
                }
            }
            return s.Length == 0 ? "Nenhum aparelho Razer encontrado." + Environment.NewLine : s.ToString();
        }

        class Info { public ushort Vid, Pid, Uso, Pagina, Feature; }

        static Info Ler(SafeFileHandle h)
        {
            HIDD_ATTRIBUTES a = new HIDD_ATTRIBUTES();
            a.Size = Marshal.SizeOf(typeof(HIDD_ATTRIBUTES));
            if (!HidD_GetAttributes(h, ref a)) return null;
            IntPtr dados;
            if (!HidD_GetPreparsedData(h, out dados)) return null;
            try
            {
                ushort[] caps = new ushort[32]; // HIDP_CAPS
                if (HidP_GetCaps(dados, caps) != 0x00110000) return null;
                return new Info { Vid = a.VendorID, Pid = a.ProductID, Uso = caps[0], Pagina = caps[1], Feature = caps[4] };
            }
            finally { HidD_FreePreparsedData(dados); }
        }

        static SafeFileHandle Abrir(string caminho)
        {
            // O Windows reserva a leitura de mouses para si; acesso 0 basta para os relatorios de configuracao.
            SafeFileHandle h = CreateFile(caminho, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (!h.IsInvalid) return h;
            h.Dispose();
            return null;
        }

        static List<string> Caminhos()
        {
            List<string> lista = new List<string>();
            Guid guid;
            HidD_GetHidGuid(out guid);
            IntPtr conjunto = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, 0x12); // PRESENT | DEVICEINTERFACE
            if (conjunto == new IntPtr(-1)) return lista;
            try
            {
                SP_DEVICE_INTERFACE_DATA d = new SP_DEVICE_INTERFACE_DATA();
                d.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
                for (int i = 0; SetupDiEnumDeviceInterfaces(conjunto, IntPtr.Zero, ref guid, i, ref d); i++)
                {
                    int tamanho;
                    SetupDiGetDeviceInterfaceDetail(conjunto, ref d, IntPtr.Zero, 0, out tamanho, IntPtr.Zero);
                    if (tamanho <= 0) continue;
                    IntPtr p = Marshal.AllocHGlobal(tamanho);
                    try
                    {
                        Marshal.WriteInt32(p, IntPtr.Size == 8 ? 8 : 6);
                        if (SetupDiGetDeviceInterfaceDetail(conjunto, ref d, p, tamanho, out tamanho, IntPtr.Zero))
                            lista.Add(Marshal.PtrToStringUni(new IntPtr(p.ToInt64() + 4)));
                    }
                    finally { Marshal.FreeHGlobal(p); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(conjunto); }
            return lista;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct HIDD_ATTRIBUTES { public int Size; public ushort VendorID, ProductID, VersionNumber; }

        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid Classe; public int Flags; public IntPtr Reservado; }

        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)]
        static extern bool HidD_GetAttributes(SafeFileHandle h, ref HIDD_ATTRIBUTES a);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)]
        static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr dados);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)]
        static extern bool HidD_FreePreparsedData(IntPtr dados);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr dados, [Out] ushort[] caps);
        [DllImport("hid.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.U1)]
        static extern bool HidD_SetFeature(SafeFileHandle h, byte[] b, int tamanho);
        [DllImport("hid.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.U1)]
        static extern bool HidD_GetFeature(SafeFileHandle h, [In, Out] byte[] b, int tamanho);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string nome, uint acesso, uint partilha, IntPtr seg, uint criacao, uint flags, IntPtr modelo);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerador, IntPtr janela, int flags);
        [DllImport("setupapi.dll", SetLastError = true)]
        static extern bool SetupDiEnumDeviceInterfaces(IntPtr conjunto, IntPtr info, ref Guid guid, int indice, ref SP_DEVICE_INTERFACE_DATA d);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr conjunto, ref SP_DEVICE_INTERFACE_DATA d, IntPtr detalhe, int tamanho, out int necessario, IntPtr info);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr conjunto);
    }
}
