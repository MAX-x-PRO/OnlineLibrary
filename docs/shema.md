# Схема бази даних: Система онлайн-бібліотеки (OnlineLibrary)

**Автор:** Гавязь Максим, група ІМ-53  
**СУБД:** PostgreSQL  
**Рівень нормалізації:** BCNF

---

## Опис предметної області

База даних обслуговує backend онлайн-бібліотеки: користувачі читають книги онлайн за рівнем підписки, автори публікують власні твори (у тому числі в співавторстві), тегують їх за ієрархією жанрів, залишають коментарі й рецензії, формують власні полиці та підписуються на авторів або жанри.

Поза межами системи: фізичні бібліотеки, друковані книги, аудіокниги, рецензії на серії, коментарі до рецензій та мови поза набором uk, en, zh.

---

## ER-діаграма

```mermaid
erDiagram
    direction LR

    UserProfile {
        UUID user_id PK,FK
        TEXT avatar_image_url
        TEXT profile_description
        VARCHAR(100) name
        VARCHAR(100) surname
        VARCHAR(20) phone UK
        TIMESTAMPTZ updated_at "NN"
    }

    UserSubscription {
        UUID user_id PK,FK
        TIMESTAMPTZ subscription_date
        TIMESTAMPTZ next_pay
        enum plan "basic, premium | NN"
        TIMESTAMPTZ updated_at "NN"
        INTEGER version "NN"
    }

    BookMetadata {
        VARCHAR(20) book_isbn PK,FK
        TEXT description
        DATE publication_date
        INTEGER pages "CHECK > 0"
        enum language "uk, en, zh | NN"
    }

    User {
        UUID id PK
        VARCHAR(50) nickname UK "NN"
        VARCHAR(255) email UK "NN"
        VARCHAR(255) pass_hash "NN"
        enum role "user, mod, admin | NN"
        TIMESTAMPTZ created_at "NN"
        TIMESTAMPTZ updated_at "NN"
        TIMESTAMPTZ deleted_at "NULL = active"
    }

    Book {
        VARCHAR(20) isbn PK
        VARCHAR(255) title UK "NN"
        enum status "draft, published, archived | NN"
        enum subscription_level "guest, basic, premium | NN"
        TIMESTAMPTZ created_at "NN"
        TIMESTAMPTZ updated_at "NN"
        TIMESTAMPTZ deleted_at "NULL = active"
        INTEGER version "NN"
    }

    OnUserSubscription {
        UUID subscription_id PK
        UUID subscriber_id FK "NN, UQ(subscriber, subscribed_on)"
        UUID subscribed_on_id FK "NN, UQ(subscriber, subscribed_on)"
        TIMESTAMPTZ subscription_date "NN"
        enum notification_settings "all, recommend, nothing | NN"
    }

    Rate {
        UUID id PK
        UUID user_id FK "NN"
        VARCHAR(20) book_isbn FK "NN"
        TEXT text
        INTEGER rating "CHECK 1..5"
        enum type "comment, review | NN"
        enum status "draft, pending, approved, rejected | NN"
        TIMESTAMPTZ created_at "NN"
        TIMESTAMPTZ updated_at "NN"
        TIMESTAMPTZ deleted_at "NULL = active"
        INTEGER version "NN"
    }

    BookAuthor {
        UUID id PK
        UUID user_id FK "NN, UQ(user, book)"
        VARCHAR(20) book_isbn FK "NN, UQ(user, book)"
    }

    Shelf {
        UUID id PK
        UUID user_id FK "NULL = auto, UQ(user, title)"
        VARCHAR(150) title "NN, UQ(user, title)"
        TEXT description
        TIMESTAMPTZ created_at "NN"
        TIMESTAMPTZ updated_at "NN"
    }

    BookOnShelf {
        UUID id PK
        VARCHAR(20) book_isbn FK "NN, UQ(book, shelf)"
        UUID shelf_id FK "NN, UQ(book, shelf)"
        TIMESTAMPTZ added_at "NN"
    }

    BookGenre {
        UUID id PK
        VARCHAR(20) book_isbn FK "NN, UQ(book, genre)"
        UUID genre_id FK "NN, UQ(book, genre)"
    }

    OnGenreSubscription {
        UUID subscription_id PK
        UUID subscriber_id FK "NN, UQ(subscriber, genre)"
        UUID genre_id FK "NN, UQ(subscriber, genre)"
        TIMESTAMPTZ subscription_date "NN"
        enum notification_settings "all, recommend, nothing | NN"
    }

    Genre {
        UUID id PK
        UUID parent_genre_id FK "NULL = root, UQ(parent, title)"
        VARCHAR(100) title "NN, UQ(parent, title)"
        TEXT description
    }

    UserProfile ||--|| User : "profile"
    UserSubscription ||--|| User : "subscription"
    BookMetadata ||--|| Book : "metadata"

    User ||--o{ OnUserSubscription : "subscribes"
    User ||--o{ OnUserSubscription : "subscribed to"
    User ||--o{ Rate : "writes"
    User ||--o{ BookAuthor : "authors"
    User |o--o{ Shelf : "owns"
    User ||--o{ OnGenreSubscription : "subscribes"

    Book ||--o{ Rate : "receives"
    Book ||--|{ BookAuthor : "written by"
    Book ||--o{ BookOnShelf : "placed on"
    Book ||--|{ BookGenre : "tagged with"

    Shelf ||--o{ BookOnShelf : "contains"
    Genre ||--o{ BookGenre : "categorizes"
    Genre ||--o{ OnGenreSubscription : "has subscribers"
    Genre |o--o{ Genre : "parent of"
```

