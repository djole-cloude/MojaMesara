using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Orders;
using MojaMesara.Domain.Aggregates.Orders;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Orders.Commands;

/// <summary>
/// Places the signed-in customer's order with one shop. The customer is the current user (invariant
/// owner-only-writes); product names, units and prices are read from the database and copied onto the lines,
/// never taken from the request. Every product must be offered by that shop and available now, and the pickup
/// slot must pass <see cref="PickupSlotRule"/> against the shop's opening hours.
/// </summary>
public sealed record PlaceOrderCommand(PlaceOrderRequest Request) : ICommand<OrderDto>;

internal sealed class PlaceOrderCommandHandler(
    IRepository<Order> orderRepository,
    IReadOnlyRepository<Shop> shopRepository,
    IReadOnlyRepository<Product> productRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<PlaceOrderCommand, OrderDto>
{
    public async ValueTask<ValueResult<OrderDto>> Handle(PlaceOrderCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } customerUserId)
        {
            return ValueResult<OrderDto>.Failure(Error.Unauthorized("Prijavi se da bi poručio."));
        }

        if (!currentUser.IsInRole(AuthRoles.Customer))
        {
            return ValueResult<OrderDto>.Failure(Error.Unauthorized("Poručivati mogu samo kupci."));
        }

        if (command.Request is not { } request)
        {
            return ValueResult<OrderDto>.Failure(Error.Validation("Podaci porudžbine su obavezni."));
        }

        var requestedLines = request.Lines ?? [];
        if (requestedLines.Count == 0)
        {
            return ValueResult<OrderDto>.Failure(Error.Validation("Porudžbina mora imati bar jedan proizvod."));
        }

        if (requestedLines.Count > Order.MaxLines)
        {
            return ValueResult<OrderDto>.Failure(Error.Validation($"Porudžbina može imati najviše {Order.MaxLines} proizvoda."));
        }

        var shopId = ShopId.FromGuid(request.ShopId);
        var shop = await shopRepository.FirstOrDefaultAsync(s => s.Id == shopId, ShopMapper.ToDtoProjection, cancellationToken)
            .ConfigureAwait(false);
        if (shop is null)
        {
            return ValueResult<OrderDto>.Failure(Error.NotFound("Mesara nije pronađena."));
        }

        // Only this shop's products, filtered by id list and shop together in SQL.
        ProductId[] productIds = [.. requestedLines.Select(line => ProductId.FromGuid(line.ProductId)).Distinct()];
        var products = await productRepository.GetArrayAsync(
            product => productIds.Contains(product.Id) && product.ShopId == shopId,
            OrderMapper.ToOrderableProductProjection,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        var byId = products.ToDictionary(product => product.Id);

        var drafts = new List<OrderLineDraft>(requestedLines.Count);
        foreach (var line in requestedLines)
        {
            if (!byId.TryGetValue(ProductId.FromGuid(line.ProductId), out var product))
            {
                return ValueResult<OrderDto>.Failure(Error.Validation("Jedan od proizvoda više nije u ponudi ove mesare. Osveži korpu."));
            }

            if (!product.IsAvailable)
            {
                return ValueResult<OrderDto>.Failure(Error.Validation($"„{product.Name}“ trenutno nema na stanju."));
            }

            drafts.Add(new OrderLineDraft(product.Id, product.Name, product.Unit, product.Price, line.Quantity));
        }

        Order order;
        try
        {
            order = Order.Place(
                customerUserId,
                shopId,
                shop.Name,
                drafts,
                shop.OpeningHours.MapToDomainHours(),
                request.PickupAt,
                request.Note,
                timeProvider.GetUtcNow());
        }
        catch (ArgumentException ex)
        {
            return ValueResult<OrderDto>.Failure(Error.Validation(ex.Message));
        }

        orderRepository.Save(order);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ValueResult<OrderDto>.Success(order.MapToDto().WithCustomerActions());
    }
}
