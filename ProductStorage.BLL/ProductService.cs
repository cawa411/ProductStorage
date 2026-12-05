using FluentValidation;
using ProductStorage.BLL.Exceptions;
using ProductStorage.BLL.Models;
using ProductStorage.DAL;
using ProductStorage.DAL.Models;

namespace ProductStorage.BLL;

public class ProductService(
    IProductRepository repository,
    IValidator<ProductInput> productValidator,
    IValidator<GetProductsQuery> listValidator) : IProductService
{
    public Guid Create(ProductInput input)
    {
        productValidator.ValidateAndThrow(input);

        var product = new Product(
            Guid.NewGuid(),
            input.Name.Trim(),
            input.Price,
            input.Weight,
            input.Type,
            DateTime.UtcNow,
            input.WarehouseNumber);

        return repository.Add(product);
    }

    public void Update(Guid id, ProductInput input)
    {
        productValidator.ValidateAndThrow(input);

        var updated = repository.Update(
            id,
            input.Name.Trim(),
            input.Price,
            input.Weight,
            input.Type,
            input.WarehouseNumber);

        if (!updated)
            throw new ProductNotFoundException(id);
    }

    public ProductModel GetById(Guid id)
    {
        var product = repository.GetById(id) ?? throw new ProductNotFoundException(id);
        return ToModel(product);
    }

    public PagedResult<ProductModel> GetList(GetProductsQuery query)
    {
        listValidator.ValidateAndThrow(query);

        var filter = new ProductFilter(query.CreatedDate, query.Type, query.WarehouseNumber);
        var skip = (int)Math.Min((long)(query.Page - 1) * query.PageSize, int.MaxValue);
        var (items, totalCount) = repository.Find(filter, skip, query.PageSize);

        return new PagedResult<ProductModel>(items.Select(ToModel).ToList(), totalCount, query.Page, query.PageSize);
    }

    private static ProductModel ToModel(Product product) => new(
        product.Id,
        product.Name,
        product.Price,
        product.Weight,
        product.Type,
        product.CreatedAt,
        product.WarehouseNumber);
}
