# Трекер привычек

API для отслеживания привычек: сколько дней подряд человек их выполняет.
Контрольная точка по контейнерам, тема проекта зафиксирована в api-plan.md.

## Endpoints

- GET /health — проверка, что сервис отвечает
- GET /habits — список привычек, у каждой id, name, period, created_at и текущая серия streak_days
- GET /habits/{id} — одна привычка по номеру
- GET /habits/{id}/streak — короткий ответ про серию: id, name, streak

Несуществующий id отдаёт 404. Привычки тестовые (Чтение, Зарядка, Изучение
английского), лежат в памяти процесса — перезапустил контейнер, они вернулись
к исходным. База данных по плану подключится позже.

## Как устроен контейнер

Dockerfile многоступенчатый, инструкции в нём и зачем они:

FROM mcr.microsoft.com/dotnet/sdk:8.0 — первый этап, собираем проект в образе с полным SDK
WORKDIR /app — рабочая папка внутри образа
COPY . ./ — копируем исходники проекта
RUN dotnet publish -c Release -o out — публикуем приложение (restore выполняется автоматически внутри)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 — второй этап, финальный образ уже только с рантаймом
COPY --from=build /app/out — переносим собранное приложение из первого этапа во второй
EXPOSE 8080 — порт приложения внутри контейнера
ENTRYPOINT ["dotnet", "HabitTracker.dll"] — команда, которая запускается по умолчанию

Файл .dockerignore исключает bin, obj и md из контекста, чтобы в образ не
попадал мусор и сборка была быстрее.

## Сборка, запуск и проверка

Нужен работающий Docker Desktop (Engine running в трее).

Собрать образ:

docker build -t habit-tracker .

Запустить контейнер с пробросом порта:

docker run -d -p 8080:8080 --name habit-tracker-container habit-tracker

Проверить API:

curl http://localhost:8080/health
curl http://localhost:8080/habits
curl http://localhost:8080/habits/1/streak

## Что получилось на самом деле

Хвост вывода docker build, сборка без ошибок:

#10 6.244   HabitTracker -> /app/bin/Release/net8.0/HabitTracker.dll
#10 6.300   HabitTracker -> /app/out/
#13 naming to docker.io/library/habit-tracker:latest
#13 DONE 4.5s

ID контейнера, который вернула команда docker run:

f3c724d323e180e3a943be5f967a003541f05553ab63643e486f69565acb2737

docker ps — контейнер работает, порт 8080 проброшен:

CONTAINER ID   IMAGE           COMMAND                  CREATED         STATUS         PORTS                                         NAMES
f3c724d323e1   habit-tracker   "dotnet HabitTracker…"   6 seconds ago   Up 3 seconds   0.0.0.0:8080->8080/tcp, [::]:8080->8080/tcp   habit-tracker-container

curl http://localhost:8080/habits:

[{"id":1,"name":"Чтение","period":"каждый день","created_at":"2026-10-15T00:00:00","streak_days":7},{"id":2,"name":"Зарядка","period":"каждый день","created_at":"2026-10-20T00:00:00","streak_days":4},{"id":3,"name":"Изучение английского","period":"3 раза в неделю","created_at":"2026-10-25T00:00:00","streak_days":2}]

curl http://localhost:8080/habits/1/streak:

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

## Остановка

docker stop habit-tracker-container
docker rm habit-tracker-container
