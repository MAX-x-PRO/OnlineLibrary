-- no CONCURRENTLY: DbUp runs inside a transaction

CREATE EXTENSION IF NOT EXISTS pg_trgm;

CREATE INDEX idx_users_active_created
    ON users (created_at DESC)
    WHERE deleted_at IS NULL;

CREATE INDEX idx_book_catalog_filter
    ON book (status, subscription_level, created_at DESC)
    WHERE deleted_at IS NULL;

CREATE INDEX idx_book_title_trgm
    ON book USING GIN (title gin_trgm_ops)
    WHERE deleted_at IS NULL;

CREATE INDEX idx_book_metadata_lang_pages
    ON book_metadata (language, pages, publication_date);

CREATE INDEX idx_genre_parent_id
    ON genre (parent_genre_id);

CREATE UNIQUE INDEX uq_genre_root_title
    ON genre (LOWER(title))
    WHERE parent_genre_id IS NULL;

CREATE UNIQUE INDEX uq_genre_child_title
    ON genre (parent_genre_id, LOWER(title))
    WHERE parent_genre_id IS NOT NULL;

CREATE INDEX idx_shelf_user_id
    ON shelf (user_id);

CREATE UNIQUE INDEX uq_shelf_user_title
    ON shelf (user_id, LOWER(title))
    WHERE user_id IS NOT NULL;

CREATE UNIQUE INDEX uq_shelf_system_title
    ON shelf (LOWER(title))
    WHERE user_id IS NULL;

CREATE INDEX idx_rate_book_status_created
    ON rate (book_isbn, status, created_at DESC)
    WHERE deleted_at IS NULL;

CREATE INDEX idx_rate_user_created
    ON rate (user_id, created_at DESC)
    WHERE deleted_at IS NULL;

CREATE UNIQUE INDEX uq_rate_active_review
    ON rate (user_id, book_isbn)
    WHERE type = 'review' AND deleted_at IS NULL;

CREATE INDEX idx_book_author_book_isbn
    ON book_author (book_isbn);

CREATE INDEX idx_book_on_shelf_shelf_id
    ON book_on_shelf (shelf_id);

CREATE INDEX idx_book_genre_genre_id
    ON book_genre (genre_id);

CREATE INDEX idx_on_user_subscription_target
    ON on_user_subscription (subscribed_on_id);

CREATE INDEX idx_on_genre_subscription_genre
    ON on_genre_subscription (genre_id);
