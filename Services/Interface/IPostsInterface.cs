using Model.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Interface
{
    public interface IPostsInterface
    {
        Task<PostResponse> Post(PostsModel request);
        Task<PostPlatformResponse> PostPlatform(PostPlatformModel request);
        Task<SchedulesResponse> Schedules(SchedulesModel request);
    }
}
