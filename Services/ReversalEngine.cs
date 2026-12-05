#nullable enable
using Microsoft.Data.Sqlite;
using SihyuPOSPayroll.Data;
using SihyuPOSPayroll.Models;
using System;
using System.Collections.Generic;

namespace SihyuPOSPayroll.Services
{
    /// <summary>Restores the stock consumed by a paid order during a void/refund.</summary>
    public sealed class ReversalEngine
    {
        public void ApplyWithinTransaction(SqliteConnection conn, SqliteTransaction tx,
            IEnumerable<OrderItemModel> items, OrderType orderType)
        {
            if (SettingsService.Instance.CurrentMode == SystemMode.StoreMode)
            {
                foreach (var item in items)
                    RestoreInventory(conn, tx, item.ProductId, item.Quantity, "Receipt void/refund");
                return;
            }

            foreach (var item in items)
            {
                var recipes = new List<(int IngredientId, decimal Quantity)>();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "SELECT IngredientId, QuantityPerServing FROM IngredientRecipes WHERE MenuItemId=@id;";
                    cmd.Parameters.AddWithValue("@id", item.ProductId);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                        recipes.Add((reader.GetInt32(0), Convert.ToDecimal(reader.GetValue(1)) * item.Quantity));
                }

                foreach (var (ingredientId, quantity) in recipes)
                {
                    using var batch = conn.CreateCommand();
                    batch.Transaction = tx;
                    batch.CommandText = @"
                        INSERT INTO IngredientBatches (IngredientId, BatchQuantity, YieldPerBatch)
                        VALUES (@id, @quantity, @quantity);";
                    batch.Parameters.AddWithValue("@id", ingredientId);
                    batch.Parameters.AddWithValue("@quantity", (double)quantity);
                    batch.ExecuteNonQuery();
                }

                if (orderType == OrderType.TakeOut)
                {
                    using var packaging = conn.CreateCommand();
                    packaging.Transaction = tx;
                    packaging.CommandText = @"
                        SELECT InventoryItemId, QuantityPerOrder
                        FROM PackagingMaterials WHERE MenuItemId=@id;";
                    packaging.Parameters.AddWithValue("@id", item.ProductId);
                    using var reader = packaging.ExecuteReader();
                    var rows = new List<(int Id, int Quantity)>();
                    while (reader.Read()) rows.Add((reader.GetInt32(0), reader.GetInt32(1) * item.Quantity));
                    reader.Close();
                    foreach (var row in rows)
                        RestoreInventory(conn, tx, row.Id, row.Quantity, "Receipt void/refund packaging");
                }
            }
        }

        private static void RestoreInventory(SqliteConnection conn, SqliteTransaction tx,
            int itemId, int quantity, string remarks)
        {
            if (quantity <= 0) return;
            using var update = conn.CreateCommand();
            update.Transaction = tx;
            update.CommandText = "UPDATE inventory_items SET Quantity=Quantity+@qty, UpdatedAt=datetime('now') WHERE Id=@id;";
            update.Parameters.AddWithValue("@qty", quantity);
            update.Parameters.AddWithValue("@id", itemId);
            if (update.ExecuteNonQuery() == 0)
                throw new InvalidOperationException($"Cannot restore missing inventory item {itemId}.");

            using var after = conn.CreateCommand();
            after.Transaction = tx;
            after.CommandText = "SELECT Quantity, Cost FROM inventory_items WHERE Id=@id;";
            after.Parameters.AddWithValue("@id", itemId);
            using var reader = after.ExecuteReader();
            if (!reader.Read()) throw new InvalidOperationException($"Cannot read restored inventory item {itemId}.");
            var quantityAfter = reader.GetInt32(0);
            var cost = Convert.ToDecimal(reader.GetValue(1));
            reader.Close();

            using var movement = conn.CreateCommand();
            movement.Transaction = tx;
            movement.CommandText = @"
                INSERT INTO inventory_movements
                    (InventoryItemId, QuantityDelta, QuantityAfter, UnitCost, TotalCost,
                     MovementType, Supplier, Remarks)
                VALUES (@id, @delta, @after, @cost, @total, 'Void/Refund', '', @remarks);";
            movement.Parameters.AddWithValue("@id", itemId);
            movement.Parameters.AddWithValue("@delta", quantity);
            movement.Parameters.AddWithValue("@after", quantityAfter);
            movement.Parameters.AddWithValue("@cost", (double)cost);
            movement.Parameters.AddWithValue("@total", (double)(quantity * cost));
            movement.Parameters.AddWithValue("@remarks", remarks);
            movement.ExecuteNonQuery();
        }
    }
}
