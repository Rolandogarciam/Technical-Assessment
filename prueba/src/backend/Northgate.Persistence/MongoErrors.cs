using MongoDB.Driver;

namespace Northgate.Persistence;

public static class MongoErrors
{
    public static bool IsDuplicateKey(Exception? ex)
    {
        for (; ex is not null; ex = ex.InnerException)
        {
            if (ex is MongoWriteException { WriteError.Category: ServerErrorCategory.DuplicateKey }) return true;
            if (ex is MongoBulkWriteException bulk && bulk.WriteErrors.Any(e => e.Category == ServerErrorCategory.DuplicateKey)) return true;
            if (ex is MongoCommandException { Code: 11000 }) return true;
        }
        return false;
    }
}
