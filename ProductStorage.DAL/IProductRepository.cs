using ProductStorage.DAL.Models;

namespace ProductStorage.DAL;

public interface IProductRepository
{
    Guid Add(Product product);

    bool Update(Guid id, string name, decimal price, double weight, ProductType type, int warehouseNumber);

    Product? GetById(Guid id);

    (List<Product> Items, int TotalCount) Find(ProductFilter filter, int skip, int take);
}