---

## Типи ENUM

| Тип | Дозволені значення | Призначення |
|---|---|---|
| `user_role` | `'user'`, `'mod'`, `'admin'` | Роль користувача в системі |
| `subscription_plan` | `'basic'`, `'premium'` | Тарифний план підписки користувача |
| `book_status` | `'draft'`, `'published'`, `'archived'` | Стан життєвого циклу книги в каталозі |
| `subscription_level` | `'guest'`, `'basic'`, `'premium'` | Мінімальний рівень доступу для читання книги |
| `book_language` | `'uk'`, `'en'`, `'zh'` | Мова книги (українська, англійська, мандаринська) |
| `notification_setting` | `'all'`, `'recommend'`, `'nothing'` | Налаштування сповіщень для підписок |
| `rate_type` | `'comment'`, `'review'` | Тип відгуку: короткий коментар чи повноцінна рецензія |
| `rate_status` | `'draft'`, `'pending'`, `'approved'`, `'rejected'` | Стан модерації відгуку |

---

## Опис таблиць

### 1. Таблиця: `users`

Призначення: зберігає облікові записи користувачів та дані для автентифікації.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `id` | `UUID` | `PRIMARY KEY`, `DEFAULT gen_random_uuid()` | Унікальний ідентифікатор користувача |
| `nickname` | `VARCHAR(50)` | `NOT NULL`, `UNIQUE`, `CHECK (LENGTH(TRIM(nickname)) >= 3)` | Публічний нікнейм |
| `email` | `VARCHAR(255)` | `NOT NULL`, `UNIQUE`, `CHECK (POSITION('@' IN email) > 1)` | Електронна пошта |
| `pass_hash` | `VARCHAR(255)` | `NOT NULL` | Хеш пароля |
| `role` | `user_role` | `NOT NULL`, `DEFAULT 'user'` | Роль користувача |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Дата й час реєстрації |
| `updated_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час останньої зміни |
| `deleted_at` | `TIMESTAMPTZ` | `NULL` | Мітка м'якого видалення облікового запису |

Індекси:
- `idx_users_active_created` на `(created_at DESC) WHERE deleted_at IS NULL` — вибірка активних користувачів та аналітика реєстрацій.

Зв'язки:
- `1..1` з `user_profile` та `user_subscription`.
- `0..1` до `0..N` з `shelf`.
- `1..1` до `0..N` з `rate`, `book_author`, `on_genre_subscription` і двічі з `on_user_subscription` (`subscriber_id`, `subscribed_on_id`).

---

### 2. Таблиця: `user_profile`

Призначення: зберігає публічні та контактні відомості користувача, відділені від облікових даних.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `user_id` | `UUID` | `PRIMARY KEY`, `FK → users(id) ON DELETE CASCADE` | Власник профілю |
| `avatar_image_url` | `TEXT` | `NULL` | Посилання на аватар |
| `profile_description` | `TEXT` | `NULL` | Опис профілю / біографія автора |
| `name` | `VARCHAR(100)` | `NULL` | Ім'я |
| `surname` | `VARCHAR(100)` | `NULL` | Прізвище |
| `phone` | `VARCHAR(20)` | `UNIQUE`, `NULL` | Контактний номер телефону |
| `updated_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час останнього оновлення профілю |

