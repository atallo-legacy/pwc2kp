using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FullExportPwc
{
    public partial class MainForm : Form
    {
        private CancellationTokenSource export;

        public MainForm()
        {
            InitializeComponent();
            fileTextBox.Text = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "export.csv");
        }

        private void browseButton_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Export to";
                dialog.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
                dialog.DefaultExt = "csv";
                dialog.OverwritePrompt = false; // Asked when exporting

                try
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(fileTextBox.Text);
                    dialog.FileName = Path.GetFileName(fileTextBox.Text);
                }
                catch (ArgumentException)
                {
                    // What is written is not a valid path: open the default folder
                }

                if (dialog.ShowDialog(this) == DialogResult.OK) fileTextBox.Text = dialog.FileName;
            }
        }

        private async void exportButton_Click(object sender, EventArgs e)
        {
            string fileName = fileTextBox.Text.Trim();

            if (fileName == "")
            {
                ShowMessage("Choose the file to export to.", MessageBoxIcon.Warning);
                return;
            }

            if (File.Exists(fileName) && MessageBox.Show(this,
                fileName + Environment.NewLine + "already exists. Do you want to replace it?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            SetExporting(true);
            export = new CancellationTokenSource();
            try
            {
                IProgress<string> progress = new Progress<string>(text => statusLabel.Text = text);
                CancellationToken cancellation = export.Token;
                int entries = await Task.Run(() => CsvExporter.Export(fileName, progress, cancellation));

                statusLabel.Text = "Entries exported: " + entries;
                ShowMessage("Entries exported: " + entries + Environment.NewLine + fileName + Environment.NewLine +
                    Environment.NewLine + "This file contains your passwords without encryption. " +
                    "Delete it as soon as you have imported it.", MessageBoxIcon.Information);
            }
            catch (OperationCanceledException)
            {
                statusLabel.Text = "Export canceled.";
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Export failed.";
                ShowMessage(ex.Message, MessageBoxIcon.Error);
            }
            finally
            {
                bool closing = export.IsCancellationRequested;
                export.Dispose();
                export = null;
                SetExporting(false);
                if (closing) Close();
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (export == null) return;

            // Let the export stop and delete its incomplete file. The form is closed afterwards.
            export.Cancel();
            e.Cancel = true;
        }

        private void SetExporting(bool exporting)
        {
            fileTextBox.Enabled = !exporting;
            browseButton.Enabled = !exporting;
            exportButton.Enabled = !exporting;
        }

        private void ShowMessage(string text, MessageBoxIcon icon)
        {
            MessageBox.Show(this, text, Text, MessageBoxButtons.OK, icon);
        }
    }
}
