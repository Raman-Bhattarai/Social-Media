CREATE OR ALTER PROCEDURE sp_analytics
(
    @flag               CHAR(5),
    @post_platform_id   BIGINT,

    @impressions        BIGINT = NULL,
    @reach              BIGINT = NULL,
    @likes              BIGINT = NULL,
    @comments           BIGINT = NULL,
    @shares             BIGINT = NULL,
    @clicks             BIGINT = NULL,

    @fetched_at         DATETIME = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    /* ===============================
       I : Insert analytics (only once)
    =============================== */
    IF (@flag = 'I')
    BEGIN
        IF EXISTS (
            SELECT 1
            FROM tbl_analytics
            WHERE post_platform_id = @post_platform_id
              AND is_del = 'N'
        )
        BEGIN
            UPDATE tbl_analytics
			SET
				impressions = ISNULL(@impressions, impressions),
				reach       = ISNULL(@reach, reach),
				likes       = ISNULL(@likes, likes),
				comments    = ISNULL(@comments, comments),
				shares      = ISNULL(@shares, shares),
				clicks      = ISNULL(@clicks, clicks),
				fetched_at  = ISNULL(@fetched_at, GETDATE())
			WHERE post_platform_id = @post_platform_id
			  AND is_del = 'N';
			RETURN;
        END

        INSERT INTO tbl_analytics
        (
            post_platform_id,
            impressions,
            reach,
            likes,
            comments,
            shares,
            clicks,
            fetched_at
        )
        VALUES
        (
            @post_platform_id,
            ISNULL(@impressions, 0),
            ISNULL(@reach, 0),
            ISNULL(@likes, 0),
            ISNULL(@comments, 0),
            ISNULL(@shares, 0),
            ISNULL(@clicks, 0),
            ISNULL(@fetched_at, GETDATE())
        );
        RETURN;
    END

    /* ===============================
       U : Update analytics
    =============================== */
    IF (@flag = 'SI')
    BEGIN
        SELECT 
			impressions AS Impression,
			reach AS Reach,
			likes AS Likes,
			comments As Comments,
			shares AS Shares,
			clicks AS Clicks,
			fetched_at AS FetchedTime
		FROM tbl_analytics 
		WHERE post_platform_id = @post_platform_id 
		AND is_del = 'N';
		RETURN;
    END
END;
