# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY . .
RUN dotnet restore Payments.Api/Payments.Api.csproj
RUN dotnet publish Payments.Api/Payments.Api.csproj -c Release -o /app

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

COPY --from=build /app .
EXPOSE 8080

ENTRYPOINT ["dotnet", "Payments.Api.dll"]