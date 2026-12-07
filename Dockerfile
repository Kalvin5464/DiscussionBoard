FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER root
WORKDIR /app
RUN mkdir -p /app/Data /app/Logs \
    && chown app:app /app/Data /app/Logs \
    && chmod 750 /app/Data /app/Logs
USER $APP_UID
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY . .
RUN dotnet restore "src/DiscussionBoard/DiscussionBoard.csproj"
WORKDIR "/src/src/DiscussionBoard"
RUN dotnet build "DiscussionBoard.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
RUN dotnet publish "DiscussionBoard.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DiscussionBoard.dll"]
