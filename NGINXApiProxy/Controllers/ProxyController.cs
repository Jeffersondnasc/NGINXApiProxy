using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGINXApiProxy.Services;

namespace NGINXApiProxy.Controllers
{
    /// <summary>
    /// Controller responsável por receber requisições autenticadas via OAuth2
    /// e delegar o encaminhamento para o IProxyService.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ProxyController : ControllerBase
    {
        private readonly IProxyService _proxyService;

        public ProxyController(IProxyService proxyService)
        {
            _proxyService = proxyService;
        }

        /// <summary>
        /// Encaminha uma requisição GET para o backend especificado.
        /// Requer autenticação via Bearer Token (OAuth2).
        /// Adiciona automaticamente o cabeçalho Ocp-Apim-Subscription-Key.
        /// </summary>
        /// <param name="agente">Alias do serviço de backend cadastrado em BackendApi:BackendUrls no appsettings.json.</param>
        /// <param name="path">Caminho relativo a ser concatenado à URL base do agente (ex: /v1/clientes/123/pedidos).</param>
        /// <returns>Resposta do backend.</returns>
        [HttpGet("forward")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> ForwardGet([FromQuery] string agente, [FromQuery] string path = "")
        {
            return await Dispatch(HttpMethod.Get, agente, path, null);
        }

        /// <summary>
        /// Encaminha uma requisição POST para o backend especificado.
        /// Requer autenticação via Bearer Token (OAuth2).
        /// Adiciona automaticamente o cabeçalho Ocp-Apim-Subscription-Key.
        /// </summary>
        /// <param name="agente">Alias do serviço de backend cadastrado em BackendApi:BackendUrls no appsettings.json.</param>
        /// <param name="path">Caminho relativo a ser concatenado à URL base do agente (ex: /v1/clientes/123/pedidos).</param>
        /// <param name="body">Corpo da requisição em formato JSON.</param>
        /// <returns>Resposta do backend.</returns>
        [HttpPost("forward")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> ForwardPost([FromQuery] string agente, [FromQuery] string path = "", [FromBody] object? body = null)
        {
            return await Dispatch(HttpMethod.Post, agente, path, body);
        }

        /// <summary>
        /// Encaminha uma requisição PUT para o backend especificado.
        /// Requer autenticação via Bearer Token (OAuth2).
        /// Adiciona automaticamente o cabeçalho Ocp-Apim-Subscription-Key.
        /// </summary>
        /// <param name="agente">Alias do serviço de backend cadastrado em BackendApi:BackendUrls no appsettings.json.</param>
        /// <param name="path">Caminho relativo a ser concatenado à URL base do agente (ex: /v1/clientes/123/pedidos).</param>
        /// <param name="body">Corpo da requisição em formato JSON.</param>
        /// <returns>Resposta do backend.</returns>
        [HttpPut("forward")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> ForwardPut([FromQuery] string agente, [FromQuery] string path = "", [FromBody] object? body = null)
        {
            return await Dispatch(HttpMethod.Put, agente, path, body);
        }

        /// <summary>
        /// Encaminha uma requisição DELETE para o backend especificado.
        /// Requer autenticação via Bearer Token (OAuth2).
        /// Adiciona automaticamente o cabeçalho Ocp-Apim-Subscription-Key.
        /// </summary>
        /// <param name="agente">Alias do serviço de backend cadastrado em BackendApi:BackendUrls no appsettings.json.</param>
        /// <param name="path">Caminho relativo a ser concatenado à URL base do agente (ex: /v1/clientes/123/pedidos).</param>
        /// <returns>Resposta do backend.</returns>
        [HttpDelete("forward")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<IActionResult> ForwardDelete([FromQuery] string agente, [FromQuery] string path = "")
        {
            return await Dispatch(HttpMethod.Delete, agente, path, null);
        }

        private async Task<IActionResult> Dispatch(HttpMethod method, string agente, string path, object? body)
        {
            if (string.IsNullOrWhiteSpace(agente))
                return BadRequest(new { error = "O parâmetro 'agente' é obrigatório." });

            var authHeader = Request.Headers.Authorization.ToString();
            var result = await _proxyService.ForwardAsync(method, agente, path, authHeader, body);

            if (!result.Success)
                return StatusCode(result.StatusCode, new { error = result.ErrorMessage });

            return Content(result.Content, result.ContentType);
        }
    }
}
