FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BlogSite.Search/BlogSite.Search.csproj BlogSite.Search/
RUN dotnet restore BlogSite.Search/BlogSite.Search.csproj
COPY BlogSite.Search/ BlogSite.Search/
RUN dotnet publish BlogSite.Search/BlogSite.Search.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BlogSite.Search.dll"]