Індекси: неявні PK (`user_id`) та UNIQUE (`phone`).

Зв'язки:
- `1..1` з `users`.

---

### 3. Таблиця: `user_subscription`

Призначення: зберігає поточний тарифний план користувача та стан оплатного періоду.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `user_id` | `UUID` | `PRIMARY KEY`, `FK → users(id) ON DELETE CASCADE` | Власник підписки |
| `subscription_date` | `TIMESTAMPTZ` | `NULL` | Початок поточного періоду підписки |
| `next_pay` | `TIMESTAMPTZ` | `NULL` | Дата наступного списання |
| `plan` | `subscription_plan` | `NOT NULL`, `DEFAULT 'basic'` | Поточний тариф |
| `updated_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час останньої зміни тарифу |
| `version` | `INTEGER` | `NOT NULL`, `DEFAULT 1`, `CHECK (version >= 1)` | Лічильник версії для оптимістичного блокування |

Обмеження таблиці:
- `chk_user_subscription_dates`: `next_pay >= subscription_date OR next_pay IS NULL`
- `chk_user_subscription_premium_dates`: `plan = 'basic' OR (subscription_date IS NOT NULL AND next_pay IS NOT NULL)`

Індекси: неявний PK (`user_id`).

Зв'язки:
- `1..1` з `users`.

---

### 4. Таблиця: `book`

Призначення: основна сутність книги, її статус у каталозі та рівень доступу.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `isbn` | `VARCHAR(20)` | `PRIMARY KEY`, `CHECK (LENGTH(TRIM(isbn)) BETWEEN 10 AND 20)` | Міжнародний номер книги |
| `title` | `VARCHAR(255)` | `NOT NULL`, `UNIQUE` | Унікальна назва книги |
| `status` | `book_status` | `NOT NULL`, `DEFAULT 'draft'` | Статус публікації (`draft` / `published` / `archived`) |
| `subscription_level` | `subscription_level` | `NOT NULL`, `DEFAULT 'guest'` | Потрібний рівень доступу |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час створення запису |
| `updated_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час останньої зміни |
| `deleted_at` | `TIMESTAMPTZ` | `NULL` | Мітка м'якого видалення книги |
| `version` | `INTEGER` | `NOT NULL`, `DEFAULT 1`, `CHECK (version >= 1)` | Версія запису для оптимістичного блокування |

Індекси:
- `idx_book_catalog_filter` на `(status, subscription_level, created_at DESC) WHERE deleted_at IS NULL` — фільтрація й сортування активного каталогу.
- `idx_book_title_trgm` (`GIN` з `gin_trgm_ops`) на `title WHERE deleted_at IS NULL` — швидкий пошук підрядка (`ILIKE '%...%'`).

Зв'язки:
- `1..1` з `book_metadata`.
- `1..1` до `1..N` з `book_author` та `book_genre` (інваріант мінімум 1 автор і 1 жанр контролюється транзакційним сервісом).
- `1..1` до `0..N` з `rate` та `book_on_shelf`.

---

### 5. Таблиця: `book_metadata`

Призначення: розширені описові характеристики книги, винесені в окрему таблицю 1..1.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `book_isbn` | `VARCHAR(20)` | `PRIMARY KEY`, `FK → book(isbn) ON DELETE CASCADE` | Посилання на книгу |
| `description` | `TEXT` | `NULL` | Анотація / опис |
| `publication_date` | `DATE` | `NULL` | Дата публікації (`NULL` для неопублікованих чернеток) |
| `pages` | `INTEGER` | `NULL`, `CHECK (pages > 0)` | Кількість сторінок |
| `language` | `book_language` | `NOT NULL`, `DEFAULT 'uk'` | Мова тексту |

Індекси:
- `idx_book_metadata_lang_pages` на `(language, pages, publication_date)` — багатопараметрична фільтрація каталогу.

Зв'язки:
- `1..1` з `book`.

---

### 6. Таблиця: `genre`

Призначення: ієрархічний довідник жанрів і піджанрів (модель Adjacency List).

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `id` | `UUID` | `PRIMARY KEY`, `DEFAULT gen_random_uuid()` | Ідентифікатор жанру |
| `parent_genre_id` | `UUID` | `NULL`, `FK → genre(id) ON DELETE SET NULL` | Батьківський жанр (`NULL` для кореневого) |
| `title` | `VARCHAR(100)` | `NOT NULL` | Назва жанру |
| `description` | `TEXT` | `NULL` | Опис жанру |

