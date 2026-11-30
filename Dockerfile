FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/LinuxAtlas.Web/LinuxAtlas.Web.csproj src/LinuxAtlas.Web/
RUN dotnet restore src/LinuxAtlas.Web/LinuxAtlas.Web.csproj
COPY src/ src/
RUN dotnet publish src/LinuxAtlas.Web/LinuxAtlas.Web.csproj -c Release --no-restore -o /out
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
RUN mkdir -p /app/keys && chown -R app:app /app
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "LinuxAtlas.Web.dll"]
