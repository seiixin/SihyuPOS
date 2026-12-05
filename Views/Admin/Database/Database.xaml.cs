using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using SihyuPOSPayroll.Services;

namespace SihyuPOSPayroll.Views.Admin.Database
{
    public partial class Database : UserControl
    {
        private readonly DatabaseBackupService _service = new();

        public Database()
        {
            InitializeComponent();
            DatabasePathText.Text = _service.DatabasePath;
        }

        private void Backup_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Save Full Database Backup",
                Filter = "SQLite database backup (*.db)|*.db",
                FileName = $"sihyupos_backup_{DateTime.Now:yyyyMMdd_HHmmss}.db",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog() != true) return;

            try
            {
                _service.BackupDatabase(dialog.FileName);
                StatusText.Text = $"Backup created: {dialog.FileName}";
                MessageBox.Show("Full database backup completed successfully.", "Database Backup",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { ShowError("Backup failed", ex); }
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Export Inventory, Sales, Employees, and Payroll",
                Filter = "ZIP archive (*.zip)|*.zip",
                FileName = $"sihyupos_data_{DateTime.Now:yyyyMMdd_HHmmss}.zip",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog() != true) return;

            try
            {
                _service.ExportRequestedData(dialog.FileName);
                StatusText.Text = $"Data export created: {dialog.FileName}";
                MessageBox.Show("Inventory, sales, employee, and payroll exports completed.", "Data Export",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { ShowError("Export failed", ex); }
        }

        private void Restore_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select Full Database Backup",
                Filter = "SQLite database backup (*.db)|*.db|All files (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false
            };
            if (dialog.ShowDialog() != true) return;

            var confirm = MessageBox.Show(
                "Restore this backup? Current data will be replaced. A safety backup will be created first, and the app must be restarted afterward.",
                "Confirm Database Restore", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var folder = Path.GetDirectoryName(_service.DatabasePath) ?? AppContext.BaseDirectory;
                var safetyBackup = Path.Combine(folder, $"sihyupos_before_restore_{DateTime.Now:yyyyMMdd_HHmmss}.db");
                _service.BackupDatabase(safetyBackup);
                _service.RestoreDatabase(dialog.FileName);

                StatusText.Text = $"Restore completed. Safety backup: {safetyBackup}. Restart the application.";
                MessageBox.Show($"Restore completed. Please restart the application.\n\nSafety backup:\n{safetyBackup}",
                    "Database Restored", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { ShowError("Restore failed", ex); }
        }

        private static void ShowError(string title, Exception ex) =>
            MessageBox.Show($"{title}.\n{ex.Message}", "Database", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
