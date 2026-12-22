# Dümen sunucusu (API). Şifre bu dosyaya yazılmaz, barındırma panelindeki ortam değişkeninden gelir.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS derleme
WORKDIR /kaynak
COPY src/ src/
# ReadyToRun: kod önceden derlenir, ücretsiz sunucunun yavaş işlemcisinde ilk açılış kısalır
RUN dotnet publish src/Dumen.Api/Dumen.Api.csproj -c Release -r linux-x64 --self-contained false -p:PublishReadyToRun=true -o /cikti

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /uygulama
# Tarihler yerel saat olarak saklanıyor
ENV TZ=Europe/Istanbul
ENV DOTNET_TieredPGO=0
COPY --from=derleme /cikti .
USER $APP_UID
ENTRYPOINT ["dotnet", "Dumen.Api.dll"]
