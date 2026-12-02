using NpgsqlTypes;

namespace OnlineLibrary.Api.Models.Enums;

public enum NotificationSetting
{
    [PgName("all")]
    All,

    [PgName("recommend")]
    Recommend,

    [PgName("nothing")]
    Nothing
}
