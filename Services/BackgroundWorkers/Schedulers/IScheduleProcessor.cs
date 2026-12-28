using Hangfire;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.BackgroundWorkers.Schedulers
{
    public interface IScheduleProcessor
    {
        [DisableConcurrentExecution(timeoutInSeconds: 1)]
        [AutomaticRetry(Attempts = 0, OnAttemptsExceeded = AttemptsExceededAction.Delete)]
        Task ProcessDueSchedules(CancellationToken token);
    }
}
