using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace delibackend.model.DB;

[Table("delivery_table")]
public class DeliveryTable
{
    [Key]
    public int Id {get;set;}
    public string? OrderId {get;set;}
    public DeliveryStatus OrderStatus {get;set;}
    public double PickupLatitude {get;set;}
    public double PickupLongitude {get;set;}
    public string? PickupAddress {get;set;}
    public string? PickupPhoneNumber {get;set;}
     public double DestinationLatitude {get;set;}
    public double DestinationLongitude {get;set;}
    public string? DestinationAddress {get;set;}
    public string? DestinationPhoneNumber {get;set;}
    public string? deliveryInstruction {get;set;}
     public int PackageType {get;set;}
    public int PackageWeight {get;set;}
    public int Length {get;set;}
    public int Width {get;set;}
    public int Height {get;set;}
    public int? DriverId {get;set;}
    public DriverTable? Driver {get;set;}
    public int? CustomerUserId {get;set;}
    public UserTable? Customer {get;set;}
    public DateTime? CreatedAt {get;set;}
    public DateTime? UpdatedAt {get;set;}
    public DateTime? SearchDeadlineAt {get;set;}
    public ICollection<DriverOfferTable> DriverOffers {get;set;} = [];
}

public enum DeliveryStatus
{
    PlacedOrder,
    SearchingDriver,
    Assigned,
    PickedUp,
    InTransit,
    Delivered,
    Returning,
    Cancelled,
    NoDriverFound
}
