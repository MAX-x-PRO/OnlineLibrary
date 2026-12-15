# Складні аналітичні SQL-запити (`OnlineLibrary`)

Усі 4 аналітичні запити реалізовані в [`AnalyticsRepository.cs`](../src/OnlineLibrary.Api/Repositories/AnalyticsRepository.cs) через **строго параметризований raw SQL** (`Database.SqlQuery<T>($"...")`, без конкатенації рядків) відповідно до [`ADR-0004`](adr/0004-ef-core-and-raw-sql-analytics.md) та доступні через [`AnalyticsController.cs`](../src/OnlineLibrary.Api/Controllers/AnalyticsController.cs).

> [!IMPORTANT]
> **Загальні правила для всіх аналітичних запитів:**
> - Global Query Filters EF Core **не застосовуються** до `Database.SqlQuery<T>`, тому в кожному CTE явно прописано `deleted_at IS NULL`.
> - Рейтинги обчислюються виключно за активними схваленими оцінками (`r.status = 'approved' AND r.deleted_at IS NULL AND r.rating IS NOT NULL`) відповідно до [`ADR-0013`](adr/0013-rate-moderation-and-uniqueness.md).
> - У наведених нижче SQL-блоках інтерпольовані параметри EF Core (`{minRatings}`, `{topN}` тощо) показано у вигляді іменованих плейсхолдерів (`@minRatings`, `@topN` тощо) для зручності читання й запуску в `psql`/DBeaver; під час виконання EF Core передає їх як параметри `NpgsqlParameter` (`@p0`, `@p1`, ...).
> - Перераховувані типи PostgreSQL (`subscription_level`, `language`) явно приводяться до `::text` для коректного мапінгу у рядкові властивості DTO.
> - Усі таблиці «Приклад виводу» знято на **чистих демо-даних [`migrations/seed.sql`](../migrations/seed.sql)** (на `postgres-test:5433`).

---

### Запит 1: Топ-N книг у кожному кореневому жанрі за середнім рейтингом

- **HTTP-ендпоінт:** `GET /api/analytics/top-books-by-root-genre?topN=3&minRatings=1`
- **Валідація параметрів:** `topN` у межах `1..20` (за замовчуванням `3`), `minRatings >= 1` (за замовчуванням `1`).
- **Бізнес-питання:** Які опубліковані книги мають найвищий рейтинг усередині кожного кореневого жанру (з урахуванням усіх рівнів вкладеності піджанрів)?

#### SQL-запит
```sql
WITH RECURSIVE genre_hierarchy AS (
    SELECT
        g.id AS genre_id,
        g.id AS root_genre_id,
        g.title AS root_genre_title
    FROM genre AS g
    WHERE g.parent_genre_id IS NULL
    UNION ALL
    SELECT
        c.id AS genre_id,
        gh.root_genre_id,
        gh.root_genre_title
    FROM genre AS c
    INNER JOIN genre_hierarchy AS gh ON c.parent_genre_id = gh.genre_id
),
book_root_genres AS (
    SELECT DISTINCT
        gh.root_genre_id,
        gh.root_genre_title,
        bg.book_isbn
    FROM book_genre AS bg
    INNER JOIN genre_hierarchy AS gh ON gh.genre_id = bg.genre_id
),
ranked_books AS (
    SELECT
        brg.root_genre_id,
        brg.root_genre_title,
        b.isbn,
        b.title AS book_title,
        bm.language::text AS language,
        ROUND(AVG(r.rating)::numeric, 2) AS avg_rating,
        COUNT(r.id)::int AS ratings_count,
        DENSE_RANK() OVER (
            PARTITION BY brg.root_genre_id
            ORDER BY AVG(r.rating) DESC, COUNT(r.id) DESC
        )::int AS dense_rank_in_genre,
        ROW_NUMBER() OVER (
            PARTITION BY brg.root_genre_id
            ORDER BY AVG(r.rating) DESC, COUNT(r.id) DESC, b.title ASC, b.isbn ASC
        )::int AS position_in_genre
    FROM book_root_genres AS brg
    INNER JOIN book AS b
        ON b.isbn = brg.book_isbn
       AND b.deleted_at IS NULL
       AND b.status = 'published'
    INNER JOIN book_metadata AS bm ON bm.book_isbn = b.isbn
    INNER JOIN rate AS r
        ON r.book_isbn = b.isbn
       AND r.deleted_at IS NULL
       AND r.status = 'approved'
       AND r.rating IS NOT NULL
    GROUP BY
        brg.root_genre_id,
        brg.root_genre_title,
        b.isbn,
        b.title,
        bm.language
    HAVING COUNT(r.id) >= @minRatings
)
SELECT
    rb.root_genre_id,
    rb.root_genre_title,
    rb.isbn,
    rb.book_title,
    rb.language,
    rb.avg_rating,
    rb.ratings_count,
    rb.dense_rank_in_genre,
    rb.position_in_genre
FROM ranked_books AS rb
WHERE rb.position_in_genre <= @topN
ORDER BY rb.root_genre_title ASC, rb.position_in_genre ASC
```

