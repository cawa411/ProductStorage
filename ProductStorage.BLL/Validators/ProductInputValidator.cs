using FluentValidation;
using ProductStorage.BLL.Models;

namespace ProductStorage.BLL.Validators;

public class ProductInputValidator : AbstractValidator<ProductInput>
{
    public ProductInputValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200)
            .Must(name => name?.Contains('\0') != true)
            .WithMessage("'Name' не должно содержать нулевой символ.");
        RuleFor(x => x.Price).GreaterThan(0).PrecisionScale(18, 2, true);
        RuleFor(x => x.Weight).GreaterThan(0).Must(double.IsFinite).WithMessage("'Weight' должно быть конечным числом.");
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.WarehouseNumber).GreaterThan(0);
    }
}
