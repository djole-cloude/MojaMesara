using System.Text.Json.Serialization;

namespace MojaMesara.Contracts.Products;

/// <summary>
/// The kind of meat a product is. Travels as its name ("Beef") in JSON and in the query string; the numbers
/// match the domain enum of the same name.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ProductCategory>))]
public enum ProductCategory
{
    Beef = 1,
    Pork = 2,
    Chicken = 3,
    Lamb = 4,
    CuredMeat = 5,
    Other = 6,
}
