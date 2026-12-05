using MojaMesara.Application.Abstractions;
using MojaMesara.Application.Mappers;
using MojaMesara.Contracts.Shops;
using MojaMesara.Domain.Aggregates.Shops;

namespace MojaMesara.Application.Shops.Commands;

/// <summary>
/// Replaces the signed-in owner's shop profile. The shop is found by the current user only, so another
/// owner's shop can never be addressed (invariant owner-only-writes); without a shop the answer is NotFound.
/// </summary>
public sealed record UpdateMyShopCommand(SaveShopRequest Request) : ICommand<MyShopDto>;

internal sealed class UpdateMyShopCommandHandler(
    IRepository<Shop> shopRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<UpdateMyShopCommand, MyShopDto>
{
    public async ValueTask<ValueResult<MyShopDto>> Handle(UpdateMyShopCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (currentUser.UserId is not { } ownerUserId)
        {
            return ValueResult<MyShopDto>.Failure(Error.Unauthorized("Sign in to change your shop."));
        }

        if (command.Request is not { } request)
        {
            return ValueResult<MyShopDto>.Failure(Error.Validation("The shop profile is required."));
        }

        // Tracked read through the write repository: only the changed columns are written.
        var shop = await shopRepository.SingleOrDefaultAsync(s => s.OwnerUserId == ownerUserId, cancellationToken).ConfigureAwait(false);
        if (shop is null)
        {
            return ValueResult<MyShopDto>.Failure(Error.NotFound("You have no shop yet."));
        }

        try
        {
            shop.ChangeProfile(
                request.Name,
                request.MapToAddress(),
                request.Phone,
                request.Description,
                request.MapToOpeningHours(),
                timeProvider.GetUtcNow());
        }
        catch (ArgumentException ex)
        {
            return ValueResult<MyShopDto>.Failure(Error.Validation(ex.Message));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return ValueResult<MyShopDto>.Success(shop.MapToMyShopDto());
    }
}
