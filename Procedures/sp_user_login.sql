CREATE OR ALTER PROCEDURE [dbo].[sp_user_login]
    @email NVARCHAR(250),
	@comid NVARCHAR(50),
	@devicename NVARCHAR(50) = NULL,
    @password NVARCHAR(250),
    @notification_token NVARCHAR(250) = NULL,
    @source NVARCHAR(50) = 'Mobile',
    @login_source NVARCHAR(100) = 'App',
    @device_id NVARCHAR(100) = NULL,
    @imgurl NVARCHAR(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE 
        @user_id INT,
        @stored_password NVARCHAR(250),
        @is_blocked CHAR(1),
		@login_fail_count BIGINT;

        ------------------------------------------------------------------
        -- NORMAL ADMIN LOGIN USING PWD_COMPARE
        ------------------------------------------------------------------
    SELECT
        @user_id = id,
        @stored_password = password,
		@is_blocked = is_blocked,
		@login_fail_count = login_fail_count
    FROM tbl_user
    WHERE email = @email
        AND is_del = 'N';

    IF @user_id IS NULL
    BEGIN
        SELECT 201 AS StatusCode, 'User does not exist.' AS Message;
        RETURN;
    END;

	-- Check if user is blocked
    IF @is_blocked = 'Y'
    BEGIN
        SELECT 203 AS StatusCode, 'Your account has been blocked. Please contact support.' AS Message;
        RETURN;
    END;

    -- Use PWD_COMPARE to verify password
    IF PWDCOMPARE(@password, @stored_password) <> 1
    BEGIN
        -- Increment failed attempts
		UPDATE tbl_user
		SET login_fail_count = ISNULL(login_fail_count, 0) + 1,
			updated_date = CONVERT(NVARCHAR, GETDATE(), 120)
		WHERE id = @user_id;

		-- Check if should block account after 5 failed attempts
		IF (ISNULL(@login_fail_count, 0) + 1) >= 5
		BEGIN
			UPDATE tbl_user 
			SET is_blocked = 'Y',
				updated_date = CONVERT(NVARCHAR, GETDATE(), 120)
			WHERE id = @user_id;

			SELECT 204 AS StatusCode, 'Too many failed attempts. Your account has been blocked.' AS Message;
			RETURN;
		END

		SELECT 202 AS StatusCode, 
			   'Invalid password. ' + CAST(5 - (ISNULL(@login_fail_count, 0) + 1) AS NVARCHAR) + ' attempts remaining.' AS Message;
		RETURN;
    END;

	-- Reset failed attempts on successful login
    UPDATE tbl_user
    SET login_fail_count = 0,
        is_blocked = 'N',
        updated_date = CONVERT(NVARCHAR, GETDATE(), 120)
    WHERE id = @user_id
		AND is_del = 'N';

    ------------------------------------------------------------------
    -- GENERATE AUTH CODE
    ------------------------------------------------------------------
    DECLARE @auth_code NVARCHAR(60) = REPLACE(NEWID(), '-', '');

    -- Update or insert authentication log
    IF EXISTS (SELECT 1 FROM tbl_authentication_log WHERE user_id = @user_id AND com_id = @comid)
    BEGIN
        UPDATE tbl_authentication_log
        SET 
			com_id = @comid,
            auth_code = @auth_code,
            source = @source,
            device_id = @device_id,
			imei_code = @devicename,
            authentication_date = GETDATE(),
            Status = 'A',
            login_source = @login_source
        WHERE user_id = @user_id;
    END
    ELSE
    BEGIN
        INSERT INTO tbl_authentication_log
        (
			com_id,
            user_id,
            auth_code,
            source,
            device_id,
			imei_code,
            authentication_date,
            Status,
            login_source
        )
        VALUES
        (
			@comid,
            @user_id,
            @auth_code,
            @source,
            @device_id,
			@devicename,
            GETDATE(),
            'A',
            @login_source
        );
    END;

    -- Return user details with success status
    SELECT 
        @auth_code AS AuthCode,
        u.id AS UserID,
		a.com_id as ComID,
        u.full_name AS FullName,
        u.email AS Email,
        u.contact AS Contact,
		a.imei_code as DeviceName,
        u.role AS Role,
		u.status AS Status,
		u.address AS Address,
        CASE 
            WHEN u.user_image IS NOT NULL THEN @imgurl + 'photo/user/' + u.user_image
            ELSE NULL
        END AS UserImage,
        u.created_date AS CreatedDate
    FROM tbl_user u
	LEFT JOIN tbl_authentication_log a ON u.id = a.user_id
    WHERE u.id = @user_id;
END;