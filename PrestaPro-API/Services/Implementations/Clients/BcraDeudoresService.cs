using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using PrestaPro.Models.EntidadesApisTerceros;
using PrestaPro.Models.Enums;
using PrestaPro.Services.Interfaces.Clients;

namespace PrestaPro.Services.Implementations.Clients;
    public class BcraDeudoresService : IBcraDeudoresService
    {
        private readonly HttpClient _httpClient;
        private readonly IMemoryCache _cache;

        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(15);

        public BcraDeudoresService(HttpClient httpClient, IMemoryCache cache)
        {
            _httpClient = httpClient;
            _cache = cache;
        }

        public async Task<DeudaResponse?> GetDeudasByCuitAsync(long cuit, CancellationToken cancellationToken = default)
        {
            var cacheKey = $"bcra-deudas-{cuit}";
            if (_cache.TryGetValue<DeudaResponse>(cacheKey, out var cached) && cached is not null)
                return cached;

            var requestUrl = $"Deudas/{cuit}";

            try
            {
                var response = await _httpClient.GetAsync(requestUrl, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        return null;
                    }
                    response.EnsureSuccessStatusCode();
                }

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    Converters = { new JsonStringEnumConverter() } 
                };

                var bcraResponse = await response.Content.ReadFromJsonAsync<BcraApiResponse>(options, cancellationToken);
                
                if (bcraResponse == null || bcraResponse.Results == null) return null;

                var resultado = new DeudaResponse
                {
                    Cuit = bcraResponse.Results.Identificacion,
                    Deudas = bcraResponse.Results.Periodos?
                        .SelectMany(p => p.Entidades ?? new List<BcraEntidad>())
                        .Select(e => new EntidadDeuda
                        {
                            Entidad = e.Entidad,
                            Situacion = Enum.IsDefined(typeof(SituacionCrediticia), e.Situacion)
                                        ? (SituacionCrediticia)e.Situacion
                                        : SituacionCrediticia.Desconocido, 
                            Monto = e.Monto,
                            DiasAtraso = e.DiasAtrasoPago
                        }).ToList() ?? new List<EntidadDeuda>()
                };

                _cache.Set(cacheKey, resultado, CacheDuration);

                return resultado;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al consultar la API del BCRA: {ex.Message}", ex);
            }
        }
    }
