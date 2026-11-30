# Alpha Medical Academy — server image (multi-stage).
# The client (Vite/React) is built into the server's wwwroot by the MSBuild project reference.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Node is required to build the React client referenced by the server project.
RUN apt-get update \
    && apt-get install -y --no-install-recommends nodejs npm \
    && rm -rf /var/lib/apt/lists/*

COPY . .
RUN dotnet restore AlphaMedicalAcademy.Server/AlphaMedicalAcademy.Server.csproj
RUN dotnet publish AlphaMedicalAcademy.Server/AlphaMedicalAcademy.Server.csproj \
    -c Release -o /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out .

# Run as a non-root user.
RUN adduser --disabled-password --gecos "" appuser \
    && chown -R appuser:appuser /app
USER appuser

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "AlphaMedicalAcademy.Server.dll"]