# NGINXApiProxy

API Gateway desenvolvida em **.NET 10 (C#)** que:

- Recebe requisições autenticadas via **OAuth 2.0 (Bearer Token)**
- Encaminha as chamadas para APIs de backend configuradas
- Injeta automaticamente o cabeçalho **`Ocp-Apim-Subscription-Key`** em todas as requisições ao backend
- Expõe documentação interativa via **Swagger / OpenAPI**

---

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Provedor OAuth2 configurado (ex: Azure AD, Keycloak, Auth0)

---

## Como executar

```bash
cd NGINXApiProxy
dotnet run --launch-profile https
```

Após a inicialização, acesse a documentação Swagger em:

- **HTTPS:** https://localhost:7007/swagger
- **HTTP:** http://localhost:5149/swagger

---

## Configuração

Todas as configurações ficam no arquivo **`appsettings.json`** (ou `appsettings.Development.json` para desenvolvimento):

```json
{
  "OAuth2": {
    "Authority": "https://seu-provedor-oauth2.com/",
    "Audience": "sua-audience-api"
  },
  "BackendApi": {
    "SubscriptionKey": "SUA_CHAVE_OCP_APIM_AQUI",
    "BackendUrls": {
      "servico-a": "https://api-backend-a.exemplo.com",
      "servico-b": "https://api-backend-b.exemplo.com"
    }
  }
}
```

### Descrição das configurações

| Chave | Descrição |
|---|---|
| `OAuth2:Authority` | URL do provedor de identidade OAuth2 (ex: `https://login.microsoftonline.com/{tenant}/`) |
| `OAuth2:Audience` | Audience / Client ID da sua API registrada no provedor |
| `BackendApi:SubscriptionKey` | Chave enviada no cabeçalho `Ocp-Apim-Subscription-Key` para o backend |
| `BackendApi:BackendUrls` | **Dicionário de URLs de backend permitidas** (ver seção abaixo) |

---

## 📌 Cadastro de URLs de Backend

> **Este é o local onde devem ser registradas todas as URLs de backend para redirecionamento.**

Edite a seção `BackendApi:BackendUrls` no arquivo:

```
NGINXApiProxy/appsettings.json
```

Cada entrada é composta por:
- **Chave (alias):** nome identificador do serviço (ex: `"servico-pedidos"`)
- **Valor (URL base):** endereço base da API de backend (ex: `"https://api.minha-empresa.com/pedidos"`)

**Exemplo:**

```json
"BackendUrls": {
  "servico-pedidos":   "https://api.minha-empresa.com/pedidos",
  "servico-clientes":  "https://api.minha-empresa.com/clientes",
  "servico-produtos":  "https://api.minha-empresa.com/produtos"
}
```

> **Atenção:** Para ambientes de produção, utilize `appsettings.Production.json` ou variáveis de ambiente para não versionar dados sensíveis.

---

## Endpoints disponíveis

| Método | Rota | Descrição |
|---|---|---|
| `GET` | `/api/Proxy/forward?agente={alias}&path={rota}` | Encaminha GET para o backend |
| `POST` | `/api/Proxy/forward?agente={alias}&path={rota}` | Encaminha POST com body JSON |
| `PUT` | `/api/Proxy/forward?agente={alias}&path={rota}` | Encaminha PUT com body JSON |
| `DELETE` | `/api/Proxy/forward?agente={alias}&path={rota}` | Encaminha DELETE para o backend |

### Parâmetros

| Parâmetro | Obrigatório | Descrição |
|---|---|---|
| `agente` | Sim | Alias do serviço cadastrado em `BackendApi:BackendUrls` no `appsettings.json` |
| `path` | Não | Caminho relativo concatenado à URL base (ex: `/v1/clientes/123/pedidos`) |

**Exemplo de chamada:**
```
GET /api/Proxy/forward?agente=servico-pedidos&path=/v1/clientes/123/itens
→ encaminha para: https://api.empresa.com/pedidos/v1/clientes/123/itens
```

Todos os endpoints exigem **Bearer Token** no cabeçalho `Authorization`.

---

## Fluxo de requisição

```
Cliente
  └─► NGINX (nginx.conf)          → porta 443 (HTTPS)
        └─► NGINXApiProxy (.NET)  → porta 7007/5149
              └─► Valida token OAuth2
                    └─► Backend   → com Ocp-Apim-Subscription-Key
```

---

## Configuração do NGINX

O arquivo `nginx.conf` na raiz do repositório contém um exemplo completo de configuração do NGINX como reverse proxy, incluindo:

- Redirecionamento HTTP → HTTPS
- Passagem do cabeçalho `Authorization` para a API .NET
- Proxy reverso para o Swagger UI

Substitua `sua.api.com` pelo seu domínio real e configure os certificados TLS em `/etc/nginx/ssl/`.
