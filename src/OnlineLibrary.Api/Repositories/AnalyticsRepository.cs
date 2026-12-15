using Microsoft.EntityFrameworkCore;
using OnlineLibrary.Api.Data;

namespace OnlineLibrary.Api.Repositories;

public sealed class AnalyticsRepository(AppDbContext dbContext) : IAnalyticsRepository
{
    public async Task<IReadOnlyList<TopBookByRootGenreRow>> GetTopBooksByRootGenreAsync(
        int topN,
        int minRatings,
        CancellationToken cancellationToken = default)
    {
        // raw SQL bypasses EF global query filters
        return await dbContext.Database
            .SqlQuery<TopBookByRootGenreRow>($"""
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
                    HAVING COUNT(r.id) >= {minRatings}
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
                WHERE rb.position_in_genre <= {topN}
                ORDER BY rb.root_genre_title ASC, rb.position_in_genre ASC
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuthorAnalyticsRow>> GetAuthorAnalyticsAsync(
        int minPublishedBooks,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Database
            .SqlQuery<AuthorAnalyticsRow>($"""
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
                    HAVING COUNT(b.isbn) >= {minPublishedBooks}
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
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MonthlyDynamicsRow>> GetMonthlyDynamicsAsync(
        DateOnly startMonth,
        DateOnly endMonth,
        CancellationToken cancellationToken = default)
    {
        var startUtc = new DateTimeOffset(startMonth.Year, startMonth.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var nextAfterEnd = endMonth.AddMonths(1);
        var endExclusiveUtc = new DateTimeOffset(nextAfterEnd.Year, nextAfterEnd.Month, 1, 0, 0, 0, TimeSpan.Zero);

        return await dbContext.Database
            .SqlQuery<MonthlyDynamicsRow>($"""
                WITH months AS (
                    SELECT gs::date AS month_start
                    FROM generate_series(
                        DATE_TRUNC('month', {startUtc} AT TIME ZONE 'UTC'),
                        DATE_TRUNC('month', ({endExclusiveUtc} - INTERVAL '1 day') AT TIME ZONE 'UTC'),
                        INTERVAL '1 month'
                    ) AS gs
                ),
                initial_balances AS (
                    SELECT
                        (SELECT COUNT(*)::int FROM users AS u WHERE u.deleted_at IS NULL AND u.created_at < {startUtc}) AS users_before,
                        (SELECT COUNT(*)::int FROM book AS b WHERE b.deleted_at IS NULL AND b.created_at < {startUtc}) AS books_before
                ),
                monthly_users AS (
                    SELECT
                        DATE_TRUNC('month', u.created_at AT TIME ZONE 'UTC')::date AS month_start,
                        COUNT(u.id)::int AS new_users_count
                    FROM users AS u
                    WHERE u.deleted_at IS NULL
                      AND u.created_at >= {startUtc}
                      AND u.created_at < {endExclusiveUtc}
                    GROUP BY DATE_TRUNC('month', u.created_at AT TIME ZONE 'UTC')::date
                ),
                monthly_books AS (
                    SELECT
                        DATE_TRUNC('month', b.created_at AT TIME ZONE 'UTC')::date AS month_start,
                        COUNT(b.isbn)::int AS new_books_count
                    FROM book AS b
                    WHERE b.deleted_at IS NULL
                      AND b.created_at >= {startUtc}
                      AND b.created_at < {endExclusiveUtc}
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
                      AND r.created_at >= {startUtc}
                      AND r.created_at < {endExclusiveUtc}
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
                """)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CatalogMatrixRow>> GetCatalogMatrixAsync(
        bool includeDrafts,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Database
            .SqlQuery<CatalogMatrixRow>($"""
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
                  AND ({includeDrafts} OR b.status IN ('published', 'archived'))
                GROUP BY b.subscription_level, bm.language
                ORDER BY
                    CASE b.subscription_level
                        WHEN 'guest' THEN 1
                        WHEN 'basic' THEN 2
                        WHEN 'premium' THEN 3
                    END ASC,
                    bm.language::text ASC
                """)
            .ToListAsync(cancellationToken);
    }
}
