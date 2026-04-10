FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution-level files
COPY Arctiq.sln ./
COPY src/Arctiq.API/Arctiq.API.csproj src/Arctiq.API/
COPY src/Arctiq.ServiceDefaults/Arctiq.ServiceDefaults.csproj src/Arctiq.ServiceDefaults/
RUN dotnet restore src/Arctiq.API/Arctiq.API.csproj

# Copy source and publish
COPY src/Arctiq.API/ src/Arctiq.API/
COPY src/Arctiq.ServiceDefaults/ src/Arctiq.ServiceDefaults/
RUN dotnet publish src/Arctiq.API/Arctiq.API.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Persist SQLite data outside the container
ENV ConnectionStrings__DefaultConnection="Data Source=/data/arctiq.db"
VOLUME /data

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Arctiq.API.dll"]
