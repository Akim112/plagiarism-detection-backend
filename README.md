# Система антиплагиата (Plagiarism Detection System)

Микросервисная система для проверки студенческих работ на плагиат.

## Архитектура системы

Система реализована в виде микросервисной архитектуры и состоит из трех основных компонентов:

### 1. API Gateway (Порт 8080)
Центральный сервис-посредник, который принимает все запросы от клиентов и маршрутизирует их к соответствующим микросервисам. Обеспечивает единую точку входа и обработку ошибок при недоступности микросервисов.

**Основные функции:**
- Агрегация запросов к микросервисам
- Обработка ошибок и fallback при недоступности сервисов
- Единый API для клиентов
- Проксирование запросов к File Storing Service и File Analysis Service

**API Endpoints:**
- `POST /api/works` - загрузка работы (проксирует в File Storing Service)
- `GET /api/works/{workId}` - получение информации о работе
- `GET /api/works/{workId}/reports` - получение отчетов по работе
- `GET /api/works/{workId}/wordcloud` - получение облака слов

### 2. File Storing Service (Порт 5001)
Сервис для хранения и управления файлами работ студентов. Отвечает только за хранение и выдачу файлов.

**Основные функции:**
- Загрузка файлов работ
- Хранение файлов на сервере
- Выдача файлов по запросу
- Хранение метаданных о работах в БД (SQLite)
- Получение списка работ по заданию

**API Endpoints:**
- `POST /api/Files/upload` - загрузка работы
- `GET /api/Files/{id}` - получение информации о работе
- `GET /api/Files/{id}/download` - скачивание файла работы
- `GET /api/Files/assignment/{assignmentId}` - получение всех работ по заданию

### 3. File Analysis Service (Порт 5002)
Сервис для анализа работ на плагиат и генерации отчетов.

**Основные функции:**
- Анализ работ на плагиат (сравнение с другими работами по заданию)
- Создание отчетов о проверке
- Хранение отчетов в БД (SQLite)
- Сохранение отчетов в JSON файлы
- Генерация облака слов для визуализации

**API Endpoints:**
- `POST /api/Analysis/analyze/{workId}` - запуск анализа работы
- `GET /api/Analysis/work/{workId}` - получение отчетов по работе
- `GET /api/Analysis/assignment/{assignmentId}` - получение отчетов по заданию
- `GET /api/WordCloud/work/{workId}` - получение облака слов для работы


## Сборка приложения

### Требования

- .NET 9.0 SDK
- Docker и Docker Compose (для запуска в контейнерах)


### Сборка Docker образов

1. **Соберите все образы:**
   ```bash
   docker compose build
   ```

2. **Соберите конкретный сервис:**
   ```bash
   docker compose build file-storing-service
   docker compose build file-analysis-service
   docker compose build api-gateway
   ```

---

## Запуск приложения

### Запуск с Docker Compose

1. **Убедитесь, что Docker и Docker Compose установлены:**
   ```bash
   docker --version
   docker compose version
   ```

2. **Запустите всю систему:**
   ```bash
   docker compose up --build
   ```

3. **Остановка системы:**
   ```bash
   docker compose down
   ```

4. **Остановка с удалением volumes (удалит все данные):**
   ```bash
   docker compose down -v
   ```

**Доступные адреса:**
- API Gateway: http://localhost:8080
- File Storing Service: http://localhost:5001
- File Analysis Service: http://localhost:5002

**Swagger UI:**
- API Gateway: http://localhost:8080/swagger
- File Storing Service: http://localhost:5001/swagger
- File Analysis Service: http://localhost:5002/swagger


---

## Использование приложения

### 1. Отправка работы студентом

**Через Swagger UI:**
1. Откройте http://localhost:8080/swagger
2. Найдите endpoint `POST /api/works`
3. Нажмите "Try it out"
4. Заполните форму:
   - `StudentName`: Имя студента (например, "Иван Иванов")
   - `AssignmentId`: ID задания (например, "assignment-1")
   - `File`: Выберите файл для загрузки
5. Нажмите "Execute"


Сохраните `id` из ответа - он понадобится для дальнейших запросов.


### 2. Получение отчетов по работе

**Через Swagger UI:**
1. Откройте http://localhost:8080/swagger
2. Найдите endpoint `GET /api/works/{workId}/reports`
3. Введите `workId`
4. Нажмите "Execute"


### 3. Получение отчетов по заданию

**Через Swagger UI:**
1. Откройте http://localhost:8080/swagger
2. Найдите endpoint `GET /api/works/assignment/{assignmentId}/reports`
3. Введите `assignmentId` (например, "assignment-1")
4. Нажмите "Execute"


### 4. Получение облака слов

