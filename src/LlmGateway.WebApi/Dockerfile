# syntax=docker/dockerfile:1
# Build from the repository root so the shared build props are in the context:
#   docker build -f src/LlmGateway.WebApi/Dockerfile -t llm-gateway .

ARG DOTNET_VERSION=10.0

# ---- build ----
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
ARG TARGETARCH
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Restore first, from the project files only, so this layer is cached until a dependency changes.
COPY Directory.Build.props Directory.Packages.props .editorconfig ./
# --parents keeps each file's folder (src/X/X.csproj), so new projects are picked up automatically.
COPY --parents src/*/*.csproj ./

RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet restore src/LlmGateway.WebApi/LlmGateway.WebApi.csproj -a $TARGETARCH

COPY src/ src/
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet publish src/LlmGateway.WebApi/LlmGateway.WebApi.csproj \
        -c $BUILD_CONFIGURATION -a $TARGETARCH --no-restore \
        -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080
COPY --from=build /app/publish .

USER $APP_UID
ENTRYPOINT ["dotnet", "LlmGateway.WebApi.dll"]
