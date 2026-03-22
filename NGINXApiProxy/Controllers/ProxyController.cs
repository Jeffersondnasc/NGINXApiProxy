using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;

namespace NGINXApiProxy.Controllers
{
    /// <summary>
    /// Controller responsável por receber requisições autenticadas via OAuth2
    /// e fazer proxy para APIs de backend, adicionando a chave de assinatura.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ProxyController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ProxyController> _logger;

        public ProxyController(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<ProxyController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// Encaminha uma requisição GET para o backend especificado.
        /// Requer autenticação via Bearer Token (OAuth2).
        /// Adiciona automaticamente o cabeçalho Ocp-Apim-Subscription-Key.
        /// </summary>
        /// <param name="backendUrl">URL completa do endpoint de backend para onde a requisição será encaminhada.</param>
        /// <returns>Resposta do backend.</returns>
        [HttpGet("forward")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> ForwardGet([FromQuery] string backendUrl)
        {
            return await ForwardRequest(HttpMethod.Get, backendUrl, null);
        }

        /// <summary>
        /// Encaminha uma requisição POST para o backend especificado.
        /// Requer autenticação via Bearer Token (OAuth2).
        /// Adiciona automaticamente o cabeçalho Ocp-Apim-Subscription-Key.
        /// </summary>
        /// <param name="backendUrl">URL completa do endpoint de backend para onde a requisição será encaminhada.</param>
        /// <param name="body">Corpo da requisição em formato JSON.</param>
        /// <returns>Resposta do backend.</returns>
        [HttpPost("forward")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> ForwardPost([FromQuery] string backendUrl, [FromBody] object? body)
        {
            return await ForwardRequest(HttpMethod.Post, backendUrl, body);
        }

        /// <summary>
        /// Encaminha uma requisição PUT para o backend especificado.
        /// Requer autenticação via Bearer Token (OAuth2).
        /// Adiciona automaticamente o cabeçalho Ocp-Apim-Subscription-Key.
        /// </summary>
        /// <param name="backendUrl">URL completa do endpoint de backend para onde a requisição será encaminhada.</param>
        /// <param name="body">Corpo da requisição em formato JSON.</param>
        /// <returns>Resposta do backend.</returns>
        [HttpPut("forward")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> ForwardPut([FromQuery] string backendUrl, [FromBody] object? body)
        {
            return await ForwardRequest(HttpMethod.Put, backendUrl, body);
        }

        /// <summary>
        /// Encaminha uma requisição DELETE para o backend especificado.
        /// Requer autenticação via Bearer Token (OAuth2).
        /// Adiciona automaticamente o cabeçalho Ocp-Apim-Subscription-Key.
        /// </summary>
        /// <param name="backendUrl">URL completa do endpoint de backend para onde a requisição será encaminhada.</param>
        /// <returns>Resposta do backend.</returns>
        [HttpDelete("forward")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> ForwardDelete([FromQuery] string backendUrl)
        {
            return await ForwardRequest(HttpMethod.Delete, backendUrl, null);
        }

        private async Task<IActionResult> ForwardRequest(HttpMethod method, string backendUrl, object? body)
        {
            if (string.IsNullOrWhiteSpace(backendUrl))
                return BadRequest(new { error = "O parâmetro 'backendUrl' é obrigatório." });

            if (!Uri.TryCreate(backendUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return BadRequest(new { error = "O parâmetro 'backendUrl' deve ser uma URL absoluta válida (http ou https)." });

            var subscriptionKey = _configuration["BackendApi:SubscriptionKey"];
            if (string.IsNullOrWhiteSpace(subscriptionKey))
            {
                _logger.LogError("BackendApi:SubscriptionKey não configurada.");
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Configuração de chave de assinatura ausente." });
            }

            try
            {
                var client = _httpClientFactory.CreateClient("BackendClient");
                var request = new HttpRequestMessage(method, uri);

                // Adiciona a chave de assinatura do backend
                request.Headers.Add("Ocp-Apim-Subscription-Key", subscriptionKey);

                // Propaga o token Bearer do usuário autenticado
                var authHeader = Request.Headers.Authorization.ToString();
                if (!string.IsNullOrEmpty(authHeader))
                    request.Headers.Authorization = AuthenticationHeaderValue.Parse(authHeader);

                // Propaga o corpo da requisição, se houver
                if (body != null)
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(body);
                    request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                }

                _logger.LogInformation("Encaminhando {Method} para {Url}", method, uri);

                var response = await client.SendAsync(request);
                var content = await response.Content.ReadAsStringAsync();
                var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";

                return Content(content, contentType);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erro ao encaminhar requisição para {Url}", backendUrl);
                return StatusCode(StatusCodes.Status502BadGateway, new { error = "Erro ao conectar ao backend.", details = ex.Message });
            }
        }
    }
}
