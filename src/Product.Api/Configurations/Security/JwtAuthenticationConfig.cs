using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Product.Api.Configurations.Security;

public static class JwtAuthenticationConfig
{
    public static void AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Cada permissão vira uma policy de mesmo nome.
        services.AddAuthorization(options =>
        {
            foreach (var permission in Permissions.All)
                options.AddPolicy(permission, policy => policy.RequireClaim("permission", permission));
        });

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, configuration) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = Required(configuration, "Jwt:Issuer"),
                    ValidAudience = Required(configuration, "Jwt:Audience"),
                    IssuerSigningKey = PublicKey(configuration),
                    ValidAlgorithms = [SecurityAlgorithms.EcdsaSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.Name
                };
            });
    }

    // Só a chave pública: esta API confere tokens, mas não consegue emitir nenhum.
    private static ECDsaSecurityKey PublicKey(IConfiguration configuration)
    {
        var key = ECDsa.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(Required(configuration, "Jwt:PublicKey")), out _);
        return new ECDsaSecurityKey(key);
    }

    private static string Required(IConfiguration configuration, string name) =>
        configuration[name] ?? throw new InvalidOperationException($"{name} não configurada. Veja o README.");
}
