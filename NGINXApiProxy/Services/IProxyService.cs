namespace NGINXApiProxy.Services
{
    /// <summary>
    /// Contrato do serviço responsável por encaminhar requisições HTTP para os backends configurados.
    /// </summary>
    public interface IProxyService
    {
        /// <summary>
        /// Encaminha uma requisição HTTP para o backend correspondente ao alias informado,
        /// concatenando o path relativo à URL base cadastrada no appsettings.json.
        /// </summary>
        /// <param name="method">Método HTTP (GET, POST, PUT, DELETE).</param>
        /// <param name="agente">Alias do serviço em BackendApi:BackendUrls.</param>
        /// <param name="path">Caminho relativo a ser adicionado à URL base.</param>
        /// <param name="authorizationHeader">Valor do cabeçalho Authorization do cliente original.</param>
        /// <param name="body">Corpo da requisição (apenas para POST/PUT).</param>
        /// <returns>Resultado da chamada ao backend.</returns>
        Task<ProxyResult> ForwardAsync(
            HttpMethod method,
            string agente,
            string path,
            string? authorizationHeader,
            object? body);
    }

    /// <summary>
    /// Representa o resultado de uma chamada de proxy ao backend.
    /// </summary>
    public sealed record ProxyResult(bool Success, int StatusCode, string Content, string ContentType, string? ErrorMessage = null);
}
