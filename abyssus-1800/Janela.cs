using System;
using System.Drawing;
using System.Windows.Forms;

namespace AbyssusControle
{
    public class Janela : Form
    {
        static readonly Color Fundo = Color.FromArgb(24, 24, 24), Painel = Color.FromArgb(38, 38, 38);
        static readonly Color Verde = Color.FromArgb(68, 214, 44), Claro = Color.FromArgb(230, 230, 230);

        readonly Func<Mouse> conectar;
        Mouse mouse;
        bool carregando;

        readonly Label estado = new Label(), valorDpi = new Label(), aviso = new Label();
        readonly TrackBar barra = new TrackBar();
        readonly RadioButton[] taxas = new RadioButton[3];
        static readonly int[] Hz = { 125, 500, 1000 };
        readonly CheckBox luz = new CheckBox(), iniciar = new CheckBox();
        readonly Button aplicar;
        readonly Timer espera = new Timer();

        public Janela(Func<Mouse> conectar)
        {
            this.conectar = conectar;
            Text = "Abyssus 1800 - Controle";
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(460, 480);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Fundo;
            ForeColor = Claro;
            Font = new Font("Segoe UI", 9.5f);

            Texto(this, "ABYSSUS 1800", 20, 14, 250, 30, 15f, Verde);
            estado.SetBounds(20, 46, 420, 22);
            Controls.Add(estado);

            Panel p = Caixa("Sensibilidade (DPI)", 78, 142);
            valorDpi.SetBounds(290, 8, 115, 30);
            valorDpi.TextAlign = ContentAlignment.MiddleRight;
            valorDpi.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            valorDpi.ForeColor = Verde;
            p.Controls.Add(valorDpi);
            barra.AutoSize = false;
            barra.SetBounds(8, 42, 404, 42);
            barra.Minimum = Mouse.DpiMin / 50;
            barra.Maximum = Mouse.DpiMax / 50;
            barra.TickFrequency = 2;
            barra.LargeChange = 2;
            barra.BackColor = Painel;
            barra.ValueChanged += delegate { valorDpi.Text = barra.Value * 50 + " DPI"; };
            p.Controls.Add(barra);
            int x = 14;
            foreach (int dpi in new int[] { 450, 900, 1800 })
            {
                int d = dpi;
                Button b = Botao(p, d.ToString(), x, 94, 90);
                b.Click += delegate { barra.Value = d / 50; };
                x += 100;
            }

            p = Caixa("Taxa de resposta", 230, 74);
            for (int i = 0; i < 3; i++)
            {
                taxas[i] = new RadioButton();
                taxas[i].Text = Hz[i] + " Hz";
                taxas[i].SetBounds(16 + i * 110, 38, 100, 26);
                p.Controls.Add(taxas[i]);
            }

            luz.Text = "Luz do logo ligada";
            luz.SetBounds(24, 314, 400, 26);
            Controls.Add(luz);
            iniciar.Text = "Aplicar sozinho quando o Windows iniciar";
            iniciar.SetBounds(24, 342, 400, 26);
            Controls.Add(iniciar);

            aplicar = Botao(this, "APLICAR", 20, 380, 270);
            aplicar.Height = 38;
            aplicar.BackColor = Verde;
            aplicar.ForeColor = Color.Black;
            aplicar.Click += delegate { Aplicar(); };
            Button diag = Botao(this, "Diagnóstico", 300, 380, 140);
            diag.Height = 38;
            diag.Click += delegate { Diagnostico(); };
            aviso.SetBounds(20, 426, 420, 46);
            Controls.Add(aviso);

            carregando = true;
            Mostrar(Configuracao.Carregar() ?? new Ajustes());
            try
            {
                iniciar.Checked = Configuracao.IniciaComWindows;
                if (iniciar.Checked) Configuracao.IniciaComWindows = true; // atualiza se o programa mudou de pasta
            }
            catch (Exception e) { Avisar(e.Message, true); }
            carregando = false;
            iniciar.CheckedChanged += delegate { MudarInicio(); };

            espera.Interval = 800;
            espera.Tick += delegate { espera.Stop(); Verificar(); };
            Shown += delegate { Conectar(false); };
            FormClosed += delegate { espera.Dispose(); Soltar(); };
        }

        Panel Caixa(string titulo, int y, int altura)
        {
            Panel p = new Panel();
            p.SetBounds(20, y, 420, altura);
            p.BackColor = Painel;
            Controls.Add(p);
            Texto(p, titulo, 12, 10, 260, 24, 10f, Claro);
            return p;
        }

