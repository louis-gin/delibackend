using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace delibackend.model.DB;

[Table("driver_table")]
public class DriverTable
{
    [Key]
    public int DriverId {get;set;}
    public int UserId {get;set;}
    public UserTable User {get;set;} =null!;
    public double? Latitude {get;set;}
    public double? Longitude {get;set;}
    public bool IsAvailable {get;set;}
    public bool OnlineStatus {get;set;}
    public DateTime? LocationUpdatedAt {get;set;}
    public ICollection<DeliveryTable> Deliveries {get;set;} = [];
    public ICollection<DriverOfferTable> DriverOffers {get;set;} = [];
}