using Dapper;
using Helper.DBHelper;
using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.BackgroundWorkers.Repo
{
    public class JobLogRepository : IJobLogRepository
    {
        // Create a new job log. Stores job log in DB.
        public Task<long> StartJobAsync(JobLogModel log) =>
            DBHelper.RunProcScalar<long>(
                "sp_job_logs",
                new
                {
                    flag = "I",
                    job_type = log.JobType,
                    reference_type = log.ReferenceType,
                    reference_id = log.ReferenceId,
                    job_status = "STARTED",
                    message = log.Message,
                    created_by = log.CreatedBy
                }
            );

        // Updates the created job log based on success status.
        public Task CompleteJobAsync(long job_id, string status, string? message) =>
            DBHelper.RunProcWithoutReturn(
                "sp_job_logs",
                new
                {
                    flag = "U",
                    job_id,
                    job_status = status,
                    message
                }
            );
    }
}
