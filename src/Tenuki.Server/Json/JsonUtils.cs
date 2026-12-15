using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tenuki.Server.Json;

internal static class JsonUtils
{
    public static void ConfigureOptions(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new IdJsonConverterFactory());
        options.Converters.Add(new SecretTokenHashJsonConverter());
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    }
}
