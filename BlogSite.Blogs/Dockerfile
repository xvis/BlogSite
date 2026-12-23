FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BlogSite.Blogs/BlogSite.Blogs.csproj BlogSite.Blogs/
RUN dotnet restore BlogSite.Blogs/BlogSite.Blogs.csproj
COPY BlogSite.Blogs/ BlogSite.Blogs/
RUN dotnet publish BlogSite.Blogs/BlogSite.Blogs.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BlogSite.Blogs.dll"]
