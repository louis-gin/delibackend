using delibackend.model.DB;

namespace delibackend.Repository;

public interface IDriverRepository
{
    Task<DriverTable?> GetDriver(int driverId);
    Task<DriverTable?> GetAvailableDriversToOffer(int deliveryId);
    Task<bool> CreateDriverOffer(DriverOfferTable driverOfferTable,OutBoxMessageTable message);
    Task<DriverOfferTable?> GetAssignedDriverOffer(int offerId, int driverId, int orderId);
    Task<bool> CheckDriverCanAcceptOffer(int driverId);
    Task<bool> AcceptDriverOffer(int offerId, int driverId, int deliveryId);
    Task MarkExpiredDriverOffers(DateTime expiresAtOrBefore, CancellationToken cancellationToken);
}
