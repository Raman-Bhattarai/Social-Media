ALTER PROCEDURE sp_post_media
(
    @flag NVARCHAR(10),                 
    @id BIGINT = NULL,                  -- tbl_platform_media.id (used for SI / R)
    @post_platform_id BIGINT = NULL,         -- tbl_post_platform.id (USED FOR UPDATE)
    @media_id BIGINT = NULL,             
    @platform_media_id NVARCHAR(200) = NULL,
	@storage_path NVARCHAR(500) = NULL,
    @status NVARCHAR(20) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    /* =========================================================
       SI : SELECT BY ID
    ========================================================= */
    IF (@flag = 'SI')
    BEGIN
        IF (@id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Post media ID is required.' AS Message;
            RETURN;
        END

        SELECT
            pm.id AS PostMediaId,
            pm.media_id AS MediaId,
            pm.post_platform_id AS PostPlatformId,
            pm.platform_media_id AS PlatformMediaId,
            pm.status AS Status,
            pm.uploaded_date AS UploadedDate,
            mf.file_type AS FileType,
            mf.storage_path AS StoragePath
        FROM tbl_platform_media pm
        INNER JOIN tbl_mediafiles mf
            ON pm.media_id = mf.id
        WHERE pm.id = @id;

        RETURN;
    END

    /* =========================================================
       S : SELECT BY PLATFORM (optional but useful)
    ========================================================= */
    IF (@flag = 'S')
    BEGIN
        IF (@post_platform_id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Platform ID is required.' AS Message;
            RETURN;
        END

        SELECT
            pm.id AS PostMediaId,
            pm.media_id AS MediaId,
            pm.post_platform_id AS PostPlatformId,
            pm.platform_media_id AS PlatformMediaId,
            pm.status AS Status,
            pm.uploaded_date AS UploadedDate,
            mf.file_type AS FileType,
            mf.storage_path AS StoragePath
        FROM tbl_platform_media pm
        INNER JOIN tbl_mediafiles mf
            ON pm.media_id = mf.id
        WHERE pm.post_platform_id = @post_platform_id;

        RETURN;
    END

    /* =========================================================
       U : UPDATE BY post_platform_id
       Purpose: save platform_media_id after upload
    ========================================================= */
    IF (@flag = 'U')
    BEGIN
        UPDATE pm
		SET
			pm.platform_media_id = @platform_media_id,
			pm.status = ISNULL(@status, pm.status),
			pm.uploaded_date = GETUTCDATE()
		FROM tbl_platform_media pm
		JOIN tbl_mediafiles mf ON mf.id = pm.media_id
		WHERE pm.post_platform_id = @post_platform_id
		  AND mf.storage_path = @storage_path;

        IF (@@ROWCOUNT = 0)
        BEGIN
            SELECT 404 AS StatusCode, 'Post media mapping not found.' AS Message;
            RETURN;
        END
    END

	/* =========================================================
       SML : Select Platform Media Id List  
	   After platform media upload is done, list is needed to upload in LinkedIn and Twitter
    ========================================================= */
	IF (@flag = 'SML')
	BEGIN
		SELECT platform_media_id
		FROM tbl_platform_media
		WHERE post_platform_id = @post_platform_id
			AND status = 'UPLOADED'; -- optional but recommended   Returns multiple rows	
		RETURN;
	END

	/* =========================================================
       SMI : Select Platform Media Id
       Check is already uploaded so that previous id can be used in facebook.
    ========================================================= */
	IF (@flag = 'SMI')
	BEGIN
		SELECT pm.platform_media_id
		FROM tbl_platform_media pm
		INNER JOIN tbl_mediafiles mf
			ON pm.media_id = mf.id
		WHERE pm.post_platform_id = @post_platform_id
		  AND mf.storage_path = @storage_path
		  AND pm.uploaded_date >= DATEADD(DAY, -2, GETUTCDATE());

		RETURN;
	END

    /* =========================================================
       R : REMOVE MEDIA FROM PLATFORM POST
    ========================================================= */
    IF (@flag = 'R')
    BEGIN
        IF (@id IS NULL)
        BEGIN
            SELECT 400 AS StatusCode, 'Post media ID is required.' AS Message;
            RETURN;
        END

        DELETE FROM tbl_platform_media
        WHERE id = @id;

        SELECT 200 AS StatusCode, 'Post media removed successfully.' AS Message;
        RETURN;
    END

    /* =========================================================
       INVALID FLAG
    ========================================================= */
    SELECT 400 AS StatusCode, 'Invalid flag value.' AS Message;
END;
GO
