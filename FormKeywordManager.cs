// FormKeywordManager.cs
using System;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;

namespace PKE_Labor04
{
    public partial class FormKeywordManager : Form
    {
        private Form1 mainForm;

        public FormKeywordManager(Form1 caller)
        {
            InitializeComponent();
            mainForm = caller;
            txtNewKeyword.KeyDown += TxtNewKeyword_KeyDown;
            this.Text = "Kulcsszó Kezelő";
        }

        private async void btnAddKeyword_Click(object sender, EventArgs e)
        {
            string newKeyword = txtNewKeyword.Text.Trim();
            if (string.IsNullOrWhiteSpace(newKeyword))
            {
                MessageBox.Show("Adjon meg egy kulcsszót!", "Figyelmeztetés", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool success = await mainForm.AddKeywordToDbAsync(newKeyword);

            if (success)
            {
                MessageBox.Show($"A(z) '{newKeyword}' kulcsszó sikeresen hozzáadva.", "Siker", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtNewKeyword.Clear();
            }
        }

        private void TxtNewKeyword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnAddKeyword_Click(sender, e);
            }
        }
    }
}