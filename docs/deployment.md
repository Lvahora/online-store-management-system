# Развёртывание OnlineStore

## Системные требования

- Windows 10/11 x64
- .NET 10 SDK
- PostgreSQL 14 или новее
- Visual Studio 2022 (версия 17.12+) или VS Code с C# Dev Kit

## Установка PostgreSQL

1. Скачайте установщик с официального сайта: https://www.postgresql.org/download/windows/
2. При установке выберите порт `5432` и задайте пароль для пользователя `postgres`.
3. После установки запустите pgAdmin и убедитесь, что сервер запущен.

## Сборка проекта

```bash
git clone https://github.com/Lvahora/online-store-management-system.git
cd online-store-management-system
dotnet restore
dotnet build OnlineStore.slnx
```

## Настройка подключения

Откройте `src/OnlineStore.Api/appsettings.json` и `src/OnlineStore.Wpf/appsettings.json` и укажите строку подключения:

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=online_store;Username=postgres;Password=ваш_пароль"
  }
}
```

## Запуск миграций

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update -p src/OnlineStore.Data -s src/OnlineStore.Api
```
*При первом запуске `DatabaseInitializer` автоматически создаст схему и заполнит демо-данными.*

## Запуск приложения

**Десктопный клиент (WPF):**
```bash
dotnet run --project src/OnlineStore.Wpf
```

**Веб-API (опционально):**
```bash
dotnet run --project src/OnlineStore.Api
```
*API будет доступен по адресу http://localhost:5050.*

## Учётные записи

| Логин | Пароль | Роль |
|-------|--------|------|
| `admin` | `admin123` | Администратор |
| `manager` | `manager123` | Менеджер |

*Пароли можно изменить через переменные окружения `Seed__AdminPassword` и `Seed__ManagerPassword`.*

## Тестирование

```bash
dotnet test OnlineStore.slnx
```
*Проект содержит 39 автоматических тестов (unit + integration).*

## Устранение неполадок

- **Ошибка подключения к PostgreSQL:** Убедитесь, что служба PostgreSQL запущена (`services.msc` → `postgresql-x64-14`). Проверьте пароль в строке подключения.
- **Ошибка миграций:** Удалите базу `online_store` через pgAdmin и запустите миграции заново.
- **Порт 5050 занят:** Измените порт в `src/OnlineStore.Api/Properties/launchSettings.json`.