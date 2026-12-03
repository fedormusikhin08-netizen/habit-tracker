# Трекер привычек

Небольшая система для учёта привычек. Пользователь создаёт привычку, отмечает выполнение по дням и смотрит, сколько дней подряд она выполняется. Отдельно можно получить сводку по всем привычкам и список напоминаний на сегодня.

В первой версии был один сервис на ASP.NET Core с данными в памяти. Для финальной контрольной точки я разделил его на три сервиса и добавил PostgreSQL. Старый одиночный `Program.cs` и `Dockerfile` в корне больше не используются, весь код лежит в `services/`.

## Что делает система

Минимальный сценарий:

1. Пользователь открывает список привычек.
2. Создаёт новую привычку, например «Медитация».
3. Отмечает её выполнение за сегодня.
4. Смотрит сводку: сколько всего привычек, сколько отметок, средний streak.
5. Смотрит напоминания: по каким привычкам сегодня ещё нет отметки.

## Сервисы

| Сервис | Порт | Ответственность |
|---|---:|---|
| `habit-api` | 8081 | Основной сервис: привычки, отметки, streak, хранение в PostgreSQL |
| `stats-api` | 8082 | Сводка и топ привычек. Данные получает у `habit-api` по HTTP |
| `reminder-api` | 8083 | Напоминания на сегодня. Данные получает у `habit-api` по HTTP |
| `db` | 5432 внутри сети | PostgreSQL 16, том `db_data` |

`stats-api` и `reminder-api` не ходят в базу напрямую. Они обращаются к `habit-api`, поэтому взаимодействие сервисов видно в Docker-сети.

## Архитектура C4

Подробная схема лежит в `docs/architecture.drawio`, экспорт — `docs/architecture.png`.

### Context

Пользователь работает с системой трекера привычек. Система хранит данные в PostgreSQL. Внешних интеграций нет.

### Container

- `habit-api` — ASP.NET Core Web API, работает с PostgreSQL через Npgsql.
- `stats-api` — ASP.NET Core Web API, считает сводку по данным `habit-api`.
- `reminder-api` — ASP.NET Core Web API, формирует напоминания по данным `habit-api`.
- `db` — PostgreSQL 16 с томом `db_data`.

Связи:

- пользователь → `habit-api`, `stats-api`, `reminder-api` по HTTP;
- `habit-api` → `db` по протоколу PostgreSQL;
- `stats-api` → `habit-api` по HTTP;
- `reminder-api` → `habit-api` по HTTP.

### Component

`habit-api`:

- endpoints `/habits`, `/habits/{id}`, `/habits/{id}/checkins`;
- слой работы с PostgreSQL;
- расчёт streak по датам отметок.

`stats-api`:

- HTTP-клиент к `habit-api`;
- агрегация: количество привычек, отметок, средний streak, топ.

`reminder-api`:

- HTTP-клиент к `habit-api`;
- фильтр привычек без отметки за сегодня;
- текст напоминания.

## Запуск

Нужен Docker Desktop или Docker Engine с Docker Compose.

```bash
copy .env.example .env
docker compose up --build -d
docker compose ps
```

После запуска:

- `habit-api` — http://localhost:8081
- `stats-api` — http://localhost:8082
- `reminder-api` — http://localhost:8083

Проверка:

```bash
curl http://localhost:8081/health
curl http://localhost:8081/habits
curl http://localhost:8082/stats/summary
curl http://localhost:8083/reminders/today
```

## Примеры запросов

Создать привычку:

```bash
curl -X POST http://localhost:8081/habits \
  -H "Content-Type: application/json" \
  -d "{\"name\":\"Медитация\",\"period\":\"ежедневно\"}"
```

Отметить выполнение:

```bash
curl -X POST http://localhost:8081/habits/1/checkins
```

Посмотреть отметки:

```bash
curl http://localhost:8081/habits/1/checkins
```

Топ привычек:

```bash
curl "http://localhost:8082/stats/top?limit=3"
```

Напоминание по конкретной привычке:

```bash
curl http://localhost:8083/reminders/3
```

Готовые запросы также лежат в `examples/requests.http` и `examples/curl.sh`.

## Проверка сохранения данных

Данные PostgreSQL лежат в именованном томе `db_data`. После перезапуска контейнеров они остаются:

```bash
docker compose restart
curl http://localhost:8081/habits
```

Полностью остановить систему:

```bash
docker compose down
```

Удалить и контейнеры, и данные:

```bash
docker compose down -v
```

`down -v` удаляет том `db_data`, используйте его только если нужно начать с чистого листа.

## Структура проекта

```text
habit-tracker/
  docker-compose.yml
  .env.example
  db/
    init.sql
  services/
    habit-api/
      HabitApi.csproj
      Program.cs
      Dockerfile
    stats-api/
      StatsApi.csproj
      Program.cs
      Dockerfile
    reminder-api/
      ReminderApi.csproj
      Program.cs
      Dockerfile
  docs/
    architecture.drawio
    architecture.png
    demo-output.txt
  examples/
    requests.http
    curl.sh
```

## Технологии

- C# / .NET 8
- ASP.NET Core Minimal API
- PostgreSQL 16
- Npgsql
- Docker, Docker Compose

## Вывод проверки

Текстовый вывод запуска и проверки API лежит в `docs/demo-output.txt`. Там же команды `docker compose ps`, ответы `curl` и проверка сохранения данных после перезапуска.
