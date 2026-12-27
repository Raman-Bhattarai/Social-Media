ALTER PROCEDURE sp_posts
(
    @flag               VARCHAR(5),
    @id                 BIGINT = NULL,
    @user_id            BIGINT = NULL,
	@auth_code			NVARCHAR(100) = NULL,
    @post_content       NVARCHAR(MAX) = NULL,
    @media_type         NVARCHAR(20) = NULL,
	@schedule_type		NVARCHAR(20) = NULL,
    @scheduled_at       NVARCHAR(100) = NULL,
	@imgurl				NVARCHAR(200) = NULL,
    @media_id           NVARCHAR(MAX) = NULL,       -- comma-separated media IDs
    @platform_id		NVARCHAR(MAX) = NULL        -- comma-separated platform id
)
AS
BEGIN
    SET NOCOUNT ON;
	SET XACT_ABORT ON;

    DECLARE @post_id BIGINT;

	DECLARE @imageCount INT = 0;
	DECLARE @videoCount INT = 0;

    /* =========================
       FLAG VALIDATION
    ========================= */
    IF (@flag IS NULL OR LTRIM(RTRIM(@flag)) = '')
    BEGIN
        SELECT 400 AS StatusCode, 'Flag is required.' AS Message;
        RETURN;
    END
	
    IF NOT EXISTS (SELECT 1 FROM tbl_user WHERE id = @user_id)
    BEGIN
        SELECT 201 AS StatusCode, 'User not found.' AS Message;
        RETURN;
    END

	IF NOT EXISTS (SELECT 1 FROM tbl_authentication_log WHERE user_id = @user_id AND auth_code = @auth_code)
	BEGIN
		SELECT 202 AS StatusCode, 'Authentication Required.' AS Message;
		RETURN;
	END

    /* ======================================================
       I → CREATE POST
    ====================================================== */
    IF (@flag = 'I')
    BEGIN
		DECLARE @scheduled_datetime DATETIME = NULL;

        IF (@user_id IS NULL OR @post_content IS NULL OR LTRIM(RTRIM(@post_content)) = '')
        BEGIN
            SELECT 400 AS StatusCode, 'User ID and post content are required.' AS Message;
            RETURN;
        END

        IF (@media_type IS NOT NULL AND @media_type NOT IN ('TEXT','IMAGE','VIDEO'))
        BEGIN
            SELECT 203 AS StatusCode, 'Invalid media type.' AS Message;
            RETURN;
        END

        IF (@platform_id IS NULL OR LTRIM(RTRIM(@platform_id)) = '')
        BEGIN
            SELECT 400 AS StatusCode, 'At least one platform is required.' AS Message;
            RETURN;
        END

		IF (@scheduled_at IS NOT NULL AND LTRIM(RTRIM(@scheduled_at)) <> '')
		BEGIN
			SET @scheduled_datetime = TRY_CONVERT(DATETIME, @scheduled_at, 120);

			IF (@scheduled_datetime IS NULL)
			BEGIN
				SELECT 204 AS StatusCode,
					   'Invalid scheduled date format. Use yyyy-mm-dd HH:mm:ss format.' AS Message;
				RETURN;
			END
		END

        BEGIN TRY
            BEGIN TRAN;

            /* =========================
               INSERT POST
            ========================= */
            INSERT INTO tbl_post
            (
                user_id,
                post_content,
                media_type,
				publish_at
            )
            VALUES
            (
                @user_id,
                @post_content,
                ISNULL(@media_type, 'TEXT'),
				ISNULL(@scheduled_datetime, GETDATE())
            );

            SET @post_id = SCOPE_IDENTITY();
			
			IF (@platform_id IS NOT NULL AND LTRIM(RTRIM(@platform_id)) <> '')
			BEGIN
				DECLARE @platform NVARCHAR(MAX);
				DECLARE @xml XML;

				SET @platform = @platform_id;

				/* =========================
					CLEAN JSON → XML
				========================= */

				-- Remove JSON wrappers
				SET @platform = REPLACE(REPLACE(@platform, '[{"Id":"', ''), '"}]', '');
				SET @platform = REPLACE(@platform, '[{"Id":', '');
				SET @platform = REPLACE(@platform, '}]', '');

				-- Replace object separators
				SET @platform = REPLACE(@platform, '"},{"Id":"', '</p><p>');
				SET @platform = REPLACE(@platform, '},{"Id":', '</p><p>');

				-- Cast to XML
				SET @xml = CAST('<root><p>' + @platform + '</p></root>' AS XML);

				/* =========================
					BULK INSERT
				========================= */
				INSERT INTO tbl_post_platform
				(
					post_id,
					social_account_id,
					publish_status,
					created_date
				)
				SELECT
					@post_id,
					sa.id AS social_account_id,
					'PENDING',
					GETDATE()
				FROM @xml.nodes('/root/p') AS T(x)
				INNER JOIN tbl_platforms p
					ON p.id = CAST(x.value('.', 'NVARCHAR(50)') AS BIGINT)
					--ON LOWER(LTRIM(RTRIM(p.platform_name))) =
					--   LOWER(LTRIM(RTRIM(x.value('.', 'NVARCHAR(100)'))))
					AND p.is_active = 'Y'
				INNER JOIN tbl_social_account sa
					ON sa.platform_id = p.id
					AND sa.user_id = @user_id
					AND sa.is_del = 'N'
					AND sa.is_active = 'Y'

				IF NOT EXISTS (SELECT 1 FROM tbl_post_platform WHERE post_id = @post_id)
					RAISERROR ('No valid platforms found for the post.', 16, 1);
			END


            IF (@media_id IS NOT NULL AND LTRIM(RTRIM(@media_id)) <> '')
			BEGIN
				DECLARE @media NVARCHAR(MAX);
				DECLARE @xmlMedia XML;

				SET @media = @media_id;

				/* =========================
					CLEAN JSON → XML
				========================= */

				-- Remove JSON wrappers
				SET @media = REPLACE(REPLACE(@media, '[{"Id":"', ''), '"}]', '');
				SET @media = REPLACE(@media, '[{"Id":', '');
				SET @media = REPLACE(@media, '}]', '');

				-- Replace object separators
				SET @media = REPLACE(@media, '"},{"Id":"', '</m><m>');
				SET @media = REPLACE(@media, '},{"Id":', '</m><m>');

				-- Cast to XML
				SET @xmlMedia = CAST('<root><m>' + @media + '</m></root>' AS XML);

				SELECT
					@imageCount = SUM(CASE WHEN mf.file_type = 'image' THEN 1 ELSE 0 END),
					@videoCount = SUM(CASE WHEN mf.file_type = 'video' THEN 1 ELSE 0 END)
				FROM @xmlMedia.nodes('/root/m') AS T(x)
				INNER JOIN tbl_mediafiles mf
					ON mf.id = CAST(x.value('.', 'NVARCHAR(50)') AS BIGINT)
					AND mf.is_del = 'N'
					AND mf.user_id = @user_id;

				-- mixed image + video
				IF (@imageCount > 0 AND @videoCount > 0)
					RAISERROR ('Post cannot contain both image and video media.', 16, 1);

				-- more than 1 video
				IF (@videoCount > 1)
					RAISERROR ('Only one video is allowed per post.', 16, 1);

				/* =========================
					BULK INSERT
				========================= */
				INSERT INTO tbl_platform_media
				(
					media_id,
					post_platform_id,
					status,
					uploaded_date
				)
				SELECT
					mf.id AS media_id,
					pp.id AS post_platform_id,
					'PENDING',
					NULL
				FROM @xmlMedia.nodes('/root/m') AS T(x)
				INNER JOIN tbl_mediafiles mf
					ON mf.id = CAST(x.value('.', 'NVARCHAR(50)') AS BIGINT)
					AND mf.is_del = 'N'
					AND mf.user_id = @user_id
				INNER JOIN tbl_post_platform pp
					ON pp.post_id = @post_id
					AND pp.is_del = 'N';
			END

            /* =========================
               INSERT SCHEDULES
            ========================= */
            INSERT INTO tbl_schedules
            (
                post_platform_id,
                schedule_type,
                scheduled_at,
                timezone,
                status,
                created_date,
                created_by
            )
            SELECT
                pp.id,
                @schedule_type,
                ISNULL(@scheduled_datetime, GETDATE()),
                'UTC',
                'PENDING',
                GETDATE(),
                @user_id
            FROM tbl_post_platform pp
			WHERE pp.post_id = @post_id
			  AND pp.is_del = 'N';

            COMMIT TRAN;

            SELECT 200 AS StatusCode, 'Post created successfully.' AS Message;
            RETURN;

        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK;
            SELECT 500 AS StatusCode, ERROR_MESSAGE() AS Message;
            RETURN;
        END CATCH
    END

    /* =========================
       UPDATE POST
    ========================= */
    IF (@flag = 'U')
    BEGIN
        IF (@id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Post ID is required for update.' AS Message;
            RETURN;
        END

        IF NOT EXISTS (
            SELECT 1 FROM tbl_post
            WHERE id = @id AND is_del = 'N'
        )
        BEGIN
            SELECT 204 AS StatusCode, 'Post not found.' AS Message;
            RETURN;
        END

        IF (@media_type IS NOT NULL AND @media_type NOT IN ('TEXT','IMAGE','VIDEO'))
        BEGIN
            SELECT 203 AS StatusCode, 'Invalid media type.' AS Message;
            RETURN;
        END

        UPDATE tbl_post
        SET
            post_content = ISNULL(@post_content, post_content),
            media_type = ISNULL(@media_type, media_type),
            updated_date = GETDATE()
        WHERE id = @id AND user_id = @user_id;

        SELECT 200 AS StatusCode, 'Post updated successfully.' AS Message;

        RETURN;
    END

    /* =========================
       SELECT ALL POSTS
    ========================= */
    IF (@flag = 'S')
	BEGIN
		SELECT
			p.id AS PostID,
			p.user_id AS UserID,
			p.post_content AS PostContent,
			p.media_type AS MediaType,
			p.publish_at AS PublishAt,
			p.created_date AS CreatedDate,

			-- Platform Info
			pl.id AS PlatformId,
			pl.platform_name AS PlatformName,
			@imgurl + pl.icon AS PlatformIcon,

			-- Schedule Type (only 1)
			sch.schedule_type AS ScheduleType,

			-- Media Paths (comma separated)
			MediaPath =
			ISNULL(
				STUFF((
					SELECT ',' + mf.storage_path
					FROM tbl_post_platform pp2
					INNER JOIN tbl_platform_media pm 
						ON pm.post_platform_id = pp2.id
					INNER JOIN tbl_mediafiles mf 
						ON mf.id = pm.media_id
					WHERE pp2.post_id = p.id
					  AND pp2.id = pp.id
					  AND mf.is_del = 'N'
					FOR XML PATH(''), TYPE
				).value('.', 'NVARCHAR(MAX)'), 1, 1, '')
			, '')


		FROM tbl_post p

		INNER JOIN tbl_post_platform pp 
			ON pp.post_id = p.id
		   AND pp.is_del = 'N'

		INNER JOIN tbl_social_account sa 
			ON sa.id = pp.social_account_id
		   AND sa.is_del = 'N'
		   AND sa.is_active = 'Y'

		INNER JOIN tbl_platforms pl 
			ON pl.id = sa.platform_id
		   AND pl.is_active = 'Y'

		OUTER APPLY (
			SELECT TOP 1 schedule_type
			FROM tbl_schedules s
			WHERE s.post_platform_id = pp.id
			  AND s.is_del = 'N'
			ORDER BY s.created_date DESC
		) sch

		WHERE p.is_del = 'N'
		  AND p.user_id = @user_id

		ORDER BY p.created_date DESC;

		RETURN;
	END

    /* =========================
       SELECT BY ID
    ========================= */
    IF (@flag = 'SI')
	BEGIN
		IF (@id IS NULL)
		BEGIN
			SELECT 400 AS StatusCode, 'Post ID is required.' AS Message;
			RETURN;
		END

		IF NOT EXISTS (
			SELECT 1 FROM tbl_post 
			WHERE id = @id AND is_del = 'N'
		)
		BEGIN
			SELECT 207 AS StatusCode, 'Post not found.' AS Message;
			RETURN;
		END

		SELECT
			p.id AS PostID,
			p.user_id AS UserID,
			p.post_content AS PostContent,
			p.media_type AS MediaType,
			p.publish_at AS PublishAt,
			p.created_date AS CreatedDate,

			-- Platform Info
			pl.id AS PlatformId,
			pl.platform_name AS PlatformName,
			pl.icon AS PlatformIcon,

			-- Schedule Type (only 1)
			sch.schedule_type AS ScheduleType,

			-- Media Paths (comma separated)
			MediaPath =
			ISNULL(
				STUFF((
					SELECT ',' + mf.storage_path
					FROM tbl_post_platform pp2
					INNER JOIN tbl_platform_media pm 
						ON pm.post_platform_id = pp2.id
					INNER JOIN tbl_mediafiles mf 
						ON mf.id = pm.media_id
					WHERE pp2.post_id = p.id
					  AND pp2.id = pp.id
					  AND mf.is_del = 'N'
					FOR XML PATH(''), TYPE
				).value('.', 'NVARCHAR(MAX)'), 1, 1, '')
			, '')


		FROM tbl_post p

		INNER JOIN tbl_post_platform pp 
			ON pp.post_id = p.id
		   AND pp.is_del = 'N'

		INNER JOIN tbl_social_account sa 
			ON sa.id = pp.social_account_id
		   AND sa.is_del = 'N'
		   AND sa.is_active = 'Y'

		INNER JOIN tbl_platforms pl 
			ON pl.id = sa.platform_id
		   AND pl.is_active = 'Y'

		OUTER APPLY (
			SELECT TOP 1 schedule_type
			FROM tbl_schedules s
			WHERE s.post_platform_id = pp.id
			  AND s.is_del = 'N'
			ORDER BY s.created_date DESC
		) sch

		WHERE p.id = @id
		  AND p.user_id = @user_id
		  AND p.is_del = 'N'

		ORDER BY p.created_date DESC;

		RETURN;
	END

    /* =========================
       SOFT DELETE
    ========================= */
    IF (@flag = 'R')
    BEGIN
        IF (@id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Post ID is required.' AS Message;
            RETURN;
        END

        IF NOT EXISTS (
            SELECT 1 FROM tbl_post
            WHERE id = @id AND is_del = 'N'
        )
        BEGIN
            SELECT 208 AS StatusCode, 'Post not found or already deleted.' AS Message;
            RETURN;
        END

        UPDATE tbl_post
        SET
            is_del = 'Y',
            updated_date = GETDATE()
        WHERE id = @id AND user_id = @user_id;

        SELECT 200 AS StatusCode, 'Post deleted successfully.' AS Message;
        RETURN;
    END

    /* =========================
       INVALID FLAG
    ========================= */
    SELECT 400 AS StatusCode, 'Invalid flag value.' AS Message;
END;
GO
