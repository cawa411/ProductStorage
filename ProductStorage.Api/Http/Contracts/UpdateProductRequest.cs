using ProductStorage.DAL.Models;

namespace ProductStorage.Api.Http.Contracts;

public record UpdateProductRequest(
    string Name,
    decimal Price,
    double Weight,
    ProductType Type,
    int WarehouseNumber);
