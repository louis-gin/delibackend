using delibackend.model;
using delibackend.model.DB;
using Microsoft.EntityFrameworkCore;

namespace delibackend.Repository;

public class DeliveryRepository : IDeliveryRepository
{
    private readonly AppDBContext _appDbContext;
    public DeliveryRepository(AppDBContext appDBContext)
    {
        _appDbContext = appDBContext;
    }

    public async Task<bool?> CheckDeliveryOfferExist(int orderId,CancellationToken cancellationToken)
    {
        return await _appDbContext.DriverOffers
                .AnyAsync(w => w.DeliveryId == orderId && w.OfferStatus == OfferStatus.Pending,cancellationToken);
    }

    public async Task<DeliveryTable?> CreateDeliveryOrder(Delivery delivery)
    {
        DeliveryTable deliveryData = new()
        {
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
            Height = delivery.Package.PackageDimension.Height,
            Length = delivery.Package.PackageDimension.Length,
            OrderStatus = DeliveryStatus.PlacedOrder,
            PackageType = delivery.Package.PackageType,
            PackageWeight = delivery.Package.PackageWeight,
            Width = delivery.Package.PackageDimension.Width,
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
        DeliveryTable? delivery = await _appDbContext.Delvieries.FirstOrDefaultAsync(
            w => w.OrderId == orderId
        );

        return delivery;
    }

    public async Task<List<DeliveryTable>?> GetDeliveryWithStatus(DeliveryStatus deliveryStatus)
    {
        List<DeliveryTable>? deliveries = await _appDbContext.Delvieries.Where(w => w.OrderStatus == deliveryStatus).ToListAsync();

        return deliveries;
    }

    public async Task<List<OutBoxMessageTable>?> GetDriverOfferWithStatus(OutBoxStatus status)
    {
        return await _appDbContext.OutBoxMessages.Where(w => w.Status == status).ToListAsync();
    }
}