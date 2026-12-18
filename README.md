# КулиBook — Fullstack

Каталог рецептов «КулиBook»: Angular 20 на фронтенде и ASP.NET Core на бэкенде.
Список рецептов с поиском и пагинацией, карточка рецепта с похожими рецептами,
создание и редактирование собственного рецепта, вход и регистрация, а также
админ-панель с модерацией пользователей и редактированием любых рецептов.

- **Фронтенд** (`src/`) — standalone-компоненты, signals, TypeScript `strict`,
  SCSS и собственные дизайн-токены (`src/styles/`), тёмная тема.
- **Бэкенд** (`backend/`) — слоистая архитектура в стиле DDD
  (`Domain → Presentation ← Infrastructure`), REST API `/api/v1`, JWT (HS256)
  в httpOnly-cookie, PostgreSQL (EF Core для пользователей, сырой SQL для
  рецептов), xUnit-тесты.

## Технологии

- Angular 20, `HttpClient` + RxJS (Observable → Promise на границе сервисов);
- TypeScript 5.9 в режиме `strict`, signals, OnPush;
- ASP.NET Core (.NET 10), контроллеры, `ActionResult<T>`, Swagger в Development;
- аутентификация: JWT в httpOnly-cookie `access_token` (`SameSite=Strict`),
  роль (`user` / `admin`) хранится в токене;
- пароли: PBKDF2-SHA256 (210 000 итераций, случайная соль), в БД только хеш;
- хранилище: PostgreSQL; `users` — через EF Core, `recipes` — через параметризованный SQL.

## Роли