#### Пояснення
- **`WITH RECURSIVE genre_hierarchy`:** обходить дерево жанрів (у демо-даних — 3 рівні вкладеності) і прив'язує кожен піджанр до його кореневого жанру.
- **`book_root_genres` (`SELECT DISTINCT`):** запобігає подвоєнню оцінок, якщо книга позначена одразу кількома піджанрами одного кореня (наприклад, *«Тіні зоряного Києва»* належить і до *«Наукової фантастики»*, і до *«Кіберпанку»*).
- **Фільтрація активних даних:** враховуються **тільки опубліковані активні книги** (`b.status = 'published' AND b.deleted_at IS NULL`) та активні схвалені оцінки (`r.status = 'approved' AND r.deleted_at IS NULL AND r.rating IS NOT NULL`). Архівні книги й чернетки виключені.
- **Ранжування та детермінований tie-breaker:** `DENSE_RANK()` показує чесне місце при однакових показниках (`Справа загубленого архіву` та `星际编年史：沉默的轨道` обидві мають ранг `1`), а `ROW_NUMBER()` із tie-breaker `b.title ASC, b.isbn ASC` гарантує стабільний відбір рівно `@topN` позицій.
- **Використані індекси:** `idx_genre_parent_id`, `idx_book_genre_genre_id`, `idx_book_catalog_filter`, `idx_rate_book_status_created`.

#### Приклад виводу (`topN=3&minRatings=1`)
| root_genre_title | isbn | book_title | language | avg_rating | ratings_count | dense_rank_in_genre | position_in_genre |
|---|---|---|---|---:|---:|---:|---:|
| Нехудожня література | `978-966-02-0006-5` | Практичний PostgreSQL для бекенду | `uk` | 5.00 | 2 | 1 | 1 |
| Нехудожня література | `978-1-4920-5635-5` | Designing Reliable Data Systems | `en` | 5.00 | 1 | 2 | 2 |
| Художня література | `978-966-01-0003-5` | Справа загубленого архіву | `uk` | 5.00 | 1 | 1 | 1 |
| Художня література | `978-7-111-60005-2` | 星际编年史：沉默的轨道 | `zh` | 5.00 | 1 | 1 | 2 |
| Художня література | `978-966-01-0001-1` | Тіні зоряного Києва | `uk` | 4.50 | 2 | 2 | 3 |

---

### Запит 2: Аналітика ефективності та сегментація авторів

- **HTTP-ендпоінт:** `GET /api/analytics/authors?minPublishedBooks=1`
- **Валідація параметрів:** `minPublishedBooks >= 0` (за замовчуванням `1`).
- **Бізнес-питання:** Які автори є найуспішнішими за аудиторією підписників, кількістю опублікованих книг та середнім рейтингом схвалених відгуків, і до якого сегмента належить кожен автор?