        static void Texto(Control pai, string t, int x, int y, int l, int a, float tam, Color cor)
        {
            Label r = new Label();
            r.Text = t;
            r.SetBounds(x, y, l, a);
            r.Font = new Font("Segoe UI", tam, FontStyle.Bold);
            r.ForeColor = cor;
            pai.Controls.Add(r);
        }

        static Button Botao(Control pai, string t, int x, int y, int l)
        {
            Button b = new Button();
            b.Text = t;
            b.SetBounds(x, y, l, 32);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Verde;
            b.BackColor = Fundo;
            pai.Controls.Add(b);
            return b;
        }

        void Mostrar(Ajustes a)
        {
            barra.Value = Math.Max(barra.Minimum, Math.Min(barra.Maximum, a.Dpi / 50));
            valorDpi.Text = barra.Value * 50 + " DPI";
            for (int i = 0; i < 3; i++) taxas[i].Checked = Hz[i] == a.Hz;
            luz.Checked = a.Luz;
        }

        Ajustes Escolhidos()
        {
            Ajustes a = new Ajustes();
            a.Dpi = barra.Value * 50;
            for (int i = 0; i < 3; i++) if (taxas[i].Checked) a.Hz = Hz[i];
            a.Luz = luz.Checked;
            return a;
        }

        static Ajustes LerDoMouse(Mouse m)
        {
            Ajustes a = new Ajustes();
            a.Dpi = m.LerDpi();
            a.Hz = m.LerHz();
            a.Luz = m.LerLuz();
            return a;
        }

        void Avisar(string t, bool erro)
        {
            aviso.Text = t;
            aviso.ForeColor = erro ? Color.Orange : Verde;
        }

        void Soltar()
        {
            if (mouse != null) mouse.Dispose();
            mouse = null;
        }

        void Conectar(bool reaplicar)
        {
            Soltar();
            try
            {
                mouse = conectar();
                if (mouse != null)
                {
                    Ajustes salvos = reaplicar ? Configuracao.Carregar() : null;
                    if (salvos != null) mouse.Aplicar(salvos);
                    Mostrar(LerDoMouse(mouse));
                    Avisar(salvos != null ? "Mouse reconectado: ajustes salvos aplicados." : "", false);
                }
            }
            catch (Exception e) { Avisar(e.Message, true); }
            estado.Text = mouse != null ? "● Mouse conectado" : "○ Abyssus 1800 não encontrado. Conecte o mouse na USB.";
            estado.ForeColor = mouse != null ? Verde : Color.Orange;
            aplicar.Enabled = mouse != null;
        }

        // Chamado quando algum aparelho USB entra ou sai.
        void Verificar()
        {
            if (mouse != null)
            {
                try { mouse.LerHz(); return; }
                catch (ErroMouse) { }
            }
            Conectar(true);
        }

        void Aplicar()
        {
            Ajustes a = Escolhidos();
            try
            {
                mouse.Aplicar(a);
                Configuracao.Salvar(a);
                Ajustes lido = LerDoMouse(mouse);
                if (lido.Dpi == a.Dpi && lido.Hz == a.Hz && lido.Luz == a.Luz)
                    Avisar("Pronto! O mouse confirmou os ajustes.", false);
                else
                    Avisar(string.Format("O mouse ficou em {0} DPI, {1} Hz, luz {2}, diferente do pedido.",
                        lido.Dpi, lido.Hz, lido.Luz ? "ligada" : "desligada"), true);
            }
            catch (Exception e) { Avisar(e.Message, true); }
        }

        void MudarInicio()
        {
            if (carregando) return;
            try { Configuracao.IniciaComWindows = iniciar.Checked; }
            catch (Exception e) { Avisar(e.Message, true); }
        }

        void Diagnostico()
        {
            try
            {
                string t = CanalHid.Diagnostico()
                    + "Conectado: " + (mouse != null ? "sim" : "não") + Environment.NewLine
                    + "Última resposta: " + (mouse != null ? mouse.UltimaResposta : "-") + Environment.NewLine
                    + "Aviso: " + aviso.Text + Environment.NewLine
                    + Environment.OSVersion + (IntPtr.Size == 8 ? " 64 bits" : " 32 bits");
                Clipboard.SetText(t);
                MessageBox.Show(this, t, "Copiado! Cole na conversa com Ctrl+V");
            }
            catch (Exception e) { Avisar(e.Message, true); }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x0219) { espera.Stop(); espera.Start(); } // WM_DEVICECHANGE
        }
    }
}
