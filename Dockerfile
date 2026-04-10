# Use the official ASP.NET Core SDK image for building
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore dependencies
COPY ["CiiSysBkTool.Server/CiiSysBkTool.Server.csproj", "CiiSysBkTool.Server/"]
COPY ["CiiSysBkTool.Shared/CiiSysBkTool.Shared.csproj", "CiiSysBkTool.Shared/"]
RUN dotnet restore "CiiSysBkTool.Server/CiiSysBkTool.Server.csproj"

# Copy the rest of the source code
COPY . .
WORKDIR "/src/CiiSysBkTool.Server"
RUN dotnet build "CiiSysBkTool.Server.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "CiiSysBkTool.Server.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use the official ASP.NET Core Runtime image for running
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000
ENTRYPOINT ["dotnet", "CiiSysBkTool.Server.dll"]
