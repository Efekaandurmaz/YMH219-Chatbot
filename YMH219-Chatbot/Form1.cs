namespace YMH219_Chatbot;

public partial class Form1 : Form
{
    private readonly TextBox _sohbet = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 10.5f),
        BackColor = Color.White
    };
    private readonly TextBox _giris = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 10.5f)
    };
    private readonly Button _gonder = new() { Text = "Gönder", Dock = DockStyle.Fill };
    private readonly Button _temizle = new() { Text = "Temizle", Dock = DockStyle.Fill };
    private ChatServisi? _servis;

    public Form1()
    {
        InitializeComponent();

        Text = "YMH219 Chatbot";
        ClientSize = new Size(700, 520);
        MinimumSize = new Size(450, 350);

        var alt = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 42,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(6)
        };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        alt.Controls.Add(_giris, 0, 0);
        alt.Controls.Add(_gonder, 1, 0);
        alt.Controls.Add(_temizle, 2, 0);

        Controls.Add(_sohbet);
        Controls.Add(alt);
        _sohbet.BringToFront();

        _gonder.Click += (s, e) => Gonder();
        _temizle.Click += (s, e) => Temizle();
        _giris.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Gonder();
            }
        };

        var anahtar = ChatServisi.AnahtariOku();
        if (anahtar == null)
        {
            Yaz("Hata", "API anahtarı bulunamadı. GEMINI_API_KEY ortam değişkenini " +
                        "veya apikey.txt dosyasını ayarla.");
            _gonder.Enabled = false;
        }
        else
        {
            _servis = new ChatServisi(anahtar);
            Yaz("Bot", "Merhaba! Bana bir şey sorabilirsin.");
        }
    }

    private async void Gonder()
    {
        var metin = _giris.Text.Trim();
        if (metin.Length == 0 || _servis == null) return;

        _giris.Clear();
        Yaz("Sen", metin);
        Kilitle(true);
        try
        {
            var cevap = await _servis.MesajGonderAsync(metin);
            Yaz("Bot", cevap);
        }
        catch (ChatHatasi ex)
        {
            Yaz("Hata", ex.Message);
        }
        finally
        {
            Kilitle(false);
        }
    }

    private void Temizle()
    {
        _servis?.GecmisiTemizle();
        _sohbet.Clear();
        Yaz("Bot", "Geçmiş temizlendi.");
    }

    private void Kilitle(bool bekliyor)
    {
        _gonder.Enabled = !bekliyor;
        _giris.Enabled = !bekliyor;
        if (bekliyor) _gonder.Text = "...";
        else { _gonder.Text = "Gönder"; _giris.Focus(); }
    }

    private void Yaz(string kim, string metin)
    {
        _sohbet.AppendText($"{kim}: {metin}{Environment.NewLine}{Environment.NewLine}");
    }
}