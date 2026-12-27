using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.PostCredentials
{
    public class JobLogModel
    {
        public string JobType { get; set; }
        public string? ReferenceType { get; set; }
        public long? ReferenceId { get; set; }
        public string? Message { get; set; }
        public long? CreatedBy { get; set; }
    }
}
