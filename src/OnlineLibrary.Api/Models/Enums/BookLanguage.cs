using NpgsqlTypes;

namespace OnlineLibrary.Api.Models.Enums;

public enum BookLanguage
{
    [PgName("uk")]
    Uk,

    [PgName("en")]
    En,

    [PgName("zh")]
    Zh
}
