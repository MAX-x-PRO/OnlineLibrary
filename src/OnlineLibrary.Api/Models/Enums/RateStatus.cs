using NpgsqlTypes;

namespace OnlineLibrary.Api.Models.Enums;

public enum RateStatus
{
    [PgName("draft")]
    Draft,

    [PgName("pending")]
    Pending,

    [PgName("approved")]
    Approved,

    [PgName("rejected")]
    Rejected
}
