# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
 
COPY *.csproj ./
RUN dotnet restore
 
COPY . .
RUN dotnet publish -c Release -o /app/publish
 
# Runtime stage
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
 
COPY --from=build /app/publish .
 
ENV BOT_TOKEN=""
 
ENTRYPOINT ["dotnet", "TelegramBot.dll"]