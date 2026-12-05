using System.Linq.Expressions;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using CategoryDto = MojaMesara.Contracts.Products.ProductCategory;
using DomainCategory = MojaMesara.Domain.Aggregates.Products.ProductCategory;
using DomainUnit = MojaMesara.Domain.Aggregates.Products.ProductUnit;
using UnitDto = MojaMesara.Contracts.Products.ProductUnit;

namespace MojaMesara.Application.Mappers;

/// <summary>
/// Product ↔ contract mapping. The projections are expressions, not extension methods, so EF Core translates
/// them to a column list (see <see cref="ShopMapper"/>). The enums exist twice (Domain cannot reference
/// Contracts) with the same numbers, so a cast maps them and the database reads the stored number unchanged.
/// There is no <c>MapToEntity()</c>: a <see cref="Product"/> is only built through its factory or changed
/// through its intent methods.
/// </summary>
internal static class ProductMapper
{
    /// <summary>Translatable projection to the public product, for repository reads.</summary>
    internal static Expression<Func<Product, ProductDto>> ToDtoProjection { get; } = product => new ProductDto
    {
        ProductId = product.Id.Value,
        ShopId = product.ShopId.Value,
        Name = product.Name,
        Category = (CategoryDto)(int)product.Category,
        Description = product.Description,
        Price = product.Price,
        Unit = (UnitDto)(int)product.Unit,
        IsAvailable = product.IsAvailable,
        CreatedAt = product.CreatedAt,
        ChangedAt = product.ChangedAt,
    };

    /// <summary>Translatable projection to a row of the owner's own list, for repository reads.</summary>
    internal static Expression<Func<Product, MyProductDto>> ToMyProductProjection { get; } = product => new MyProductDto
    {
        ProductId = product.Id.Value,
        Details = new SaveProductRequest
        {
            Name = product.Name,
            Category = (CategoryDto)(int)product.Category,
            Description = product.Description,
            Price = product.Price,
            Unit = (UnitDto)(int)product.Unit,
            IsAvailable = product.IsAvailable,
        },
        CreatedAt = product.CreatedAt,
        ChangedAt = product.ChangedAt,
    };

    // Declared after the projections on purpose: static initializers run in textual order.
    private static Func<Product, MyProductDto> CompiledToMyProductDto { get; } = ToMyProductProjection.Compile();

    /// <summary>In-memory mapping of a loaded product, the same shape as <see cref="ToMyProductProjection"/>.</summary>
    internal static MyProductDto MapToMyProductDto(this Product product) => CompiledToMyProductDto(product);

    /// <summary>The domain category with the same number; the aggregate rejects a number it does not know.</summary>
    internal static DomainCategory MapToDomain(this CategoryDto category) => (DomainCategory)(int)category;

    /// <summary>The domain unit with the same number; the aggregate rejects a number it does not know.</summary>
    internal static DomainUnit MapToDomain(this UnitDto unit) => (DomainUnit)(int)unit;
}
