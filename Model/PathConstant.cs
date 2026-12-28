using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Model
{
    public class PathConstant
    {
        // Used to store Customer Image
        public static string file_loc(string ComID)
        {
            return "C:\\easysoft\\assets\\elitesocial\\" + ComID + "\\";
        }
        public static string file_url(string ComID)
        {
            return "https://testing.esnep.com/assets/elitesocial/" + ComID + "/";
        }

        // Used to store Post Image for each users
        public static string media_loc(int UserID, string FileType)
        {
            return "C:\\easysoft\\assets\\elitesocial\\medias\\" + UserID + "\\" + FileType + "\\";
        }
        public static string media_url(int UserID, string FileType, string FileName)
        {
            return "https://testing.esnep.com/assets/elitesocial/medias/" + UserID + "/" + FileType + "/" + FileName;
        }

        // Used to store Logo of platform
        public static string file_loc_logo()
        {
            return "C:\\easysoft\\assets\\elitesocial\\icon\\";
        }

        public static string media_path_from_url(string url)
        {
            const string root = "https://testing.esnep.com/assets/elitesocial/medias/";
            if (!url.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Unexpected media URL");

            return @"C:\easysoft\assets\elitesocial\medias\" + url[root.Length..].Replace('/', '\\');
        }

        public static string file_url_logo()
        {
            return "https://testing.esnep.com/assets/elitesocial/icon/";
        }
    }
}