FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY src/AcxiomCRM/AcxiomCRM.csproj src/AcxiomCRM/
RUN dotnet restore src/AcxiomCRM/AcxiomCRM.csproj
COPY src/AcxiomCRM/ src/AcxiomCRM/
RUN dotnet publish src/AcxiomCRM/AcxiomCRM.csproj -c Release -o /publish --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish .
RUN mkdir -p /app/App_Data/keys && chown -R app:app /app/App_Data
USER app
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8443
ENTRYPOINT ["dotnet", "AcxiomCRM.dll"]
