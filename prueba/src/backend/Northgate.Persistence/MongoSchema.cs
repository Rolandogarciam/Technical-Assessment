using MongoDB.Bson;
using MongoDB.Driver;

namespace Northgate.Persistence;

// The MongoDB EF Core provider has no migrations: indexes and additive backfills run idempotently at startup.
public static class MongoSchema
{
    public static async Task EnsureAsync(IMongoDatabase db)
    {
        var policies = db.GetCollection<BsonDocument>("policies");
        await policies.Indexes.CreateManyAsync(
        [
            // Guarantees a quote becomes at most one policy, even under concurrent issue requests.
            new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Ascending("QuoteId"), new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Ascending("PolicyNumber"), new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Descending("IssuedAt")),
        ]);

        var quotes = db.GetCollection<BsonDocument>("quotes");

        // Quotes saved before the review rule existed (R07) were never subject to review.
        await quotes.UpdateManyAsync(
            Builders<BsonDocument>.Filter.Exists("ReviewRequired", false),
            Builders<BsonDocument>.Update.Set("ReviewRequired", false).Set("ReviewReasons", new BsonArray()));

        await quotes.Indexes.CreateManyAsync(
        [
            new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Ascending("QuoteNumber"), new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<BsonDocument>(Builders<BsonDocument>.IndexKeys.Descending("CreatedAt")),
        ]);
    }
}