#### SQL-запит
```sql
WITH author_books AS (
    SELECT
        u.id AS author_id,
        u.nickname AS author_nickname,
        COUNT(b.isbn)::int AS published_books_count,
        COALESCE(SUM(bm.pages), 0)::int AS total_pages
    FROM users AS u
    LEFT JOIN book_author AS ba ON ba.user_id = u.id
    LEFT JOIN book AS b
        ON b.isbn = ba.book_isbn
       AND b.deleted_at IS NULL
       AND b.status = 'published'
    LEFT JOIN book_metadata AS bm ON bm.book_isbn = b.isbn
    WHERE u.deleted_at IS NULL
    GROUP BY u.id, u.nickname
    HAVING COUNT(b.isbn) >= @minPublishedBooks
),
author_ratings AS (
    SELECT
        ba.user_id AS author_id,
        COUNT(r.id)::int AS approved_ratings_count,
        ROUND(AVG(r.rating)::numeric, 2) AS avg_book_rating
    FROM book_author AS ba
    INNER JOIN book AS b
        ON b.isbn = ba.book_isbn
       AND b.deleted_at IS NULL
       AND b.status = 'published'
    INNER JOIN rate AS r
        ON r.book_isbn = b.isbn
       AND r.deleted_at IS NULL
       AND r.status = 'approved'
       AND r.rating IS NOT NULL
    GROUP BY ba.user_id
),
author_followers AS (
    SELECT
        ous.subscribed_on_id AS author_id,
        COUNT(ous.subscription_id)::int AS followers_count
    FROM on_user_subscription AS ous
    INNER JOIN users AS sub_u
        ON sub_u.id = ous.subscriber_id
       AND sub_u.deleted_at IS NULL
    GROUP BY ous.subscribed_on_id
)
SELECT
    ab.author_id,
    ab.author_nickname,
    ab.published_books_count,
    ab.total_pages,
    COALESCE(ar.approved_ratings_count, 0)::int AS approved_ratings_count,
    ar.avg_book_rating,
    COALESCE(af.followers_count, 0)::int AS followers_count,
    DENSE_RANK() OVER (
        ORDER BY
            COALESCE(af.followers_count, 0) DESC,
            COALESCE(ar.avg_book_rating, 0) DESC,
            ab.published_books_count DESC
    )::int AS author_rank,
    CASE
        WHEN ab.published_books_count >= 2
             AND COALESCE(af.followers_count, 0) >= 3
             AND COALESCE(ar.avg_book_rating, 0) >= 4.5
            THEN 'Топ-автор'
        WHEN ab.published_books_count >= 2
             AND (COALESCE(af.followers_count, 0) >= 2 OR COALESCE(ar.avg_book_rating, 0) >= 4.0)
            THEN 'Активний автор'
        ELSE 'Автор-початківець'
    END AS author_segment
FROM author_books AS ab
LEFT JOIN author_ratings AS ar ON ar.author_id = ab.author_id
LEFT JOIN author_followers AS af ON af.author_id = ab.author_id
ORDER BY author_rank ASC, ab.author_nickname ASC
```

#### Пояснення
- **Ізоляція агрегатів через 3 CTE (`author_books`, `author_ratings`, `author_followers`):** кожна метрика рахується окремо до фінального `LEFT JOIN`, що повністю виключає декартове розмноження рядків (fan-out) між книгами, оцінками й підписниками.
- **Обробка м'якого видалення:** `u.deleted_at IS NULL` перевіряється як для самих авторів (`author_books`), так і для підписників (`author_followers`).
- **Узгодженість статусу книг (`archived` не враховуються):** і в `author_books`, і в `author_ratings` фільтр строго однаковий — `b.status = 'published' AND b.deleted_at IS NULL`. Архівні книги (`archived`) та чернетки (`draft`) не входять ні до кількості книг, ні до сторінок, ні до середнього рейтингу автора.
- **Сегментація через `CASE` і ранжування:** `DENSE_RANK()` впорядковує авторів за підписниками, середнім рейтингом і кількістю опублікованих книг, а `CASE` розподіляє їх на `Топ-автор`, `Активний автор` та `Автор-початківець`.
- **Використані індекси:** `uq_book_author`, `idx_on_user_subscription_target`, `idx_rate_book_status_created`.

#### Приклад виводу (`minPublishedBooks=1`)
| author_nickname | published_books_count | total_pages | approved_ratings_count | avg_book_rating | followers_count | author_rank | author_segment |
|---|---:|---:|---:|---:|---:|---:|---|
| `taras_koval` | 3 | 1098 | 5 | 4.60 | 4 | 1 | Топ-автор |
| `chen_wei` | 4 | 1728 | 5 | 4.80 | 2 | 2 | Активний автор |
| `iryna_melnyk` | 3 | 1064 | 4 | 4.50 | 2 | 3 | Активний автор |

