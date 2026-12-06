using Microsoft.Extensions.Options;

namespace AtfLogBook.Services.Json;

public static class JsonStoreExtensions
{
    /// <summary>Registers the JSON store and the repositories the pages use.</summary>
    public static IServiceCollection AddJsonContextStore(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ContextOptions>(configuration.GetSection(ContextOptions.SectionName));
        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<ContextOptions>>().Value;
            var root = provider.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
            return new JsonContextStore(Resolve(root, options.Path), Resolve(root, options.SeedPath));
        });
        services.AddSingleton<IAtfLogRepository, JsonAtfLogRepository>();
        services.AddSingleton<IOpsRepository, JsonOpsRepository>();
        services.AddSingleton<ISalesRepository, JsonSalesRepository>();
        services.AddSingleton<ISalesByDateRepository, JsonSalesByDateRepository>();
        services.AddSingleton<IAcquisitionsByDateRepository, JsonAcquisitionsByDateRepository>();
        return services;
    }

    private static string Resolve(string contentRoot, string path) =>
        Path.IsPathRooted(path) ? path : Path.Combine(contentRoot, path);
}
