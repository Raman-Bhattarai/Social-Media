using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.BackgroundWorkers.Schedulers
{
    public interface IScheduleProcessor
    {
        Task ProcessDueSchedules(CancellationToken token);
    }
}
