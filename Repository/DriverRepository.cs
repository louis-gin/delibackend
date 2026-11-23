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

    public async Task<bool> CreateDriverOffer(DriverOfferTable driverOfferTable,OutBoxMessageTable message)
    {
        _appdbcontext.DriverOffers.Add(driverOfferTable);
        _appdbcontext.OutBoxMessages.Add(message);

        return await _appdbcontext.SaveChangesAsync() > 0;
    }

    public async Task<DriverTable?> GetAvailableDriversToOffer(int deliveryId)
    {
        return await _appdbcontext.Drivers.Where(d => 
        d.IsAvailable &&
        !_appdbcontext.DriverOffers.Any(o =>
        o.DeliveryId == deliveryId &&
         o.DriverId == d.DriverId
        )
        ).FirstOrDefaultAsync();
    }
}