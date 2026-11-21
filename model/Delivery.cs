namespace delibackend.model;

public sealed record Location(double latitude,double longitude,string address, string phoneNumber);

public sealed record Delivery(
    string? orderId,
    string ?deliveryInstruction,
    Location? pickupLocation,
    Location? deliveryLocation,
    DeliveryStatus? status,
    Package? Package);

public enum DeliveryStatus{
    Orderplaced = 1,
    DriverSearching = 2
    };

public sealed record Package(
    int PackageType,
    int PackageWeight,
    Dimension PackageDimension
);

public sealed record Dimension(
    int Length,
    int Width,
    int Height
);