using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using ProductStorage.BLL;
using ProductStorage.BLL.Models;
using DomainProductType = ProductStorage.DAL.Models.ProductType;

namespace ProductStorage.Api.Grpc;

public class ProductsGrpcService(IProductService productService) : Products.ProductsBase
{
    private const int DefaultPageSize = 20;

    public override Task<CreateProductResponse> CreateProduct(CreateProductRequest request, ServerCallContext context)
    {
        var id = productService.Create(new ProductInput(
            request.Name,
            ToPrice(request.Price),
            request.Weight,
            (DomainProductType)request.Type,
            request.WarehouseNumber));

        return Task.FromResult(new CreateProductResponse { Id = id.ToString() });
    }

    public override Task<Empty> UpdateProduct(UpdateProductRequest request, ServerCallContext context)
    {
        var id = ParseId(request.Id);
        productService.Update(id, new ProductInput(
            request.Name,
            ToPrice(request.Price),
            request.Weight,
            (DomainProductType)request.Type,
            request.WarehouseNumber));

        return Task.FromResult(new Empty());
    }

    public override Task<GetProductsResponse> GetProducts(GetProductsRequest request, ServerCallContext context)
    {
        var result = productService.GetList(new GetProductsQuery(
            request.HasCreatedDate ? ParseDate(request.CreatedDate) : null,
            request.HasType ? (DomainProductType)request.Type : null,
            request.HasWarehouseNumber ? request.WarehouseNumber : null,
            request.Page == 0 ? 1 : request.Page,
            request.PageSize == 0 ? DefaultPageSize : request.PageSize));

        var response = new GetProductsResponse
        {
            TotalCount = result.TotalCount,
            Page = result.Page,
            PageSize = result.PageSize,
        };
        response.Items.AddRange(result.Items.Select(ToReply));

        return Task.FromResult(response);
    }

    public override Task<ProductReply> GetProductById(GetProductByIdRequest request, ServerCallContext context)
    {
        return Task.FromResult(ToReply(productService.GetById(ParseId(request.Id))));
    }

    private static Guid ParseId(string value)
    {
        if (!Guid.TryParse(value, out var id))
            throw new RpcException(new Status(StatusCode.InvalidArgument, $"Некорректный Id: \"{value}\"."));

        return id;
    }

    private static decimal ToPrice(double value)
    {
        var text = value.ToString("R", CultureInfo.InvariantCulture);
        if (!decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var price))
            throw new RpcException(new Status(StatusCode.InvalidArgument, $"Некорректная цена: {text}."));

        var rounded = decimal.Round(price, 2);
        if (price == rounded || Math.Abs(price - rounded) > 0.000000001m)
            return price;

        var roundedValue = (double)rounded;
        if (value >= Math.BitDecrement(roundedValue) && value <= Math.BitIncrement(roundedValue))
            return rounded;

        return price;
    }

    private static DateOnly ParseDate(string value)
    {
        if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new RpcException(new Status(StatusCode.InvalidArgument, $"Некорректная дата: \"{value}\", ожидается yyyy-MM-dd."));

        return date;
    }

    private static ProductReply ToReply(ProductModel product) => new()
    {
        Id = product.Id.ToString(),
        Name = product.Name,
        Price = (double)product.Price,
        Weight = product.Weight,
        Type = (ProductType)product.Type,
        CreatedAt = Timestamp.FromDateTime(DateTime.SpecifyKind(product.CreatedAt, DateTimeKind.Utc)),
        WarehouseNumber = product.WarehouseNumber,
    };
}
