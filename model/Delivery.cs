namespace delibackend.model;

public sealed record Location(double latitude,double longitude);

public sealed record Delivery(Location pickupLocation,Location destinationLocation);