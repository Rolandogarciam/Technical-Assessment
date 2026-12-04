using MongoDB.Bson;

namespace Northgate.Persistence;

/// <summary>Ids for new documents: MongoDB ObjectIds as strings, so callers never depend on the driver.</summary>
public static class DocumentIds
{
    public static string New() => ObjectId.GenerateNewId().ToString();
}
