using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.BackgroundWorkers.Repo
{
    public interface ICryptoInterface
    {
        string Encrypt(string plainText);
        string Decrypt(string cipherText);
    }
}
