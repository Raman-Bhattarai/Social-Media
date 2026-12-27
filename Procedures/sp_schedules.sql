ALTER PROCEDURE sp_schedules
(
    @flag               VARCHAR(10),
    @schedule_id		BIGINT = NULL,        -- Schedule ID
    @post_platform_id   BIGINT = NULL,        -- PostPlatformId
    @schedule_type      NVARCHAR(20) = NULL,
    @scheduled_at       DATETIME = NULL,
    @status             NVARCHAR(20) = NULL,
	@user_id			INT = NULL,
	@auth_code			NVARCHAR(80) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    /* =========================
       FLAG VALIDATION
    ========================= */
    IF (@flag IS NULL OR LTRIM(RTRIM(@flag)) = '')
    BEGIN
        SELECT 400 AS StatusCode, 'Flag is required.' AS Message;
        RETURN;
    END

    /* =====================================================
       GET DUE SCHEDULES (BACKGROUND WORKER)
    ===================================================== */
    IF (@flag = 'DUE')
    BEGIN
        SELECT
            s.id                AS ScheduleId,
            pl.platform_name    AS Platform

        FROM tbl_schedules s
        INNER JOIN tbl_post_platform pp
            ON s.post_platform_id = pp.id
            AND pp.is_del = 'N'

        INNER JOIN tbl_post p
            ON pp.post_id = p.id
            AND p.is_del = 'N'

        INNER JOIN tbl_social_account sa
            ON pp.social_account_id = sa.id
            AND sa.is_del = 'N'
            AND sa.is_active = 'Y'

        INNER JOIN tbl_platforms pl
            ON sa.platform_id = pl.id
            AND pl.is_active = 'Y'

        WHERE s.is_del = 'N'
          AND s.status = 'PENDING'
          AND s.retry_count < s.max_retries
		  AND (
				s.schedule_type = 'IMMEDIATE'
				OR (
					s.schedule_type = 'ONETIME'
					AND s.scheduled_at <= GETDATE()
				)
			)

        ORDER BY s.id;

        RETURN;
    END

    /* =====================================================
       MARK PROCESSING
    ===================================================== */
    IF (@flag = 'PROCESSING')
    BEGIN
        UPDATE tbl_schedules
        SET
            status = 'PROCESSING',
            updated_date = GETDATE()
        WHERE id = @schedule_id
          AND status = 'PENDING'
          AND is_del = 'N';

        IF @@ROWCOUNT = 0
            SELECT 206 AS StatusCode, 'Schedule already locked or not found.' AS Message;

        RETURN;
    END

    /* =====================================================
       MARK POSTED
    ===================================================== */
    IF (@flag = 'POSTED')
    BEGIN
        UPDATE tbl_schedules
        SET
            status = 'COMPLETED',
            last_run_at = GETDATE(),
            updated_date = GETDATE()
        WHERE id = @schedule_id
          AND is_del = 'N'
		  AND status = 'PROCESSING';

        SELECT 200 AS StatusCode, 'Schedule completed successfully.' AS Message;
        RETURN;
    END

    /* =====================================================
       MARK FAILED
    ===================================================== */
    IF (@flag = 'FAILED')
    BEGIN
        UPDATE tbl_schedules
        SET
            retry_count = retry_count + 1,
            last_run_at = GETDATE(),
            status =
                CASE
                    WHEN retry_count + 1 >= max_retries THEN 'FAILED'
                    ELSE 'PENDING'
                END,
            updated_date = GETDATE()
        WHERE id = @schedule_id
          AND is_del = 'N'
		  AND status IN ('PENDING', 'PROCESSING');

        SELECT 200 AS StatusCode, 'Schedule failure recorded.' AS Message;
        RETURN;
    END

    /* =====================================================
       INSERT   not needed as it is created automatically
    ===================================================== */
    IF (@flag = 'I')
    BEGIN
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

        IF (@post_platform_id IS NULL OR @schedule_type IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'PostPlatformId, and schedule type are required.' AS Message;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM tbl_post_platform WHERE id = @post_platform_id AND is_del = 'N')
        BEGIN
            SELECT 404 AS StatusCode, 'Post platform mapping not found.' AS Message;
            RETURN;
        END

		IF (@schedule_type = 'ONETIME' AND @scheduled_at IS NULL)
		BEGIN
			SELECT 400 AS StatusCode, 'Scheduled time required for one-time posts.' AS Message;
			RETURN;
		END

        INSERT INTO tbl_schedules
        (
            post_platform_id,
            schedule_type,
            scheduled_at,
            status,
            created_by
        )
        VALUES
        (
            @post_platform_id,
            @schedule_type,
            @scheduled_at,
            'PENDING',
            @user_id
        );

        SELECT SCOPE_IDENTITY() AS ScheduleId;
        RETURN;
    END
	
    /* =====================================================
       UPDATE
    ===================================================== */
    IF (@flag = 'U')
    BEGIN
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

		IF (@schedule_id IS NULL)
		BEGIN
			SELECT 400 AS StatusCode, 'Schedule ID is required.' AS Message;
			RETURN;
		END

        UPDATE tbl_schedules
        SET
            schedule_type = ISNULL(@schedule_type, schedule_type),
            scheduled_at = ISNULL(@scheduled_at, scheduled_at),
            updated_date = GETDATE(),
            updated_by = @user_id
        WHERE id = @schedule_id
          AND is_del = 'N';

        SELECT 200 AS StatusCode, 'Schedule updated successfully.' AS Message;
        RETURN;
    END

    /* =====================================================
       SOFT DELETE
    ===================================================== */
    IF (@flag = 'R')
    BEGIN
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

        UPDATE tbl_schedules
        SET
            is_del = 'Y',
            updated_date = GETDATE(),
            updated_by = @user_id
        WHERE id = @schedule_id
          AND is_del = 'N'
		  AND status <> 'COMPLETED';

        SELECT 200 AS StatusCode, 'Schedule deleted successfully.' AS Message;
        RETURN;
    END

    /* =====================================================
       SELECT BY ID
    ===================================================== */
    IF (@flag = 'SI')
    BEGIN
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

        SELECT 
			s.id AS ScheduleID,
            s.post_platform_id AS PostPlatformID,
            p.post_content AS PostContent,
            s.schedule_type AS ScheduleType,
            s.scheduled_at AS ScheduledAt,
            s.status AS Status,
            s.created_date AS CreatedDate
        FROM tbl_schedules s
        INNER JOIN tbl_post_platform pp ON s.post_platform_id = pp.id
        INNER JOIN tbl_post p ON pp.post_id = p.id
        WHERE s.id = @schedule_id AND s.is_del = 'N' AND p.user_id = @user_id AND pp.is_del = 'N';

		IF @@ROWCOUNT = 0
			SELECT 404 AS StatusCode, 'Schedule not found.' AS Message;

        RETURN;
    END

    /* =====================================================
       SELECT ALL
    ===================================================== */
    IF (@flag = 'S')
    BEGIN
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
		
        SELECT
            s.id AS ScheduleID,
            s.post_platform_id AS PostPlatformID,
            p.post_content AS PostContent,
            s.schedule_type AS ScheduleType,
            s.scheduled_at AS ScheduledAt,
            s.status AS Status,
            s.created_date AS CreatedDate
        FROM tbl_schedules s
        INNER JOIN tbl_post_platform pp ON s.post_platform_id = pp.id
        INNER JOIN tbl_post p ON pp.post_id = p.id
        WHERE s.is_del = 'N' AND p.user_id = @user_id AND pp.is_del = 'N'
        ORDER BY s.created_date DESC;

        RETURN;
    END

    /* =========================
       INVALID FLAG
    ========================= */
    SELECT 400 AS StatusCode, 'Invalid flag value.' AS Message;
END;
GO
