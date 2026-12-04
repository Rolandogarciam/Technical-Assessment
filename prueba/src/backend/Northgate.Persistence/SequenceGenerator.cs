using MongoDB.Bson;
using MongoDB.Driver;

namespace Northgate.Persistence;

// The EF Core Mongo provider has no sequences, so numbers come from an atomic $inc on a counters document.
public sealed class SequenceGenerator(IMongoDatabase database)
{
    private readonly IMongoCollection<BsonDocument> _counters = database.GetCollection<BsonDocument>("counters");

    public async Task<long> NextAsync(string name, CancellationToken ct)
    {
        var counter = await _counters.FindOneAndUpdateAsync(
            Builders<BsonDocument>.Filter.Eq("_id", name),
            Builders<BsonDocument>.Update.Inc("value", 1L),
            new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = true, ReturnDocument = ReturnDocument.After },
            ct);
        return counter["value"].ToInt64();
    }
}
