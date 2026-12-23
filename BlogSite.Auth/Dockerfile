FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BlogSite.Auth/BlogSite.Auth.csproj BlogSite.Auth/
RUN dotnet restore BlogSite.Auth/BlogSite.Auth.csproj
COPY BlogSite.Auth/ BlogSite.Auth/
RUN dotnet publish BlogSite.Auth/BlogSite.Auth.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BlogSite.Auth.dll"]
