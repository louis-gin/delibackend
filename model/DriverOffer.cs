namespace delibackend.model;

public class DriverOffer
{
    public int OfferId {get;set;}
    public int DriverId {get;set;}
    public string? OrderId {get;set;}
    public int DeliveryId {get;set;}
    public DriverOfferStatus OfferStatus {get;set;}
    public DateTime ExpireTime {get;set;}
}

public enum DriverOfferStatus
{
    Pending,
    Accept,
    Reject
}