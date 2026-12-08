namespace Customers.Contracts;

public interface ICustomerQueries
{
    Task<CustomerAuthInfo?> GetByUserIdAsync(Guid userId, CancellationToken ct);
    Task<CustomerInfo?> GetByIdAsync(Guid customerId, CancellationToken ct);
    Task<CustomerOwnerInfo?> GetOwnerByCustomerIdAsync(Guid customerId, CancellationToken ct);
    Task<CustomerMeInfo?> GetMeByUserIdAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlyList<CustomerAssignmentInfo>> GetByIdsAsync(
    IReadOnlyCollection<Guid> customerIds,
    CancellationToken ct);
    Task<IReadOnlyList<CustomerAssignmentInfo>> GetAllForAssignmentAsync(
    CancellationToken ct);
    Task<IReadOnlyList<CustomerOperationOption>> GetAllForOperationsAsync(
        CancellationToken ct);
}

public sealed record CustomerAuthInfo(Guid CustomerId, bool IsActive, bool IsDeleted);
public sealed record CustomerInfo(Guid CustomerId, bool IsActive, bool IsDeleted);
public sealed record CustomerOwnerInfo(Guid CustomerId, Guid OwnerUserId, string OwnerEmail);
public sealed record CustomerMeInfo(Guid CustomerId, string OwnerName, string CompanyName, string OwnerPhone, string OwnerEmail);


public sealed record CustomerAssignmentInfo(
    Guid CustomerId,
    string OwnerName,
    string CompanyName,
    bool IsActive,
    bool IsDeleted);

public sealed record CustomerOperationOption(
    Guid CustomerId,
    string CompanyName,
    string OwnerName,
    string OwnerEmail,
    string? Abbreviation);




