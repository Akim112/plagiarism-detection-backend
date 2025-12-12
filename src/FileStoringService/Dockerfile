FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/FileStoringService/FileStoringService.csproj", "FileStoringService/"]
COPY ["src/SharedModels/SharedModels.csproj", "SharedModels/"]
RUN dotnet restore "FileStoringService/FileStoringService.csproj"
COPY src/ .
WORKDIR "/src/FileStoringService"
RUN dotnet build "FileStoringService.csproj" -c Release -o /app/build

FROM build AS publish
WORKDIR "/src/FileStoringService"
RUN dotnet publish "FileStoringService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FileStoringService.dll"]
