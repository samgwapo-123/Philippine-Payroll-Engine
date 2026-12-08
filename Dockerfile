FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Payroll.Domain/Payroll.Domain.csproj Payroll.Domain/
COPY Payroll.Web/Payroll.Web.csproj Payroll.Web/
RUN dotnet restore Payroll.Web/Payroll.Web.csproj
COPY Payroll.Domain/ Payroll.Domain/
COPY Payroll.Web/ Payroll.Web/
RUN dotnet publish Payroll.Web/Payroll.Web.csproj --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    PORT=8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Payroll.Web.dll"]
