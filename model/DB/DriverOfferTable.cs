using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace delibackend.model.DB;

[Table("driver_offer_table")]
public class DriverOfferTable
{
    [Key]
    public int Id {get;set;}
    public int DriverId {get;set;}
    public DriverTable Driver {get;set;} = null!;
    public int DeliveryId {get;set;}
    public DeliveryTable Delivery {get;set;} = null!;
    public DateTime? ExpireAt {get;set;}
    public OfferStatus OfferStatus {get;set;}
    
}

public enum OfferStatus
{
    Pending,
    Accepted,
    Rejected,
    Expired,
    Cancelled
}