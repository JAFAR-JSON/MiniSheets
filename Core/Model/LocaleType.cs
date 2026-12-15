using System.Text.Json.Serialization;

namespace MiniSheets.Core.Model;

public enum LocaleType
{
    [JsonStringEnumMemberName("en-US")]
    EN_US,
    [JsonStringEnumMemberName("lt-LT")]
    LT_LT
}
