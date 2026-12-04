# Multi-stage image for the Siesa Business API (.NET 10).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first to cache NuGet packages between builds.
COPY Directory.Build.props Siesa.Business.slnx ./
COPY src/Siesa.Business.Domain/Siesa.Business.Domain.csproj src/Siesa.Business.Domain/
COPY src/Siesa.Business.Application/Siesa.Business.Application.csproj src/Siesa.Business.Application/
COPY src/Siesa.Business.Infrastructure/Siesa.Business.Infrastructure.csproj src/Siesa.Business.Infrastructure/
COPY src/Siesa.Business.Api/Siesa.Business.Api.csproj src/Siesa.Business.Api/
RUN dotnet restore src/Siesa.Business.Api/Siesa.Business.Api.csproj

COPY src/ src/
RUN dotnet publish src/Siesa.Business.Api/Siesa.Business.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Siesa.Business.Api.dll"]
