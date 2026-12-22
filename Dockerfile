# Dümen sunucusu (API). Şifre bu dosyaya yazılmaz, barındırma panelindeki ortam değişkeninden gelir.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS derleme
WORKDIR /kaynak
COPY src/ src/
RUN dotnet publish src/Dumen.Api/Dumen.Api.csproj -c Release -o /cikti

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /uygulama
COPY --from=derleme /cikti .
USER $APP_UID
ENTRYPOINT ["dotnet", "Dumen.Api.dll"]
