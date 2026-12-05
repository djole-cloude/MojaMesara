using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Products;
using MojaMesara.Domain.Aggregates.Products;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Products.Commands;

/// <summary>
/// Adds a product to the signed-in owner's shop. The shop comes from the current user, never from the request
/// (invariant owner-only-writes); without a shop the answer is NotFound.
/// </summary>
public sealed record CreateMyProductCommand(SaveProductRequest Request) : ICommand<MyProductDto>;

internal sealed class CreateMyProductCommandHandler(
    IRepository<Product> productRepository,
    IReadOnlyRepository<Shop> shopRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<CreateMyProductCommand, MyProductDto>
{
    public async ValueTask<ValueResult<MyProductDto>> Handle(CreateMyProductCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<MyProductDto>.Failure(Error.Unauthorized("Sign in to add a product."));
        }

        if (command.Request is not { } request)
        {
            return ValueResult<MyProductDto>.Failure(Error.Validation("The product details are required."));
        }

        var shopId = await shopRepository.FindShopIdOfOwnerAsync(ownerUserId, cancellationToken).ConfigureAwait(false);
        if (shopId is not { } ownShopId)
        {
            return ValueResult<MyProductDto>.Failure(Error.NotFound("You have no shop yet. Create your shop first."));
        }

        Product product;
        try
        {
            product = Product.Create(
                ownShopId,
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

        productRepository.Save(product);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ValueResult<MyProductDto>.Success(product.MapToMyProductDto());
    }
}
