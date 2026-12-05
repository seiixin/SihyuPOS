#nullable enable
using Microsoft.Data.Sqlite;
using SihyuPOSPayroll.Data;
using SihyuPOSPayroll.Models;
using System;

namespace SihyuPOSPayroll.Services
{
    public sealed class CashSessionService
    {
        public CashSessionModel Open(decimal openingCash, string remarks = "")
        {
            if (openingCash < 0) throw new ArgumentOutOfRangeException(nameof(openingCash));
            using var conn = SqliteConnectionFactory.CreateOpenConnection();
            if (GetOpen(conn) != null) throw new InvalidOperationException("A cash session is already open.");
            using var cmd = conn.CreateCommand(); cmd.CommandText = "INSERT INTO cash_sessions (OpeningCash, Remarks) VALUES (@cash, @remarks); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@cash", (double)openingCash); cmd.Parameters.AddWithValue("@remarks", remarks); int id = Convert.ToInt32(cmd.ExecuteScalar());
            return Get(id)!;
        }

        public CashSessionModel? GetOpen() { using var conn = SqliteConnectionFactory.CreateOpenConnection(); return GetOpen(conn); }

        public CashSessionModel Close(decimal countedCash, string remarks = "")
        {
            using var conn = SqliteConnectionFactory.CreateOpenConnection(); var open = GetOpen(conn) ?? throw new InvalidOperationException("No open cash session.");
            using var expected = conn.CreateCommand(); expected.CommandText = "SELECT OpeningCash + COALESCE((SELECT SUM(cash_received - change_amount) FROM cash_reconciliation WHERE payment_method = 'Cash' AND recorded_at >= (SELECT OpenedAt FROM cash_sessions WHERE Id = @id)), 0) FROM cash_sessions WHERE Id = @id;"; expected.Parameters.AddWithValue("@id", open.Id); decimal expectedCash = Convert.ToDecimal(expected.ExecuteScalar());
            using var cmd = conn.CreateCommand(); cmd.CommandText = "UPDATE cash_sessions SET ExpectedCash = @expected, CountedCash = @counted, ClosedAt = datetime('now'), Remarks = @remarks WHERE Id = @id AND ClosedAt IS NULL;"; cmd.Parameters.AddWithValue("@expected", (double)expectedCash); cmd.Parameters.AddWithValue("@counted", (double)countedCash); cmd.Parameters.AddWithValue("@remarks", remarks); cmd.Parameters.AddWithValue("@id", open.Id); cmd.ExecuteNonQuery();
            return Get(open.Id)!;
        }

        public CashSessionModel? Get(int id)
        { using var conn = SqliteConnectionFactory.CreateOpenConnection(); using var cmd = conn.CreateCommand(); cmd.CommandText = "SELECT Id, OpenedAt, OpeningCash, ExpectedCash, CountedCash, ClosedAt, Remarks FROM cash_sessions WHERE Id = @id;"; cmd.Parameters.AddWithValue("@id", id); using var r = cmd.ExecuteReader(); return r.Read() ? Map(r) : null; }

        private static CashSessionModel? GetOpen(SqliteConnection conn)
        { using var cmd = conn.CreateCommand(); cmd.CommandText = "SELECT Id, OpenedAt, OpeningCash, ExpectedCash, CountedCash, ClosedAt, Remarks FROM cash_sessions WHERE ClosedAt IS NULL ORDER BY Id DESC LIMIT 1;"; using var r = cmd.ExecuteReader(); return r.Read() ? Map(r) : null; }
        private static CashSessionModel Map(SqliteDataReader r) => new() { Id = r.GetInt32(0), OpenedAt = DateTime.Parse(r.GetString(1)), OpeningCash = Convert.ToDecimal(r.GetValue(2)), ExpectedCash = r.IsDBNull(3) ? 0 : Convert.ToDecimal(r.GetValue(3)), CountedCash = r.IsDBNull(4) ? 0 : Convert.ToDecimal(r.GetValue(4)), ClosedAt = r.IsDBNull(5) ? null : DateTime.Parse(r.GetString(5)), Remarks = r.GetString(6) };
    }
}
