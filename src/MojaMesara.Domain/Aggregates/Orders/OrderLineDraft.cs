using MojaMesara.Domain.Aggregates.Products;

namespace MojaMesara.Domain.Aggregates.Orders;

/// <summary>A line as the handler builds it from the database copy of the product and the customer's quantity.</summary>
public sealed record OrderLineDraft(ProductId ProductId, string ProductName, ProductUnit Unit, decimal UnitPrice, decimal Quantity);
