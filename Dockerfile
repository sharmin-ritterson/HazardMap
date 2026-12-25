FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish HazardMap.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN mkdir /data
ENV HAZARDMAP_DB=/data/hazardmap.db
COPY --from=build /app .
ENTRYPOINT ["dotnet", "HazardMap.dll"]