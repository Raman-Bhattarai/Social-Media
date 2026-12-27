CREATE OR ALTER PROCEDURE sp_job_logs
(
    @flag            NVARCHAR(10),
    @job_id          BIGINT = NULL,
    @job_type        NVARCHAR(50) = NULL,
    @reference_type  NVARCHAR(50) = NULL,
    @reference_id    BIGINT = NULL,
    @job_status      NVARCHAR(20) = NULL,
    @message         NVARCHAR(MAX) = NULL,
    @created_by      BIGINT = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    -- INSERT job log
    IF (@flag = 'I')
    BEGIN
        INSERT INTO tbl_joblogs
        (
            job_type,
            reference_type,
            reference_id,
            job_status,
            message_obtained,
            started_at,
            created_by
        )
        VALUES
        (
            @job_type,
            @reference_type,
            @reference_id,
            @job_status,
            @message,
            GETDATE(),
            @created_by
        );

        SELECT SCOPE_IDENTITY() AS id;
    END

    -- UPDATE status (SUCCESS / FAILED)
    ELSE IF (@flag = 'U')
    BEGIN
        UPDATE tbl_joblogs
        SET
            job_status = @job_status,
            message_obtained = @message,
            completed_at = GETDATE()
        WHERE id = @job_id;
    END
END;
