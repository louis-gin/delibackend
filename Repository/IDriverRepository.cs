using delibackend.model.DB;

namespace delibackend.Repository;

public interface IDriverRepository
{
    Task<DriverTable?> GetDriver(int driverId);
    Task<DriverTable?> GetDriverByUserId(int userId);
    Task<bool> UpdateDeliveryLocation(string deliveryId, int driverId, double latitude, double longitude, CancellationToken cancellationToken);
    Task<DriverTable?> GetAvailableDriversToOffer(int deliveryId);
    Task<DriverTable?> GetExpiredDriverOffer(int deliveryId);
    Task<bool> CreateDriverOffer(DriverOfferTable driverOfferTable,OutBoxMessageTable message);
    Task<DriverOfferTable?> GetAssignedDriverOffer(int offerId, int driverId, int orderId);
    Task<bool> CheckDriverCanAcceptOffer(int driverId);
    Task<bool> AcceptDriverOffer(int offerId, int driverId, int deliveryId);
    Task<bool> RejectDriverOffer(int offerId, int driverId, int deliveryId);
    Task MarkExpiredDriverOffers(DateTime expiresAtOrBefore, CancellationToken cancellationToken);
}
