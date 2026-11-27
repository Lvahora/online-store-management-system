# База данных

СУБД: PostgreSQL. База `online_store`. Схема создаётся из моделей EF Core при первом запуске, затем `DatabaseInitializer` заполняет её тестовыми данными.

![ER-диаграмма](images/diagrams/er.png)

## Таблицы

![Список таблиц](images/db/db-tables.png)

### categories

![categories](images/db/db-categories.png)

### products

![products](images/db/db-products.png)

### customers

![customers](images/db/db-customers.png)

### orders

![orders](images/db/db-orders.png)

### order_items

Название и цена товара копируются в строку заказа, поэтому история не меняется при изменении каталога.

![order_items](images/db/db-order-items.png)

### users

Пароль хранится в виде хеша PBKDF2 с солью.

![users](images/db/db-users.png)

## Связи

- `products.CategoryId` → `categories.Id`, удаление категории с товарами запрещено;
- `orders.CustomerId` → `customers.Id`, удаление клиента с заказами запрещено;
- `order_items.OrderId` → `orders.Id`, при удалении заказа позиции удаляются каскадом;
- `orders.Number` — уникальный сквозной номер заказа.

## Статусы заказа

`New` → `Processing` → `Shipped` → `Delivered`; из `New` и `Processing` заказ можно отменить (`Cancelled`).
