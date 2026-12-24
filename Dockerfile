FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /source
COPY . .
RUN dotnet restore src/SAUYMT.Web/SAUYMT.Web.csproj && dotnet publish src/SAUYMT.Web/SAUYMT.Web.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS runtime
WORKDIR /app
COPY --from=build /app .
USER root
RUN mkdir -p /app/App_Data && chown -R app:app /app/App_Data
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SAUYMT.Web.dll"]
