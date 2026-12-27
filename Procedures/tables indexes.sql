CREATE DATABASE socialmediaDB;
GO

USE socialmediaDB;
GO


CREATE TABLE tbl_user (
    id BIGINT IDENTITY(1,1) PRIMARY KEY,
	com_id NVARCHAR(20) NOT NULL,
	user_code NVARCHAR(250) NOT NULL,
    email NVARCHAR(250) NOT NULL UNIQUE,
    password NVARCHAR(250) NOT NULL,
    full_name NVARCHAR(250) NOT NULL,
	contact NVARCHAR(250) NULL,
	address NVARCHAR(250) NULL,
    user_image NVARCHAR(250) NULL,
    role NVARCHAR(50) DEFAULT 'User',
	notification_token NVARCHAR(250) NULL,
	login_source NVARCHAR(250) NULL,
	status NVARCHAR(50),
    created_by BIGINT NULL,
    updated_by BIGINT NULL,
    created_date DATETIME NOT NULL,
    updated_date DATETIME NULL,
    last_login_date DATETIME NULL,
    login_fail_count BIGINT DEFAULT 0,
    is_blocked CHAR(1) DEFAULT 'N',
    is_active CHAR(1) DEFAULT 'Y',
    is_del CHAR(1) DEFAULT 'N'
);

CREATE TABLE tbl_authentication_log (
	id BIGINT IDENTITY(1,1) PRIMARY KEY,
	com_id NVARCHAR(20) NOT NULL,
	user_id BIGINT NULL,
	auth_code NVARCHAR(70) NULL,
	source NVARCHAR(70) NULL,
	imei_code NVARCHAR(200) NULL,
	mac_id NVARCHAR(100) NULL,
	device_id NVARCHAR(100) NULL,
	version_use NVARCHAR(100) NULL,
	authentication_date DATETIME NULL,
	status CHAR(1) NULL,
	logoutdate DATETIME NULL,
	device_type CHAR(1) NULL,
	login_source NVARCHAR(100) NULL
);

CREATE TABLE tbl_platforms (
	id INT IDENTITY(1,1) PRIMARY KEY,
	platform_name NVARCHAR(100) NOT NULL,
	icon NVARCHAR(100),
	client_id NVARCHAR(200),
	client_secret NVARCHAR(200),
	is_active CHAR(1) DEFAULT 'Y' NOT NULL
);

-- Stores social media accounts connected by users (Facebook Page, Instagram Business, LinkedIn Page/Profile, etc.).
CREATE TABLE tbl_social_account (
    id BIGINT IDENTITY(1,1) PRIMARY KEY,
    user_id BIGINT NOT NULL,                         -- Foreign Key
    platform_id INT,                                 -- Foreign Key       (user_id + platform_id)  makes each row unique i.e each platform is seperated for the user.
    page_access_token NVARCHAR(MAX),
	ig_business_account_id NVARCHAR(100),
	user_urn NVARCHAR(100),				-- Author_urn for a user's own account/ Organizational_urn for linkedIn account of an organization where the person has admin access
    account_name NVARCHAR(200) NULL,             -- platform specific account name
    account_type NVARCHAR(50) NULL,              -- platform specific account type like business account
    access_token_enc NVARCHAR(MAX) NULL,
	refresh_token_enc NVARCHAR(MAX) NULL,
    access_token_expiry DATETIME NULL,               -- Required for insta 
	last_token_refresh_at DATETIME NULL,
	refresh_token_expiry DATETIME NULL,
    is_active CHAR(1) DEFAULT 'Y',
    is_del CHAR(1) DEFAULT 'N',
    created_date DATETIME DEFAULT GETDATE(),
    updated_date DATETIME NULL
);

-- Stores logical posts created by users. A single post can be published to multiple platforms.
CREATE TABLE tbl_post (
    id BIGINT IDENTITY(1,1) PRIMARY KEY,
    user_id BIGINT NOT NULL,
    post_content NVARCHAR(MAX) NOT NULL,
    media_type NVARCHAR(20) DEFAULT 'TEXT',			 -- TEXT / IMAGE
    publish_at DATETIME NULL,
    is_del CHAR(1) DEFAULT 'N',
    created_date DATETIME DEFAULT GETDATE(),
    updated_date DATETIME NULL
);

-- Maps one post to multiple social platforms and tracks platform-specific publish results.
CREATE TABLE tbl_post_platform (
    id BIGINT IDENTITY(1,1) PRIMARY KEY,
	post_id BIGINT NULL,                     -- Internal Post ID reference to tbl_post
    social_account_id BIGINT NOT NULL,
    platform_post_id NVARCHAR(200) NULL,            -- Post Id from social media. Is string or int with 
    platform_content NVARCHAR(MAX) NULL,
    publish_status NVARCHAR(20) DEFAULT 'PENDING',  -- PENDING / SUCCESS / FAILED
    message_obtained NVARCHAR(1000) NULL,
    published_at DATETIME NULL,
    is_del CHAR(1) DEFAULT 'N',
    created_date DATETIME DEFAULT GETDATE(),
    updated_date DATETIME NULL
);

