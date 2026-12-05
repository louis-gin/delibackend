using System.Text.Json;
using delibackend.model;
using delibackend.model.DB;
using Microsoft.EntityFrameworkCore;

namespace delibackend.Repository;

public class DeliveryRepository : IDeliveryRepository
{
    private readonly AppDBContext _appDbContext;
    private readonly TimeSpan _searchTimeout;
    public DeliveryRepository(AppDBContext appDBContext, IConfiguration configuration)
    {
        _appDbContext = appDBContext;
        var timeoutSeconds = configuration.GetValue("BackGroundWorkers:DeliverySearchTimeoutInSec", 300);
        if (timeoutSeconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(timeoutSeconds), "Delivery search timeout must be positive.");
        _searchTimeout = TimeSpan.FromSeconds(timeoutSeconds);
    }

    public async Task<bool?> CheckDeliveryOfferExist(int orderId,CancellationToken cancellationToken)
    {
        return await _appDbContext.DriverOffers
                .AnyAsync(w => w.DeliveryId == orderId && w.OfferStatus == OfferStatus.Pending
                    && w.ExpireAt > DateTime.UtcNow, cancellationToken);
    }

    public async Task<DeliveryTable?> CreateDeliveryOrder(Delivery delivery)
    {
        DeliveryTable deliveryData = new()
        {
            CustomerUserId = delivery.customerUserId,
            OrderId = Guid.NewGuid().ToString("N")[..10],
            CreatedAt = DateTime.UtcNow,
            DestinationAddress = delivery.deliveryLocation.address,
            DestinationLatitude = delivery.deliveryLocation.latitude,
            DestinationLongitude = delivery.deliveryLocation.longitude,
            DestinationPhoneNumber = delivery.deliveryLocation.phoneNumber,
            PickupAddress = delivery.pickupLocation.address,
            PickupLatitude = delivery.pickupLocation.latitude,
            PickupLongitude = delivery.pickupLocation.longitude,
            PickupPhoneNumber = delivery.pickupLocation.phoneNumber,
            deliveryInstruction = delivery.deliveryInstruction,
            Height = delivery.package.packageDimension.height,
            Length = delivery.package.packageDimension.length,
            OrderStatus = DeliveryStatus.PlacedOrder,
            PackageType = delivery.package.packageType,
            PackageWeight = delivery.package.packageWeight,
            Width = delivery.package.packageDimension.width,
        };

        _appDbContext.Delvieries.Add(deliveryData);

    if(await _appDbContext.SaveChangesAsync() > 0)
        {
            return deliveryData;
        }

        return null;

        
    }

    public async Task<DeliveryTable?> EditDeliveryOrder(Delivery delivery)
    {
        var item = await _appDbContext.Delvieries.FirstOrDefaultAsync(w => w.OrderId == delivery.orderId);

        if(item != null && delivery.status != null){
        item.OrderStatus = (DeliveryStatus)delivery.status;
        item.UpdatedAt = DateTime.UtcNow;

         _appDbContext.Delvieries.Update(item);

         if(await _appDbContext.SaveChangesAsync() > 0)
        {
            return item;
        }

        }

        return item;
    }

    public async Task<DeliveryTable?> GetDelivery(string orderId)
    {
        DeliveryTable? delivery = await _appDbContext.Delvieries.AsNoTracking().FirstOrDefaultAsync(
            w => w.OrderId == orderId
        );

        return delivery;
    }

    public async Task StartDeliverySearch(string orderId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var deadline = now.Add(_searchTimeout);
        await _appDbContext.Delvieries
            .Where(d => d.OrderId == orderId && d.DriverId == null &&
                (d.OrderStatus == DeliveryStatus.PlacedOrder ||
                    (d.OrderStatus == DeliveryStatus.SearchingDriver && d.SearchDeadlineAt == null)))
            .ExecuteUpdateAsync(update => update
                .SetProperty(d => d.OrderStatus, DeliveryStatus.SearchingDriver)
                .SetProperty(d => d.SearchDeadlineAt, d => d.SearchDeadlineAt ?? deadline)
                .SetProperty(d => d.UpdatedAt, now), cancellationToken);
    }

    public async Task<bool> ExpireDeliverySearch(string orderId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var updated = await _appDbContext.Delvieries
            .Where(d => d.OrderId == orderId && d.OrderStatus == DeliveryStatus.SearchingDriver &&
                d.DriverId == null && d.SearchDeadlineAt <= now &&
                !d.DriverOffers.Any(o => o.OfferStatus == OfferStatus.Pending && o.ExpireAt > now))
            .ExecuteUpdateAsync(update => update
                .SetProperty(d => d.OrderStatus, DeliveryStatus.NoDriverFound)
                .SetProperty(d => d.UpdatedAt, now), cancellationToken);
        return updated == 1;
    }

