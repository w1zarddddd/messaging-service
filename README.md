📨 Messaging Service

Простой web-сервис обмена сообщениями.
Состоит из:

- .NET 8 Web API — серверная часть

- PostgreSQL — база данных

- HTML-клиенты:

1. send.html — отправка сообщений

2. realtime.html — приём сообщений в реальном времени через WebSocket

3. history.html — просмотр истории сообщений за последние 10 минут

Запуск приложения
1. Клонировать репозиторий:
git clone https://github.com/w1zarddddd/messaging-service.git
cd messaging-service

2. Собрать и запустить контейнеры
docker-compose up --build

3. После успешного запуска будут доступны:
Swagger (REST API) - http://localhost:8080/index.html
history.html - http://localhost:8080/client/history.html
send.html - http://localhost:8080/client/send.html
realtime.html - http://localhost:8080/client/realtime.html


