using ProductStorage.BLL.Models;

namespace ProductStorage.BLL;

public interface IProductService
{
    Guid Create(ProductInput input);

    void Update(Guid id, ProductInput input);

    ProductModel GetById(Guid id);

    PagedResult<ProductModel> GetList(GetProductsQuery query);
}
