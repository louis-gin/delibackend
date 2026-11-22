namespace delibackend.model;

public class Driver
{
    public int DriverId {get;private set;}
    public int UserId {get; private set;}
    public bool IsAvailable {get; private set;}
    public Location? CurrentLocation {get; private set;}
    public bool CanReceiveOffers()
    {
        return false;
    }
}