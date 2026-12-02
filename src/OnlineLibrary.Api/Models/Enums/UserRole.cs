using NpgsqlTypes;

namespace OnlineLibrary.Api.Models.Enums;

public enum UserRole
{
    [PgName("user")]
    User,

    [PgName("mod")]
    Mod,

    [PgName("admin")]
    Admin
}
