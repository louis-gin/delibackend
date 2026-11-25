using delibackend.model.DB;

namespace delibackend.model;

public sealed record Location(double latitude,double longitude,string address, string phoneNumber);

public sealed record Delivery(
    string? orderId,
    string ?deliveryInstruction,
    Location? pickupLocation,
    Location? deliveryLocation,
    DeliveryStatus? status,
    Package? package,
    int? customerUserId = null);


public sealed record Package(
    int packageType,
    int packageWeight,
    Dimension packageDimension
);

public sealed record Dimension(
    int length,
    int width,
    int height
);
