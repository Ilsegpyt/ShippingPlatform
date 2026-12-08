using Customers.Application.Abstractions;
using Customers.Contracts;
using Customers.Domain.Entities;

namespace Customers.Application.Services;

/// <summary>
/// Application service responsible for Customer queries exposed
/// through the shared ICustomerQueries contract.
/// </summary>
internal sealed class CustomerQueries(ICustomerRepository repository) : ICustomerQueries
{
    public async Task<CustomerAuthInfo?> GetByUserIdAsync(
     Guid userId,
     CancellationToken ct)
    {
        var customer = await repository.GetByUserIdAsync(userId, ct);

        return customer is null
            ? null
            : new CustomerAuthInfo(
                customer.Id,
                customer.Status == CustomerStatus.Active,
                customer.IsDeleted);
    }

    public async Task<CustomerInfo?> GetByIdAsync(
        Guid customerId,
        CancellationToken ct)
    {
        var customer = await repository.GetByIdAsync(customerId, ct);

        return customer is null
            ? null
            : new CustomerInfo(
                customer.Id,
                customer.Status == CustomerStatus.Active,
                customer.IsDeleted);
    }
    public async Task<CustomerOwnerInfo?> GetOwnerByCustomerIdAsync(Guid customerId, CancellationToken ct)
    {
        var customer = await repository.GetOwnerByCustomerIdAsync(customerId, ct);

        return customer is null
            ? null
            : new CustomerOwnerInfo(
                customer.Id,
                customer.OwnerUserId,
                  customer.OwnerEmail);
    }
    public async Task<CustomerMeInfo?> GetMeByUserIdAsync(Guid userId, CancellationToken ct)
    {
        var customer = await repository.GetByUserIdAsync(userId, ct);

        return customer is null
            ? null
            : new CustomerMeInfo(
                customer.Id,
                customer.OwnerName,
                customer.CompanyName,
                customer.OwnerPhone,
                customer.OwnerEmail);
    }
    public async Task<IReadOnlyList<CustomerAssignmentInfo>> GetByIdsAsync(
    IReadOnlyCollection<Guid> customerIds,
    CancellationToken ct)
    {
        if (customerIds.Count == 0)
            return [];

        var customers = await repository.ListByIdsAsync(
            customerIds,
            0,
            customerIds.Count,
            ct);

        return customers
            .Select(customer => new CustomerAssignmentInfo(
                customer.Id,
                customer.OwnerName,
                customer.CompanyName,
                customer.Status == CustomerStatus.Active,
                customer.IsDeleted))
            .ToList();
    }
    public async Task<IReadOnlyList<CustomerAssignmentInfo>> GetAllForAssignmentAsync(
    CancellationToken ct)
    {
        var customers = await repository.ListAsync(
            0,
            int.MaxValue,
            ct);

        return customers
            .Select(customer =>
                new CustomerAssignmentInfo(
                    customer.Id,
                    customer.OwnerName,
                    customer.CompanyName,
                    customer.Status == CustomerStatus.Active,
                    customer.IsDeleted))
            .ToList();
    }

    public async Task<IReadOnlyList<CustomerOperationOption>> GetAllForOperationsAsync(
        CancellationToken ct)
    {
        var customers = await repository.ListAsync(
            0,
            int.MaxValue,
            ct);

        return customers
            .Where(customer =>
                customer.Status == CustomerStatus.Active &&
                !customer.IsDeleted)
            .Select(customer => new CustomerOperationOption(
                customer.Id,
                customer.CompanyName,
                customer.OwnerName,
                customer.OwnerEmail,
                customer.Abbreviation))
            .ToList();
    }

}