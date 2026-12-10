namespace Tenuki.Server.Configuration;

public static class HttpConfiguration
{
    public static void AddTenukiHttp(this IServiceCollection services)
    {
        services.ConfigureHttpJsonOptions(options =>
            JsonUtils.ConfigureOptions(options.SerializerOptions)
        );
    }
}
