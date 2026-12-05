# ProductStorage

Учебный сервис для хранения товаров. HTTP и gRPC работают с одной PostgreSQL. SQL-запросы выполняются через Dapper и Npgsql. FluentMigrator создаёт таблицу `products` при первом запуске API.

## Запуск

Нужны .NET 10 SDK и Docker с Compose. Команды выполняются из папки с `ProductStorage.sln`.

1. Запусти PostgreSQL и дождись готовности контейнера.

   ```bash
   docker compose up -d --wait
   ```

2. Запусти API. При каждом старте FluentMigrator применяет ещё не выполненные миграции.

   ```bash
   dotnet run --project ProductStorage.Api
   ```

   Swagger открывается на [localhost:5100/swagger](http://localhost:5100/swagger). gRPC слушает `localhost:5101` по HTTP/2 без TLS. В Postman можно выбрать gRPC и загрузить список методов через server reflection.

3. Во втором терминале запусти консольный клиент.

   ```bash
   dotnet run --project ProductStorage.Client
   ```

   Клиент создаёт несколько товаров, обновляет их и читает обратно через gRPC и HTTP. Он также показывает фильтры, пагинацию и ожидаемые ошибки. Для запуска одного режима передай аргумент `-- grpc` или `-- http`.

В Rider можно сначала запустить профиль `ProductStorage.Api`, затем запустить проект `ProductStorage.Client`.

PostgreSQL доступна на `localhost:55432`. Параметры локальной БД заданы в [compose.yaml](compose.yaml) и [appsettings.json](ProductStorage.Api/appsettings.json). Для своей PostgreSQL задай строку подключения через переменную окружения `ConnectionStrings__DefaultConnection`.

Чтобы остановить базу, выполни `docker compose stop`. При следующем запуске данные будут доступны из Docker-тома.

## Операции

| Операция | HTTP | gRPC |
| --- | --- | --- |
| Создать товар и получить ID | `POST /api/products` → `201` | `CreateProduct` |
| Получить товар по ID | `GET /api/products/{id}` → `200` | `GetProductById` |
| Получить список | `GET /api/products` → `200` | `GetProducts` |
| Обновить товар | `PUT /api/products/{id}` → `204` | `UpdateProduct` |

Для создания и обновления передаются название, цена, вес, вид товара и номер склада. Например, это тело можно использовать в Swagger для POST или PUT.

```json
{
  "name": "Чайник",
  "price": 2499.90,
  "weight": 1.2,
  "type": "Appliances",
  "warehouseNumber": 1
}
```

Чтобы проверить обновление, создай товар через POST, скопируй ID из ответа и вызови PUT с этим ID и новым телом. Последующий GET покажет изменённые поля, а ID и `createdAt` сохранятся. Неверные данные дают `400` / `InvalidArgument`, отсутствующий товар — `404` / `NotFound`.

В списке можно комбинировать `createdDate`, `type` и `warehouseNumber`. Например, `GET /api/products?createdDate=2024-05-01&type=Food&warehouseNumber=2&page=1&pageSize=10`. Дата фильтрует по календарному дню UTC. Нумерация страниц с 1, по умолчанию выдаётся 20 товаров, максимальный размер страницы — 100. `totalCount` показывает количество подходящих товаров до пагинации.

HTTP принимает цену как десятичное число. В gRPC используется `double`, поэтому у очень больших цен точность до копейки ограничена форматом передачи.

## Структура

- `ProductStorage.Api` принимает запросы по HTTP и gRPC.
- `ProductStorage.BLL` проверяет данные и выполняет операции с товарами.
- `ProductStorage.DAL` содержит миграции и SQL-запросы к PostgreSQL.
- `ProductStorage.Client` демонстрирует работу обоих API.
