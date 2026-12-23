FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BlogSite.Gateway/BlogSite.Gateway.csproj BlogSite.Gateway/
RUN dotnet restore BlogSite.Gateway/BlogSite.Gateway.csproj
COPY BlogSite.Gateway/ BlogSite.Gateway/
RUN dotnet publish BlogSite.Gateway/BlogSite.Gateway.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BlogSite.Gateway.dll"]
