using delibackend.model.DB;
using Microsoft.EntityFrameworkCore;

namespace delibackend.Repository;

public class DriverRepository : IDriverRepository
{
    private readonly AppDBContext _appdbcontext;

    public DriverRepository(AppDBContext appDBContext)
    {
        _appdbcontext = appDBContext;
    }

    public Task<DriverTable?> GetDriverByUserId(int userId)
    {
        return _appdbcontext.Drivers.AsNoTracking().FirstOrDefaultAsync(d => d.UserId == userId);
    }

    public Task<DriverTable?> GetDriver(int driverId)
    {
        return _appdbcontext.Drivers.AsNoTracking().FirstOrDefaultAsync(d => d.DriverId == driverId);
    }

    public async Task<bool> UpdateDeliveryLocation(string deliveryId, int driverId, double latitude, double longitude, CancellationToken cancellationToken)
    {
        // Check assignment and status in the update itself, avoiding a separate stale read.
        var updated = await _appdbcontext.Drivers
            .Where(driver => driver.DriverId == driverId &&
                _appdbcontext.Delvieries.Any(delivery =>
                    delivery.OrderId == deliveryId && delivery.DriverId == driver.DriverId &&
                    (delivery.OrderStatus == DeliveryStatus.Assigned ||
                     delivery.OrderStatus == DeliveryStatus.InTransit)))
            .ExecuteUpdateAsync(update => update
                .SetProperty(driver => driver.Latitude, latitude)
                .SetProperty(driver => driver.Longitude, longitude)
                .SetProperty(driver => driver.LocationUpdatedAt, DateTime.UtcNow), cancellationToken);

        return updated == 1;
    }

