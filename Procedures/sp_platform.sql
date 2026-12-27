ALTER PROCEDURE sp_platform
(
	@userid			INT = NULL,
    @flag           NVARCHAR(5),
    @platform_id    INT = NULL,
    @platform_name  NVARCHAR(100) = NULL,
	@client_id		NVARCHAR(200) = NULL,
	@client_secret	NVARCHAR(200) = NULL,
	@imgurl			NVARCHAR(200) = NULL,
	@icon			NVARCHAR(100) = NULL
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
	
	IF (@userid IS NULL OR NOT EXISTS (SELECT 1 FROM tbl_user WHERE id = @userid AND is_del = 'N' AND is_blocked = 'N')
	BEGIN
		SELECT 400 AS StatusCode, 'User does not exists' AS Message;
		RETURN;
	END

    /* =========================
       INSERT
    ========================= */
    IF (@flag = 'I')
    BEGIN
        IF (@platform_name IS NULL OR LTRIM(RTRIM(@platform_name)) = '')
        BEGIN
            SELECT 400 AS StatusCode, 'Platform name is required.' AS Message;
            RETURN;
        END

        IF EXISTS (
            SELECT 1 FROM tbl_platforms
            WHERE platform_name = @platform_name
			AND is_active = 'Y'
        )
        BEGIN
            SELECT 201 AS StatusCode, 'Platform already exists.' AS Message;
            RETURN;
        END

        INSERT INTO tbl_platforms
        (
            platform_name,
            icon,
            client_id,
            client_secret,
            is_active
        )
        VALUES
        (
            @platform_name,
            @icon,
            @client_id,
            @client_secret,
            'Y'
        );

        SELECT 200 AS StatusCode, 'Platfrom insert successful.' AS Message;
        RETURN;
    END

    /* =========================
       UPDATE
    ========================= */
    IF (@flag = 'U')
    BEGIN
        IF (@platform_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Platform ID is required for update.' AS Message;
            RETURN;
        END

        IF NOT EXISTS (
            SELECT 1 FROM tbl_platforms
            WHERE id = @platform_id AND is_active = 'Y'
        )
        BEGIN
            SELECT 202 AS StatusCode, 'Platform not found.' AS Message;
            RETURN;
        END

		IF EXISTS (
			SELECT 1 FROM tbl_platforms
			WHERE platform_name = @platform_name
			  AND id <> @platform_id
			  AND is_active = 'Y'
		)
		BEGIN
			SELECT 201 AS StatusCode, 'Platform name already exists.' AS Message;
			RETURN;
		END
		
        UPDATE tbl_platforms
        SET
            platform_name  = ISNULL(@platform_name, platform_name),
            icon           = ISNULL(@icon, icon),
            client_id      = ISNULL(@client_id, client_id),
            client_secret  = ISNULL(@client_secret, client_secret)
        WHERE id = @platform_id;

        SELECT 200 AS StatusCode, 'Platfrom update successful.' AS Message;

        RETURN;
    END

    /* =========================
       SELECT ALL
    ========================= */
    IF (@flag = 'S')
    BEGIN
        SELECT
            id AS PlatformID,
            platform_name AS PlatformName,
            CASE 
                WHEN @imgurl IS NOT NULL THEN @imgurl + icon
                ELSE icon
            END AS PlatformIcon,
            is_active AS IsActive
        FROM tbl_platforms
        WHERE is_active = 'Y'
        ORDER BY id DESC;

        RETURN;
    END

    /* =========================
       SELECT BY ID
    ========================= */
    IF (@flag = 'SI')
    BEGIN
        IF (@platform_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Platform ID is required.' AS Message;
            RETURN;
        END

        SELECT
            id AS PlatformID,
            platform_name AS PlatformName,
            CASE 
                WHEN @imgurl IS NOT NULL THEN @imgurl + icon
                ELSE icon
            END AS PlatformIcon,
            is_active AS IsActive
        FROM tbl_platforms
        WHERE id = @platform_id
          AND is_active = 'Y';

        IF @@ROWCOUNT = 0
            SELECT 203 AS StatusCode, 'Platform not found.' AS Message;

        RETURN;
    END

    /* =========================
       SOFT DELETE
    ========================= */
    IF (@flag = 'R')
    BEGIN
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
            SELECT 204 AS StatusCode, 'Platform not found or already deleted.' AS Message;
            RETURN;
        END

        UPDATE tbl_platforms
        SET is_active = 'N'
        WHERE id = @platform_id;

        SELECT 200 AS StatusCode, 'Platform deleted successfully.' AS Message;
        RETURN;
    END

    /* =========================
       INVALID FLAG
    ========================= */
    SELECT 400 AS StatusCode, 'Invalid flag value.' AS Message;
END;
GO
