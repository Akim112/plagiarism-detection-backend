FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/FileAnalysisService/FileAnalysisService.csproj", "FileAnalysisService/"]
COPY ["src/SharedModels/SharedModels.csproj", "SharedModels/"]
RUN dotnet restore "FileAnalysisService/FileAnalysisService.csproj"
COPY src/ .
WORKDIR "/src/FileAnalysisService"
RUN dotnet build "FileAnalysisService.csproj" -c Release -o /app/build

FROM build AS publish
WORKDIR "/src/FileAnalysisService"
RUN dotnet publish "FileAnalysisService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FileAnalysisService.dll"]
