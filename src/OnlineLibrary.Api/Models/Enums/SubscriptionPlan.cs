using NpgsqlTypes;

namespace OnlineLibrary.Api.Models.Enums;

public enum SubscriptionPlan
{
    [PgName("basic")]
    Basic,

    [PgName("premium")]
    Premium
}