- `user` — обычный пользователь: создаёт рецепты и редактирует **только свои**;
  админ-панель ему недоступна (маршрут закрыт guard'ом, API отвечает **403**);
- `admin` — администратор: видит админ-панель, блокирует/разблокирует
  пользователей и редактирует **любой** рецепт каталога.

Регистрация через API **всегда создаёт `user`**. Поле `role` в теле запроса
отсутствует и игнорируется, если его прислать, — повысить привилегии через
регистрацию нельзя. Пользователь `admin` создаётся только сидом.

Заблокированный пользователь (`is_banned`) не может войти (403), а уже выданный
ему JWT перестаёт приниматься на защищённых маршрутах — проверка флага идёт на
каждом запросе. Администратор не может заблокировать самого себя.

## Быстрый старт

### 1. База данных (PostgreSQL 14+)

Создайте пустую БД (например, `cookbookyammy`) и выполните скрипт
`backend/docs/db/kulibook_init.sql`:

```bash
psql -U postgres -d cookbookyammy -f backend/docs/db/kulibook_init.sql
```

Или в pgAdmin: выбрать БД → Query Tool → открыть файл → F5. Скрипт пересоздаёт
схему и засеивает демо-данные: двух пользователей и восемь рецептов.

Строка подключения задаётся в `ConnectionStrings:Default`
(`backend/CookBook.Api/appsettings.json`, там она намеренно пустая) и
переопределяется локально через gitignored `appsettings.Development.json`,
user-secrets или переменную окружения `ConnectionStrings__Default`.
Учётные данные PostgreSQL в репозитории не хранятся — в CI они берутся из
GitHub Actions secrets.

### 2. Бэкенд

```bash
cd backend/CookBook.Api
# один раз: локальный конфиг с секретом (в git не попадает, см. .gitignore)
cp appsettings.Development.json.template appsettings.Development.json
#   замените YOUR_USER / YOUR_PASSWORD на свои данные PostgreSQL
#   …или: dotnet user-secrets set "Auth:JwtKey" "local-dev-jwt-key-please-change-me-32+"
dotnet run
```

- API: <http://localhost:8080/api/v1>
- Swagger UI: <http://localhost:8080/swagger>
- Демо-учётки (создаются сидом):
  - **demo / demo123** — роль `user` (Мария Козлова);
  - **admin / admin123** — роль `admin` (Иван Зорин).

`Auth:JwtKey` — секрет: минимум 32 символа. В `backend/CookBook.Api/appsettings.json`
он пуст, реальное значение живёт только в `appsettings.Development.json`
(gitignored) или в переменной окружения `Auth__JwtKey`. Без ключа приложение
падает на старте с понятным сообщением (`ValidateOnStart`).

### 3. Фронтенд

```bash
npm install
npm start        # http://localhost:4200
npm run build    # production-сборка в dist/
```

Дев-сервер проксирует `/api/*` на `http://localhost:8080` (`proxy.conf.json`,
подключён в `angular.json`), поэтому браузер работает с тем же origin и
httpOnly-cookie сессии ходит с каждым запросом.

## Тесты

```bash
dotnet test backend/CookBook.sln
```

Тестам нужна реальная PostgreSQL-база. Строка подключения передаётся через
переменную окружения `KULIBOOK_PG` (в CI — из одноимённого секрета GitHub
Actions); без неё тесты не запустятся:

```powershell
# PowerShell
$env:KULIBOOK_PG="Host=localhost;Port=5432;Database=<база>;Username=<пользователь>;Password=<пароль>"
dotnet test backend/CookBook.sln
```

```bash
# bash
KULIBOOK_PG="Host=localhost;Port=5432;Database=<база>;Username=<пользователь>;Password=<пароль>" \
  dotnet test backend/CookBook.sln
```

## CI и секреты

Workflow `.github/workflows/backend.yml` не содержит учётных данных PostgreSQL:
они хранятся в GitHub Actions secrets репозитория — `POSTGRES_USER`,
`POSTGRES_PASSWORD`, `POSTGRES_DB` (service-контейнер) и `KULIBOOK_PG`
(строка подключения для тестов). Локальные данные подключения к приложению
также не коммитятся: при необходимости они хранятся в секретах
`DB_USER`, `DB_PASSWORD`, `DB_NAME`, `DB_CONNECTION_STRING` или в
gitignored `appsettings.Development.json` / user-secrets.

Покрыто: доменные объекты-значения и тексты ошибок, PBKDF2 и JWT, регистрация и
вход по логину, роли, блокировка пользователей и её влияние на вход и выданный
токен, полный CRUD репозитория, создание и редактирование рецепта с проверкой
владельца/администратора, интеграционные сценарии API через
`WebApplicationFactory`, контракт ошибок и отсутствие `passwordHash` в ответах.

## API

| Метод, путь | Auth | Успех |
|---|---|---|
| `POST /api/v1/auth/register` | анонимно | 201 + `UserDto` + cookie |
| `POST /api/v1/auth/login` | анонимно | 200 + `UserDto` + cookie |
| `POST /api/v1/auth/logout` | анонимно | 204 |
| `GET /api/v1/auth/me` | cookie | 200 + `UserDto` |
| `GET /api/v1/recipes?query=&page=&pageSize=` | анонимно | 200 + `PagedResult<RecipeCardDto>` |
| `GET /api/v1/recipes/{id}` | анонимно | 200 + `RecipeDto` |
| `GET /api/v1/recipes/{id}/similar` | анонимно | 200 + `RecipeCardDto[]` (≤ 4) |
| `POST /api/v1/recipes` | cookie, `user` или `admin` | 201 + `RecipeDto` (автор — из сессии) |
| `PUT /api/v1/recipes/{id}` | cookie, автор или `admin` | 200 + `RecipeDto` (чужой рецепт у `user` → 403) |
| `GET /api/v1/admin/users` | cookie, `admin` | 200 + `AdminUserDto[]` |
| `PATCH /api/v1/admin/users/{id}/ban` | cookie, `admin` | 200 + `AdminUserDto` (тело `{ "isBanned": true }`) |
| `GET /api/v1/health` | анонимно | 200 + `{ status: "ok" }` |

### Регистрация и вход

```jsonc
// POST /api/v1/auth/register
// name — ФИО, 2..100 символов; role не передаётся
{ "name": "Иван Иванов", "login": "ivan", "email": "ivan@example.com", "password": "secret123" }

// POST /api/v1/auth/login
{ "login": "ivan", "password": "secret123" }
```

- `login` — 3..100 символов, латиница, цифры, `.`, `-`, `_`; хранится и
  сравнивается без учёта регистра;
- `password` — 6..128 символов; в БД попадает только PBKDF2-хеш;
- занятый логин или email при регистрации → **409**;
- неверная пара логин/пароль → **401** (без подсказки, существует ли логин);
- заблокированный пользователь → **403** «Пользователь заблокирован» (и при
  входе, и на защищённых маршрутах с ранее выданным токеном).

`UserDto`: `{ id, login, fullName, email, role, avatarUrl }`; `passwordHash`
не возвращается никогда. `AdminUserDto` (только админ-панель) добавляет
`isBanned` и `createdAt`.

Каталог и похожие рецепты отдаются от новых к старым: только что созданный
рецепт оказывается первым на главной странице.

Единый формат отказа: `{ "message": "…", "errors": { "поле": "текст" } }`
(`errors` — только у 400 валидации формы). Коды: 400/401/403/404/409/500.
**403** — недостаточно прав: роль не подходит, пользователь заблокирован или
обычный пользователь пытается изменить чужой рецепт.

## Архитектура фронтенда

```
core/
  config/      app.config.ts, app.routes.ts, api-base-url.ts
  http/        api-prefix.interceptor.ts, api-error.interceptor.ts
  navigation/  guards.ts                       (асинхронные authGuard, adminGuard, guestGuard, homeGuard)
  services/    auth.service.ts, recipe.service.ts, admin.service.ts
shared/        models.ts, api-error.ts, loading/, notifications/, components/, pipes/
layout/        app-root/, app-shell/, guest-shell/
features/      auth/ (login, register), recipes/ (список, создание/редактирование, карточка, компоненты),
               admin/ (админ-панель)
```

Слои и зависимости: `features → core/services + shared`; `layout → core + shared`;
`core/services → HttpClient`; `core/http → shared/models + core/services`.
Все запросы к API — через `HttpClient` с явным методом (`get`/`post`/`put`/`patch`)
и продолжением в `.pipe()`; публичные сигнатуры сервисов остаются `Promise`.

Маршруты фич подключаются лениво (`loadChildren` + `loadComponent`): каждая
страница грузится отдельным чанком при первой навигации на свой маршрут.

`loadMe()` мемоизирует `GET /auth/me`: guard'ы и оболочка переиспользуют один
запрос, а после входа/выхода кэш сбрасывается.

## Архитектура бэкенда

```
backend/
  CookBook.sln
  CookBook.Api/
    Program.cs                 # Composition Root: Add* → Build → middleware
    Domain/                    # сущности, VO, enum, интерфейсы репозиториев и сервисов
    Infrastructure/            # EF Core + SQL (PostgreSQL), PBKDF2, JWT, Options
    Presentation/              # контроллеры, DTO, маппер, middleware
  CookBook.Tests/              # xUnit: домен, репозитории, API, контракт ошибок
  docs/db/kulibook_init.sql    # схема (3НФ) и демо-данные
```

Правила слоёв: домен не знает ни про HTTP, ни про хранилище; репозитории
объявлены интерфейсами в домене; реализации и криптография — в инфраструктуре;
контроллеры только парсят запрос и вызывают доменные сервисы.

`RequestLoggingMiddleware` — самый внешний: пишет «до» (`→ метод путь`) и
«после» (`← статус, мс`) обработчика; `ExceptionHandlingMiddleware` превращает
исключения в единый `ErrorResponse`.

## Маршруты фронтенда

| URL | Экран |
| --- | --- |
| `/` | редирект на домашний маршрут роли (`user` → `/recipes`, `admin` → `/admin`) |
| `/recipes` | каталог рецептов (публично) |
| `/recipes/new` | создание рецепта (только для авторизованных; гость → `/auth/register`) |
| `/recipes/:id` | карточка рецепта (публично); кнопка «Редактировать» — автору и админу |
| `/recipes/:id/edit` | редактирование рецепта (автор или `admin`; иначе возврат на карточку) |
| `/admin` | админ-панель (только `admin`; `user` → `/recipes`, гость → `/auth/login`) |
| `/auth/login` | вход (только для гостя) |
| `/auth/register` | регистрация (только для гостя) |
