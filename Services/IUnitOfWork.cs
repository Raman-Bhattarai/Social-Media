using Services.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services
{
    public interface IUnitOfWork
    {
        IAuthInterface authService { get; }
        IPostsInterface postsService { get; }
        IAnalyticsInterface analyticsService { get; }
        IPlatformInterface platformService { get; }
        IMediaInterface mediaService { get; }
    }
}