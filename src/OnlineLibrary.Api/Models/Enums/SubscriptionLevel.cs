using NpgsqlTypes;

namespace OnlineLibrary.Api.Models.Enums;

public enum SubscriptionLevel
{
    [PgName("guest")]
    Guest,

    [PgName("basic")]
    Basic,

    [PgName("premium")]
    Premium
}
