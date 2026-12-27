CREATE OR ALTER   PROCEDURE [dbo].[sp_user_profile_update]
    @comid NVARCHAR(250),
    @userid INT,
    @flag NVARCHAR(4),
    @auth_code NVARCHAR(50) = NULL,
	@full_name NVARCHAR(250) = NULL,
    @user_image NVARCHAR(250) = NULL,
    @address NVARCHAR(250) = NULL,
    @contact NVARCHAR(50) = NULL,
    @email NVARCHAR(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- Check if the customer exists
    IF NOT EXISTS (SELECT 1 FROM tbl_user WHERE id = @userid)
    BEGIN
        SELECT 201 AS StatusCode, 'User does not exist.' AS Message;
        RETURN;
    END

    -- Validate customer Auth
    IF NOT EXISTS (SELECT 1 FROM tbl_authentication_log WHERE user_id = @userid AND auth_code = @auth_code)
    BEGIN
        SELECT 202 AS StatusCode, 'AuthCode does not exist. Please log in again.' AS Message;
        RETURN;
    END

	IF @flag = 'U'
    BEGIN
        -- Check if email already exists (excluding current customer)
        IF EXISTS (SELECT 1 FROM tbl_user 
                   WHERE email = @email AND ID != @userid AND is_del = 'N')
        BEGIN
            SELECT 203 AS StatusCode, 'Email already exists.' AS Message;
            RETURN;
        END

        -- Check if contact already exists (excluding current customer)
        IF EXISTS (SELECT 1 FROM tbl_user 
                   WHERE contact = @contact AND ID != @userid AND is_del = 'N')
        BEGIN
            SELECT 204 AS StatusCode, 'Contact number already exists.' AS Message;
            RETURN;
        END

        UPDATE tbl_user
        SET 
            full_name = CASE 
                           WHEN @full_name = '' THEN NULL
                           WHEN @full_name IS NULL THEN full_name
                           ELSE @full_name
                        END,
            user_image = CASE 
                       WHEN @user_image = '' THEN NULL
                       WHEN @user_image IS NULL THEN user_image
                       ELSE @user_image
                    END,
            address = CASE 
                         WHEN @address = '' THEN NULL
                         WHEN @address IS NULL THEN address
                         ELSE @address
                      END,
            contact = CASE 
                         WHEN @contact = '' THEN NULL
                         WHEN @contact IS NULL THEN contact
                         ELSE @contact
                      END,
            email = CASE 
                       WHEN @email = '' THEN NULL
                       WHEN @email IS NULL THEN email
                       ELSE @email
                    END,
            updated_by = @userid,
            updated_date = GETDATE()
        WHERE ID = @userid
          AND is_del = 'N';

        SELECT 200 AS StatusCode, 'Customer updated successfully.' AS Message;
        RETURN;
    END

	SELECT 400 AS StatusCode, 'Invalid flag or missing parameters.' AS Message;
END