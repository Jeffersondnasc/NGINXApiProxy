using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// -------------------------------------------------------
// Controllers
// -------------------------------------------------------
builder.Services.AddControllers();

// -------------------------------------------------------
// Services
// -------------------------------------------------------
builder.Services.AddScoped<NGINXApiProxy.Services.IProxyService, NGINXApiProxy.Services.ProxyService>();

// -------------------------------------------------------
// HttpClient com política de resiliência básica
// -------------------------------------------------------
builder.Services.AddHttpClient("BackendClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

// -------------------------------------------------------
// Autenticação OAuth2 / JWT Bearer
// -------------------------------------------------------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Authority: URL do provedor de identidade (ex: Keycloak, Azure AD, Auth0)
        options.Authority = builder.Configuration["OAuth2:Authority"];

        // Audience: identificador da sua API registrada no provedor
        options.Audience = builder.Configuration["OAuth2:Audience"];

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
        };
    });

builder.Services.AddAuthorization();

// -------------------------------------------------------
// Swagger / OpenAPI com suporte a Bearer Token
// -------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "NGINX API Proxy",
        Version = "v1",
        Description = "API Gateway que valida tokens OAuth2 e encaminha requisições para APIs de backend, " +
                      "adicionando automaticamente o cabeçalho Ocp-Apim-Subscription-Key.",
        Contact = new OpenApiContact { Name = "Dev Team" }
    });

    // Habilita comentários XML no Swagger
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath);

    // Definição do esquema de segurança Bearer
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Informe o token JWT com o prefixo Bearer. Exemplo: **Bearer {seu_token}**",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// -------------------------------------------------------
// Pipeline HTTP
// -------------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "NGINX API Proxy v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
