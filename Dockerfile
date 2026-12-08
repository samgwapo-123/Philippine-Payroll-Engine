FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Payroll.Domain/Payroll.Domain.csproj", "Payroll.Domain/"]
COPY ["Payroll.Web/Payroll.Web.csproj", "Payroll.Web/"]
RUN dotnet restore "Payroll.Web/Payroll.Web.csproj"

COPY . .
WORKDIR /src/Payroll.Web
RUN dotnet publish "Payroll.Web.csproj" --configuration Release --output /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "Payroll.Web.dll"]
