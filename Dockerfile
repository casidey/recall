# Builds and runs Recall in a container (used by Render, Railway, Fly.io, Azure…).
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Recall/Recall.csproj Recall/
RUN dotnet restore Recall/Recall.csproj
COPY Recall/ Recall/
RUN dotnet publish Recall/Recall.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
# Hosts tell the app which port to use in $PORT (Render uses 10000); 8080 otherwise.
CMD ["sh", "-c", "dotnet Recall.dll --urls http://0.0.0.0:${PORT:-8080}"]