    public async Task<bool> CreateDriverOffer(DriverOfferTable driverOfferTable,OutBoxMessageTable message)
    {
        await using var transaction = await _appdbcontext.Database.BeginTransactionAsync();

        // Lock the driver first, matching the lock order used when accepting an offer.
        // Keep availability unchanged until acceptance, but serialize competing searches.
        var availableDriver = await EligibleDrivers(driverOfferTable.DriverId)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.IsAvailable, true));
        if (availableDriver != 1)
            return false;

        if (await _appdbcontext.DriverOffers.AnyAsync(o =>
            o.DriverId == driverOfferTable.DriverId && o.OfferStatus == OfferStatus.Pending &&
            o.ExpireAt > DateTime.UtcNow))
            return false;

        // Serialize matching for this delivery, including duplicate SQS messages.
        var searching = await _appdbcontext.Delvieries
            .Where(d => d.Id == driverOfferTable.DeliveryId &&
                d.OrderStatus == DeliveryStatus.SearchingDriver && d.DriverId == null &&
                d.SearchDeadlineAt > DateTime.UtcNow)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.UpdatedAt, DateTime.UtcNow));
        if (searching != 1)
            return false;

        if (await _appdbcontext.DriverOffers.AnyAsync(o =>
            o.DeliveryId == driverOfferTable.DeliveryId && o.OfferStatus == OfferStatus.Pending &&
            o.ExpireAt > DateTime.UtcNow))
            return false;

        _appdbcontext.DriverOffers.Add(driverOfferTable);
        await _appdbcontext.SaveChangesAsync();

        // Use the generated offer ID while keeping both inserts in one transaction.
        message.OfferId = driverOfferTable.Id;
        _appdbcontext.OutBoxMessages.Add(message);
        await _appdbcontext.SaveChangesAsync();

        await transaction.CommitAsync();
        return true;
    }

    public async Task<DriverOfferTable?> GetAssignedDriverOffer(int offerId, int driverId, int orderId)
    {
        return await _appdbcontext.DriverOffers.AsNoTracking().Include(o => o.Delivery).Where(o =>
        o.OfferStatus == OfferStatus.Pending &&
        o.Id == offerId &&
        o.DriverId == driverId &&
        o.DeliveryId == orderId
        ).FirstOrDefaultAsync();
    }

    public async Task<bool> CheckDriverCanAcceptOffer(int driverId)
    {
        return await EligibleDrivers(driverId).AnyAsync();
    }

    private IQueryable<DriverTable> EligibleDrivers(int driverId)
    {
        return _appdbcontext.Drivers.Where(d => d.DriverId == driverId && d.IsAvailable &&
            !_appdbcontext.Delvieries.Any(delivery => delivery.DriverId == driverId &&
                (delivery.OrderStatus == DeliveryStatus.Assigned ||
                 delivery.OrderStatus == DeliveryStatus.PickedUp ||
                 delivery.OrderStatus == DeliveryStatus.InTransit ||
                 delivery.OrderStatus == DeliveryStatus.Returning)));
    }

    public async Task<bool> AcceptDriverOffer(int offerId, int driverId, int deliveryId)
    {
        await using var transaction = await _appdbcontext.Database.BeginTransactionAsync();

        // Conditional updates lock the driver and delivery so concurrent requests cannot
        // assign two orders to one driver, or assign one order to two drivers.
        var claimedDriver = await EligibleDrivers(driverId)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.IsAvailable, false));
        if (claimedDriver != 1)
            return false;

        var claimedDelivery = await _appdbcontext.Delvieries
            .Where(d => d.Id == deliveryId && d.OrderStatus == DeliveryStatus.SearchingDriver &&
                d.DriverId == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(d => d.DriverId, driverId)
                .SetProperty(d => d.OrderStatus, DeliveryStatus.Assigned)
                .SetProperty(d => d.UpdatedAt, DateTime.UtcNow));
        if (claimedDelivery != 1)
            return false;

        var now = DateTime.UtcNow;
        var acceptedOffer = await _appdbcontext.DriverOffers
            .Where(o => o.Id == offerId && o.DriverId == driverId && o.DeliveryId == deliveryId &&
                o.OfferStatus == OfferStatus.Pending && o.ExpireAt > now)
            .ExecuteUpdateAsync(update => update.SetProperty(o => o.OfferStatus, OfferStatus.Accepted));
        if (acceptedOffer != 1)
            return false;

        await _appdbcontext.DriverOffers
            .Where(o => o.Id != offerId && o.OfferStatus == OfferStatus.Pending &&
                (o.DeliveryId == deliveryId || o.DriverId == driverId))
            .ExecuteUpdateAsync(update => update.SetProperty(o => o.OfferStatus, OfferStatus.Cancelled));

        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> RejectDriverOffer(int offerId, int driverId, int deliveryId)
    {
        await using var transaction = await _appdbcontext.Database.BeginTransactionAsync();

        // Lock the delivery so acceptance or matching cannot change it during rejection.
        var searching = await _appdbcontext.Delvieries
            .Where(d => d.Id == deliveryId && d.OrderStatus == DeliveryStatus.SearchingDriver &&
                d.DriverId == null)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.UpdatedAt, DateTime.UtcNow));
        if (searching != 1)
            return false;

        var rejected = await _appdbcontext.DriverOffers
            .Where(o => o.Id == offerId && o.DriverId == driverId && o.DeliveryId == deliveryId &&
                o.OfferStatus == OfferStatus.Pending && o.ExpireAt > DateTime.UtcNow)
            .ExecuteUpdateAsync(update => update.SetProperty(o => o.OfferStatus, OfferStatus.Rejected));
        if (rejected != 1)
            return false;

        await transaction.CommitAsync();
        return true;
    }

    public async Task MarkExpiredDriverOffers(DateTime expiresAtOrBefore, CancellationToken cancellationToken)
    {
        await _appdbcontext.DriverOffers
            .Where(offer => offer.OfferStatus == OfferStatus.Pending &&
                offer.ExpireAt.HasValue && offer.ExpireAt.Value <= expiresAtOrBefore)
            .ExecuteUpdateAsync(update => update
                .SetProperty(offer => offer.OfferStatus, OfferStatus.Expired), cancellationToken);
    }

    public async Task<DriverTable?> GetAvailableDriversToOffer(int deliveryId)
    {
        return await _appdbcontext.Drivers.Where(d => 
        d.IsAvailable &&
        !_appdbcontext.Delvieries.Any(delivery => delivery.DriverId == d.DriverId &&
            (delivery.OrderStatus == DeliveryStatus.Assigned ||
             delivery.OrderStatus == DeliveryStatus.PickedUp ||
             delivery.OrderStatus == DeliveryStatus.InTransit ||
             delivery.OrderStatus == DeliveryStatus.Returning)) &&
        !_appdbcontext.DriverOffers.Any(o =>
            o.DriverId == d.DriverId && o.OfferStatus == OfferStatus.Pending &&
            o.ExpireAt > DateTime.UtcNow) &&
        !_appdbcontext.DriverOffers.Any(o =>
        o.DeliveryId == deliveryId &&
         o.DriverId == d.DriverId
        )
        ).FirstOrDefaultAsync();
    }

    public Task<DriverTable?> GetExpiredDriverOffer(int deliveryId)
    {
        return null;
    }
}
