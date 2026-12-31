using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace Product.Application.Common;

public class CacheInvalidator(HybridCache cache, ILogger<CacheInvalidator> logger)
{
    // Chamado depois de gravar no banco: uma falha aqui não pode virar erro, nem o pedido ser cancelado no meio.
    public async Task InvalidateAsync(string tag)
    {
        try
        {
            await cache.RemoveByTagAsync(tag);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Cache {Tag} não foi limpo; pode ficar desatualizado até expirar", tag);
        }
    }
}
