using Identity.Application.Abstractions;
using Identity.Domain.Impersonation;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Persistence.Repositories;

public sealed class ImpersonationAuditLogRepository(IdentityDbContext dbContext) : IImpersonationAuditLogRepository
{
  
    public void Add(ImpersonationAuditLog auditLog, CancellationToken ct)
    {
         dbContext.Add(auditLog);
    }

    public async Task<ImpersonationAuditLog?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await dbContext.ImpersonationAuditLogs.FirstOrDefaultAsync(x => x.Id == id, ct);

    }

    // TargetCustomerUserId holds the customer id (ImpersonateCustomerCommandHandler passes CustomerId).
    public async Task<ImpersonationAuditLog?> GetLatestOpenAsync(Guid impersonatorUserId, Guid customerId, CancellationToken ct)
    {
        return await dbContext.ImpersonationAuditLogs
            .Where(x => x.ImpersonatorUserId == impersonatorUserId
                     && x.TargetCustomerUserId == customerId
                     && x.EndedAtUtc == null)
            .OrderByDescending(x => x.StartedAtUtc)
            .FirstOrDefaultAsync(ct);
    }
}