using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Helper.DBHelper
{
    public class DBCon
    {
        //public static string MainString = "Server=WIN-\SQLEXPRESS;Database=...;user id=**;password=****;MultipleActiveResultSets=true;";
        public static string MainString = "Server=WIN-\\SQLEXPRESS;Database=socialmediaDB;user id=**;password=****;MultipleActiveResultSets=true;Encrypt=false;";

        //public static string ConnectionString= "Server=WIN-PPQN8\\SQLEXPRESS;Database=...;user id=**;password=****;MultipleActiveResultSets=true;Encrypt=false;";
        public static string ConnectionString = "Server=WIN-PQN8\\SQLEXPRESS;Database=socialmediaDB;user id=**;password=****;MultipleActiveResultSets=true";

        //public static string ConnectionString = "Server=DESKTOP-TRLUODL; Database=...; Trusted_Connection=True; TrustServerCertificate=True;";

        public static string MainConnectionString(string sname, string dbanme, string uid, string upwd)
        {
            string conn = "Server=" + sname + ";Database=" + dbanme + ";user id=" + uid + "; password=" + upwd + "; MultipleActiveResultSets=true;Encrypt=false";
            return conn;
        }
    }
}