-- Stores images, videos, GIFs uploaded for posts.
CREATE TABLE tbl_mediafiles (
	id BIGINT IDENTITY(1,1) PRIMARY KEY,
	user_id BIGINT NOT NULL,
	file_type NVARCHAR(50),                 -- image / video
	file_name NVARCHAR(100),
	storage_path NVARCHAR(500) ,            -- local / cloud path
	created_date DATETIME DEFAULT GETDATE(),
	created_by BIGINT,
	updated_date DATETIME NULL,
	updated_by BIGINT NULL,
	is_del CHAR(1) DEFAULT 'N'
)

CREATE TABLE tbl_platform_media (
	id BIGINT IDENTITY(1,1) PRIMARY KEY,
	media_id BIGINT,
	post_platform_id BIGINT,
	platform_media_id NVARCHAR(200),
	status NVARCHAR(20),
	uploaded_date DATETIME
)

-- Controls when a post should be published.
CREATE TABLE tbl_schedules (
	id BIGINT IDENTITY(1,1) PRIMARY KEY,
	post_platform_id BIGINT NOT NULL,     -- FK to tbl_post_platform
	schedule_type NVARCHAR(20),        -- IMMEDIATE / ONETIME / RECURRING
	scheduled_at DATETIME,           -- for one-time posts
	status NVARCHAR(20),        -- PENDING / PROCESSING / COMPLETED / FAILED
	last_run_at DATETIME NULL,
	retry_count BIGINT DEFAULT 0,
	max_retries BIGINT DEFAULT 3,
	is_del CHAR(1) DEFAULT 'N',
	created_date DATETIME DEFAULT GETDATE(),
	created_by BIGINT,
	updated_date DATETIME NULL,
	updated_by BIGINT NULL
);

-- Tracks background jobs executed by .NET services.
CREATE TABLE tbl_joblogs (
	id BIGINT IDENTITY(1,1) PRIMARY KEY,
	job_type NVARCHAR(50) NOT NULL,        -- POST_PUBLISH / ANALYTICS_FETCH
	reference_type NVARCHAR(50),  -- POST / SCHEDULE
	reference_id BIGINT,
	job_status NVARCHAR(20) NOT NULL,        -- STARTED / SUCCESS / FAILED
	message_obtained NVARCHAR(MAX) NULL,
	started_at DATETIME,
	completed_at DATETIME NULL,
	created_date DATETIME DEFAULT GETDATE(),
	created_by BIGINT
);

-- Stores analytics fetched from social platforms.
CREATE TABLE tbl_analytics (
	id BIGINT IDENTITY(1,1) PRIMARY KEY,
	post_platform_id BIGINT NOT NULL,     -- FK → tbl_post_platform
	impressions BIGINT DEFAULT 0,
	reach BIGINT DEFAULT 0,
	likes BIGINT DEFAULT 0,
	comments BIGINT DEFAULT 0,
	shares BIGINT DEFAULT 0,
	clicks BIGINT DEFAULT 0,
	fetched_at DATETIME,       -- when data was pulled
	is_del CHAR(1) DEFAULT 'N',
	created_date DATETIME DEFAULT GETDATE()
);

-- Tracks every important action for compliance & debugging.
CREATE TABLE tbl_auditlogs (
	audit_id BIGINT IDENTITY(1,1) PRIMARY KEY,
	user_id BIGINT,
	action NVARCHAR(100),       -- CREATE_POST, DELETE_POST, LOGIN
	entity_name NVARCHAR(50),        -- tbl_post, tbl_user
	entity_id BIGINT,
	old_value NVARCHAR(MAX) NULL,  -- JSON
	new_value NVARCHAR(MAX) NULL,  -- JSON
	ip_address NVARCHAR(50),
	user_agent NVARCHAR(250),
	created_date DATETIME DEFAULT GETDATE()
);

CREATE INDEX IX_user_email ON tbl_user(email);

CREATE UNIQUE INDEX IX_social_user_platform
ON tbl_social_account(user_id, platform_id);

CREATE INDEX IX_post_user_status
ON tbl_post(user_id, id);

CREATE INDEX IX_schedule_next_run
ON tbl_schedules(status, next_run_at);

CREATE INDEX IX_joblogs_status
ON tbl_joblogs(job_status);

CREATE INDEX IX_analytics_post_platform
ON tbl_analytics(post_platform_id);
