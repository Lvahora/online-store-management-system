# Архитектура

Решение разделено на проекты по ответственности. WPF-клиент и API зависят только от интерфейсов из `OnlineStore.Contracts`, реализации подключаются через внедрение зависимостей.

![Архитектура](images/diagrams/architecture.png)

## Слои

- **Contracts** — интерфейсы `IProductService`, `IOrderService`, `ICustomerService`, `IStatisticsService`, `IAuthService`, DTO и `ServiceResult<T>`. Сервисы возвращают `ServiceResult`, поэтому ошибки проверки (нет остатка, неверный пароль) не бросаются исключениями.
- **Data** — сущности, `StoreDbContext` и `DatabaseInitializer`. Все запросы к базе пишутся на LINQ через EF Core.
- **Catalog, Orders, Auth** — реализации сервисов. Каждый сервис получает `IDbContextFactory<StoreDbContext>` и создаёт контекст на одну операцию.
- **Api** — Minimal API с эндпоинтами товаров, заказов и входа.
- **Wpf** — клиент на MVVM: `ViewModels` не знают про окна, диалоги открываются через `IDialogService`.

## Классы сервисов

![Диаграмма классов](images/diagrams/classes.png)

## Оформление заказа

![Последовательность оформления заказа](images/diagrams/sequence-create-order.png)

`OrderService.CreateOrderAsync` проверяет, что товары существуют и их хватает на складе, считает сумму, сохраняет заказ с позициями и уменьшает остатки в одной транзакции. При отмене заказа остатки возвращаются.

## WPF-клиент

| Папка | Содержимое |
|---|---|
| `Themes` | палитра и стили светлой темы |
| `Controls` | иконки и график выручки |
| `Infrastructure` | `ObservableObject`, команды, конвертеры, сессия пользователя |
| `ViewModels` | логика экранов |
| `Views` | окна и страницы |
| `Fonts` | Inter и JetBrains Mono (лицензия OFL) |

Оформление: светлая тема, один акцентный цвет, шрифт Inter для текста и JetBrains Mono для чисел, цветная точка у остатков и статусов.
