using System.Net.Http.Headers;

namespace NGINXApiProxy.Services
{
    /// <summary>
    /// Implementação do serviço de proxy responsável por encaminhar requisições autenticadas
    /// para os backends configurados em BackendApi:BackendUrls, injetando a chave Ocp-Apim-Subscription-Key.
    /// </summary>
    public class ProxyService : IProxyService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ProxyService> _logger;

        public ProxyService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<ProxyService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<ProxyResult> ForwardAsync(
            HttpMethod method,
            string agente,
            string path,
            string? authorizationHeader,
            object? body)
        {
            var baseUrl = _configuration[$"BackendApi:BackendUrls:{agente}"];
            if (string.IsNullOrWhiteSpace(baseUrl))
                return Fail(400, $"Agente '{agente}' não encontrado em BackendApi:BackendUrls.");

            var fullUrl = baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');

            if (!Uri.TryCreate(fullUrl, UriKind.Absolute, out var uri))
                return Fail(400, "A URL final construída não é válida.");

            var subscriptionKey = _configuration["BackendApi:SubscriptionKey"];
            if (string.IsNullOrWhiteSpace(subscriptionKey))
            {
                _logger.LogError("BackendApi:SubscriptionKey não configurada.");
                return Fail(500, "Configuração de chave de assinatura ausente.");
            }

            try
            {
                var client = _httpClientFactory.CreateClient("BackendClient");
                var request = new HttpRequestMessage(method, uri);

                request.Headers.Add("Ocp-Apim-Subscription-Key", subscriptionKey);

                if (!string.IsNullOrEmpty(authorizationHeader))
                    request.Headers.Authorization = AuthenticationHeaderValue.Parse(authorizationHeader);

                if (body != null)
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(body);
                    request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                }

                _logger.LogInformation("Encaminhando {Method} para {Url}", method, uri);

                var response = await client.SendAsync(request);
                var content = await response.Content.ReadAsStringAsync();
                var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";

                return new ProxyResult(true, (int)response.StatusCode, content, contentType);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erro ao encaminhar requisição para {Url}", fullUrl);
                return Fail(502, $"Erro ao conectar ao backend. {ex.Message}");
            }
        }

        private static ProxyResult Fail(int statusCode, string message) =>
            new ProxyResult(false, statusCode, string.Empty, "application/json", message);
    }
}
