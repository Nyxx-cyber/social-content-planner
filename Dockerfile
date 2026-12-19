# Builds the Content Planner into a small container image.
# Used by Render (render.yaml), and works with any Docker host.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/ContentPlanner.Web/ContentPlanner.Web.csproj src/ContentPlanner.Web/
RUN dotnet restore src/ContentPlanner.Web/ContentPlanner.Web.csproj
COPY src/ src/
RUN dotnet publish src/ContentPlanner.Web/ContentPlanner.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The demo runs on SQLite in a temporary folder. It needs no database server, and the
# demo data is recreated whenever the container restarts.
ENV Database__Provider=Sqlite \
    ConnectionStrings__Sqlite="Data Source=/tmp/contentplanner.db" \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
USER $APP_UID
# Render tells the app which port to use in $PORT; default to 8080 elsewhere.
CMD ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-8080} exec dotnet ContentPlanner.Web.dll"]