Обмеження таблиці:
- `chk_genre_not_self_parent`: `parent_genre_id IS NULL OR parent_genre_id <> id`

Індекси:
- `idx_genre_parent_id` на `(parent_genre_id)` — обхід дерева жанрів і рекурсивні CTE.
- `uq_genre_root_title` (`UNIQUE`) на `(LOWER(title)) WHERE parent_genre_id IS NULL` — заборона дублів кореневих жанрів.
- `uq_genre_child_title` (`UNIQUE`) на `(parent_genre_id, LOWER(title)) WHERE parent_genre_id IS NOT NULL` — заборона дублів піджанрів у межах одного батька.

Зв'язки:
- Самозв'язок `0..1` до `0..N` з `genre`.
- `1..1` до `0..N` з `book_genre` та `on_genre_subscription`.

---

### 7. Таблиця: `shelf`

Призначення: користувацькі або системні добірки (полиці) книг.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `id` | `UUID` | `PRIMARY KEY`, `DEFAULT gen_random_uuid()` | Ідентифікатор полиці |
| `user_id` | `UUID` | `NULL`, `FK → users(id) ON DELETE CASCADE` | Власник (`NULL` для системних полиць) |
| `title` | `VARCHAR(150)` | `NOT NULL` | Назва полиці |
| `description` | `TEXT` | `NULL` | Опис добірки |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час створення |
| `updated_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час оновлення |

Індекси:
- `idx_shelf_user_id` на `(user_id)` — завантаження полиць користувача.
- `uq_shelf_user_title` (`UNIQUE`) на `(user_id, LOWER(title)) WHERE user_id IS NOT NULL` — унікальність назв полиць у користувача.
- `uq_shelf_system_title` (`UNIQUE`) на `(LOWER(title)) WHERE user_id IS NULL` — унікальність системних полиць.

Зв'язки:
- `0..1` з `users`.
- `1..1` до `0..N` з `book_on_shelf` (жорстке видалення полиці каскадно прибирає записи з `book_on_shelf`, самі книги лишаються).

---

### 8. Таблиця: `rate`

Призначення: коментарі й рецензії користувачів на книги з підтримкою модерації.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `id` | `UUID` | `PRIMARY KEY`, `DEFAULT gen_random_uuid()` | Ідентифікатор відгуку |
| `user_id` | `UUID` | `NOT NULL`, `FK → users(id) ON DELETE CASCADE` | Автор відгуку |
| `book_isbn` | `VARCHAR(20)` | `NOT NULL`, `FK → book(isbn) ON DELETE CASCADE` | Книга |
| `text` | `TEXT` | `NULL` | Текст коментаря або рецензії |
| `rating` | `INTEGER` | `NULL`, `CHECK (rating BETWEEN 1 AND 5)` | Оцінка від 1 до 5 |
| `type` | `rate_type` | `NOT NULL` | `'comment'` або `'review'` |
| `status` | `rate_status` | `NOT NULL`, `DEFAULT 'pending'` | Статус модерації |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час створення |
| `updated_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час оновлення / модерації |
| `deleted_at` | `TIMESTAMPTZ` | `NULL` | Мітка м'якого видалення |
| `version` | `INTEGER` | `NOT NULL`, `DEFAULT 1`, `CHECK (version >= 1)` | Версія запису для оптимістичного блокування |

Обмеження таблиці:
- `chk_rate_content_by_type`: `(type = 'comment' AND (text IS NOT NULL OR rating IS NOT NULL)) OR (type = 'review' AND text IS NOT NULL AND rating IS NOT NULL)`

Індекси:
- `idx_rate_book_status_created` на `(book_isbn, status, created_at DESC) WHERE deleted_at IS NULL` — стрічка відгуків книги та черга модерації.
- `idx_rate_user_created` на `(user_id, created_at DESC) WHERE deleted_at IS NULL` — історія відгуків користувача.
- `uq_rate_active_review` на `(user_id, book_isbn) WHERE type = 'review' AND deleted_at IS NULL` — максимум одна активна рецензія на книгу від одного користувача

Зв'язки:
- `N..1` до `users` та `book`.

---

### 9. Таблиця: `book_author`

