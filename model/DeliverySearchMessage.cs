namespace delibackend.model;

public sealed record DeliverySearchMessage(string OrderId, string ReceiptHandle);

public enum DispatchStatus
{
    WaitingOffer,
    NoDriverFound,
    NotSearchingDriver
}
