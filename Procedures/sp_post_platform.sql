ALTER PROCEDURE sp_post_platform
(
    @flag               NVARCHAR(10),
	
	-- identifiers
	@userid				INT = NULL,
	@id                 BIGINT = NULL,
	@post_platform_id	BIGINT = NULL,
    @post_id			BIGINT = NULL,
    @platform_name		NVARCHAR(100) = NULL,
	@schedule_id		BIGINT = NULL,

    -- update payload
    @platform_post_id	NVARCHAR(200) = NULL,
    @platform_content   NVARCHAR(MAX) = NULL,
    @publish_status		NVARCHAR(20) = NULL,
    @message			NVARCHAR(1000) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    /* =========================
       FLAG VALIDATION
    ========================= */
    IF @flag NOT IN ('U','G','AC','GPC','GAC','S','SI','R')
	BEGIN
		SELECT 400 AS StatusCode, 'Invalid flag value.' AS Message;
		RETURN;
	END
	
	IF (@userid IS NULL OR NOT EXISTS (SELECT 1 FROM tbl_user WHERE id = @userid))
	BEGIN
		SELECT 400 AS StatusCode, 'Invalid user' AS Message;
		RETURN;
	END

    /* =========================
       UPDATE PUBLISH RESULT
    ========================= */
    IF (@flag = 'U')
    BEGIN
        IF (@platform_post_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'platform_post_id is required.' AS Message;
            RETURN;
        END

        UPDATE pp
        SET
            pp.platform_post_id = @platform_post_id,
            pp.publish_status = 'PUBLISHED',
            pp.published_at = GETDATE(),
            pp.updated_date = GETDATE()
        FROM tbl_post_platform pp
        WHERE pp.is_del = 'N'
		  AND pp.publish_status IN ('PENDING', 'PROCESSING')
          AND pp.id = @post_platform_id;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 202 AS StatusCode, 'Post platform mapping not found.' AS Message;
            RETURN;
        END

        SELECT 200 AS StatusCode, 'Platform post updated successfully.' AS Message;
        RETURN;
    END

	/* =========================================================
	   G  : GET platform_post_id for checking if already posted
	=========================================================  */
	IF (@flag = 'G')
	BEGIN
		SELECT platform_post_id AS PlatformPostId 
		FROM tbl_post_platform 
		WHERE id = @post_platform_id AND is_del='N';
		
		RETURN;
	END

    /* =====================================================
       AC  : GET platform_post_id and other credentials for analytics checking
    ===================================================== */
    IF (@flag = 'AC')
    BEGIN
        SELECT
            pp.platform_post_id AS PlatformPostId,
            sa.user_urn AS OrganizationUrn,
			sa.access_token_enc AS AccessToken,
            sa.refresh_token_enc AS RefreshToken,
            sa.access_token_expiry AS AccessTokenExpiresAt,
            sa.refresh_token_expiry AS RefreshTokenExpiresAt
        FROM tbl_post_platform pp
        INNER JOIN tbl_social_account sa ON pp.social_account_id = sa.id
        INNER JOIN tbl_platforms pl ON sa.platform_id = pl.id
        WHERE pp.is_del = 'N'
          AND pp.id = @post_platform_id;

        RETURN;
    END

	/* =====================================================
       GAC : GET ALL CREDENTIALS
       (for posting)
    ===================================================== */
	IF (@flag = 'GAC')
	BEGIN
		DECLARE 
			@postPlatformId BIGINT,
			@postId BIGINT;

		/* 1️ Get post_platform + post */
		SELECT
			@postPlatformId = pp.id,
			@postId = pp.post_id
		FROM tbl_schedules s
		INNER JOIN tbl_post_platform pp ON pp.id = s.post_platform_id
		WHERE s.id = @schedule_id
		  AND s.is_del = 'N'
		  AND s.status IN ('PENDING','PROCESSING')
		  AND pp.is_del = 'N';

		IF (@postPlatformId IS NULL)
		BEGIN
			RAISERROR('Invalid schedule or post platform not found.', 16, 1);
			RETURN;
		END;

		/* 2️ Detect media types */
		DECLARE 
			@hasImage BIT = 0,
			@hasVideo BIT = 0;

		SELECT
			@hasImage = MAX(CASE WHEN mf.file_type = 'IMAGE' THEN 1 ELSE 0 END),
			@hasVideo = MAX(CASE WHEN mf.file_type = 'VIDEO' THEN 1 ELSE 0 END)
		FROM tbl_platform_media pm
		INNER JOIN tbl_mediafiles mf ON mf.id = pm.media_id
		WHERE pm.post_platform_id = @postPlatformId
		  AND mf.is_del = 'N';

		/* Invalid state: image + video */
		IF (@hasImage = 1 AND @hasVideo = 1)
		BEGIN
			RAISERROR('Post cannot contain both image and video.', 16, 1);
			RETURN;
		END;

		DECLARE @ImagePaths NVARCHAR(MAX);
		IF (@hasImage = 1)
		BEGIN
			SELECT @ImagePaths = STUFF((
				SELECT ',' + mf.storage_path
				FROM tbl_platform_media pm
				INNER JOIN tbl_mediafiles mf ON mf.id = pm.media_id
				WHERE pm.post_platform_id = @postPlatformId
				  AND mf.file_type = 'IMAGE'
				  AND mf.is_del = 'N'
				FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 1, '');
		END

		ELSE
		BEGIN
			SET @ImagePaths = '';
		END;

		DECLARE @VideoPath NVARCHAR(500);
		IF (@hasVideo = 1)
		BEGIN
			SELECT TOP 1 @VideoPath = mf.storage_path
			FROM tbl_platform_media pm
			INNER JOIN tbl_mediafiles mf ON mf.id = pm.media_id
			WHERE pm.post_platform_id = @postPlatformId
			  AND mf.file_type = 'VIDEO'
			  AND mf.is_del = 'N';
		END
		ELSE
		BEGIN
			SET @VideoPath = NULL;
		END;

		/* 3️ Main result */
		SELECT
			sa.access_token_enc      AS AccessToken,
			sa.page_access_token	 AS PageAccessToken,
			sa.refresh_token_enc     AS RefreshToken,
			pp.id                    AS PostPlatformID,
			sa.user_urn				 AS IdOrUrn,
			sa.ig_business_account_id AS IgBusinessId,
			p.post_content           AS Text,
			@ImagePaths              AS ImagePaths,
			@VideoPath               AS VideoPath
		FROM tbl_post_platform pp
		INNER JOIN tbl_post p ON p.id = pp.post_id
		INNER JOIN tbl_social_account sa ON sa.id = pp.social_account_id
		WHERE pp.id = @postPlatformId
		  AND p.is_del = 'N'
		  AND sa.is_del = 'N';

		RETURN;
	END

    /* =========================
       SELECT ALL (FILTERABLE)
    ========================= */
    IF (@flag = 'S')
    BEGIN
        SELECT
            pp.id AS PostPlatformID,
            pp.post_id AS PostID,
            p.post_content AS PostContent,
            sa.account_name AS AccountName,
            pp.publish_status AS PublishStatus,
            pp.message_obtained AS MessageObtained,
            pp.published_at AS PublishedAt,
            pp.created_date AS CreatedDate
        FROM tbl_post_platform pp
        INNER JOIN tbl_post p ON pp.post_id = p.id
        INNER JOIN tbl_social_account sa ON pp.social_account_id = sa.id
        WHERE pp.is_del = 'N'
          AND (@post_id IS NULL OR pp.post_id = @post_id)
          AND (@publish_status IS NULL OR pp.publish_status = @publish_status)
        ORDER BY pp.created_date DESC;

        RETURN;
    END

    /* =========================
       SELECT BY ID
    ========================= */
    IF (@flag = 'SI')
    BEGIN
        IF (@id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'PostPlatform ID is required.' AS Message;
            RETURN;
        END

        SELECT
            pp.id AS PostPlatformID,
            pp.post_id AS PostID,
            p.post_content AS PostContent,
            sa.account_name AS AccountName,
            pp.publish_status AS PublishStatus,
            pp.message_obtained AS MessageObtained,
            pp.published_at AS PublishedAt,
            pp.created_date AS CreatedDate
        FROM tbl_post_platform pp
		INNER JOIN tbl_post p ON pp.post_id = p.id
        INNER JOIN tbl_social_account sa ON pp.social_account_id = sa.id
        WHERE pp.id = @post_platform_id
          AND pp.is_del = 'N';

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 206 AS StatusCode, 'Post-platform mapping not found.' AS Message;
        END

        RETURN;
    END

    /* =========================
       SOFT DELETE
    ========================= */
    IF (@flag = 'R')
    BEGIN
        IF (@id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'ID is required.' AS Message;
            RETURN;
        END

        UPDATE tbl_post_platform
        SET
            is_del = 'Y',
            updated_date = GETDATE()
        WHERE id = @id
          AND is_del = 'N';

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 207 AS StatusCode, 'Post-platform mapping not found or already deleted.' AS Message;
            RETURN;
        END

        SELECT 200 AS StatusCode, 'Post-platform mapping deleted successfully.' AS Message;
        RETURN;
    END
END;
GO
