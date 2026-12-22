FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY CodeCampus.API/CodeCampus.API.csproj CodeCampus.API/
RUN dotnet restore CodeCampus.API/CodeCampus.API.csproj
COPY CodeCampus.API/ CodeCampus.API/
RUN dotnet publish CodeCampus.API/CodeCampus.API.csproj -c Release --no-restore -o /out
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
RUN mkdir -p /app/App_Data && chown app:app /app/App_Data
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet","CodeCampus.API.dll"]
