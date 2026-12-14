# Builds the website image. Build from the repository root:
# docker build -t tailormanager-web -f TailorManager.Web/Dockerfile .

# Build stage: the SDK image compiles and publishes the website. The result is static files, because it runs in the browser.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish TailorManager.Web/TailorManager.Web.csproj -c Release -o /app/publish

# Runtime stage: nginx sends the files to the browser on port 80. No .NET is needed for that.
FROM nginx:alpine
COPY TailorManager.Web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
