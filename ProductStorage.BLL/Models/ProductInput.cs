using ProductStorage.DAL.Models;

namespace ProductStorage.BLL.Models;

public record ProductInput(
    string Name,
    decimal Price,
    double Weight,
    ProductType Type,
    int WarehouseNumber);
