namespace Product.Api.Configurations.Extensions;

public static class RequiredSettingsExtensions
{
    // Falha ao iniciar, e não na primeira requisição, listando tudo o que falta de uma vez.
    public static void RequireSettings(this IConfiguration configuration, params string[] names)
    {
        var missing = names.Where(name => string.IsNullOrWhiteSpace(configuration[name])).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"Configuração ausente: {string.Join(", ", missing)}. Veja o README.");
    }
}
