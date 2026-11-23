using delibackend.model.DB;

namespace delibackend.Repository;

public interface IDriverRepository
{
    Task<DriverTable?> GetAvailableDriversToOffer(int deliveryId);
    Task<bool> CreateDriverOffer(DriverOfferTable driverOfferTable,OutBoxMessageTable message);
}