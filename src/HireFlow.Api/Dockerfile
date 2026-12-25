FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and build config first to cache restore layers
COPY global.json Directory.Build.props HireFlow.sln ./
COPY src/HireFlow.Api/HireFlow.Api.csproj src/HireFlow.Api/
COPY src/HireFlow.Application/HireFlow.Application.csproj src/HireFlow.Application/
COPY src/HireFlow.Domain/HireFlow.Domain.csproj src/HireFlow.Domain/
COPY src/HireFlow.Infrastructure/HireFlow.Infrastructure.csproj src/HireFlow.Infrastructure/
COPY src/HireFlow.ML/HireFlow.ML.csproj src/HireFlow.ML/

RUN dotnet restore src/HireFlow.Api/HireFlow.Api.csproj

# Copy the rest of the source and publish
COPY src/ src/
RUN dotnet publish src/HireFlow.Api/HireFlow.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends wget && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "HireFlow.Api.dll"]
