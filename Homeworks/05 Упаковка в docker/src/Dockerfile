# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# сначала копируем только csproj-ы, чтобы dotnet restore кэшировался
COPY src/PromoCodeFactory.Core/PromoCodeFactory.Core.csproj src/PromoCodeFactory.Core/
COPY src/PromoCodeFactory.DataAccess/PromoCodeFactory.DataAccess.csproj src/PromoCodeFactory.DataAccess/
COPY src/PromoCodeFactory.WebHost/PromoCodeFactory.WebHost.csproj src/PromoCodeFactory.WebHost/
COPY src/.editorconfig src/
RUN dotnet restore src/PromoCodeFactory.WebHost/PromoCodeFactory.WebHost.csproj

# затем остальные исходники
COPY src/ src/
RUN dotnet build src/PromoCodeFactory.WebHost/PromoCodeFactory.WebHost.csproj -c Release --no-restore
RUN dotnet publish src/PromoCodeFactory.WebHost/PromoCodeFactory.WebHost.csproj -c Release -o /app/publish --no-build

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN mkdir -p /app/db
COPY --from=build /app/publish/ ./
EXPOSE 8080
ENTRYPOINT ["dotnet", "PromoCodeFactory.WebHost.dll"]