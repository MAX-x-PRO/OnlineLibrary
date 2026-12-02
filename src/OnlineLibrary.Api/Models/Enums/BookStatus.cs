using NpgsqlTypes;

namespace OnlineLibrary.Api.Models.Enums;

public enum BookStatus
{
    [PgName("draft")]
    Draft,

    [PgName("published")]
    Published,

    [PgName("archived")]
    Archived
}
