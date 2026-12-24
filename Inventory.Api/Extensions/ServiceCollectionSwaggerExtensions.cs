using Inventory.Api.Constants;
using Microsoft.OpenApi;

namespace Inventory.Api.Extensions;

internal static class ServiceCollectionSwaggerExtensions
{
    internal static IServiceCollection RegisterSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc(SwaggerConstants.Version, new OpenApiInfo
            {
                Version = SwaggerConstants.Version,
                Title = SwaggerConstants.Title,
                Description = SwaggerConstants.Description
            });

            options.AddSecurityDefinition(SwaggerConstants.BearerScheme, new OpenApiSecurityScheme
            {
                In = ParameterLocation.Header,
                Name = SwaggerConstants.AuthorizationHeader,
                Description = SwaggerConstants.BearerDescription,
                Type = SecuritySchemeType.Http,
                Scheme = SwaggerConstants.BearerScheme.ToLowerInvariant(),
                BearerFormat = SwaggerConstants.BearerFormat
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecuritySchemeReference(SwaggerConstants.BearerScheme, document),
                    new List<string>()
                }
            });

            var xmlPath = Path.ChangeExtension(typeof(Startup).Assembly.Location, ".xml");
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }
        });
        return services;
    }
}
