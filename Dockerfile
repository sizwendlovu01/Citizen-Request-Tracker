# Builds the app into a container image. Vercel's Container runtime builds this file
# automatically when it finds it in the project root. It also works with plain Docker.

# ---------- Stage 1: build with the full SDK ----------
# The SDK version matches global.json, so the build uses the same SDK as local and CI.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS build
WORKDIR /source

# Restore first, using only the project file, so Docker can reuse this layer when only code changes.
COPY global.json ./
COPY src/CitizenTracker.Web/CitizenTracker.Web.csproj src/CitizenTracker.Web/
RUN dotnet restore src/CitizenTracker.Web/CitizenTracker.Web.csproj

COPY src/CitizenTracker.Web/ src/CitizenTracker.Web/
RUN dotnet publish src/CitizenTracker.Web/CitizenTracker.Web.csproj -c Release -o /app --no-restore

# ---------- Stage 2: run with the smaller ASP.NET Core runtime only ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Vercel's file system is read-only except /tmp, so the SQLite file and ASP.NET Core's
# own key files (HOME) go there. /tmp is wiped when the instance stops, and the app then
# starts again with fresh demo data (see "Deploy" in the README).
ENV ConnectionStrings__DefaultConnection="Data Source=/tmp/citizentracker.db" \
    HOME=/tmp

# Vercel handles HTTPS and passes requests on as plain HTTP, with the original scheme in the
# X-Forwarded-Proto header. This built-in ASP.NET Core switch trusts that header, so the app
# knows the visitor used https: redirects stay on https and the login cookie is marked Secure.
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true

# Vercel sends traffic to port 80 unless the PORT setting says otherwise.
EXPOSE 80
ENTRYPOINT ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-80} exec dotnet CitizenTracker.Web.dll"]
