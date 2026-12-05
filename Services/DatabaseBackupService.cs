#nullable enable
using Microsoft.Data.Sqlite;
using SihyuPOSPayroll.Data;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace SihyuPOSPayroll.Services
{
    public sealed class DatabaseBackupService
    {
        public string DatabasePath => SqliteConnectionFactory.DatabasePath;

        public void BackupDatabase(string destinationPath)
        {
            EnsureAdmin();
            using var source = SqliteConnectionFactory.CreateOpenConnection();
            var destinationBuilder = new SqliteConnectionStringBuilder { DataSource = destinationPath };
            using var destination = new SqliteConnection(destinationBuilder.ToString());
            destination.Open();
            source.BackupDatabase(destination);
        }

        public void RestoreDatabase(string backupPath)
        {
            EnsureAdmin();
            if (!File.Exists(backupPath)) throw new FileNotFoundException("Backup file was not found.", backupPath);
            if (string.Equals(Path.GetFullPath(backupPath), Path.GetFullPath(DatabasePath), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose a backup file different from the active database.");

            using var source = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = backupPath }.ToString());
            source.Open();
            using var target = SqliteConnectionFactory.CreateOpenConnection();
            source.BackupDatabase(target);
        }

        public void ExportRequestedData(string zipPath)
        {
            EnsureAdmin();
            using var conn = SqliteConnectionFactory.CreateOpenConnection();
            using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);

            AddQueryCsv(archive, conn, "inventory.csv", @"
                SELECT Id, Barcode, ProductName, CategoryName, Quantity, Cost, Price, ExpiryDate, CreatedAt, UpdatedAt
                FROM inventory_items ORDER BY ProductName;");
            AddQueryCsv(archive, conn, "sales.csv", @"
                SELECT o.id AS OrderId, r.id AS ReceiptId, o.created_at AS SaleDate,
                       o.total_amount AS TotalAmount, o.payment_status AS PaymentStatus,
                       o.payment_method AS PaymentMethod, o.cash_received AS CashReceived,
                       o.change_amount AS ChangeAmount, o.payment_remarks AS Remarks,
                       r.status AS ReceiptStatus, r.void_reason AS VoidReason
                FROM orders o LEFT JOIN receipts r ON r.order_id=o.id
                ORDER BY o.created_at DESC;");
            AddQueryCsv(archive, conn, "employees.csv", @"
                SELECT * FROM employees ORDER BY id;");
            AddQueryCsv(archive, conn, "payroll.csv", @"
                SELECT * FROM payroll ORDER BY end_date DESC;");
        }

        private static void AddQueryCsv(ZipArchive archive, SqliteConnection conn, string fileName, string sql)
        {
            using var command = conn.CreateCommand();
            command.CommandText = sql;
            using var reader = command.ExecuteReader();
            var builder = new StringBuilder();
            var headers = Enumerable.Range(0, reader.FieldCount).Select(i => Escape(reader.GetName(i)));
            builder.AppendLine(string.Join(",", headers));
            while (reader.Read())
            {
                var row = new string[reader.FieldCount];
                for (var i = 0; i < reader.FieldCount; i++)
                    row[i] = Escape(reader.IsDBNull(i) ? string.Empty : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture) ?? string.Empty);
                builder.AppendLine(string.Join(",", row));
            }

            var entry = archive.CreateEntry(fileName, CompressionLevel.Fastest);
            using var stream = entry.Open();
            using var writer = new StreamWriter(stream, new UTF8Encoding(true));
            writer.Write(builder.ToString());
        }

        private static string Escape(string value)
        {
            return value.Contains(',') || value.Contains('"') || value.Contains('\r') || value.Contains('\n')
                ? '"' + value.Replace("\"", "\"\"") + '"'
                : value;
        }

        private static void EnsureAdmin()
        {
            if (!Helpers.Session.IsAdmin)
                throw new UnauthorizedAccessException("Only an administrator can manage database backups.");
        }
    }
}
