using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Northgate.Api.Tests;

public class QuoteStorageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Amounts_are_stored_as_decimal128_and_dates_as_iso_strings()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/quotes",
            new { businessName = "Acme", businessType = "Office", insuredValue = 200000.50m, startDate = "2026-12-10" });
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        var db = factory.Services.GetRequiredService<IMongoDatabase>();
        var doc = await db.GetCollection<BsonDocument>("quotes").Find(new BsonDocument("_id", id)).SingleAsync();

        Assert.Equal(BsonType.Decimal128, doc["InsuredValue"].BsonType);
        Assert.Equal(200000.50m, doc["InsuredValue"].AsDecimal);
        Assert.Equal(BsonType.Decimal128, doc["Rating"]["AnnualPremium"].BsonType);
        Assert.Equal("2026-12-10", doc["StartDate"].AsString);
        Assert.Equal("Office", doc["BusinessType"].AsString);
    }
}
