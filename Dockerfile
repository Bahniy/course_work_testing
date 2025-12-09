# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj and restore dependencies
COPY ["KanbanApp/KanbanApp.csproj", "KanbanApp/"]
RUN dotnet restore "KanbanApp/KanbanApp.csproj"

# Copy everything else and build
COPY KanbanApp/ KanbanApp/
WORKDIR "/src/KanbanApp"
RUN dotnet build "KanbanApp.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "KanbanApp.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Install curl for healthcheck
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

EXPOSE 8080
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "KanbanApp.dll"]