---

### Запит 3: Помісячна динаміка активності платформи

- **HTTP-ендпоінт:** `GET /api/analytics/monthly-dynamics?fromMonth=2026-07-01&toMonth=2026-12-01`
- **Валідація параметрів:** обидві дати нормалізуються до 1-го числа місяця; `fromMonth <= toMonth`; максимальна тривалість діапазону — **60 місяців**. За замовчуванням повертаються останні 6 місяців відносно поточного UTC-місяця.
- **Бізнес-питання:** Як змінюються щомісячні реєстрації користувачів, кількість нових книг, схвалених відгуків і загальна активність платформи відносно попереднього місяця?

#### SQL-запит
```sql
WITH months AS (
    SELECT gs::date AS month_start
    FROM generate_series(
        DATE_TRUNC('month', @startUtc AT TIME ZONE 'UTC'),
        DATE_TRUNC('month', (@endExclusiveUtc - INTERVAL '1 day') AT TIME ZONE 'UTC'),
        INTERVAL '1 month'
    ) AS gs
),
initial_balances AS (
    SELECT
        (SELECT COUNT(*)::int FROM users AS u WHERE u.deleted_at IS NULL AND u.created_at < @startUtc) AS users_before,
        (SELECT COUNT(*)::int FROM book AS b WHERE b.deleted_at IS NULL AND b.created_at < @startUtc) AS books_before
),
monthly_users AS (
    SELECT
        DATE_TRUNC('month', u.created_at AT TIME ZONE 'UTC')::date AS month_start,
        COUNT(u.id)::int AS new_users_count
    FROM users AS u
    WHERE u.deleted_at IS NULL
      AND u.created_at >= @startUtc
      AND u.created_at < @endExclusiveUtc
    GROUP BY DATE_TRUNC('month', u.created_at AT TIME ZONE 'UTC')::date
),
monthly_books AS (
    SELECT
        DATE_TRUNC('month', b.created_at AT TIME ZONE 'UTC')::date AS month_start,
        COUNT(b.isbn)::int AS new_books_count
    FROM book AS b
    WHERE b.deleted_at IS NULL
      AND b.created_at >= @startUtc
      AND b.created_at < @endExclusiveUtc
    GROUP BY DATE_TRUNC('month', b.created_at AT TIME ZONE 'UTC')::date
),
monthly_rates AS (
    SELECT
        DATE_TRUNC('month', r.created_at AT TIME ZONE 'UTC')::date AS month_start,
        COUNT(r.id)::int AS new_approved_rates_count,
        ROUND(AVG(r.rating) FILTER (WHERE r.rating IS NOT NULL)::numeric, 2) AS monthly_avg_rating
    FROM rate AS r
    INNER JOIN book AS b
        ON b.isbn = r.book_isbn
       AND b.deleted_at IS NULL
    WHERE r.deleted_at IS NULL
      AND r.status = 'approved'
      AND r.created_at >= @startUtc
      AND r.created_at < @endExclusiveUtc
    GROUP BY DATE_TRUNC('month', r.created_at AT TIME ZONE 'UTC')::date
),
monthly_combined AS (
    SELECT
        m.month_start,
        COALESCE(mu.new_users_count, 0)::int AS new_users_count,
        COALESCE(mb.new_books_count, 0)::int AS new_books_count,
        COALESCE(mr.new_approved_rates_count, 0)::int AS new_approved_rates_count,
        mr.monthly_avg_rating,
        (COALESCE(mu.new_users_count, 0) + COALESCE(mb.new_books_count, 0) + COALESCE(mr.new_approved_rates_count, 0))::int AS total_monthly_activity,
        ib.users_before,
        ib.books_before
    FROM months AS m
    CROSS JOIN initial_balances AS ib
    LEFT JOIN monthly_users AS mu ON mu.month_start = m.month_start
    LEFT JOIN monthly_books AS mb ON mb.month_start = m.month_start
    LEFT JOIN monthly_rates AS mr ON mr.month_start = m.month_start
)
SELECT
    TO_CHAR(mc.month_start, 'YYYY-MM') AS month,
    mc.new_users_count,
    mc.new_books_count,
    mc.new_approved_rates_count,
    mc.monthly_avg_rating,
    mc.total_monthly_activity,
    LAG(mc.total_monthly_activity) OVER (ORDER BY mc.month_start)::int AS previous_month_activity,
    (mc.total_monthly_activity - LAG(mc.total_monthly_activity) OVER (ORDER BY mc.month_start))::int AS activity_delta,
    (mc.users_before + SUM(mc.new_users_count) OVER (ORDER BY mc.month_start ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW))::int AS cumulative_users,
    (mc.books_before + SUM(mc.new_books_count) OVER (ORDER BY mc.month_start ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW))::int AS cumulative_books
FROM monthly_combined AS mc
ORDER BY mc.month_start ASC
```

