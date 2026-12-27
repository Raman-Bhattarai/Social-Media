ALTER PROCEDURE sp_social_account
(
    @flag                       VARCHAR(5),
    @id                         BIGINT = NULL,
    @user_id                    BIGINT = NULL,
	@auth_code					NVARCHAR(100) = NULL,
    @platform_id                BIGINT = NULL,

	@post_platform_id			BIGINT = NULL,
	@schedule_id				BIGINT = NULL,

    @ig_business_account_id     NVARCHAR(100) = NULL,
    @id_or_urn			        NVARCHAR(200) = NULL,

    @account_name               NVARCHAR(200) = NULL,
    @account_type               NVARCHAR(50) = NULL,

	@page_access_token			NVARCHAR(MAX) = NULL,
    @access_token_enc           NVARCHAR(MAX) = NULL,
    @refresh_token_enc          NVARCHAR(MAX) = NULL,
    @access_token_expiry        DATETIME = NULL,
    @refresh_token_expiry       DATETIME = NULL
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

    /* =========================================================
       I → CREATE SOCIAL ACCOUNT
    ========================================================= */
    IF (@flag = 'I')
    BEGIN
        IF (
            @user_id IS NULL OR
            @platform_id IS NULL
        )
        BEGIN
            SELECT 400 AS StatusCode, 'Required fields are missing.' AS Message;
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

        IF NOT EXISTS (
            SELECT 1 FROM tbl_platforms
            WHERE id = @platform_id AND is_active = 'Y'
        )
        BEGIN
            SELECT 203 AS StatusCode, 'Platform not found or inactive.' AS Message;
            RETURN;
        END

        IF EXISTS (
            SELECT 1
            FROM tbl_social_account
            WHERE user_id = @user_id
              AND platform_id = @platform_id
              AND is_del = 'N'
        )
        BEGIN
            SELECT 204 AS StatusCode, 'Social account already exists.' AS Message;
            RETURN;
        END

        INSERT INTO tbl_social_account
        (
            user_id,
            platform_id,
            user_urn,
			ig_business_account_id,
            account_name,
            account_type,
            access_token_enc,
			page_access_token,
            refresh_token_enc,
            access_token_expiry,
            refresh_token_expiry
        )
        VALUES
        (
            @user_id,
            @platform_id,
            @id_or_urn,
			@ig_business_account_id,
            @account_name,
            @account_type,
            @access_token_enc,
			@page_access_token,
            @refresh_token_enc,
            @access_token_expiry,
            @refresh_token_expiry
        );

        SELECT
            200 AS StatusCode,
            'Social account created successfully.' AS Message;

        RETURN;
    END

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

		IF (@id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Social account ID is required.' AS Message;
            RETURN;
        END

		IF NOT EXISTS (
            SELECT 1 FROM tbl_social_account
            WHERE id = @id AND is_del = 'N'
        )
        BEGIN
            SELECT 205 AS StatusCode, 'Social account not found.' AS Message;
            RETURN;
        END

		UPDATE tbl_social_account
        SET
            platform_id = ISNULL(@platform_id, platform_id),
			ig_business_account_id = ISNULL(@ig_business_account_id, ig_business_account_id),
			user_urn = ISNULL(@id_or_urn, user_urn),
			account_name = ISNULL(@account_name, account_name),
			account_type = ISNULL(@account_type, account_type),
            access_token_enc = ISNULL(@access_token_enc, access_token_enc),
			page_access_token = ISNULL(@page_access_token, page_access_token),
            refresh_token_enc = ISNULL(@refresh_token_enc, refresh_token_enc),
            access_token_expiry = ISNULL(@access_token_expiry, access_token_expiry),
            refresh_token_expiry = ISNULL(@refresh_token_expiry, refresh_token_expiry),
            updated_date = GETDATE()
        WHERE id = @id AND user_id = @user_id;

		SELECT
            200 AS StatusCode,
            'Social account updated successfully.' AS Message;
		RETURN;
	END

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
            sa.id AS SocialAccountID,
            sa.user_id AS UserID,
            sa.platform_id AS PlatformID,
            p.platform_name AS PlatformName,
            sa.account_name AS AccountName,
            sa.account_type AS AccountType,
			sa.is_active AS IsActive
        FROM tbl_social_account sa
		INNER JOIN tbl_platforms p ON sa.platform_id = p.id
		WHERE sa.user_id = @user_id
		  AND sa.is_del = 'N'

		RETURN;
	END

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
            sa.id AS SocialAccountID,
            sa.user_id AS UserID,
            sa.platform_id AS PlatformID,
            p.platform_name AS PlatformName,
            sa.account_name AS AccountName,
            sa.account_type AS AccountType,
			sa.is_active AS IsActive
        FROM tbl_social_account sa
		INNER JOIN tbl_platforms p ON sa.platform_id = p.id
		WHERE sa.user_id = @user_id
		  AND sa.is_del = 'N'
		  AND sa.id = @id;
		
		RETURN;
	END

	IF (@flag = 'SPI')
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

		IF (@platform_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Platform ID is required.' AS Message;
            RETURN;
        END

		IF NOT EXISTS (
            SELECT 1 FROM tbl_platforms
            WHERE id = @platform_id AND is_active = 'Y'
        )
        BEGIN
            SELECT 210 AS StatusCode, 'Platform not found or already deleted.' AS Message;
            RETURN;
        END

		SELECT 
			sa.id AS SocialAccountID,
            sa.user_id AS UserID,
            sa.platform_id AS PlatformID,
            p.platform_name AS PlatformName,
            sa.account_name AS AccountName,
            sa.account_type AS AccountType,
			sa.is_active AS IsActive
		FROM tbl_social_account sa
		INNER JOIN tbl_platforms p
		ON p.id = sa.platform_id
		WHERE p.id = @platform_id AND user_id = @user_id AND p.is_active = 'Y' AND sa.is_del = 'N'

		RETURN;
	END

    /* =========================================================
       UC → UPDATE SOCIAL ACCOUNT CREDENTIALS IN RUNTIME
    ========================================================= */
    IF (@flag = 'UC')
    BEGIN
        IF NOT EXISTS (
            SELECT 1 FROM tbl_social_account
            WHERE id = @id AND is_del = 'N'
        )
        BEGIN
            SELECT 205 AS StatusCode, 'Social account not found.' AS Message;
            RETURN;
        END

        UPDATE tbl_social_account
        SET
            user_urn = ISNULL(@id_or_urn, user_urn),
			ig_business_account_id = ISNULL(@ig_business_account_id, ig_business_account_id),
            access_token_enc = ISNULL(@access_token_enc, access_token_enc),
			page_access_token = ISNULL(@page_access_token, page_access_token),
            refresh_token_enc = ISNULL(@refresh_token_enc, refresh_token_enc),
            access_token_expiry = ISNULL(@access_token_expiry, access_token_expiry),
            refresh_token_expiry = ISNULL(@refresh_token_expiry, refresh_token_expiry),
            last_token_refresh_at = GETDATE(),
            updated_date = GETDATE()
        WHERE id = @id;

        SELECT 200 AS StatusCode, 'Credentials updated successfully.' AS Message;
        RETURN;
    END

    /* =========================================================
       GC → GET CREDENTIALS BY SCHEDULE ID
       (Scheduler worker entry point)
    ========================================================= */
    IF (@flag = 'GC')
    BEGIN
        IF (@schedule_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Schedule ID is required.' AS Message;
            RETURN;
        END

        SELECT
			sa.id AS SocialAccountID,
            p.client_id AS ClientID,
            p.client_secret AS ClientSecret,
            sa.access_token_enc AS AccessToken,
            sa.refresh_token_enc AS RefreshToken,
            sa.access_token_expiry AS AccessTokenExpiresAt,
            sa.refresh_token_expiry AS RefreshTokenExpiresAt,
			sa.last_token_refresh_at AS LastTokenRefreshAt
        FROM tbl_schedules s
        INNER JOIN tbl_post_platform pp
            ON s.post_platform_id = pp.id
        INNER JOIN tbl_social_account sa
            ON pp.social_account_id = sa.id
		INNER JOIN tbl_platforms p
			ON p.id = sa.platform_id
        WHERE s.id = @schedule_id
          AND s.is_del = 'N'
          AND pp.is_del = 'N'
          AND sa.is_del = 'N'
          AND sa.is_active = 'Y';

        IF @@ROWCOUNT = 0
            SELECT 206 AS StatusCode, 'No credentials found for schedule.' AS Message;

        RETURN;
    END

    /* =========================================================
       GCC → GET CREDENTIALS BY POST PLATFORM ID
       (Used during publish execution)
    ========================================================= */
    IF (@flag = 'GCC')
    BEGIN
        IF (@post_platform_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Post platform ID is required.' AS Message;
            RETURN;
        END

        SELECT
			p.client_id AS ClientID,
            p.client_secret AS ClientSecret,
			sa.id AS SocialAccountID,
            sa.access_token_enc AS AccessToken,
            sa.refresh_token_enc AS RefreshToken,
            sa.access_token_expiry AS AccessTokenExpiresAt,
            sa.refresh_token_expiry AS RefreshTokenExpiresAt,
			sa.last_token_refresh_at AS LastTokenRefreshAt
        FROM tbl_post_platform pp
        INNER JOIN tbl_social_account sa
            ON pp.social_account_id = sa.id
		INNER JOIN tbl_platforms p
			ON p.id = sa.platform_id
        WHERE pp.id = @post_platform_id
          AND pp.is_del = 'N'
          AND sa.is_del = 'N'
          AND sa.is_active = 'Y';

        IF @@ROWCOUNT = 0
            SELECT 207 AS StatusCode, 'No credentials found for post platform.' AS Message;

        RETURN;
    END

	/* =========================================================
       UPC → Update Page Credentials of Meta
       (Needed for publish execution of facebook and instagram)
    ========================================================= */
    IF (@flag = 'UPC')
    BEGIN
        UPDATE sa
		SET page_access_token = @page_access_token,
			user_urn = @id_or_urn,
			ig_business_account_id = @ig_business_account_id
		FROM tbl_social_account sa
		INNER JOIN tbl_post_platform pp
			ON sa.id = pp.social_account_id
		WHERE pp.id = @post_platform_id

        IF @@ROWCOUNT = 0
            SELECT 209 AS StatusCode, 'Page credentials update failed.' AS Message;

        RETURN;
    END

	/* =========================================================
		D → DEACTIVATE SOCIAL ACCOUNT
	========================================================= */
	IF (@flag = 'DE')
	BEGIN
		IF NOT EXISTS (SELECT 1 FROM tbl_user WHERE id = @user_id)
		BEGIN
			SELECT 201 AS StatusCode, 'User not found.' AS Message;
			RETURN;
		END

		IF NOT EXISTS (SELECT 1 FROM tbl_authentication_log 
						WHERE user_id = @user_id AND auth_code = @auth_code)
		BEGIN
			SELECT 202 AS StatusCode, 'Authentication Required.' AS Message;
			RETURN;
		END

		IF (@id IS NULL)
		BEGIN
			SELECT 400 AS StatusCode, 'Social account ID is required.' AS Message;
			RETURN;
		END

		IF NOT EXISTS (
			SELECT 1 FROM tbl_social_account
			WHERE id = @id 
				AND user_id = @user_id
				AND is_del = 'N'
		)
		BEGIN
			SELECT 205 AS StatusCode, 'Social account not found.' AS Message;
			RETURN;
		END

		UPDATE tbl_social_account
		SET 
			is_active = 'N',
			updated_date = GETDATE()
		WHERE id = @id AND is_active = 'Y' AND is_del = 'N';

		SELECT 200 AS StatusCode,
				'Social account deactivated successfully.' AS Message;

		RETURN;
	END

	/* =========================================================
		R → REACTIVATE SOCIAL ACCOUNT
	========================================================= */
	IF (@flag = 'RE')
	BEGIN
		IF NOT EXISTS (SELECT 1 FROM tbl_user WHERE id = @user_id)
		BEGIN
			SELECT 201 AS StatusCode, 'User not found.' AS Message;
			RETURN;
		END

		IF NOT EXISTS (SELECT 1 FROM tbl_authentication_log 
						WHERE user_id = @user_id AND auth_code = @auth_code)
		BEGIN
			SELECT 202 AS StatusCode, 'Authentication Required.' AS Message;
			RETURN;
		END

		IF (@id IS NULL)
		BEGIN
			SELECT 400 AS StatusCode, 'Social account ID is required.' AS Message;
			RETURN;
		END

		IF NOT EXISTS (
			SELECT 1 FROM tbl_social_account
			WHERE id = @id 
				AND user_id = @user_id
				AND is_del = 'N'
		)
		BEGIN
			SELECT 205 AS StatusCode, 'Social account not found.' AS Message;
			RETURN;
		END

		UPDATE tbl_social_account
		SET 
			is_active = 'Y',
			updated_date = GETDATE()
		WHERE id = @id AND is_active = 'N' AND is_del = 'N';

		SELECT 200 AS StatusCode,
				'Social account reactivated successfully.' AS Message;

		RETURN;
	END

	/* =========================================================
       R  : Remove social account of customer (soft delete)
    ========================================================= */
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

		IF (@id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Social account ID is required.' AS Message;
            RETURN;
        END

		IF NOT EXISTS (
            SELECT 1 FROM tbl_social_account
            WHERE id = @id AND is_del = 'N'
        )
        BEGIN
            SELECT 205 AS StatusCode, 'Social account not found.' AS Message;
            RETURN;
        END

		IF EXISTS (SELECT 1 FROM tbl_social_account WHERE id = @id AND is_del = 'Y')
		BEGIN
			SELECT 208 AS StatusCode, 'Social account already deleted.' AS Message;
		END

		UPDATE tbl_social_account
		SET is_del = 'Y' 
		WHERE id = @id AND user_id = @user_id AND is_del = 'N';

		RETURN;
	END

    /* =========================
       INVALID FLAG
    ========================= */
    SELECT 400 AS StatusCode, 'Invalid flag value.' AS Message;
END;
GO
