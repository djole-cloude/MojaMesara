using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Account;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Shops.Commands;

/// <summary>
/// Creates the signed-in shop owner's shop. The owner is the current user, never a value from the request
/// (invariant owner-only-writes). One shop per owner account in v1: a second one is a conflict.
/// </summary>
public sealed record CreateMyShopCommand(SaveShopRequest Request) : ICommand<ShopDto>;

internal sealed class CreateMyShopCommandHandler(
    IRepository<Shop> shopRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<CreateMyShopCommand, ShopDto>
{
    public async ValueTask<ValueResult<ShopDto>> Handle(CreateMyShopCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<ShopDto>.Failure(Error.Unauthorized("Sign in to create a shop."));
        }

        if (!currentUser.IsInRole(AuthRoles.ShopOwner))
        {
            return ValueResult<ShopDto>.Failure(Error.Unauthorized("Only shop owners can create a shop."));
        }

        if (command.Request is not { } request)
        {
            return ValueResult<ShopDto>.Failure(Error.Validation("The shop profile is required."));
        }

        var hasShop = await shopRepository.AnyAsync(shop => shop.OwnerUserId == ownerUserId, cancellationToken).ConfigureAwait(false);
        if (hasShop)
        {
            return ValueResult<ShopDto>.Failure(Error.Conflict("You already have a shop. Each shop owner account has one shop."));
        }

        Shop shop;
        try
        {
            shop = Shop.Create(
                ownerUserId,
                request.Name,
                request.MapToAddress(),
                request.Phone,
                request.Description,
                request.MapToOpeningHours(),
                timeProvider.GetUtcNow());
        }
        catch (ArgumentException ex)
        {
            return ValueResult<ShopDto>.Failure(Error.Validation(ex.Message));
        }

        shopRepository.Save(shop);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ValueResult<ShopDto>.Success(shop.MapToDto());
    }
}