Призначення: асоціативна таблиця `M:N` між книгами та авторами (підтримка співавторства).

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `id` | `UUID` | `PRIMARY KEY`, `DEFAULT gen_random_uuid()` | Сурогатний ключ |
| `user_id` | `UUID` | `NOT NULL`, `FK → users(id) ON DELETE CASCADE` | Автор |
| `book_isbn` | `VARCHAR(20)` | `NOT NULL`, `FK → book(isbn) ON DELETE CASCADE` | Книга |

Обмеження таблиці: `uq_book_author UNIQUE (user_id, book_isbn)`.

Індекси:
- `idx_book_author_book_isbn` на `(book_isbn)` — зворотний пошук усіх авторів книги (оскільки `uq_book_author` починається з `user_id`).

---

### 10. Таблиця: `book_on_shelf`

Призначення: асоціативна таблиця `M:N` між книгами та полицями.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `id` | `UUID` | `PRIMARY KEY`, `DEFAULT gen_random_uuid()` | Сурогатний ключ |
| `book_isbn` | `VARCHAR(20)` | `NOT NULL`, `FK → book(isbn) ON DELETE CASCADE` | Книга |
| `shelf_id` | `UUID` | `NOT NULL`, `FK → shelf(id) ON DELETE CASCADE` | Полиця |
| `added_at` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Коли книгу додано на полицю |

Обмеження таблиці: `uq_book_on_shelf UNIQUE (book_isbn, shelf_id)`.

Індекси:
- `idx_book_on_shelf_shelf_id` на `(shelf_id)` — зворотна вибірка книг на полиці.

---

### 11. Таблиця: `book_genre`

Призначення: асоціативна таблиця `M:N` між книгами та жанрами.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `id` | `UUID` | `PRIMARY KEY`, `DEFAULT gen_random_uuid()` | Сурогатний ключ |
| `book_isbn` | `VARCHAR(20)` | `NOT NULL`, `FK → book(isbn) ON DELETE CASCADE` | Книга |
| `genre_id` | `UUID` | `NOT NULL`, `FK → genre(id) ON DELETE CASCADE` | Жанр |

Обмеження таблиці: `uq_book_genre UNIQUE (book_isbn, genre_id)`.

Індекси:
- `idx_book_genre_genre_id` на `(genre_id)` — зворотна вибірка книг конкретного жанру.

---

### 12. Таблиця: `on_user_subscription`

Призначення: підписки користувачів на інших користувачів (авторів).

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `subscription_id` | `UUID` | `PRIMARY KEY`, `DEFAULT gen_random_uuid()` | Сурогатний ключ |
| `subscriber_id` | `UUID` | `NOT NULL`, `FK → users(id) ON DELETE CASCADE` | Хто підписався |
| `subscribed_on_id` | `UUID` | `NOT NULL`, `FK → users(id) ON DELETE CASCADE` | На кого підписалися |
| `subscription_date` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час оформлення підписки |
| `notification_settings` | `notification_setting` | `NOT NULL`, `DEFAULT 'all'` | Режим сповіщень |

Обмеження таблиці:
- `uq_user_subscription UNIQUE (subscriber_id, subscribed_on_id)`
- `chk_no_self_subscription CHECK (subscriber_id <> subscribed_on_id)`

Індекси:
- `idx_on_user_subscription_target` на `(subscribed_on_id)` — підрахунок і список підписників автора.

---

### 13. Таблиця: `on_genre_subscription`

Призначення: підписки користувачів на жанри.

| Стовпець | Тип | Обмеження | Опис |
|---|---|---|---|
| `subscription_id` | `UUID` | `PRIMARY KEY`, `DEFAULT gen_random_uuid()` | Сурогатний ключ |
| `subscriber_id` | `UUID` | `NOT NULL`, `FK → users(id) ON DELETE CASCADE` | Хто підписався |
| `genre_id` | `UUID` | `NOT NULL`, `FK → genre(id) ON DELETE CASCADE` | Жанр |
| `subscription_date` | `TIMESTAMPTZ` | `NOT NULL`, `DEFAULT NOW()` | Час оформлення підписки |
| `notification_settings` | `notification_setting` | `NOT NULL`, `DEFAULT 'all'` | Режим сповіщень |

Обмеження таблиці: `uq_genre_subscription UNIQUE (subscriber_id, genre_id)`.

Індекси:
- `idx_on_genre_subscription_genre` на `(genre_id)` — підрахунок і список підписників жанру.

---

## Рішення щодо дизайну

