# -------------------------------------------------------
# Stage 1: Build
# -------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["NGINXApiProxy/NGINXApiProxy.csproj", "NGINXApiProxy/"]
RUN dotnet restore "NGINXApiProxy/NGINXApiProxy.csproj"

COPY . .
WORKDIR "/src/NGINXApiProxy"
RUN dotnet build "NGINXApiProxy.csproj" -c Release -o /app/build

# -------------------------------------------------------
# Stage 2: Publish
# -------------------------------------------------------
FROM build AS publish
RUN dotnet publish "NGINXApiProxy.csproj" -c Release -o /app/publish /p:UseAppHost=false

# -------------------------------------------------------
# Stage 3: Runtime
# -------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development

COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "NGINXApiProxy.dll"]
