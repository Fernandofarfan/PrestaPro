using Microsoft.Extensions.Caching.Memory;
using TuCredito.Models.EntidadesApisTerceros;
using TuCredito.Services.Interfaces.Clients;

namespace TuCredito.Services.Implementations.Clients;
    public class DolarService : IDolarService
    {
        private readonly HttpClient _httpClient;
        private readonly IMemoryCache _cache;
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        private const string CacheKey = "dolar-oficial";
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

        public DolarService(HttpClient httpClient, IMemoryCache cache)
        {
            _httpClient = httpClient;
            _cache = cache;
        }

        public async Task<DolarOficialModel?> GetDolarOficialAsync(CancellationToken cancellationToken = default)
        {
            if (_cache.TryGetValue<DolarOficialModel>(CacheKey, out var cached))
                return cached;

            await _semaphore.WaitAsync(cancellationToken);
            try
            {
                if (_cache.TryGetValue<DolarOficialModel>(CacheKey, out var cached2))
                    return cached2;

                var response = await _httpClient.GetFromJsonAsync<DolarOficialModel>("dolares/oficial", cancellationToken);

                if (response != null)
                    _cache.Set(CacheKey, response, CacheDuration);

                return response;
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }
