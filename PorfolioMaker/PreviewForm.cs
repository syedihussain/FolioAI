using Microsoft.Web.WebView2.WinForms;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;

namespace PorfolioMaker;

public class PreviewForm : Form
{
    WebView2 webView = new WebView2();
    Button btnBack = new Button();
    Button btnSave = new Button();
    Label lblTitle = new Label();
    Label lblInfo = new Label();

    Dictionary<string, string> files;
    PortfolioOptions options;
    string tempFolder;
    string resumeText;
    string pdfPath;
    public PreviewForm(Dictionary<string, string> files, PortfolioOptions options, string resumeText, string pdfPath)
    {
        this.files = files;
        this.options = options;
        this.resumeText = resumeText;
        this.pdfPath = pdfPath;

        // Preview ke liye files temp folder mein likho
        tempFolder = Path.Combine(Path.GetTempPath(), "FolioAI", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempFolder);
        foreach (var f in files)
        {
            File.WriteAllText(Path.Combine(tempFolder, Path.GetFileName(f.Key)), f.Value, new UTF8Encoding(false));
        }

        BuildUI();
    }

    void BuildUI()
    {
        this.Text = "FolioAI - Portfolio Preview";
        this.WindowState = FormWindowState.Maximized;
        this.MinimumSize = new Size(900, 600);
        this.BackColor = ColorTranslator.FromHtml("#0F172A");

        Panel topBar = new Panel();
        topBar.Dock = DockStyle.Top;
        topBar.Height = 70;
        topBar.BackColor = ColorTranslator.FromHtml("#1E293B");

        btnBack.Text = "< Back";
        btnBack.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        btnBack.Size = new Size(110, 40);
        btnBack.Location = new Point(15, 15);
        btnBack.FlatStyle = FlatStyle.Flat;
        btnBack.FlatAppearance.BorderSize = 0;
        btnBack.BackColor = ColorTranslator.FromHtml("#475569");
        btnBack.ForeColor = Color.White;
        btnBack.Cursor = Cursors.Hand;
        btnBack.Click += (s, e) => AppNavigator.GoTo(new ResumeForm(resumeText, pdfPath), this);

        lblTitle.Text = "Portfolio Preview";
        lblTitle.Font = new Font("Segoe UI", 16, FontStyle.Bold);
        lblTitle.ForeColor = Color.White;
        lblTitle.AutoSize = true;
        lblTitle.Location = new Point(150, 10);

        lblInfo.Text = options.Describe() + "   |   " + files.Count + (files.Count == 1 ? " file" : " files");
        lblInfo.Font = new Font("Segoe UI", 10);
        lblInfo.ForeColor = ColorTranslator.FromHtml("#38BDF8");
        lblInfo.AutoSize = true;
        lblInfo.Location = new Point(152, 42);

        btnSave.Text = files.Count == 1 ? "Save as HTML" : "Save as ZIP";
        btnSave.Font = new Font("Segoe UI", 14, FontStyle.Bold);
        btnSave.Size = new Size(260, 54);
        btnSave.FlatStyle = FlatStyle.Flat;
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.BackColor = ColorTranslator.FromHtml("#22C55E");
        btnSave.ForeColor = Color.White;
        btnSave.Cursor = Cursors.Hand;
        btnSave.Click += BtnSave_Click;

        topBar.Controls.Add(btnBack);
        topBar.Controls.Add(lblTitle);
        topBar.Controls.Add(lblInfo);
        topBar.Controls.Add(btnSave);

        void PlaceSave()
        {
            btnSave.Location = new Point(topBar.ClientSize.Width - btnSave.Width - 20, 8);
        }
        topBar.Resize += (s, e) => PlaceSave();
        this.Shown += (s, e) => PlaceSave();
        PlaceSave();

        webView.Dock = DockStyle.Fill;
        this.Controls.Add(webView);
        this.Controls.Add(topBar);

        this.Load += async (s, e) =>
        {
            try
            {
                await webView.EnsureCoreWebView2Async();
                string indexPath = Path.Combine(tempFolder, "index.html");
                webView.CoreWebView2.Navigate(new Uri(indexPath).AbsoluteUri);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not show preview: " + ex.Message);
            }
        };

        // Band hone par temp files saaf karo
        this.FormClosed += (s, e) =>
        {
            try
            {
                webView.Dispose();
                Directory.Delete(tempFolder, true);
            }
            catch { }
        };
    }

    void BtnSave_Click(object? sender, EventArgs e)
    {
        bool single = files.Count == 1;

        using (SaveFileDialog dialog = new SaveFileDialog())
        {
            dialog.Title = "Where do you want to save your portfolio?";
            dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

            if (single)
            {
                dialog.Filter = "HTML file (*.html)|*.html";
                dialog.FileName = "portfolio.html";
            }
            else
            {
                dialog.Filter = "ZIP archive (*.zip)|*.zip";
                dialog.FileName = "portfolio.zip";
            }

            if (dialog.ShowDialog() != DialogResult.OK) return;

            try
            {
                if (single)
                {
                    File.WriteAllText(dialog.FileName, files.Values.First(), new UTF8Encoding(false));

                    var open = MessageBox.Show(
                        "Saved successfully!\n\nOpen it in your browser now?",
                        "FolioAI", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

                    if (open == DialogResult.Yes)
                    {
                        Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
                    }
                }
                else
                {
                    SaveZip(dialog.FileName);

                    MessageBox.Show(
                        "Saved successfully!\n\nExtract the ZIP and open index.html in your browser.",
                        "FolioAI", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Explorer mein file highlight karke dikhao
                    Process.Start("explorer.exe", "/select,\"" + dialog.FileName + "\"");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save the file: " + ex.Message);
            }
        }
    }

    void SaveZip(string zipPath)
    {
        using (FileStream fs = File.Create(zipPath))
        using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            foreach (var f in files)
            {
                ZipArchiveEntry entry = zip.CreateEntry(Path.GetFileName(f.Key));
                using (StreamWriter w = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
                {
                    w.Write(f.Value);
                }
            }
        }
    }
}