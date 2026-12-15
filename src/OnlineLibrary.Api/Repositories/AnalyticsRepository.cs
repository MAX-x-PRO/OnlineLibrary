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
}
