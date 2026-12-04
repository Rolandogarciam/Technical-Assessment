using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Northgate.Persistence;

namespace Northgate.Api.Tests;

public class MongoSchemaTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Quotes_saved_before_review_existed_are_backfilled_and_readable()
    {
        var client = factory.CreateClient();
        var db = factory.Services.GetRequiredService<IMongoDatabase>();
        var quotes = db.GetCollection<BsonDocument>("quotes");
        var created = await client.CreateQuoteAsync();
        await quotes.UpdateOneAsync(new BsonDocument("_id", created.Id()),
            Builders<BsonDocument>.Update.Unset("ReviewRequired").Unset("ReviewReasons").Unset("ReviewRuleVersion"));

        await MongoSchema.EnsureAsync(db);
        await MongoSchema.EnsureAsync(db);

        var list = await client.GetFromJsonAsync<JsonElement>("/api/quotes?pageSize=50");
        var old = list.GetProperty("items").EnumerateArray().Single(q => q.Id() == created.Id());
        Assert.Equal("Valid", old.GetProperty("status").GetString());
        Assert.False(old.GetProperty("review").GetProperty("required").GetBoolean());
    }
}
