using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.Model
{
	public class IdModel
	{
		public int Id { get; set; }
	}
	
    public class PostsModel
    {
        public int? PostID { get; set; }
        public string Flag { get; set; }
        public int UserID { get; set; }
        public string AuthCode { get; set; }
        public string? PostContent { get; set; }
        public string? MediaType { get; set; }
        public string? ScheduleType { get; set; }
        public string? ScheduledAt { get; set; }
        public List<IdModel>? MediaID { get; set; }
		public List<IdModel>? PlatformID { get; set; }
    }

    public class PostResponse : CommonResponse
    {
        public List<dynamic>? PostList { get; set; }
    }

    public class SchedulesModel
    {
        public string Flag { get; set; }
        public int UserID { get; set; }
        public string AuthCode { get; set; }
        public int? ScheduleID { get; set; }
        public int? PostPlatformID { get; set; }
        public string? ScheduleType { get; set; }
        public string? ScheduledAt { get; set; }
        public string? Status { get; set; }
    }
    public class SchedulesResponse : CommonResponse
    {
        public List<dynamic>? SchedulesList { get; set; }
    }

    public class PostPlatformModel
    {
        public int? UserID { get; set; }
        public string? AuthCode { get; set; }
        public string? Flag { get; set; }
        public int? PostPlatformID { get; set; }
        public int? PostID { get; set; }
        public int? SocialID { get; set; }
        public string? PlatformPostID { get; set; }
        public string? PlatformContent { get; set; }
    }
    public class PostPlatformResponse : CommonResponse
    {
        public List<dynamic>? PostPlatformList { get; set; }
    }
}
