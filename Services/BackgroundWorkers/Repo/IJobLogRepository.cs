using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.BackgroundWorkers.Repo
{
    public interface IJobLogRepository
    {
        Task<long> StartJobAsync(JobLogModel log);
        Task CompleteJobAsync(long id, string status, string? message);
    }
}
