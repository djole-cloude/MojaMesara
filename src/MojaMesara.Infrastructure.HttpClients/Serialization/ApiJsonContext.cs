using System.Text.Json;
using System.Text.Json.Serialization;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Common;
using MojaMesara.Contracts.Products;
using MojaMesara.Contracts.Shops;

namespace MojaMesara.Infrastructure.HttpClients.Serialization;

/// <summary>
/// Source-generated JSON metadata for every request and response type the API clients use. Refit 17
/// never serializes by reflection: a type missing here fails at runtime with NotSupportedException.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(RegisterRequest))]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(CurrentUserDto))]
[JsonSerializable(typeof(Guid))]
[JsonSerializable(typeof(PagedResult<ShopSummaryDto>))]
[JsonSerializable(typeof(ShopSummaryDto))]
[JsonSerializable(typeof(ShopDto))]
[JsonSerializable(typeof(MyShopDto))]
[JsonSerializable(typeof(OpeningHoursDto))]
[JsonSerializable(typeof(SaveShopRequest))]
[JsonSerializable(typeof(IReadOnlyList<ProductDto>))]
[JsonSerializable(typeof(ProductDto))]
[JsonSerializable(typeof(IReadOnlyList<MyProductDto>))]
[JsonSerializable(typeof(MyProductDto))]
[JsonSerializable(typeof(SaveProductRequest))]
[JsonSerializable(typeof(SetProductAvailabilityRequest))]
[JsonSerializable(typeof(ProductCategory))]
[JsonSerializable(typeof(ProductUnit))]
public sealed partial class ApiJsonContext : JsonSerializerContext
{
}
