using NpgsqlTypes;

namespace OnlineLibrary.Api.Models.Enums;

public enum RateType
{
    [PgName("comment")]
    Comment,

    [PgName("review")]
    Review
}
