FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["SaiMoryaCaterers.sln", "./"]
COPY ["SaiMoryaCaterers.Domain/SaiMoryaCaterers.Domain.csproj", "SaiMoryaCaterers.Domain/"]
COPY ["SaiMoryaCaterers.Application/SaiMoryaCaterers.Application.csproj", "SaiMoryaCaterers.Application/"]
COPY ["SaiMoryaCaterers.Infrastructure/SaiMoryaCaterers.Infrastructure.csproj", "SaiMoryaCaterers.Infrastructure/"]
COPY ["SaiMoryaCaterers.API/SaiMoryaCaterers.API.csproj", "SaiMoryaCaterers.API/"]
COPY ["SaiMoryaCaterers.Tests/SaiMoryaCaterers.Tests.csproj", "SaiMoryaCaterers.Tests/"]

RUN dotnet restore "SaiMoryaCaterers.API/SaiMoryaCaterers.API.csproj"

COPY . .
RUN dotnet publish "SaiMoryaCaterers.API/SaiMoryaCaterers.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SaiMoryaCaterers.API.dll"]
