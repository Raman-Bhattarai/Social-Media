ALTER   PROCEDURE [dbo].[sp_user_password_update]
(
    @userid INT,
    @flag NVARCHAR(4),
    @auth_code NVARCHAR(100) = NULL,
    @old_password NVARCHAR(MAX) = NULL,
    @new_password NVARCHAR(MAX) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

	DECLARE @stored_password NVARCHAR(MAX);

    -- Check if user exists
    IF NOT EXISTS (SELECT 1 FROM tbl_user WHERE id = @userid)
    BEGIN
        SELECT 201 AS StatusCode, 'User does not exist.' AS Message;
        RETURN;
    END

    -- Validate authentication
    IF NOT EXISTS (SELECT 1 FROM tbl_authentication_log WHERE user_id = @userid AND auth_code = @auth_code)
    BEGIN
        SELECT 203 AS StatusCode, 'AuthCode does not exist. Please log in again.' AS Message;
        RETURN;
    END

	SELECT
        @stored_password = password
    FROM tbl_user
    WHERE id = @userid
        AND is_del = 'N';

    -- Compare input old password hash with stored hash
    IF PWDCOMPARE(@old_password, @stored_password) <> 1
    BEGIN
        SELECT 202 AS StatusCode, 'Current password does not match.' AS Message;
        RETURN;
    END;

    -- Update password if flag = 'UP'
    IF @flag = 'UP'
    BEGIN
        IF @new_password IS NULL
        BEGIN
            SELECT 400 AS StatusCode, 'New password cannot be null.' AS Message;
            RETURN;
        END

        -- Store hash as VARBINARY
        UPDATE tbl_user
        SET password = PWDENCRYPT(@new_password),
            updated_by = @userid,
            updated_date = GETDATE()
        WHERE id = @userid AND is_del = 'N';

        SELECT 200 AS StatusCode, 'Password updated successfully.' AS Message;
        RETURN;
    END

    SELECT 400 AS StatusCode, 'Invalid flag or missing parameters.' AS Message;
END
