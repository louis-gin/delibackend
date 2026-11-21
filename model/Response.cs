namespace delibackend.model;

public class Response
{
    public string? OrderId {get;set;}
    public Delivery? Delivery {get;set;}
    public List<Delivery>? Deliveries {get;set;}
    public string? Message {get;set;}
    public bool IsSuccess {get;set;}
}