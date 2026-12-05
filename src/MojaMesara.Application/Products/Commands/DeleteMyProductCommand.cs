using MojaMesara.Application.Abstractions;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Products.Commands;

/// <summary>
/// Removes one of the signed-in owner's products for good. The product is loaded by its id and the owner's own
/// shop first; a delete by key alone would skip the ownership check (invariant owner-only-writes).
/// </summary>
public sealed record DeleteMyProductCommand(Guid ProductId) : ICommand;

internal sealed class DeleteMyProductCommandHandler(
    IRepository<Product> productRepository,
    IReadOnlyRepository<Shop> shopRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<DeleteMyProductCommand>
{
    public async ValueTask<ValueResult> Handle(DeleteMyProductCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult.Failure(Error.Unauthorized("Sign in to delete a product."));
        }

        var shopId = await shopRepository.FindShopIdOfOwnerAsync(ownerUserId, cancellationToken).ConfigureAwait(false);
        if (shopId is not { } ownShopId)
        {
            return ValueResult.Failure(Error.NotFound("You have no shop yet."));
        }

        var productId = ProductId.FromGuid(command.ProductId);
        var product = await productRepository.SingleOrDefaultAsync(
            p => p.Id == productId && p.ShopId == ownShopId,
            cancellationToken).ConfigureAwait(false);
        if (product is null)
        {
            return ValueResult.Failure(Error.NotFound($"Product '{command.ProductId}' was not found."));
        }

        productRepository.DeleteRange([product]);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ValueResult.Success();
    }
}
