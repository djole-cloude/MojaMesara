using System.Text.Json.Serialization;

namespace MojaMesara.Contracts.Products;

/// <summary>
/// What a price is for. Travels as its name ("Kilogram") in JSON; the numbers match the domain enum of the
/// same name.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ProductUnit>))]
public enum ProductUnit
{
    Kilogram = 1,
    Piece = 2,
    HundredGrams = 3,
}
