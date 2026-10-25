# Трекер привычек

Учебный проект для отслеживания выполнения привычек.

## Описание

Пользователь создаёт привычки (например, <Читать книгу> или <Спорт 30 минут>),
отмечает выполнение каждой из них и видит серию подряд (streak).

В рамках контрольной точки по контейнерам реализовано минимальное API:
список привычек, одна привычка, серия выполнения и проверка живости сервиса.
Данные пока лежат в памяти приложения, база данных подключится позже
по плану из api-plan.md.

## Технологии

- Язык: C# (.NET 8)
- Фреймворк: ASP.NET Core Web API
- ORM: Entity Framework Core
- Хранение: SQLite
- Тестирование: автоматическое тестирование
- Контейнеризация: Docker

## Состав проекта

- README.md - описание проекта (этот файл)
- project-notes.md - рабочие заметки проекта
- api-plan.md - план REST API
- Program.cs - код API
- HabitTracker.csproj - файл проекта
- Dockerfile - сборка образа контейнера
- .dockerignore - файлы, которые не нужны внутри образа

## Endpoints

- GET /health - проверка, что сервис жив
- GET /habits - список всех привычек
- GET /habits/{id} - одна привычка по номеру
- GET /habits/{id}/streak - текущая серия выполнения

Формат привычки: id, name, period, created_at - как в api-plan.md.

## Запуск в Docker

Сборка образа:

docker build -t habit-tracker .

Запуск контейнера:

docker run -d -p 8080:8080 --name habit-tracker-container habit-tracker

Проверка в браузере или через curl:

curl http://localhost:8080/health
curl http://localhost:8080/habits
curl http://localhost:8080/habits/1/streak

## Выводы команд

Сборка образа (docker build):

#12 6.079   HabitTracker -> /app/bin/Release/net8.0/HabitTracker.dll
#12 6.136   HabitTracker -> /app/out/
#15 naming to docker.io/library/habit-tracker:latest
#15 DONE 4.8s

Запуск контейнера (docker run):

ee6b58ab6ff0858a64060ea2091eb04647fc6f789ba57eb00d247d5a88262edf

docker ps:

CONTAINER ID   IMAGE           COMMAND                   CREATED        STATUS        PORTS                                          NAMES
ee6b58ab6ff0   habit-tracker   "dotnet HabitTracker…"   5 seconds ago   Up 3 seconds   0.0.0.0:8080->8080/tcp, [::]:8080->8080/tcp   habit-tracker-container

Ответ GET /habits:

[{"id":1,"name":"Чтение","period":"каждый день","created_at":"2026-10-15T00:00:00","streak_days":7},{"id":2,"name":"Зарядка","period":"каждый день","created_at":"2026-10-20T00:00:00","streak_days":4},{"id":3,"name":"Изучение английского","period":"3 раза в неделю","created_at":"2026-10-25T00:00:00","streak_days":2}]

Ответ GET /habits/1/streak:

{"id":1,"name":"Чтение","streak":7}

docker logs habit-tracker-container:

warn: Microsoft.AspNetCore.Hosting.Diagnostics[15]
      Overriding HTTP_PORTS '8080' and HTTPS_PORTS ''. Binding to values defined by URLS instead 'http://0.0.0.0:8080'.
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://0.0.0.0:8080
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
info: Microsoft.Hosting.Lifetime[0]
      Hosting environment: Production
info: Microsoft.Hosting.Lifetime[0]
      Content root path: /app

## Основные команды

docker build -t habit-tracker . - сборка образа
docker run -d -p 8080:8080 --name habit-tracker-container habit-tracker - запуск контейнера
docker ps - список запущенных контейнеров
docker logs habit-tracker-container - логи контейнера
docker stop habit-tracker-container - остановить контейнер
