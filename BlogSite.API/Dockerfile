FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BlogSite.API/BlogSite.API.csproj BlogSite.API/
RUN dotnet restore BlogSite.API/BlogSite.API.csproj
COPY BlogSite.API/ BlogSite.API/
RUN dotnet publish BlogSite.API/BlogSite.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BlogSite.API.dll"]
