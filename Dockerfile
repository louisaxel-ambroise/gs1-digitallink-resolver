FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /src
EXPOSE 5259

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY ["src/Goto/", "Goto/"]
COPY ["src/DigitalLinkToolkit/", "DigitalLinkToolkit/"]
COPY ["Directory.*", "."]

WORKDIR "/src/Goto"
RUN dotnet build "Goto.csproj" -c Release -o /src/build

FROM build AS publish
RUN dotnet publish "Goto.csproj" -c Release -o /src/publish

FROM base AS final
WORKDIR /src
RUN useradd -m -s /bin/bash goto
COPY --from=publish /src/publish .
RUN chown -R goto:goto /src
USER goto
RUN dotnet Goto.dll migrate-database
RUN dotnet Goto.dll apikey create TestApiKey \* cd6ef0036f69172f628003b89801d24d
ENTRYPOINT ["dotnet", "Goto.dll", "--urls=http://[::]:5259"]
