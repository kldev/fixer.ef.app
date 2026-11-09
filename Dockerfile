FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# The compose healthcheck calls curl, and the aspnet image does not ship it.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

# Angular client (web/): angular.json writes it to src/K.Fixer.Api/wwwroot, served by the API host.
# Node.js as in web/.nvmrc, npm as in web/package.json "packageManager" (the image ships an older npm).
FROM node:26-alpine AS web

RUN npm install --global npm@12.2.2 --no-audit --no-fund

WORKDIR /repo/web

COPY web/package.json web/package-lock.json ./

RUN npm ci --no-audit --no-fund

COPY web/ ./

RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# The Husky target in K.Fixer.Api.csproj installs git hooks; there is no git here.
ENV HUSKY=0

WORKDIR /src

COPY global.json NuGet.config Directory.Build.props Directory.Packages.props ./

# Transitive closure of K.Fixer.Api's ProjectReferences - a new reference needs a line here too.
COPY src/K.Fixer.Api/K.Fixer.Api.csproj K.Fixer.Api/
COPY src/K.Fixer.Domain/K.Fixer.Domain.csproj K.Fixer.Domain/
COPY src/K.Fixer.Persistence/K.Fixer.Persistence.csproj K.Fixer.Persistence/

RUN dotnet restore K.Fixer.Api/K.Fixer.Api.csproj

COPY src .

# The client comes from the web stage, not from the BuildClientApp target (no Node.js in this image).
RUN dotnet publish K.Fixer.Api/K.Fixer.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false \
    /p:BuildClientApp=false

FROM runtime AS final

WORKDIR /app

COPY --from=build --chown=app:app /app/publish .
COPY --from=web --chown=app:app /repo/src/K.Fixer.Api/wwwroot ./wwwroot

USER app

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "K.Fixer.Api.dll"]
