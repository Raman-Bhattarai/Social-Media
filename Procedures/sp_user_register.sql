CREATE OR ALTER PROCEDURE [dbo].[sp_user_register]
    @com_id NVARCHAR(20),
    @email NVARCHAR(250),
    @password NVARCHAR(250),
    @full_name NVARCHAR(250),
    @contact NVARCHAR(250),
    @address NVARCHAR(250) = NULL,
    @user_image NVARCHAR(250) = NULL,
    @role NVARCHAR(50) = NULL,
	@status NVARCHAR(50) = NULL,
    @notification_token NVARCHAR(250) = NULL,
    @login_source NCHAR(1) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        -- Check if email already exists
        IF EXISTS (SELECT 1 FROM tbl_user WHERE email = @email AND is_del != 'Y')
        BEGIN
            SELECT 201 AS StatusCode, 'Email already exists' AS Message;
            RETURN;
        END;
        -- Check if contact already exists
        IF @contact IS NOT NULL AND EXISTS (SELECT 1 FROM tbl_user WHERE contact = @contact AND is_del != 'Y')
        BEGIN
            SELECT 202 AS StatusCode, 'Phone number already exists' AS Message;
            RETURN;
        END;
 
        -- Generate user ID
        DECLARE @new_user_code NVARCHAR(250);
        DECLARE @user_count INT;
        SELECT @user_count = COUNT(*) + 1 
        FROM tbl_user 
        WHERE com_id = @com_id AND YEAR(created_date) = YEAR(GETDATE());
        SET @new_user_code = @com_id + '-' + CAST(YEAR(GETDATE()) AS NVARCHAR(4)) + 
                                RIGHT('0000' + CAST(@user_count AS NVARCHAR(4)), 4);
 
 
        -- Insert record with temporary customer_id as NULL
        INSERT INTO tbl_user (
            com_id,
			user_code,
            full_name,
            user_image,
            address,
            contact,
            email,
            role,
            status,
            password,
            notification_token,
            last_login_date,
            login_source,
            is_blocked,
            login_fail_count,
            is_active,
            created_by,
            updated_by,
            created_date,
            updated_date,
            is_del
        )
        VALUES (
            @com_id,
			@new_user_code,
            @full_name,
            @user_image,
            @address,
            @contact,
            @email,
            ISNULL(@role, 'Customer'),
            'A',
            CASE WHEN @password IS NOT NULL THEN PWDENCRYPT(@password) ELSE NULL END,
            @notification_token,
            GETDATE(),
            @login_source,
            'N',
            0,
            'Y',
            1,
            1,
            GETDATE(),
            GETDATE(),
            'N'
        );
        SELECT 200 AS StatusCode, 'Success' AS Message;
    END TRY
    BEGIN CATCH
        SELECT 500 AS StatusCode, 'Error occurred: ' + ERROR_MESSAGE() AS Message;
    END CATCH
END;
