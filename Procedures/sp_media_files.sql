ALTER PROCEDURE sp_media_files
(
    @flag           VARCHAR(2),
    @media_id       BIGINT = NULL,
    @user_id        INT = NULL,
	@auth_code		NVARCHAR(80) = NULL,
    @file_type      NVARCHAR(50) = NULL,
	@file_name		NVARCHAR(MAX) = NULL,
    @storage_path   NVARCHAR(MAX) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

	IF NOT EXISTS (SELECT 1 FROM tbl_user WHERE id = @user_id)
    BEGIN
        SELECT 201 AS StatusCode, 'User not found.' AS Message;
        RETURN;
    END

	IF NOT EXISTS (SELECT 1 FROM tbl_authentication_log WHERE user_id = @user_id AND auth_code = @auth_code)
	BEGIN
		SELECT 202 AS StatusCode, 'Authentication Failed.' AS Message;
		RETURN;
	END

    /* =========================
       FLAG VALIDATION
    ========================= */
    IF (@flag IS NULL OR LTRIM(RTRIM(@flag)) = '')
    BEGIN
        SELECT 400 AS StatusCode, 'Flag is required.' AS Message;
        RETURN;
    END

    /* =========================
       INSERT MEDIA FILE
    ========================= */
    IF (@flag = 'I')
    BEGIN
		IF (@user_id IS NULL
            OR @file_type IS NULL OR LTRIM(RTRIM(@file_type)) = ''
            OR @storage_path IS NULL OR LTRIM(RTRIM(@storage_path)) = '')
        BEGIN
            SELECT 203 AS StatusCode, 'Required fields are missing.' AS Message;
            RETURN;
        END

        IF (@file_type NOT IN ('IMAGE','GIF'))
        BEGIN
            SELECT 204 AS StatusCode, 'Invalid file type.' AS Message;
            RETURN;
        END

		-- Split comma-separated names and paths
        DECLARE @Names TABLE (idx INT IDENTITY(1,1), file_name NVARCHAR(100));
        DECLARE @Paths TABLE (idx INT IDENTITY(1,1), storage_path NVARCHAR(500));

		-- Split file_name
        DECLARE @pos INT = 0, @nextpos INT, @val NVARCHAR(255)
        WHILE LEN(@file_name) > 0
        BEGIN
            SET @nextpos = CHARINDEX(',', @file_name)
            IF @nextpos > 0
                SET @val = LTRIM(RTRIM(SUBSTRING(@file_name, 1, @nextpos - 1)))
            ELSE
                SET @val = LTRIM(RTRIM(@file_name))

            INSERT INTO @Names(file_name) VALUES (@val)

            IF @nextpos > 0
                SET @file_name = SUBSTRING(@file_name, @nextpos + 1, LEN(@file_name))
            ELSE
                BREAK
        END

        -- Split storage_path
        WHILE LEN(@storage_path) > 0
        BEGIN
            SET @nextpos = CHARINDEX(',', @storage_path)
            IF @nextpos > 0
                SET @val = LTRIM(RTRIM(SUBSTRING(@storage_path, 1, @nextpos - 1)))
            ELSE
                SET @val = LTRIM(RTRIM(@storage_path))

            INSERT INTO @Paths(storage_path) VALUES (@val)

            IF @nextpos > 0
                SET @storage_path = SUBSTRING(@storage_path, @nextpos + 1, LEN(@storage_path))
            ELSE
                BREAK
        END

        -- Insert into media table by matching index
        INSERT INTO tbl_mediafiles (user_id, file_type, file_name, storage_path, created_by)
        SELECT @user_id, @file_type, n.file_name, p.storage_path, @user_id
        FROM @Names n
        INNER JOIN @Paths p ON n.idx = p.idx

        SELECT
            200 AS StatusCode,
            'Media file inserted successfully.' AS Message;

        RETURN;
    END

    /* =========================
       UPDATE MEDIA FILE
    ========================= */
    IF (@flag = 'U')
    BEGIN
		IF (@media_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Media ID is required.' AS Message;
            RETURN;
        END

        IF NOT EXISTS (
            SELECT 1 FROM tbl_mediafiles
            WHERE id = @media_id AND user_id = @user_id AND is_del = 'N'
        )
        BEGIN
            SELECT 205 AS StatusCode, 'Media file not found for the user.' AS Message;
            RETURN;
        END

        UPDATE tbl_mediafiles
        SET
            file_type = ISNULL(@file_type, file_type),
			file_name = ISNULL(@file_name, file_name),
            storage_path = ISNULL(@storage_path, storage_path),
            updated_date = GETDATE(),
            updated_by = @user_id
        WHERE id = @media_id AND user_id = @user_id;

        SELECT 200 AS StatusCode, 'Media file updated successfully.' AS Message;
        RETURN;
    END

    /* =========================
       SELECT ALL MEDIA FILES
    ========================= */
    IF (@flag = 'S')
    BEGIN
        SELECT
            id AS MediaId,
            user_id AS UserId,
            file_type AS FileType,
			storage_path AS MediaPath,
            created_date AS CreatedDate
        FROM tbl_mediafiles
        WHERE is_del = 'N'
          AND user_id = @user_id
          AND (@file_type IS NULL OR file_type = @file_type)
        ORDER BY created_date DESC;

        RETURN;
    END

    /* =========================
       SELECT BY ID
    ========================= */
    IF (@flag = 'SI')
    BEGIN
        IF (@media_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Media ID is required.' AS Message;
            RETURN;
        END

        SELECT
            id AS MediaId,
            user_id AS UserId,
            file_type AS FileType,
			storage_path AS MediaPath,
            created_date AS CreatedDate
        FROM tbl_mediafiles
        WHERE id = @media_id
          AND user_id = @user_id
		  AND is_del = 'N';

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 206 AS StatusCode, 'Media file not found.' AS Message;
        END

        RETURN;
    END

    /* =========================
       SOFT DELETE
    ========================= */
    IF (@flag = 'R')
    BEGIN
        IF (@media_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Media ID is required.' AS Message;
            RETURN;
        END

        UPDATE tbl_mediafiles
        SET
            is_del = 'Y',
            updated_date = GETDATE(),
            updated_by = @user_id
        WHERE id = @media_id AND user_id = @user_id
          AND is_del = 'N';

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 207 AS StatusCode, 'Media file not found or already deleted.' AS Message;
            RETURN;
        END

        SELECT 200 AS StatusCode, 'Media file deleted successfully.' AS Message;
        RETURN;
    END

    /* =========================
       INVALID FLAG
    ========================= */
    SELECT 400 AS StatusCode, 'Invalid flag value.' AS Message;
END;
GO
