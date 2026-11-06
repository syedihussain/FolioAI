using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;

namespace PorfolioMaker;

public partial class ResumeForm : Form
{
    TextBox txtResume = new TextBox();
    Button btnBack = new Button();
    Button btnGenerate = new Button();
    Label lblTitle = new Label();
    string resumeText;
    WebView2 webView = new WebView2();
    string pdfPath;

    LoadingOverlay overlay = new LoadingOverlay();
    bool isGenerating = false;
    bool closed = false;

    public ResumeForm(string text, string pdfPath)
    {
        InitializeComponent();
        resumeText = text;
        this.pdfPath = pdfPath;
        BuildUI();
    }

    void BuildUI()
    {
        this.Text = "FolioAI - Resume";
        this.WindowState = FormWindowState.Maximized;
        this.MinimumSize = new Size(900, 600);
        this.BackColor = ColorTranslator.FromHtml("#0F172A");

        // Top bar
        Panel topBar = new Panel();
        topBar.Dock = DockStyle.Top;
        topBar.Height = 70;
        topBar.BackColor = ColorTranslator.FromHtml("#1E293B");

        // Back button
        btnBack.Text = "< Back";
        btnBack.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        btnBack.Size = new Size(110, 40);
        btnBack.Location = new Point(15, 15);
        btnBack.FlatStyle = FlatStyle.Flat;
        btnBack.FlatAppearance.BorderSize = 0;
        btnBack.BackColor = ColorTranslator.FromHtml("#475569");
        btnBack.ForeColor = Color.White;
        btnBack.Cursor = Cursors.Hand;
        btnBack.Click += (s, e) => AppNavigator.GoTo(new Form1(pdfPath), this);

        // Title
        lblTitle.Text = "Your Resume";
        lblTitle.Font = new Font("Segoe UI", 16, FontStyle.Bold);
        lblTitle.ForeColor = Color.White;
        lblTitle.AutoSize = true;
        lblTitle.Location = new Point(150, 18);

        // Generate button
        btnGenerate.Text = "Generate Portfolio";
        btnGenerate.Font = new Font("Segoe UI", 14, FontStyle.Bold);
        btnGenerate.Size = new Size(290, 54);
        btnGenerate.FlatStyle = FlatStyle.Flat;
        btnGenerate.FlatAppearance.BorderSize = 0;
        btnGenerate.BackColor = ColorTranslator.FromHtml("#22C55E");
        btnGenerate.ForeColor = Color.White;
        btnGenerate.Cursor = Cursors.Hand;
        btnGenerate.Click += BtnGenerate_Click;

        topBar.Controls.Add(btnBack);
        topBar.Controls.Add(lblTitle);
        topBar.Controls.Add(btnGenerate);

        // Generate button hamesha right kinare pe rahe
        void PlaceGenerateButton()
        {
            btnGenerate.Location = new Point(topBar.ClientSize.Width - btnGenerate.Width - 20, 8);
        }
        topBar.Resize += (s, e) => PlaceGenerateButton();
        this.Shown += (s, e) => PlaceGenerateButton();
        PlaceGenerateButton();

        // PDF viewer
        webView.Dock = DockStyle.Fill;

        this.Controls.Add(webView);
        this.Controls.Add(topBar);
        this.Controls.Add(overlay);

        // PDF ka size badle to overlay bhi saath badle
        webView.Resize += (s, e) =>
        {
            if (overlay.Visible) overlay.Bounds = webView.Bounds;
        };

        // Generate chalte waqt window band nahi hone dena
        this.FormClosed += (s, e) => closed = true;

        // Form khulne par PDF load karo
        this.Load += async (s, e) =>
        {
            try
            {
                await webView.EnsureCoreWebView2Async();
                webView.CoreWebView2.Navigate(new Uri(pdfPath).AbsoluteUri);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not load the PDF preview: " + ex.Message);
            }
        };
    }

    async Task<Bitmap?> CaptureWebViewAsync()
    {
        try
        {
            if (webView.CoreWebView2 == null) return null;

            using (var ms = new MemoryStream())
            {
                await webView.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, ms);
                ms.Position = 0;
                using (var img = Image.FromStream(ms))
                {
                    return new Bitmap(img);
                }
            }
        }
        catch
        {
            return null; // snapshot na mile to bina blur ke chalega
        }
    }

    async void BtnGenerate_Click(object? sender, EventArgs e)
    {
        if (isGenerating) return;

        PortfolioOptions options;
        using (OptionsForm dlg = new OptionsForm())
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            options = dlg.Options;
        }

        isGenerating = true;

        Color oldBack = btnGenerate.BackColor;
        string oldText = btnGenerate.Text;
        btnGenerate.Enabled = false;
        btnBack.Enabled = false;
        btnGenerate.BackColor = ColorTranslator.FromHtml("#334155");
        btnGenerate.Text = "Generating...";

        Bitmap? snapshot = await CaptureWebViewAsync();
        if (closed) return;

        overlay.Bounds = webView.Bounds;
        overlay.Status = "Reading your resume...";
        overlay.Start(snapshot);
        snapshot?.Dispose();

        try
        {
            var files = await GeminiService.GeneratePortfolioAsync(resumeText, options, s => overlay.Status = s);

            if (closed) return;   // user ne generate ke dauran window band kar di

            overlay.Stop();
            isGenerating = false;

            // Resume form band, Preview form khule
            AppNavigator.GoTo(new PreviewForm(files, options, resumeText, pdfPath), this);
            return;
        }
        catch (Exception ex)
        {
            if (closed) return;
            overlay.Stop();
            MessageBox.Show("Could not generate the portfolio:\n\n" + ex.Message);
        }
        finally
        {
            isGenerating = false;
            if (!closed && !IsDisposed)
            {
                btnGenerate.Enabled = true;
                btnBack.Enabled = true;
                btnGenerate.BackColor = oldBack;
                btnGenerate.Text = oldText;
            }
        }
    }

    private void ResumeForm_Load(object sender, EventArgs e)
    {

    }
}