### 1. Чому обрано таку структуру
- **Вертикальна декомпозиція `1..1` (`users` / `user_profile` / `user_subscription` і `book` / `book_metadata`):** важкі текстові поля (`description`, `profile_description`, `avatar_image_url`) та часто змінювані дані підписки відділені від основних таблиць автентифікації й каталогу. Це зменшує обсяг читань при лістингах і спрощує розділення прав доступу.
- **Природний ключ `isbn` для `book`:** ISBN однозначно ідентифікує видання в домені книг, не потребує зайвої генерації UUID і дозволяє читабельні зовнішні ключі в асоціативних таблицях.
- **Модель ієрархії Adjacency List для `genre`:** проста у підтримці (один FK `parent_genre_id`), а для вибірки всього піддерева жанрів у PostgreSQL ефективно працюють рекурсивні CTE.

### 2. Досягнутий рівень нормалізації (1НФ → BCNF)
- **1НФ:** усі значення атомарні (зв'язки «багато авторів / жанрів» винесені в окремі асоціативні таблиці), у кожної таблиці є первинний ключ.
- **2НФ:** у таблицях зі складеними потенційними ключами (`on_user_subscription`, `on_genre_subscription`) атрибути `subscription_date` і `notification_settings` залежать від повної пари ID; інші асоціативні таблиці не мають неключових атрибутів (крім `added_at` у `book_on_shelf`, який також залежить від повної пари `(book_isbn, shelf_id)`).
- **3НФ і BCNF:** усі нетривіальні функціональні залежності мають детермінантом суперключ (потенційний ключ): PK або унікальний ключ (`nickname`, `email`, `phone`, `title`). Службові поля `created_at`, `updated_at`, `deleted_at` і `version` залежать виключно від первинного ключа й не створюють транзитивних залежностей.

### 3. Прийняті компроміси
- **Сурогатний PK (`id` / `subscription_id`) у зв'язувальних таблицях + `UNIQUE` на пару:** займає трохи більше місця й потребує додаткового індексу, натомість дає стабільний ідентифікатор для API та зручну роботу в EF Core.
- **Унікальність `book.title`:** у реальному видавничому світі інколи існують різні книги з однаковою назвою; у межах цієї навчальної моделі унікальність залишено як бізнес-обмеження каталогу (потенційний ключ).
- **Розділення `status = 'archived'` та `deleted_at` у `book`:** `archived` означає, що книга залишається доступною в архіві, але знята з активної вітрини; `deleted_at IS NOT NULL` — м'яке видалення, повністю приховане від стандартних запитів.
- **Явний `version` замість системного `xmin`:** на відміну від внутрішнього стовпця PostgreSQL `xmin`, явний `version` (`INTEGER`) видно у схемі, SQL-міграціях, JSON-контрактах API (`expectedVersion`) і він не залежить від специфіки `pg_dump`/відновлення.
- **Інваріант `1..N` для `book_author` і `book_genre`:** звичайні зовнішні ключі не можуть гарантувати, що батьківський запис має щонайменше один дочірній, тому ця вимога забезпечується на рівні транзакційного сервісу створення/редагування книги. Аналогічно, для збереження авторства та історії відгуків користувачі за замовчуванням видаляються м'яко (`deleted_at`), а не через `DELETE FROM users`.

### 4. Стратегія індексування
- Первинні та унікальні ключі автоматично отримують B-tree індекси в PostgreSQL — дублювати їх вручну не потрібно.
- Для складених `UNIQUE`-обмежень асоціативних таблиць створено **зворотні індекси** на другий стовпець (`book_author(book_isbn)`, `book_genre(genre_id)`, `book_on_shelf(shelf_id)`, `on_user_subscription(subscribed_on_id)`, `on_genre_subscription(genre_id)`), оскільки B-tree працює ефективно за лівим префіксом.
- Для таблиць із `deleted_at` використано **часткові індекси (`WHERE deleted_at IS NULL`)**, щоб зменшити розмір індексів і прискорити типові запити активних даних.
- Для пошуку за підрядком назви (`ILIKE '%...%'`) використано **GIN-індекс із `pg_trgm`**, бо звичайний B-tree такий пошук не прискорює.
- Усього в окремій міграції `002_add_indexes.sql` створюється **18 явних індексів** (12 B-tree, 1 GIN `pg_trgm` та 5 часткових `UNIQUE`-індексів, включно з `uq_rate_active_review`).