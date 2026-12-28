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
    public class ScheduleRepository : IScheduleRepository
    {
        // Gets all tasks that are pending. Only those tasks are returned whose scheduled posting time has occurred.
        // Only those scheduled tasks are returned which are Pending (not Processing, Posted and Failed).
        public Task<IEnumerable<ScheduledPostPayload>> GetDuePostsAsync() =>
            DBHelper.RunProc<ScheduledPostPayload>(
                "sp_worker_schedules",
                new { flag = "DUE" }
            );

        // When a schedule, among those which are due for posting is taken for posting then it is marked Processing.
        public Task MarkProcessing(long schedule_id)
        {
            var sql = "sp_worker_schedules";
            var parameters = new DynamicParameters();

            parameters.Add("@flag", "PROCESSING");
            parameters.Add("@schedule_id", schedule_id);

            return DBHelper.RunProcWithoutReturn(sql, parameters);
        }

        // When a processing schedule is Posted successfully then it is marked Posted.
        public Task MarkPosted(long schedule_id) =>
            DBHelper.RunProcWithoutReturn(
                "sp_worker_schedules",
                new { flag = "POSTED", schedule_id }
            );

        // When a processing schedule fails during Posting then it is marked Failed.
        public Task MarkFailed(long schedule_id) =>
            DBHelper.RunProcWithoutReturn(
                "sp_worker_schedules",
                new { flag = "FAILED", schedule_id}
            );
    }
}
