using System.Data;
using Dapper;
using Npgsql;
using ProductStorage.DAL.Models;

namespace ProductStorage.DAL;

public sealed class PostgresProductRepository(NpgsqlDataSource dataSource) : IProductRepository
{
    private const string Columns = """
        id AS "Id", name AS "Name", price AS "Price", weight AS "Weight",
        type AS "Type", created_at AS "CreatedAt", warehouse_number AS "WarehouseNumber"
        """;

    private const string Filter = """
        WHERE (CAST(@CreatedFrom AS timestamptz) IS NULL OR created_at >= @CreatedFrom)
          AND (CAST(@CreatedTo AS timestamptz) IS NULL OR created_at < @CreatedTo)
          AND (CAST(@Type AS integer) IS NULL OR type = @Type)
          AND (CAST(@WarehouseNumber AS integer) IS NULL OR warehouse_number = @WarehouseNumber)
        """;

    public Guid Add(Product product)
    {
        using var connection = dataSource.OpenConnection();
        return connection.QuerySingle<Guid>(
            """
            INSERT INTO products (id, name, price, weight, type, created_at, warehouse_number)
            VALUES (@Id, @Name, @Price, @Weight, @Type, @CreatedAt, @WarehouseNumber)
            RETURNING id;
            """,
            new
            {
                product.Id,
                product.Name,
                product.Price,
                product.Weight,
                Type = (int)product.Type,
                product.CreatedAt,
                product.WarehouseNumber
            });
    }

    public bool Update(Guid id, string name, decimal price, double weight, ProductType type, int warehouseNumber)
    {
        using var connection = dataSource.OpenConnection();
        var rows = connection.Execute(
            """
            UPDATE products
            SET name = @Name, price = @Price, weight = @Weight, type = @Type, warehouse_number = @WarehouseNumber
            WHERE id = @Id;
            """,
            new { Id = id, Name = name, Price = price, Weight = weight, Type = (int)type, WarehouseNumber = warehouseNumber });

        return rows > 0;
    }

    public Product? GetById(Guid id)
    {
        using var connection = dataSource.OpenConnection();
        return connection.QuerySingleOrDefault<ProductRow>(
            $"SELECT {Columns} FROM products WHERE id = @Id;", new { Id = id })?.ToProduct();
    }

    public (List<Product> Items, int TotalCount) Find(ProductFilter filter, int skip, int take)
    {
        DateTime? createdFrom = filter.CreatedDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        DateTime? createdTo = filter.CreatedDate is null || filter.CreatedDate == DateOnly.MaxValue
            ? null
            : createdFrom!.Value.AddDays(1);

        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.RepeatableRead);
        using var results = connection.QueryMultiple(
            $"""
            SELECT count(*)::integer FROM products {Filter};
            SELECT {Columns} FROM products {Filter}
            ORDER BY created_at, id
            LIMIT @Take OFFSET @Skip;
            """,
            new
            {
                CreatedFrom = createdFrom,
                CreatedTo = createdTo,
                Type = (int?)filter.Type,
                filter.WarehouseNumber,
                Skip = skip,
                Take = take
            },
            transaction);

        var totalCount = results.ReadSingle<int>();
        var items = results.Read<ProductRow>().Select(row => row.ToProduct()).ToList();
        transaction.Commit();

        return (items, totalCount);
    }

    private sealed record ProductRow(
        Guid Id, string Name, decimal Price, double Weight, int Type, DateTime CreatedAt, int WarehouseNumber)
    {
        public Product ToProduct() => new(Id, Name, Price, Weight, (ProductType)Type, CreatedAt, WarehouseNumber);
    }
}
