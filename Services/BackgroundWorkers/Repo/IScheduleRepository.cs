using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.BackgroundWorkers.Repo
{
    public interface IScheduleRepository
    {
        Task<IEnumerable<ScheduledPostPayload>> GetDuePostsAsync();
        Task MarkProcessing(long schedule_id);
        Task MarkPosted(long schedule_id);
        Task MarkFailed(long schedule_id);
    }
}
