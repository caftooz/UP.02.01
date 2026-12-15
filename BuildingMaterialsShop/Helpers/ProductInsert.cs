using System;
using System.Data;
using System.Data.SqlClient;

namespace BuildingMaterialsShop.Helpers
{
    internal static class ProductInsert
    {
        // В билете требуется MAX(Id)+1 даже после удаления последнего товара.
        // Сохраняем существующую IDENTITY-схему и EDMX, явно задавая ID только при вставке.
        /// <summary>Вставляет товар с идентификатором, равным максимальному существующему ID плюс один.</summary>
        /// <param name="context">Контекст для подключения к SQL Server.</param>
        /// <param name="product">Проверенные данные нового товара.</param>
        /// <remarks>Транзакция и блокировка защищают вычисление идентификатора от параллельной вставки.</remarks>
        public static void Save(BuildingMaterialsShopEntities context, Products product)
        {
            var connection = (SqlConnection)context.Database.Connection;
            connection.Open();
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"
SET IDENTITY_INSERT dbo.Products ON;
BEGIN TRY
    INSERT INTO dbo.Products
        (Id, Article, Name, UnitId, Price, SupplierId, ManufacturerId,
         CategoryId, Discount, Quantity, Description, ImagePath)
    SELECT ISNULL(MAX(Id), 0) + 1, @Article, @Name, @UnitId, @Price,
           @SupplierId, @ManufacturerId, @CategoryId, @Discount,
           @Quantity, @Description, @ImagePath
    FROM dbo.Products WITH (TABLOCKX, HOLDLOCK);
    SET IDENTITY_INSERT dbo.Products OFF;
END TRY
BEGIN CATCH
    SET IDENTITY_INSERT dbo.Products OFF;
    THROW;
END CATCH;";
                command.Parameters.Add("@Article", SqlDbType.NVarChar, 20).Value = product.Article;
                command.Parameters.Add("@Name", SqlDbType.NVarChar, 255).Value = product.Name;
                command.Parameters.Add("@UnitId", SqlDbType.Int).Value = product.UnitId;
                command.Parameters.Add("@SupplierId", SqlDbType.Int).Value = product.SupplierId;
                command.Parameters.Add("@ManufacturerId", SqlDbType.Int).Value = product.ManufacturerId;
                command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = product.CategoryId;
                command.Parameters.Add("@Quantity", SqlDbType.Int).Value = product.Quantity;
                var price = command.Parameters.Add("@Price", SqlDbType.Decimal);
                price.Precision = 10;
                price.Scale = 2;
                price.Value = product.Price;
                var discount = command.Parameters.Add("@Discount", SqlDbType.Decimal);
                discount.Precision = 5;
                discount.Scale = 2;
                discount.Value = product.Discount;
                command.Parameters.Add("@Description", SqlDbType.NVarChar, -1).Value = product.Description;
                command.Parameters.Add("@ImagePath", SqlDbType.NVarChar, 255).Value =
                    (object)product.ImagePath ?? DBNull.Value;
                command.ExecuteNonQuery();
                transaction.Commit();
            }
        }
    }
}
