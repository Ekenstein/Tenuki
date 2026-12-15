using Tenuki.Server.Json;

namespace Tenuki.Server.Configuration;

internal static class HttpConfiguration
{
    public static void AddTenukiHttp(this IServiceCollection services)
    {
        services.ConfigureHttpJsonOptions(options =>
            JsonUtils.ConfigureOptions(options.SerializerOptions)
        );
    }
}
