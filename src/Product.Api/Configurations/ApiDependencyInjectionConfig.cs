using Product.Api.Configurations.Extensions;
using Product.Api.Configurations.OpenApi;
using Product.Api.Configurations.Security;

namespace Product.Api.Configurations;

public static class ApiDependencyInjectionConfig
{
    public static IServiceCollection ConfigureApi(this IServiceCollection services,
        IConfiguration configuration)
    {
        // Registrar Repositories
        services.AddControllers();

        services.AddProblemDetails();
        
        services.AddVersionedOpenApi();

        services.AddJwtAuthentication();
        
        return services;
    }

    public static WebApplication UseApi(this WebApplication app)
    {
        app.UseExceptionHandler();

        //app.ApplyMigrations();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();

            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "OpenAPI v1");
            });
        }

        app.UseHttpsRedirection();

        app.UseAuthentication();

        app.UseAuthorization();

        // Todo endpoint exige login, mesmo que alguém esqueça de declarar a permissão.
        app.MapControllers().RequireAuthorization();

        return app;
    }
}