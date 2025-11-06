using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics; // Ennek itt kell lennie!
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SQLite;
using System.IO; // Szükséges a File.Exists és File.Delete műveletekhez

namespace PKE_Labor04
{
    public partial class Form1 : Form
    {
        // === Abszolút elérési utak ===
        private static readonly string AppFolderPath = @"C:\Users\Hunor\Documents\Egyetem masodik ev 2025-2026\GitHub\PKE_Labor\PKE_Labor04";
        private static readonly string DbFilePath = Path.Combine(AppFolderPath, "BlockedKeywords.sqlite");
        private static readonly string LogFilePath = Path.Combine(AppFolderPath, "BrowserLog.txt");
        private static readonly string ConnectionString = $"Data Source={DbFilePath};Version=3;";

        private List<string> blockedKeywords = new List<string>();

        public Form1()
        {
            // === JAVÍTVA: Logolás beállítása explicit névvel ===
            try
            {
                Directory.CreateDirectory(AppFolderPath);

                // === KÉRÉS TELJESÍTVE: Log fájl törlése indításkor ===
                // Biztosítjuk, hogy minden indításkor tiszta log fájl jöjjön létre.
                if (File.Exists(LogFilePath))
                {
                    File.Delete(LogFilePath);
                }
                // ======================================================

                // JAVÍTVA: Explicit hívás a névtér-ütközés elkerülésére
                var listener = new System.Diagnostics.TextWriterTraceListener(LogFilePath);
                System.Diagnostics.Trace.Listeners.Add(listener);
                System.Diagnostics.Trace.AutoFlush = true; // JAVÍTVA

                System.Diagnostics.Trace.WriteLine("--- Logolás elindítva: " + DateTime.Now + " ---"); // JAVÍTVA
            }
            catch (Exception ex)
            {
                // Ez a catch blokk kezeli azt az esetet is, ha a File.Delete nem sikerül (pl. file lock)
                MessageBox.Show($"Nem sikerült beállítani a logolást a '{LogFilePath}' fájlba. Hiba: {ex.Message}", "Logolási Hiba", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            InitializeComponent();
            this.webBrowser1.ScriptErrorsSuppressed = true;

            // JAVÍTVA: Indítási sorrend (Race condition)
            InitializeDatabaseSync();
            _ = LoadBlockedKeywordsFromDbAsync();

            txtUrl.Text = "https://github.com/95HNR";
            webBrowser1.Navigate(txtUrl.Text);

            txtUrl.KeyDown += TxtUrl_KeyDown;
            webBrowser1.Navigating += WebBrowser1_Navigating;

            // Gombok hozzáadása
            btnDeleteKeyword = new ToolStripButton();
            btnDeleteKeyword.DisplayStyle = ToolStripItemDisplayStyle.Text;
            btnDeleteKeyword.Text = "Kulcsszó törlése";
            btnDeleteKeyword.Click += BtnDeleteKeyword_Click;
            toolStrip1.Items.Add(btnDeleteKeyword);

            btnOpenAddForm = new ToolStripButton();
            btnOpenAddForm.DisplayStyle = ToolStripItemDisplayStyle.Text;
            btnOpenAddForm.Text = "Kulcsszavak hozzáadása/kezelése";
            btnOpenAddForm.Click += BtnOpenAddForm_Click;
            toolStrip1.Items.Add(btnOpenAddForm);
        }

        #region SQLite és Aszinkron Műveletek

        // Szinkron metódus a tábla létezésének biztosítására
        private void InitializeDatabaseSync()
        {
            using (var connection = new SQLiteConnection(ConnectionString))
            {
                try
                {
                    connection.Open();
                    string sql = @"
                        CREATE TABLE IF NOT EXISTS Keywords (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Word TEXT NOT NULL UNIQUE
                        );";
                    using (var command = new SQLiteCommand(sql, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                    // JAVÍTVA: Explicit hívás
                    System.Diagnostics.Trace.WriteLine("[INFO] Adatbázis inicializálás sikeres (InitializeDatabaseSync).");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.WriteLine($"[CRITICAL ERROR] Hiba az adatbázis inicializálásakor: {ex.Message}");
                    MessageBox.Show("KRITIKUS HIBA: Nem sikerült létrehozni az adatbázis táblát. Lásd a logot.", "Adatbázis hiba", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        public async Task LoadBlockedKeywordsFromDbAsync()
        {
            List<string> tempKeywords = new List<string>();

            await Task.Run(() =>
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();
                    string sql = "SELECT Word FROM Keywords ORDER BY Word";
                    using (var command = new SQLiteCommand(sql, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tempKeywords.Add(reader["Word"].ToString().ToLower());
                        }
                    }
                }
                // JAVÍTVA: Explicit hívás
                _ = Task.Run(() => System.Diagnostics.Trace.WriteLine($"[INFO] Betöltött kulcsszavak száma az adatbázisból: {tempKeywords.Count}"));
            });

            this.Invoke((MethodInvoker)delegate
            {
                blockedKeywords = tempKeywords;
                UpdateComboBox();
            });
        }

        private async Task DeleteKeywordFromDbAsync(string keyword)
        {
            await Task.Run(() =>
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();
                    string sql = "DELETE FROM Keywords WHERE Word = @Word";
                    using (var command = new SQLiteCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Word", keyword);
                        int rowsAffected = command.ExecuteNonQuery();
                        // JAVÍTVA: Explicit hívás
                        _ = Task.Run(() => System.Diagnostics.Trace.WriteLine($"[INFO] Törölt kulcsszó az adatbázisból: {keyword}. Érintett sorok: {rowsAffected}"));
                    }
                }
            });
            await LoadBlockedKeywordsFromDbAsync();
        }

        public async Task<bool> AddKeywordToDbAsync(string keyword)
        {
            string lowerKeyword = keyword.Trim().ToLower();
            if (string.IsNullOrWhiteSpace(lowerKeyword)) return false;

            bool success = false;
            await Task.Run(() =>
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    try
                    {
                        connection.Open();
                        string sql = "INSERT INTO Keywords (Word) VALUES (@Word)";
                        using (var command = new SQLiteCommand(sql, connection))
                        {
                            command.Parameters.AddWithValue("@Word", lowerKeyword);
                            command.ExecuteNonQuery();
                            success = true;
                            _ = Task.Run(() => System.Diagnostics.Trace.WriteLine($"[INFO] Új kulcsszó hozzáadva az adatbázishoz: {lowerKeyword}"));
                        }
                    }
                    catch (SQLiteException ex) when (ex.Message.Contains("constraint failed"))
                    {
                        MessageBox.Show("A kulcsszó már létezik az adatbázisban!", "Hozzáadás hiba", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        _ = Task.Run(() => System.Diagnostics.Trace.WriteLine($"[WARN] Duplikált kulcsszó kísérlet: {lowerKeyword}"));
                    }
                    catch (Exception ex)
                    {
                        _ = Task.Run(() => System.Diagnostics.Trace.WriteLine($"[ERROR] Hiba a kulcsszó hozzáadásakor: {ex.Message}"));
                    }
                }
            });

            if (success)
            {
                await LoadBlockedKeywordsFromDbAsync();
            }
            return success;
        }

        #endregion

        #region Böngésző Navigáció és Blokkolás Logika

        private void TxtUrl_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                webBrowser1.Navigate(txtUrl.Text);
            }
        }

        private void btnNavigate_Click(object sender, EventArgs e)
        {
            _ = Task.Run(() => System.Diagnostics.Trace.WriteLine("[NAV] Navigálás gomb megnyomva: " + txtUrl.Text));
            webBrowser1.Navigate(txtUrl.Text);
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            if (webBrowser1.CanGoBack)
            {
                _ = Task.Run(() => System.Diagnostics.Trace.WriteLine("[NAV] Vissza navigált (Back)"));
                webBrowser1.GoBack();
            }
        }

        private void btnForward_Click(object sender, EventArgs e)
        {
            if (webBrowser1.CanGoForward)
            {
                _ = Task.Run(() => System.Diagnostics.Trace.WriteLine("[NAV] Előre navigált (Forward)"));
                webBrowser1.GoForward();
            }
        }

        private void btnHome_Click(object sender, EventArgs e)
        {
            _ = Task.Run(() => System.Diagnostics.Trace.WriteLine("[NAV] Kezdőlap gomb megnyomva"));
            webBrowser1.Navigate("https://github.com/95HNR");
        }

        private void webBrowser1_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
        {
            if (e.Url.Equals(webBrowser1.Url))
            {
                txtUrl.Text = webBrowser1.Url.ToString();
                _ = Task.Run(() => System.Diagnostics.Trace.WriteLine("[NAV] Betöltés sikeres: " + txtUrl.Text));
            }
        }

        private void WebBrowser1_Navigating(object sender, WebBrowserNavigatingEventArgs e)
        {
            string url = e.Url.ToString().ToLower();

            Task<bool> task = IsBlockedUrlAsync(url);
            bool isBlocked = task.Result;

            if (isBlocked)
            {
                MessageBox.Show("Ez az oldal blokkolva lett, mert tiltott kulcsszót tartalmaz!", "Hozzáférés Blokkolva", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
                _ = Task.Run(() => System.Diagnostics.Trace.WriteLine("[BLOCK] Blokkolt URL kísérlet: " + url));
            }
            else
            {
                _ = Task.Run(() => System.Diagnostics.Trace.WriteLine("[NAV] Navigálás: " + url));
            }
        }

        private Task<bool> IsBlockedUrlAsync(string url)
        {
            return Task.Run(() =>
            {
                return blockedKeywords.Any(k => url.Contains(k));
            });
        }

        #endregion

        #region Kulcsszókezelő UI

        private void BtnOpenAddForm_Click(object sender, EventArgs e)
        {
            FormKeywordManager managerForm = new FormKeywordManager(this);
            managerForm.ShowDialog();
        }

        private async void BtnDeleteKeyword_Click(object sender, EventArgs e)
        {
            if (cmbBlockedWords.SelectedItem == null)
            {
                MessageBox.Show("Válasszon ki egy kulcsszót a törléshez!", "Figyelmeztetés", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string keywordToDelete = cmbBlockedWords.SelectedItem.ToString();

            if (MessageBox.Show($"Biztosan törölni szeretné a kulcsszót: **{keywordToDelete}**?", "Törlés megerősítése", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                await DeleteKeywordFromDbAsync(keywordToDelete);
                MessageBox.Show("A kulcsszó sikeresen törölve lett!", "Siker", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void UpdateComboBox()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new MethodInvoker(UpdateComboBox));
                return;
            }

            cmbBlockedWords.Items.Clear();
            foreach (var word in blockedKeywords)
            {
                cmbBlockedWords.Items.Add(word);
            }
            if (cmbBlockedWords.Items.Count > 0)
                cmbBlockedWords.SelectedIndex = 0;
            else
                cmbBlockedWords.Text = "Nincs blokkolt kulcsszó";
        }
        #endregion
    }
}