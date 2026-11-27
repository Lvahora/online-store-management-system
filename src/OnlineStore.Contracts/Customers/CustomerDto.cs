namespace OnlineStore.Contracts.Customers;

public record CustomerDto(
    Guid Id,
    string FullName,
    string Email,
    string Phone,
    string City,
    int OrdersCount,
    decimal TotalSpent
);

public record SaveCustomerRequest(
    Guid? Id,
    string FullName,
    string Email,
    string Phone,
    string City
);