**Через Swagger UI:**
1. Откройте http://localhost:8080/swagger
2. Найдите endpoint `GET /api/works/{workId}/wordcloud`
3. Введите `workId`
4. Нажмите "Execute"

**Результат:** PNG изображение с облаком слов из текста работы.


## Технические сценарии взаимодействия

### Сценарий 1: Отправка работы студентом

```
1. Клиент → API Gateway: POST /api/works (multipart/form-data)
   - StudentName: "Иван Иванов"
   - AssignmentId: "assignment-1"
   - File: [файл работы]

2. API Gateway → File Storing Service: POST /api/Files/upload
   - Передача файла и метаданных

3. File Storing Service:
   - Сохранение файла на диск
   - Сохранение метаданных в БД
   - Возврат WorkResponse с ID работы

4. API Gateway → File Analysis Service: POST /api/Analysis/analyze/{workId}
   - Асинхронный запуск анализа (не блокирует ответ)

5. API Gateway → Клиент: 201 Created + WorkResponse
```

### Сценарий 2: Анализ работы на плагиат

```
1. File Analysis Service получает запрос на анализ

2. File Analysis Service → File Storing Service: GET /api/Files/assignment/{assignmentId}
   - Получение списка всех работ по заданию

3. File Analysis Service → File Storing Service: GET /api/Files/{id}/download
   - Получение файлов других работ для сравнения

4. File Analysis Service:
   - Чтение содержимого текущей работы
   - Сравнение с каждой ранее сданной работой
   - Вычисление коэффициента схожести
   - Определение плагиата (если схожесть > 80% и дата сдачи другой работы раньше)

5. File Analysis Service:
   - Сохранение отчета в БД
   - Сохранение отчета в JSON файл
   - Возврат ReportResponse
```

### Сценарий 3: Получение отчетов по работе

```
1. Клиент → API Gateway: GET /api/works/{workId}/reports

2. API Gateway → File Analysis Service: GET /api/Analysis/work/{workId}

3. File Analysis Service:
   - Запрос к БД для получения всех отчетов по работе
   - Возврат списка отчетов

4. API Gateway → Клиент: WorksReportsResponse с отчетами
```

## Алгоритм определения плагиата

Система использует алгоритм сравнения текстов на основе коэффициента Жаккара (Jaccard similarity coefficient).

### Этапы обработки:

1. **Декодирование текста:**
   - Автоматическое определение кодировки (UTF-8 или Windows-1251)
   - Декодирование байтов в текст

2. **Нормализация текста:**
   - Удаление знаков препинания
   - Приведение к нижнему регистру
   - Удаление лишних пробелов

3. **Извлечение слов:**
   - Разбиение текста на слова по пробелам
   - Фильтрация: минимальная длина слова 3 символа
   - Удаление стоп-слов (служебные слова)

4. **Вычисление схожести:**
   - Формула: `similarity = intersection / union`
   - Где:
     - `intersection` - количество общих уникальных слов
     - `union` - общее количество уникальных слов в обоих текстах
   - Результат: значение от 0 до 1 (0% до 100%)

5. **Определение плагиата:**
   - Порог для учета совпадения: **50%** схожести
     - Работы с схожестью > 50% добавляются в список `similarities`
   - Порог для определения плагиата: **80%** схожести
     - Если найдена работа с более ранней датой сдачи (`SubmittedAt`) и схожестью > 80%, текущая работа считается плагиатом
   - Учитывается дата сдачи: плагиатом считается только если другая работа была сдана раньше текущей


---

## Структура проекта

```
PlagiarismDetection/
├── src/                      
│   ├── ApiGateway/              # API Gateway сервис
│   │   ├── Controllers/
│   │   ├── Program.cs
│   │   ├── Dockerfile
│   │   └── appsettings.json
│   ├── FileStoringService/      # Сервис хранения файлов
│   │   ├── Controllers/
│   │   ├── Data/
│   │   ├── Services/
│   │   ├── Program.cs
│   │   ├── Dockerfile
│   │   └── appsettings.json
│   ├── FileAnalysisService/     # Сервис анализа
│   │   ├── Controllers/
│   │   ├── Data/
│   │   ├── Services/
│   │   ├── Program.cs
│   │   ├── Dockerfile
│   │   └── appsettings.json
│   └── SharedModels/           # Общие модели данных
│       ├── Models/
│       └── DTOs/
├── docker-compose.yml          # Конфигурация Docker Compose
└── README.md                   # Документация
```

---

## Базы данных

Оба сервиса используют SQLite для хранения данных:

- **File Storing Service**: `filestoring.db` - хранит информацию о работах
- **File Analysis Service**: `analysis.db` - хранит отчеты о проверке

Базы данных создаются автоматически при первом запуске.
