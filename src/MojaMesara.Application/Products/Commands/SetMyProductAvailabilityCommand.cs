using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Products.Commands;

/// <summary>
/// Marks one of the signed-in owner's products as in stock or out of stock. Same lookup as an update: by id
/// and the owner's own shop, so another shop's product answers NotFound (invariant owner-only-writes).
/// </summary>
public sealed record SetMyProductAvailabilityCommand(Guid ProductId, SetProductAvailabilityRequest Request) : ICommand<MyProductDto>;

internal sealed class SetMyProductAvailabilityCommandHandler(
    IRepository<Product> productRepository,
    IReadOnlyRepository<Shop> shopRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<SetMyProductAvailabilityCommand, MyProductDto>
{
    public async ValueTask<ValueResult<MyProductDto>> Handle(SetMyProductAvailabilityCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<MyProductDto>.Failure(Error.Unauthorized("Sign in to change a product."));
        }

        if (command.Request is not { } request)
        {
            return ValueResult<MyProductDto>.Failure(Error.Validation("The availability is required."));
        }

        var shopId = await shopRepository.FindShopIdOfOwnerAsync(ownerUserId, cancellationToken).ConfigureAwait(false);
        if (shopId is not { } ownShopId)
        {
            return ValueResult<MyProductDto>.Failure(Error.NotFound("You have no shop yet."));
        }

        var productId = ProductId.FromGuid(command.ProductId);
        var product = await productRepository.SingleOrDefaultAsync(
            p => p.Id == productId && p.ShopId == ownShopId,
            cancellationToken).ConfigureAwait(false);
        if (product is null)
        {
            return ValueResult<MyProductDto>.Failure(Error.NotFound($"Product '{command.ProductId}' was not found."));
        }

        product.SetAvailability(request.IsAvailable, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ValueResult<MyProductDto>.Success(product.MapToMyProductDto());
    }
}
