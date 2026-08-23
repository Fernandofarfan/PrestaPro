# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["PrestaPro.csproj", "./"]
RUN dotnet restore "./PrestaPro.csproj"

COPY . .
RUN dotnet publish "PrestaPro.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS="http://+:5000"
ENV ASPNETCORE_ENVIRONMENT="Production"

EXPOSE 5000
ENTRYPOINT ["dotnet", "PrestaPro.dll"]
