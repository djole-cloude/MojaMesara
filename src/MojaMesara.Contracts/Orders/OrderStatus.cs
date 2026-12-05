using System.Text.Json.Serialization;

namespace MojaMesara.Contracts.Orders;

/// <summary>
/// Where an order stands. Travels as its name ("Placed") in JSON and in the query string; the numbers match the
/// domain enum of the same name.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<OrderStatus>))]
public enum OrderStatus
{
    Placed = 1,
    Ready = 2,
    PickedUp = 3,
    Cancelled = 4,
}
