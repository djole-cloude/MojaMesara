using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Products.Commands;

/// <summary>
/// Replaces the details of one of the signed-in owner's products. The product is looked up by its id and the
/// owner's own shop in one query, so another shop's product answers NotFound (invariant owner-only-writes).
/// </summary>
public sealed record UpdateMyProductCommand(Guid ProductId, SaveProductRequest Request) : ICommand<MyProductDto>;

internal sealed class UpdateMyProductCommandHandler(
    IRepository<Product> productRepository,
    IReadOnlyRepository<Shop> shopRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<UpdateMyProductCommand, MyProductDto>
{
    public async ValueTask<ValueResult<MyProductDto>> Handle(UpdateMyProductCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<MyProductDto>.Failure(Error.Unauthorized("Sign in to change a product."));
        }

        if (command.Request is not { } request)
        {
            return ValueResult<MyProductDto>.Failure(Error.Validation("The product details are required."));
        }

        var shopId = await shopRepository.FindShopIdOfOwnerAsync(ownerUserId, cancellationToken).ConfigureAwait(false);
        if (shopId is not { } ownShopId)
        {
            return ValueResult<MyProductDto>.Failure(Error.NotFound("You have no shop yet."));
        }

        // Tracked read through the write repository, filtered by id and the owner's shop in SQL.
        var productId = ProductId.FromGuid(command.ProductId);
        var product = await productRepository.SingleOrDefaultAsync(
            p => p.Id == productId && p.ShopId == ownShopId,
            cancellationToken).ConfigureAwait(false);
        if (product is null)
        {
            return ValueResult<MyProductDto>.Failure(Error.NotFound($"Product '{command.ProductId}' was not found."));
        }

        try
        {
            product.ChangeDetails(
                request.Name,
                request.Category.MapToDomain(),
                request.Description,
                request.Price,
                request.Unit.MapToDomain(),
                request.IsAvailable,
                timeProvider.GetUtcNow());
        }
        catch (ArgumentException ex)
        {
            return ValueResult<MyProductDto>.Failure(Error.Validation(ex.Message));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ValueResult<MyProductDto>.Success(product.MapToMyProductDto());
    }
}
