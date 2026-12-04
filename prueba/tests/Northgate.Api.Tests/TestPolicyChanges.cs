using Northgate.Persistence;
using Northgate.Domain.Policies;

namespace Northgate.Api.Tests;

public static class TestPolicyChanges
{
    // Simulates a domain change by bumping the concurrency token, as every policy mutation does.
    public static void Touch(NorthgateDbContext db, Policy policy) =>
        db.Entry(policy).Property(p => p.Revision).CurrentValue = policy.Revision + 1;
}
