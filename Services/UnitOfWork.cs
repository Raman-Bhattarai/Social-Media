using Services.Interface;
using Services.Service;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services
{
    public class UnitOfWork : IUnitOfWork
    {
        public IAuthInterface authService { get; }
        public IPostsInterface postsService { get; }
        public IAnalyticsInterface analyticsService { get; }
        public IPlatformInterface platformService { get; }
        public IMediaInterface mediaService { get; }

        public UnitOfWork(
            IAuthInterface _authService,
            IPostsInterface _postsService,
            IAnalyticsInterface _analyticsService,
            IPlatformInterface _platformService,
            IMediaInterface _mediaService
        )
        {
            authService = _authService;
            postsService = _postsService;
            analyticsService = _analyticsService;
            platformService = _platformService;
            mediaService = _mediaService;
        }
    }
}
