ALTER PROCEDURE [dbo].[sp_user_logout]
    @user_id INT,
    @auth_code NVARCHAR(60),
    @com_id NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY

        -- Check if authentication record exists and is active
        IF NOT EXISTS (
            SELECT 1 
            FROM tbl_authentication_log
            WHERE user_id = @user_id
              AND auth_code = @auth_code
              AND com_id = @com_id
              AND Status = 'A'
        )
        BEGIN
            SELECT 201 AS StatusCode, 'Invalid session or already logged out.' AS Message;
            RETURN;
        END;

        -- Update authentication log to inactive
        UPDATE tbl_authentication_log
        SET 
            Status = 'I',
			auth_code = NULL,
            logoutdate = GETDATE()
        WHERE user_id = @user_id
          AND auth_code = @auth_code
          AND com_id = @com_id;

        SELECT 200 AS StatusCode, 'Logout successful.' AS Message;

    END TRY
    BEGIN CATCH
        SELECT 500 AS StatusCode, 
               'Error occurred: ' + ERROR_MESSAGE() AS Message;
    END CATCH
END;
