# Система управления интернет-магазином

Настольное приложение для сотрудников интернет-магазина: каталог товаров и складские остатки, оформление заказов и смена их статусов, база клиентов и сводка по выручке. Клиент написан на WPF, данные хранятся в PostgreSQL, доступ к базе через Entity Framework Core.

![Обзор](docs/images/dashboard.png)

## Возможности

- вход по логину и паролю, две роли: администратор и менеджер;
- обзор за 30 дней: выручка, число заказов, средний чек, новые клиенты, график выручки по дням, топ товаров, заканчивающиеся остатки;
- товары: поиск, фильтр по категории, добавление, изменение, удаление;
- заказы: поиск и фильтр по статусу, оформление заказа с проверкой остатков, перевод по статусам, отмена с возвратом товара на склад;
- клиенты: поиск, добавление, изменение, удаление, число заказов и сумма покупок;
- REST API на Minimal API с теми же сервисами (товары, заказы, вход).

Права ролей:

| Действие | Администратор | Менеджер |
|---|---|---|
| Просмотр обзора, товаров, заказов, клиентов | да | да |
| Заказы и их статусы | да | да |
| Добавление и изменение клиентов | да | да |
| Удаление клиентов | да | нет |
| Добавление, изменение, удаление товаров | да | нет |

## Структура решения

| Проект | Назначение |
|---|---|
| `OnlineStore.Contracts` | интерфейсы сервисов, DTO, `ServiceResult` |
| `OnlineStore.Data` | сущности, `StoreDbContext`, начальное заполнение базы |
| `OnlineStore.Catalog` | `ProductService` |
| `OnlineStore.Orders` | `OrderService`, `CustomerService`, `StatisticsService` |
| `OnlineStore.Auth` | `AuthService` |
| `OnlineStore.Api` | REST API |
| `OnlineStore.Wpf` | WPF-клиент (MVVM) |
| `tests/` | unit- и интеграционные тесты |

Подробнее: [архитектура](docs/architecture.md), [база данных](docs/database.md), [руководство пользователя](docs/user-guide.md).

## Инструкция сборки и запуска

### Требования

- Windows 10 или 11 (WPF-клиент работает только в Windows);
- .NET SDK 10;
- PostgreSQL 14 или новее;
- Git.

Проверка версии .NET:

```bash
dotnet --version
```

### База данных

1. Установить PostgreSQL и создать базу:

```bash
createdb -U postgres online_store
```

2. При необходимости изменить строку подключения в `src/OnlineStore.Wpf/appsettings.json` (и в `src/OnlineStore.Api/appsettings.json` для API):

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=online_store;Username=postgres;Password=postgres"
  }
}
```

Строку можно переопределить переменной окружения `ConnectionStrings__Default`. Таблицы и тестовые данные создаются при первом запуске автоматически: 5 категорий, 15 товаров, 10 клиентов, заказы за последние 60 дней.

### Запуск

```bash
git clone https://github.com/Lvahora/online-store-management-system.git
cd online-store-management-system
dotnet run --project src/OnlineStore.Wpf
```

REST API (по желанию):

```bash
dotnet run --project src/OnlineStore.Api
```

### Учётные записи

| Логин | Пароль | Роль |
|---|---|---|
| `admin` | `admin123` | администратор |
| `manager` | `manager123` | менеджер |

Пароли в базе хранятся в виде хеша PBKDF2.

### Тесты

```bash
dotnet build
dotnet test
```

Unit-тесты проверяют сервисы на базе EF Core InMemory, интеграционные тесты проверяют сценарий оформления заказа целиком.

## Скриншоты

| | |
|---|---|
| ![Вход](docs/images/login.png) | ![Ошибка входа](docs/images/login-error.png) |
| ![Товары](docs/images/products.png) | ![Заказы](docs/images/orders.png) |
| ![Клиенты](docs/images/customers.png) | ![Менеджер](docs/images/products-manager.png) |

## Документация по этапам

- [Этап 3. Рефакторинг](docs/etap3-report.md)
- [Этап 4. Отладка](docs/etap4-report.md)
- [Этап 5. Ревью кода](docs/etap5-report.md)
- [Система контроля версий](docs/version-control.md)
- [Таблица замечаний ревью](docs/code-review-table.md)
