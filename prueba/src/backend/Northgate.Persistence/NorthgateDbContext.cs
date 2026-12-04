using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.EntityFrameworkCore.Extensions;
using Northgate.Domain.Policies;
using Northgate.Domain.Quotes;

namespace Northgate.Persistence;

public sealed class NorthgateDbContext(DbContextOptions<NorthgateDbContext> options) : DbContext(options)
{
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Policy> Policies => Set<Policy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Quote>(quote =>
        {
            quote.ToCollection("quotes");
            quote.HasKey(q => q.Id);
            quote.Ignore(q => q.AnnualPremium);
            quote.Property(q => q.BusinessType).HasConversion<string>();
            quote.Property(q => q.InsuredValue).HasBsonRepresentation(BsonType.Decimal128);
            quote.Property(q => q.StartDate).HasConversion(DateOnlyAsIsoString.Converter);
            quote.Property(q => q.EndDate).HasConversion(DateOnlyAsIsoString.Converter);
            quote.Property(q => q.ValidUntil).HasConversion(DateOnlyAsIsoString.Converter);
            quote.Property(q => q.PolicyId).IsRequired(false);
            quote.Property(q => q.PolicyNumber).IsRequired(false);
            quote.Property(q => q.ReviewDecision).HasConversion<string>();
            quote.OwnsMany(q => q.ReviewReasons);
            quote.Navigation(q => q.ReviewReasons).UsePropertyAccessMode(PropertyAccessMode.Field);
            quote.OwnsOne(q => q.Rating, rating =>
            {
                rating.Property(r => r.RatePerThousand).HasBsonRepresentation(BsonType.Decimal128);
                rating.Property(r => r.BasePremium).HasBsonRepresentation(BsonType.Decimal128);
                rating.Property(r => r.LargeValueLoading).HasBsonRepresentation(BsonType.Decimal128);
                rating.Property(r => r.CalculatedPremium).HasBsonRepresentation(BsonType.Decimal128);
                rating.Property(r => r.AnnualPremium).HasBsonRepresentation(BsonType.Decimal128);
            });
        });

        modelBuilder.Entity<Policy>(policy =>
        {
            policy.ToCollection("policies");
            policy.HasKey(p => p.Id);
            policy.Property(p => p.BusinessType).HasConversion<string>();
            policy.Property(p => p.StartDate).HasConversion(DateOnlyAsIsoString.Converter);
            policy.Property(p => p.EndDate).HasConversion(DateOnlyAsIsoString.Converter);
            policy.Property(p => p.CancellationEffectiveDate).HasConversion(DateOnlyAsIsoString.Converter);
            policy.Property(p => p.Revision).IsConcurrencyToken();
            policy.Ignore(p => p.CurrentVersion);
            policy.Ignore(p => p.InsuredValue);
            policy.Ignore(p => p.TotalTermDays);
            policy.Ignore(p => p.NetPremium);
            policy.Ignore(p => p.AnnualPremiumInForce);

            policy.OwnsMany(p => p.Versions, version =>
            {
                version.Property(v => v.Type).HasConversion<string>();
                version.Property(v => v.EffectiveDate).HasConversion(DateOnlyAsIsoString.Converter);
                version.Property(v => v.InsuredValue).HasBsonRepresentation(BsonType.Decimal128);
                version.Property(v => v.AnnualPremium).HasBsonRepresentation(BsonType.Decimal128);
            });
            policy.Navigation(p => p.Versions).UsePropertyAccessMode(PropertyAccessMode.Field);

            policy.OwnsMany(p => p.Movements, movement =>
            {
                movement.Property(m => m.Type).HasConversion<string>();
                movement.Property(m => m.EffectiveDate).HasConversion(DateOnlyAsIsoString.Converter);
                movement.Property(m => m.AnnualPremiumBefore).HasBsonRepresentation(BsonType.Decimal128);
                movement.Property(m => m.AnnualPremiumAfter).HasBsonRepresentation(BsonType.Decimal128);
                movement.Property(m => m.Amount).HasBsonRepresentation(BsonType.Decimal128);
            });
            policy.Navigation(p => p.Movements).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}