#### Пояснення
- **Узгоджена часова зона UTC:** і `generate_series`, і всі `DATE_TRUNC('month', ... AT TIME ZONE 'UTC')` працюють строго в UTC, тому результат не залежить від налаштувань `TimeZone` сервера PostgreSQL.
- **Неперервний ряд і `LAG()`:** CTE `months` формує кожен місяць діапазону (навіть без подій). Для першого місяця вибірки поля `previous_month_activity` та `activity_delta` повертаються як **`NULL`** (`int?` у C#), бо попереднього місяця у вікні немає.
- **Чесна семантика `cumulative_users` і `cumulative_books`:** CTE `initial_balances` підраховує фактичний історичний залишок активних користувачів і книг **до `fromMonth`**, тому накопичувальні суми завжди відображають **повний розмір активної бази на кінець відповідного місяця** (наприклад, для зрізу `2026-10..2026-12` значення `cumulative_users` у `2026-10` одразу дорівнює `6`, а не `1`).
- **`new_approved_rates_count` vs `monthly_avg_rating`:** лічильник включає всі активні схвалені відгуки (включно з коментарями без оцінки), тоді як середня оцінка місяця обчислюється через `FILTER (WHERE r.rating IS NOT NULL)`. У грудні 2026 є лише коментар без оцінки, тому `monthly_avg_rating` дорівнює `NULL`.
- **Використані індекси:** `idx_users_active_created`, `idx_book_catalog_filter`, `idx_rate_book_status_created`.

#### Приклад виводу (`fromMonth=2026-07-01&toMonth=2026-12-01`)
| month | new_users_count | new_books_count | new_approved_rates_count | monthly_avg_rating | total_monthly_activity | previous_month_activity | activity_delta | cumulative_users | cumulative_books |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `2026-07` | 2 | 2 | 1 | 5.00 | 5 | `NULL` | `NULL` | 2 | 2 |
| `2026-08` | 2 | 2 | 3 | 4.00 | 7 | 5 | 2 | 4 | 4 |
| `2026-09` | 1 | 1 | 3 | 5.00 | 5 | 7 | -2 | 5 | 5 |
| `2026-10` | 1 | 2 | 2 | 4.50 | 5 | 5 | 0 | 6 | 7 |
| `2026-11` | 1 | 1 | 2 | 5.00 | 4 | 5 | -1 | 7 | 8 |
| `2026-12` | 1 | 2 | 1 | `NULL` | 4 | 4 | 0 | 8 | 10 |

---

### Запит 4: Матриця метрик каталогу за `subscription_level` і мовою книги

- **HTTP-ендпоінт:** `GET /api/analytics/catalog-matrix?includeDrafts=false`
- **Бізнес-питання:** Як розподілений фонд бібліотеки за рівнями доступу (`guest` / `basic` / `premium`) та мовами (`uk` / `en` / `zh`), який середній обсяг книг, скільки разів їх додавали на полиці та які середні оцінки в кожному сегменті?

#### SQL-запит
```sql
WITH book_shelf_stats AS (
    SELECT
        bos.book_isbn,
        COUNT(bos.id)::int AS shelf_additions
    FROM book_on_shelf AS bos
    INNER JOIN shelf AS s ON s.id = bos.shelf_id
    LEFT JOIN users AS u ON u.id = s.user_id
    WHERE s.user_id IS NULL OR u.deleted_at IS NULL
    GROUP BY bos.book_isbn
),
book_rating_stats AS (
    SELECT
        r.book_isbn,
        COUNT(r.id)::int AS ratings_count,
        SUM(r.rating)::int AS ratings_sum
    FROM rate AS r
    WHERE r.deleted_at IS NULL
      AND r.status = 'approved'
      AND r.rating IS NOT NULL
    GROUP BY r.book_isbn
)
SELECT
    b.subscription_level::text AS subscription_level,
    bm.language::text AS language,
    COUNT(b.isbn)::int AS books_count,
    ROUND(AVG(bm.pages)::numeric, 1) AS avg_pages,
    MIN(bm.pages)::int AS min_pages,
    MAX(bm.pages)::int AS max_pages,
    COALESCE(SUM(bss.shelf_additions), 0)::int AS shelf_additions_count,
    COALESCE(SUM(brs.ratings_count), 0)::int AS approved_ratings_count,
    ROUND(
        SUM(brs.ratings_sum)::numeric / NULLIF(SUM(brs.ratings_count), 0),
        2
    ) AS avg_rating,
    COALESCE(
        ROUND(
            COUNT(b.isbn) * 100.0 / NULLIF(SUM(COUNT(b.isbn)) OVER (), 0),
            2
        ),
        0
    ) AS catalog_share_percent
FROM book AS b
INNER JOIN book_metadata AS bm ON bm.book_isbn = b.isbn
LEFT JOIN book_shelf_stats AS bss ON bss.book_isbn = b.isbn
LEFT JOIN book_rating_stats AS brs ON brs.book_isbn = b.isbn
WHERE b.deleted_at IS NULL
  AND (@includeDrafts OR b.status IN ('published', 'archived'))
GROUP BY b.subscription_level, bm.language
ORDER BY
    CASE b.subscription_level
        WHEN 'guest' THEN 1
        WHEN 'basic' THEN 2
        WHEN 'premium' THEN 3
    END ASC,
    bm.language::text ASC
```

#### Пояснення
- **Поведінка при `includeDrafts = false`:** до вибірки включаються **обидва видані статуси — `'published'` та `'archived'`** (`b.status IN ('published', 'archived') AND b.deleted_at IS NULL`), щоб відображати весь реальний фонд каталогу без неопублікованих чернеток `'draft'`. При `includeDrafts = true` додаються також чернетки.
- **Спосіб обчислення `avg_rating`:** це **зважене середнє за всіма окремими схваленими оцінками сегмента** (`SUM(brs.ratings_sum) / NULLIF(SUM(brs.ratings_count), 0)`), а не середнє від середніх по книгах. Наприклад, у сегменті `guest / uk` є оцінки `5` і `4` (книга 1) та `4` (книга 2), тож `(5 + 4 + 4) / 3 = 4.33`.
- **Безпечна арифметика:** `COALESCE(..., 0)` після `LEFT JOIN` гарантує `0` замість `NULL` для лічильників, а `NULLIF(..., 0)` та множення на `100.0` захищають від ділення на нуль і цілочисельного ділення у `catalog_share_percent`.
- **Полиці видалених користувачів:** у `book_shelf_stats` враховуються лише системні полиці (`s.user_id IS NULL`) та полиці активних користувачів (`u.deleted_at IS NULL`).
- **Використані індекси:** `idx_book_catalog_filter`, `idx_book_metadata_lang_pages`, `idx_rate_book_status_created`.

#### Приклад виводу (`includeDrafts=false`)
| subscription_level | language | books_count | avg_pages | min_pages | max_pages | shelf_additions_count | approved_ratings_count | avg_rating | catalog_share_percent |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `guest` | `uk` | 2 | 280.0 | 240 | 320 | 2 | 3 | 4.33 | 25.00 |
| `basic` | `uk` | 3 | 355.3 | 288 | 410 | 4 | 4 | 4.75 | 37.50 |
| `premium` | `en` | 2 | 484.0 | 456 | 512 | 3 | 2 | 4.50 | 25.00 |
| `premium` | `zh` | 1 | 392.0 | 392 | 392 | 1 | 1 | 5.00 | 12.50 |
