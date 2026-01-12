# Используем официальный образ для сборки (SDK для .NET 8.0)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Копируем csproj и восстанавливаем зависимости
COPY WalletAuthService/WalletAuthService.csproj WalletAuthService/
RUN dotnet restore WalletAuthService/WalletAuthService.csproj

# Копируем весь код проекта
COPY WalletAuthService/ WalletAuthService/
WORKDIR /src/WalletAuthService

# Сборка и публикация
RUN dotnet publish -c Release -o /app/publish

# Создаём финальный образ на основе ASP.NET Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Копируем опубликованные файлы
COPY --from=build /app/publish .

# Копируем файл Firebase credentials
COPY Keys/firebase-credentials.json /app/Keys/firebase-credentials.json

# Устанавливаем переменную окружения для Firebase
ENV GOOGLE_APPLICATION_CREDENTIALS="/app/Keys/firebase-credentials.json"

# Открываем порты (если необходимо)
EXPOSE 443
EXPOSE 5443

# Точка входа
ENTRYPOINT ["dotnet", "WalletAuthService.dll"]
