CREATE TYPE user_role AS ENUM ('user', 'mod', 'admin');
CREATE TYPE subscription_plan AS ENUM ('basic', 'premium');
CREATE TYPE book_status AS ENUM ('draft', 'published', 'archived');
CREATE TYPE subscription_level AS ENUM ('guest', 'basic', 'premium');
CREATE TYPE book_language AS ENUM ('uk', 'en', 'zh');
CREATE TYPE notification_setting AS ENUM ('all', 'recommend', 'nothing');
CREATE TYPE rate_type AS ENUM ('comment', 'review');
CREATE TYPE rate_status AS ENUM ('draft', 'pending', 'approved', 'rejected');

CREATE TABLE users (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nickname VARCHAR(50) NOT NULL,
    email VARCHAR(255) NOT NULL,
    pass_hash VARCHAR(255) NOT NULL,
    role user_role NOT NULL DEFAULT 'user',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    deleted_at TIMESTAMPTZ NULL,
    CONSTRAINT uq_users_nickname UNIQUE (nickname),
    CONSTRAINT uq_users_email UNIQUE (email),
    CONSTRAINT chk_users_nickname_length CHECK (LENGTH(TRIM(nickname)) >= 3),
    CONSTRAINT chk_users_email_format CHECK (POSITION('@' IN email) > 1)
);

CREATE TABLE user_profile (
    user_id UUID PRIMARY KEY REFERENCES users(id) ON DELETE CASCADE,
    avatar_image_url TEXT NULL,
    profile_description TEXT NULL,
    name VARCHAR(100) NULL,
    surname VARCHAR(100) NULL,
    phone VARCHAR(20) NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_user_profile_phone UNIQUE (phone)
);

CREATE TABLE user_subscription (
    user_id UUID PRIMARY KEY REFERENCES users(id) ON DELETE CASCADE,
    subscription_date TIMESTAMPTZ NULL,
    next_pay TIMESTAMPTZ NULL,
    plan subscription_plan NOT NULL DEFAULT 'basic',
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    version INTEGER NOT NULL DEFAULT 1,
    CONSTRAINT chk_user_subscription_version CHECK (version >= 1),
    CONSTRAINT chk_user_subscription_dates CHECK (next_pay >= subscription_date OR next_pay IS NULL),
    CONSTRAINT chk_user_subscription_premium_dates CHECK (
        plan = 'basic' OR (subscription_date IS NOT NULL AND next_pay IS NOT NULL)
    )
);

CREATE TABLE book (
    isbn VARCHAR(20) PRIMARY KEY,
    title VARCHAR(255) NOT NULL,
    status book_status NOT NULL DEFAULT 'draft',
    subscription_level subscription_level NOT NULL DEFAULT 'guest',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    deleted_at TIMESTAMPTZ NULL,
    version INTEGER NOT NULL DEFAULT 1,
    CONSTRAINT uq_book_title UNIQUE (title),
    CONSTRAINT chk_book_isbn_length CHECK (LENGTH(TRIM(isbn)) BETWEEN 10 AND 20),
    CONSTRAINT chk_book_version CHECK (version >= 1)
);

CREATE TABLE book_metadata (
    book_isbn VARCHAR(20) PRIMARY KEY REFERENCES book(isbn) ON DELETE CASCADE,
    description TEXT NULL,
    publication_date DATE NULL,
    pages INTEGER NULL,
    language book_language NOT NULL DEFAULT 'uk',
    CONSTRAINT chk_book_metadata_pages CHECK (pages > 0)
);

CREATE TABLE genre (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    parent_genre_id UUID NULL REFERENCES genre(id) ON DELETE SET NULL,
    title VARCHAR(100) NOT NULL,
    description TEXT NULL,
    CONSTRAINT chk_genre_not_self_parent CHECK (parent_genre_id IS NULL OR parent_genre_id <> id)
);

CREATE TABLE shelf (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NULL REFERENCES users(id) ON DELETE CASCADE,
    title VARCHAR(150) NOT NULL,
    description TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE rate (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    book_isbn VARCHAR(20) NOT NULL REFERENCES book(isbn) ON DELETE CASCADE,
    text TEXT NULL,
    rating INTEGER NULL,
    type rate_type NOT NULL,
    status rate_status NOT NULL DEFAULT 'pending',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    deleted_at TIMESTAMPTZ NULL,
    version INTEGER NOT NULL DEFAULT 1,
    CONSTRAINT chk_rate_rating_range CHECK (rating BETWEEN 1 AND 5),
    CONSTRAINT chk_rate_version CHECK (version >= 1),
    CONSTRAINT chk_rate_content_by_type CHECK (
        (type = 'comment' AND (text IS NOT NULL OR rating IS NOT NULL))
        OR (type = 'review' AND text IS NOT NULL AND rating IS NOT NULL)
    )
);

CREATE TABLE book_author (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    book_isbn VARCHAR(20) NOT NULL REFERENCES book(isbn) ON DELETE CASCADE,
    CONSTRAINT uq_book_author UNIQUE (user_id, book_isbn)
);

CREATE TABLE book_on_shelf (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    book_isbn VARCHAR(20) NOT NULL REFERENCES book(isbn) ON DELETE CASCADE,
    shelf_id UUID NOT NULL REFERENCES shelf(id) ON DELETE CASCADE,
    added_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_book_on_shelf UNIQUE (book_isbn, shelf_id)
);

CREATE TABLE book_genre (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    book_isbn VARCHAR(20) NOT NULL REFERENCES book(isbn) ON DELETE CASCADE,
    genre_id UUID NOT NULL REFERENCES genre(id) ON DELETE CASCADE,
    CONSTRAINT uq_book_genre UNIQUE (book_isbn, genre_id)
);

CREATE TABLE on_user_subscription (
    subscription_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    subscriber_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    subscribed_on_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    subscription_date TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    notification_settings notification_setting NOT NULL DEFAULT 'all',
    CONSTRAINT uq_user_subscription UNIQUE (subscriber_id, subscribed_on_id),
    CONSTRAINT chk_no_self_subscription CHECK (subscriber_id <> subscribed_on_id)
);

CREATE TABLE on_genre_subscription (
    subscription_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    subscriber_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    genre_id UUID NOT NULL REFERENCES genre(id) ON DELETE CASCADE,
    subscription_date TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    notification_settings notification_setting NOT NULL DEFAULT 'all',
    CONSTRAINT uq_genre_subscription UNIQUE (subscriber_id, genre_id)
);