    public Task<List<DeliveryTable>> GetDeliveriesNeedingOfferRetry(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        // Query deliveries so several failed offers produce only one retry per sweep.
        return _appDbContext.Delvieries.AsNoTracking()
            .Where(d => d.OrderStatus == DeliveryStatus.SearchingDriver && d.DriverId == null &&
                d.DriverOffers.Any(o => o.OfferStatus == OfferStatus.Expired ||
                    o.OfferStatus == OfferStatus.Rejected) &&
                !d.DriverOffers.Any(o => o.OfferStatus == OfferStatus.Pending && o.ExpireAt > now))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> CancelDelivery(DeliveryTable delivery, int customerId)
    {
        if (delivery.CustomerUserId != customerId ||
            delivery.OrderStatus is not (DeliveryStatus.PlacedOrder or DeliveryStatus.SearchingDriver or
                DeliveryStatus.Assigned or DeliveryStatus.PickedUp or DeliveryStatus.InTransit))
            return false;

        var returning = delivery.OrderStatus is DeliveryStatus.PickedUp or DeliveryStatus.InTransit;
        var status = returning ? DeliveryStatus.Returning : DeliveryStatus.Cancelled;
        var now = DateTime.UtcNow;
        await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

        // Match acceptance's driver-before-delivery lock order. Roll back availability
        // if the delivery changed after the service read it.
        if (delivery.DriverId.HasValue)
        {
            // var updatedDriver = await _appDbContext.Drivers
            //     .Where(d => d.DriverId == delivery.DriverId.Value)
            //     .ExecuteUpdateAsync(update => update.SetProperty(d => d.IsAvailable, !returning));
            // if (updatedDriver != 1)
            //     return false;
        }

        var updated = await _appDbContext.Delvieries
            .Where(d => d.Id == delivery.Id && d.CustomerUserId == customerId &&
                d.OrderStatus == delivery.OrderStatus && d.DriverId == delivery.DriverId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(d => d.OrderStatus, status)
                .SetProperty(d => d.DriverId, returning ? delivery.DriverId : (int?)null)
                .SetProperty(d => d.UpdatedAt, now));
        if (updated != 1)
            return false;

        await _appDbContext.DriverOffers
            .Where(o => o.DeliveryId == delivery.Id && o.OfferStatus == OfferStatus.Pending)
            .ExecuteUpdateAsync(update => update.SetProperty(o => o.OfferStatus, OfferStatus.Cancelled));

        // Do not send queued offers for a delivery that has been cancelled.
        await _appDbContext.OutBoxMessages
            .Where(m => m.Status == OutBoxStatus.Pending && m.EventType == "DeliveryOfferCreated" &&
                _appDbContext.DriverOffers.Any(o => o.Id == m.OfferId && o.DeliveryId == delivery.Id))
            .ExecuteUpdateAsync(update => update.SetProperty(m => m.Status, OutBoxStatus.Skipped));

        if (delivery.DriverId.HasValue)
        {
            var offerId = await _appDbContext.DriverOffers
                .Where(o => o.DeliveryId == delivery.Id && o.DriverId == delivery.DriverId &&
                    o.OfferStatus == OfferStatus.Accepted)
                .Select(o => o.Id).FirstOrDefaultAsync();
            var eventType = returning ? "DeliveryReturning" : "DeliveryCancelled";
            _appDbContext.OutBoxMessages.Add(new OutBoxMessageTable
            {
                DriverId = delivery.DriverId.Value,
                OfferId = offerId,
                EventType = eventType,
                CreatedAt = now,
                Payload = JsonSerializer.Serialize(new { orderId = delivery.OrderId, status, eventType })
            });
            await _appDbContext.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> MarkDeliveryDelivered(int deliveryId, int driverId)
    {
        await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

        // Lock the driver first, matching offer acceptance. Both changes roll back
        // if the delivery is no longer in transit or assigned to this driver.
        var updatedDriver = await _appDbContext.Drivers
            .Where(d => d.DriverId == driverId)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.IsAvailable, true));
        if (updatedDriver != 1)
            return false;

        var delivered = await _appDbContext.Delvieries
            .Where(d => d.Id == deliveryId && d.DriverId == driverId &&
                d.OrderStatus == DeliveryStatus.InTransit)
            .ExecuteUpdateAsync(update => update
                .SetProperty(d => d.OrderStatus, DeliveryStatus.Delivered)
                .SetProperty(d => d.UpdatedAt, DateTime.UtcNow));
        if (delivered != 1)
            return false;

        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> MarkDeliveryCancel(int deliveryId, int driverId)
    {
        await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

        // Match offer acceptance's driver-before-delivery lock order. Availability
        // rolls back if the delivery is no longer returning or assigned to this driver.
        var updatedDriver = await _appDbContext.Drivers
            .Where(d => d.DriverId == driverId)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.IsAvailable, true));
        if (updatedDriver != 1)
            return false;

        var cancelled = await _appDbContext.Delvieries
            .Where(d => d.Id == deliveryId && d.DriverId == driverId &&
                d.OrderStatus == DeliveryStatus.Returning)
            .ExecuteUpdateAsync(update => update
                .SetProperty(d => d.OrderStatus, DeliveryStatus.Cancelled)
                .SetProperty(d => d.UpdatedAt, DateTime.UtcNow));
        if (cancelled != 1)
            return false;

        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> MarkDeliveryInTransit(int deliveryId, int driverId)
    {
        var updated = await _appDbContext.Delvieries
            .Where(d => d.Id == deliveryId && d.DriverId == driverId &&
                d.OrderStatus == DeliveryStatus.PickedUp)
            .ExecuteUpdateAsync(update => update
                .SetProperty(d => d.OrderStatus, DeliveryStatus.InTransit)
                .SetProperty(d => d.UpdatedAt, DateTime.UtcNow));

        return updated == 1;
    }

    public async Task<bool> MarkDeliveryPickup(int deliveryId, int driverId)
    {
        await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

        // Lock the driver before the delivery, matching the offer acceptance lock order.
        // var reservedDriver = await _appDbContext.Drivers
        //     .Where(d => d.DriverId == driverId && !d.IsAvailable)
        //     .ExecuteUpdateAsync(update => update.SetProperty(d => d.IsAvailable, false));
        // if (reservedDriver != 1)
        //     return false;

        var pickedUp = await _appDbContext.Delvieries
            .Where(d => d.Id == deliveryId && d.DriverId == driverId &&
                d.OrderStatus == DeliveryStatus.Assigned)
            .ExecuteUpdateAsync(update => update
                .SetProperty(d => d.OrderStatus, DeliveryStatus.PickedUp)
                .SetProperty(d => d.UpdatedAt, DateTime.UtcNow));
        if (pickedUp != 1)
            return false;

        await transaction.CommitAsync();
        return true;
    }

    public Task<List<DeliveryTable>> GetDriverActiveDelivery(int driverId)
    {
        return _appDbContext.Delvieries
            .AsNoTracking()
            .Where(delivery => delivery.DriverId == driverId &&
                (delivery.OrderStatus == DeliveryStatus.Assigned ||
                 delivery.OrderStatus == DeliveryStatus.PickedUp ||
                 delivery.OrderStatus == DeliveryStatus.InTransit ||
                 delivery.OrderStatus == DeliveryStatus.Returning))
            .OrderByDescending(delivery => delivery.UpdatedAt ?? delivery.CreatedAt)
            .ThenByDescending(delivery => delivery.Id)
            .ToListAsync();
    }

    public Task<List<DeliveryTable>> GetDriverDeliveryHistory(int driverId)
    {
        return _appDbContext.Delvieries
            .AsNoTracking()
            .Where(delivery => delivery.DriverId == driverId &&
                (delivery.OrderStatus == DeliveryStatus.Delivered ||
                 delivery.OrderStatus == DeliveryStatus.Cancelled))
            .OrderByDescending(delivery => delivery.UpdatedAt ?? delivery.CreatedAt)
            .ThenByDescending(delivery => delivery.Id)
            .ToListAsync();
    }

    public async Task<List<DeliveryTable>?> GetDeliveryWithStatus(DeliveryStatus deliveryStatus,int driverId)
    {
        List<DeliveryTable>? deliveries = await _appDbContext.Delvieries.Where(w => 
        w.OrderStatus == deliveryStatus
        && w.DriverId == driverId
        ).ToListAsync();

        return deliveries;
    }

    public async Task<List<DeliveryTable>?> GetDeliveriesWithStatus(DeliveryStatus deliveryStatus)
    {
        List<DeliveryTable>? deliveries = await _appDbContext.Delvieries.Where(w => 
        w.OrderStatus == deliveryStatus
        ).ToListAsync();

        return deliveries;
    }

    public async Task<List<OutBoxMessageTable>?> GetDriverOfferWithStatus(OutBoxStatus status, CancellationToken cancellationToken = default)
    {
        return await _appDbContext.OutBoxMessages.Where(w => w.Status == status).ToListAsync(cancellationToken);
    }

    public async Task MarkDriverOfferMessageProcessed(int messageId, CancellationToken cancellationToken)
    {
        var processedAt = DateTimeOffset.UtcNow;

        await _appDbContext.OutBoxMessages
            .Where(message => message.Id == messageId && message.Status == OutBoxStatus.Pending)
            .ExecuteUpdateAsync(update => update
                .SetProperty(message => message.Status, OutBoxStatus.Processed)
                .SetProperty(message => message.ProcessedAt, processedAt), cancellationToken);
    }
}
