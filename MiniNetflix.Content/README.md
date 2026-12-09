# MiniNetflix Content

Content Service из лабораторной № 2. Сервис работает на порту 5002 и использует отдельную базу `MiniNetflix_Content`. Identity на порту 5001 выдаёт JWT для доступа к каталогу.

## Запуск

Требуются .NET 10, Docker Compose и `dotnet-ef` 10.0.5. Команды выполняются из папки `MiniNetflix.Content`. В команду для JWT подставляется тот же локальный ключ, с которым запущен Identity.

```bash
docker compose up -d --wait
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' \
  'Host=127.0.0.1;Port=5433;Database=MiniNetflix_Content;Username=asvc;Password=content-local-password'
dotnet user-secrets set 'Jwt:SecretKey' '<локальный ключ Identity>'
export ASPNETCORE_ENVIRONMENT=Development
dotnet ef database update
dotnet run --launch-profile http
```

Swagger доступен по адресу `http://localhost:5002/swagger`. Токен выдаётся через `POST /api/auth/login` в Identity.

- `GET /api/movies` и `GET /api/movies/{id}` учитывают уровень подписки из JWT. Free видит бесплатные фильмы, Premium — бесплатные и премиальные.
- `POST /api/movies`, `PUT /api/movies/{id}` и `DELETE /api/movies/{id}` доступны с ролью `Admin`.
