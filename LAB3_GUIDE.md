# Лабораторная № 3. Сервис подписок MiniNetflix

## Что реализовано

В общий репозиторий MiniNetflix добавлен проект `MiniNetflix.Subscription` на .NET 10. Он запускается на порту 5003 и хранит подписки в отдельной базе `MiniNetflix_Subscription`. Пользователь определяется по JWT из Identity. Subscription использует собственную БД и получает идентификатор пользователя из проверенного токена.

В проекте зафиксированы MassTransit 8.5.8 и AutoMapper 14.0.0, как требуется по основным версиям в задании. Метод `AddAutoMapper` в AutoMapper 14 поставляется в основном пакете. [Документация AutoMapper 14](https://docs.automapper.io/en/v14.0.0/Dependency-injection.html)

| Метод и путь                      | Назначение                  | Ожидаемые статусы          |
| --------------------------------- | --------------------------- | -------------------------- |
| `GET /api/subscriptions/current`  | Получить текущую подписку   | `200`, `401`, `404`        |
| `POST /api/subscriptions/upgrade` | Повысить уровень до Premium | `200`, `400`, `401`, `409` |
| `PUT /api/subscriptions/change`   | Перейти на Free или Premium | `200`, `400`, `401`, `409` |

При первом чтении без сохранённой записи возвращается `404`. Для первого повышения исходным уровнем считается Free. Повторный запрос с текущим уровнем возвращает `409`. В этой работе у тарифов нет срока действия, поэтому `expiresAt` имеет значение `null`. При фактической смене тарифа обновляются `startedAt` и `updatedAt`.

После изменения подписки публикуется `SubscriptionUpdatedEvent` в RabbitMQ exchange `subscription.updated`. Событие содержит `userId`, `oldSubscriptionLevel`, `newSubscriptionLevel` и `updatedAt`.

## Код по файлам

| Путь в `MiniNetflix.Subscription/`                       | Что смотреть                                                                                            |
| -------------------------------------------------------- | ------------------------------------------------------------------------------------------------------- |
| `Controllers/SubscriptionsController.cs`                 | Три маршрута и получение публичного GUID пользователя из JWT                                            |
| `DTOs/SubscriptionDtos.cs`                               | В запросе передаётся только `newSubscriptionLevel`. В ответе — ID пользователя, уровень и даты подписки |
| `Mapping/SubscriptionMappingProfile.cs`                  | Преобразование сущности в DTO через AutoMapper 14                                                       |
| `Services/SubscriptionService.cs`                        | Проверка тарифа, сравнение со старым уровнем и запись события после сохранения подписки                 |
| `Repositories/SubscriptionRepository.cs`                 | Чтение по `UserId`, сохранение и транзакция EF Core                                                     |
| `Data/Subscription.cs` и `Data/SubscriptionDbContext.cs` | Модель, уникальный индекс по `UserId` и защита от одновременного изменения через `xmin`                 |
| `Contracts/SubscriptionUpdatedEvent.cs`                  | Контракт события и имя exchange                                                                         |
| `Errors/SubscriptionExceptionHandler.cs`                 | Преобразование исключений в `400`, `404` и `409`                                                        |
| `Program.cs`                                             | DI, проверка JWT, Swagger, MassTransit 8 и RabbitMQ                                                     |
| `Migrations/`                                            | Начальная миграция подписок и служебных таблиц MassTransit                                              |
| `compose.yaml`                                           | Локальные PostgreSQL и RabbitMQ с Management UI                                                         |

При изменении тарифа сервис сначала вызывает `SaveChangesAsync` для подписки. Затем `IPublishEndpoint` добавляет событие в Bus Outbox. Второй вызов `SaveChangesAsync` сохраняет событие, после чего фиксируется общая транзакция. MassTransit отправляет событие из outbox в RabbitMQ после фиксации. При временной недоступности брокера сохранённое событие остаётся в PostgreSQL, а доставка повторяется после восстановления соединения. Подписку и её событие можно проверить независимо в PostgreSQL и RabbitMQ. [Документация MassTransit Outbox](https://masstransit.massient.com/configuration/middleware/outbox)

## Запуск

Выполняй команды из корня репозитория, где находится `MiniNetflix.Identity.slnx`. Для системного Docker используется контекст `default`.

```bash
cd MiniNetflix.Subscription
docker --context default compose up -d --wait
```

Контейнер PostgreSQL создаст базу `MiniNetflix_Subscription` на порту хоста `5434`. Это освобождает от конфликта с базами Identity на `5432` и Content на `5433`. RabbitMQ доступен на `5672`, а его Management UI — на `15672`. Локальные параметры RabbitMQ уже заданы в `appsettings.json` и совпадают с параметрами контейнера.

Задай строку подключения и тот же JWT-ключ, который использует запущенный Identity. Команда чтения ключа рассчитана на стандартный запуск Identity с его `appsettings.json`. Если Identity использует переопределённый ключ, укажи его в `user-secrets` Subscription.

```bash
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' \
  'Host=127.0.0.1;Port=5434;Database=MiniNetflix_Subscription;Username=asvc;Password=subscription-local-password'

dotnet user-secrets set 'Jwt:SecretKey' "$(
  python3 -c 'import json; print(json.load(open("../MiniNetflix.Identity/appsettings.json", encoding="utf-8-sig"))["Jwt"]["SecretKey"])'
)"
```

Если команда `dotnet ef --version` не находится, установи `dotnet-ef` версии `10.0.5` командой `dotnet tool install --global dotnet-ef --version 10.0.5` и добавь `$HOME/.dotnet/tools` в `PATH`. Миграция `InitialCreate` уже находится в проекте.

```bash
export PATH="$PATH:$HOME/.dotnet/tools"
export ASPNETCORE_ENVIRONMENT=Development

dotnet ef database update && dotnet run --launch-profile http
```

Swagger Subscription доступен на [localhost:5003/swagger](http://localhost:5003/swagger). Identity должен работать отдельно на порту 5001, чтобы можно было получить JWT. Если на порту 5003 работает mock из первой лабораторной, останови его перед запуском. Для этой работы запросы отправляются прямо в Subscription Service. Маршрут Identity `/api/subscription` относится к демонстрации mock из первой работы.

JWT, уже выданный Identity, содержит прежний снимок данных. Лабораторная № 3 сохраняет подписку в своей базе и публикует событие для будущих подписчиков. Изменение тарифа здесь само по себе не обновляет данные Identity или ранее выданный JWT.

### Запуск Identity и Content

Для запросов третьей лабораторной нужны Identity и Subscription. Content запускается отдельно для проверки каталога из второй лабораторной. Команды для каждого сервиса начинаются из корня репозитория и выполняются в отдельных терминалах.

**Identity, порт 5001.** Нужна существующая база `MiniNetflix_Identity` на порту 5432. Если локальный PostgreSQL остановлен, запусти его командой `sudo systemctl start postgresql`. Миграции Identity применяются при старте.

```bash
pg_isready -h 127.0.0.1 -p 5432 &&
dotnet run --project MiniNetflix.Identity/MiniNetflix.Identity.csproj --launch-profile http
```

**Content, порт 5002.** Compose поднимает базу `MiniNetflix_Content` на порту 5433. Если Content уже настраивался, используй сохранённые `user-secrets`. Для первой настройки подставь в `Jwt:SecretKey` тот же ключ Identity, что и для Subscription.

```bash
cd MiniNetflix.Content
docker --context default compose up -d --wait

# Только при первой настройке Content
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' \
  'Host=127.0.0.1;Port=5433;Database=MiniNetflix_Content;Username=asvc;Password=content-local-password'
dotnet user-secrets set 'Jwt:SecretKey' "$(
  python3 -c 'import json; print(json.load(open("../MiniNetflix.Identity/appsettings.json", encoding="utf-8-sig"))["Jwt"]["SecretKey"])'
)"

export PATH="$PATH:$HOME/.dotnet/tools"
export ASPNETCORE_ENVIRONMENT=Development
dotnet ef database update && dotnet run --launch-profile http
```

Если Identity запущен с переопределённым JWT-ключом, укажи это значение вместо ключа из `appsettings.json`. Swagger Content открывается на [localhost:5002/swagger](http://localhost:5002/swagger).

## Проверка события в RabbitMQ

В [RabbitMQ Management](http://localhost:15672) войди с логином `lab3` и паролем `rabbit-local-password`. Создай демонстрационную очередь до выполнения повышения тарифа, чтобы она получила событие. Можно настроить её в интерфейсе или выполнить команды ниже. Они создают durable fanout exchange `subscription.updated`, очередь `lab3.subscription.updated` и связывают их.

```bash
RABBIT_API=http://localhost:15672/api
RABBIT_LOGIN=lab3:rabbit-local-password

curl -fsS -u "$RABBIT_LOGIN" -H 'Content-Type: application/json' \
  -X PUT "$RABBIT_API/exchanges/%2F/subscription.updated" \
  -d '{"type":"fanout","durable":true,"auto_delete":false,"internal":false,"arguments":{}}'

curl -fsS -u "$RABBIT_LOGIN" -H 'Content-Type: application/json' \
  -X PUT "$RABBIT_API/queues/%2F/lab3.subscription.updated" \
  -d '{"durable":true,"auto_delete":false,"arguments":{}}'

curl -fsS -u "$RABBIT_LOGIN" -H 'Content-Type: application/json' \
  -X POST "$RABBIT_API/bindings/%2F/e/subscription.updated/q/lab3.subscription.updated" \
  -d '{"routing_key":"","arguments":{}}'
```

После изменения подписки открой **Queues and Streams → lab3.subscription.updated → Get messages**. Для просмотра выбери режим возврата сообщения в очередь, если оно должно остаться после проверки. В JSON MassTransit полезная нагрузка лежит в поле `message`. После повышения должны быть видны `oldSubscriptionLevel: "Free"` и `newSubscriptionLevel: "Premium"`. Для повторного запроса с Premium ожидается `409`, нового сообщения не будет.

## Запросы для Postman или Swagger

Для Postman импортируй [коллекцию лабораторной № 3](tools/MiniNetflix.Subscription.postman_collection.json) через **Import**. Отправляй запросы сверху вниз. Регистрация задаёт новый тестовый email, а вход сохраняет JWT в переменной коллекции. В **Body → raw → JSON** видны поля `email` и `password` для входа и `newSubscriptionLevel` для смены тарифа.

1. В [Swagger Identity](http://localhost:5001/swagger) выполни `POST /api/auth/login` под тестовым аккаунтом и скопируй JWT. Для воспроизведения проверки начального `404` используй новый аккаунт.
2. В Swagger Subscription нажми **Authorize** и вставь значение JWT без префикса `Bearer`. В Postman используй **Authorization → Bearer Token** и для тела выбери **Body → raw → JSON**.
3. Выполни запросы на порту 5003 в указанном порядке.

| Запрос | Тело | Ожидаемый результат |
|---|---|---|
| `GET /api/subscriptions/current` без JWT | — | `401` |
| `GET /api/subscriptions/current` с JWT нового пользователя | — | `404` |
| `POST /api/subscriptions/upgrade` | `{"newSubscriptionLevel":"Premium"}` | `200`, подписка Premium |
| `GET /api/subscriptions/current` | — | `200`, сохранённая подписка Premium |
| Повторный `POST /api/subscriptions/upgrade` | `{"newSubscriptionLevel":"Premium"}` | `409` |
| `PUT /api/subscriptions/change` | `{"newSubscriptionLevel":"Standard"}` | `400` |
| `PUT /api/subscriptions/change` | `{"newSubscriptionLevel":"Free"}` | `200`, подписка Free |

В pgAdmin зарегистрируй подключение к `127.0.0.1:5434`. База `MiniNetflix_Subscription`, пользователь `asvc`, пароль `subscription-local-password`. Открой таблицу **Schemas → public → Tables → Subscriptions**. Выполни, например:

```sql
SELECT "UserId", "SubscriptionLevel", "StartedAt", "ExpiresAt", "UpdatedAt"
FROM public."Subscriptions";
```

Для сдачи подготовь скриншоты успешных запросов `POST upgrade`, `GET current` и `PUT change`, таблицы `Subscriptions` в pgAdmin и события в RabbitMQ Management. В кратком описании укажи, откуда берётся пользователь, почему при повторном тарифе возвращается `409` и в какой момент событие передаётся брокеру.

## Результат проверки

Выполнены 19 HTTP-проверок с реальным Identity, PostgreSQL и RabbitMQ. Для двух одновременных запросов повышения получены `200` и `409`, а в очередь поступило одно событие. После остановки RabbitMQ смена тарифа сохранилась в PostgreSQL вместе с записью в outbox. После перезапуска брокера событие доставлено и проверено по содержимому сообщения.
