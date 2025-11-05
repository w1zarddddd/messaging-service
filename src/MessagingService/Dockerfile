# --- BUILD STAGE ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore ./MessagingService/MessagingService.csproj
RUN dotnet publish ./MessagingService/MessagingService.csproj -c Release -o /app/out

# --- RUNTIME STAGE ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/out .
EXPOSE 8080
ENTRYPOINT ["dotnet", "MessagingService.dll"]
