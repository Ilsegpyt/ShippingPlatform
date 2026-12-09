using BuildingBlocks.Application;
using Customers.Contracts;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Identity.Domain.Repositories;
using Identity.Domain.ValueObjects;
using MediatR;

namespace Identity.Application.Me.GetMe;

public sealed class GetMeQueryHandler(
    ICustomerQueries customerQueries,
    ISubAccountRepository subAccounts,
    IInternalUserRepository internalUsers,
    IRoleRepository roles)
    : IRequestHandler<GetMeQuery, Result<MeResponse>>
{
    public async Task<Result<MeResponse>> Handle(
        GetMeQuery query,
        CancellationToken ct)
    {
        if (query.ImpersonatedCustomerId is { } impersonatedCustomerId)
        {
            return await GetImpersonatedCustomerAsync(
                query.UserId,
                impersonatedCustomerId,
                ct);
        }

        var customer = await customerQueries.GetByUserIdAsync(
            query.UserId,
            ct);

        if (customer is not null)
        {
            if (!customer.IsActive)
            {
                return Result.Failure<MeResponse>(
                    "This account has been deactivated.");
            }

            var customerMe = await customerQueries.GetMeByUserIdAsync(
                query.UserId,
                ct);

            var permissions = PermissionCatalog.CustomerOwnerPermissions
                .Select(x => x.Value)
                .ToList();

            return new MeResponse(
                query.UserId,
                customer.CustomerId,
                "customer",
                customer.CustomerId,
                customerMe.OwnerName,
                customerMe.OwnerEmail,
                customerMe.OwnerPhone,
                customerMe.CompanyName,
                null,
                permissions);
        }

        var subAccount = await subAccounts.GetByUserIdAsync(
            query.UserId,
            ct);

        if (subAccount is not null)
        {
            if (subAccount.Status != SubAccountStatus.Active)
            {
                return Result.Failure<MeResponse>(
                    "This account has been deactivated.");
            }

            var permissions = PermissionCatalog.All
                .Where(subAccount.HasPermission)
                .Select(x => x.Value)
                .ToList();

            return new MeResponse(
                query.UserId,
                subAccount.Id,
                "subaccount",
                subAccount.CustomerId,
                subAccount.Name,
                subAccount.Email,
                null,
                null,
                null,
                permissions);
        }

        var internalUser = await internalUsers.GetByUserIdAsync(
            query.UserId,
            ct);

        if (internalUser is null)
        {
            return Result.Failure<MeResponse>(
                "No business profile is linked to this account.");
        }

        if (internalUser.Status != InternalUserStatus.Active)
        {
            return Result.Failure<MeResponse>(
                "This account has been deactivated.");
        }

        var role = await roles.GetByIdAsync(
            internalUser.RoleId,
            ct);

        if (role is null || role.Status != RoleStatus.Active)
        {
            return Result.Failure<MeResponse>(
                "User role is not available.");
        }

        var internalPermissions = (role.Name == "Super Admin"
            ? PermissionCatalog.All
            : PermissionCatalog.All.Where(role.HasPermission))
            .Select(x => x.Value)
            .ToList();

        return new MeResponse(
            query.UserId,
            internalUser.Id,
            "internal",
            null,
            internalUser.Name,
            internalUser.Email,
            internalUser.Phone,
            null,
            role.Name,
            internalPermissions);
    }

    // A staff member impersonating a customer sees the customer's portal: the customer's
    // profile and the permissions PermissionAuthorizationHandler grants an impersonation token.
    private async Task<Result<MeResponse>> GetImpersonatedCustomerAsync(
        Guid impersonatorUserId,
        Guid customerId,
        CancellationToken ct)
    {
        var customer = await customerQueries.GetByIdAsync(customerId, ct);

        var owner = customer is { IsActive: true, IsDeleted: false }
            ? await customerQueries.GetOwnerByCustomerIdAsync(customerId, ct)
            : null;

        var customerMe = owner is null
            ? null
            : await customerQueries.GetMeByUserIdAsync(owner.OwnerUserId, ct);

        if (customerMe is null)
        {
            return Result.Failure<MeResponse>(
                "The impersonated customer account is not available.");
        }

        var permissions = PermissionCatalog.CustomerOwnerPermissions
            .Append(PermissionCatalog.ImpersonatedCustomerView)
            .Select(x => x.Value)
            .ToList();

        return new MeResponse(
            impersonatorUserId,
            customerId,
            "impersonation",
            customerId,
            customerMe.OwnerName,
            customerMe.OwnerEmail,
            customerMe.OwnerPhone,
            customerMe.CompanyName,
            null,
            permissions);
    }
}