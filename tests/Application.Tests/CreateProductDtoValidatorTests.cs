using Application.DTOs;
using Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace Application.Tests;

public class CreateProductDtoValidatorTests
{
    private readonly CreateProductDtoValidator _validator = new();

    [Fact]
    public void Should_HaveError_When_ProductNameIsEmpty()
    {
        var result = _validator.TestValidate(new CreateProductDto { ProductName = "" });
        result.ShouldHaveValidationErrorFor(x => x.ProductName);
    }

    [Fact]
    public void Should_HaveError_When_ProductNameExceedsMaxLength()
    {
        var result = _validator.TestValidate(new CreateProductDto { ProductName = new string('a', 256) });
        result.ShouldHaveValidationErrorFor(x => x.ProductName);
    }

    [Fact]
    public void Should_NotHaveError_When_ProductNameIsValid()
    {
        var result = _validator.TestValidate(new CreateProductDto { ProductName = "Valid" });
        result.ShouldNotHaveAnyValidationErrors();
    }
}
