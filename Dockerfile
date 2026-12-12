FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY . .
RUN dotnet restore LibraryCoursework.slnx
RUN dotnet publish src/Library.Api -c Release --no-restore -o /app

FROM build AS test
ENTRYPOINT ["dotnet", "test", "tests/Library.Tests", "-c", "Release", "--logger", "console;verbosity=normal", "--collect:XPlat Code Coverage", "--results-directory", "/results"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Library.Api.dll"]
