using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace Helper.DBHelper
{
    public static class DBHelper
    {
        public static SqlConnection GetConnection()
        {
            var sqlconnection = new SqlConnection(DBCon.ConnectionString);
            sqlconnection.Open();
            return sqlconnection;
        }

        public async static Task<IEnumerable<T>> RunProc<T>(string sql, object? param = null)
        {
            using (var conn = GetConnection())
            {
                var data = await conn.QueryAsync<T>(sql, param, commandType: CommandType.StoredProcedure);
                return data;

            }
        }

        public static async Task<T> RunProcScalar<T>(string sql, object? param = null)
        {
            using (var conn = GetConnection())
            {
                var data = await conn.ExecuteScalarAsync<T>(sql, param, commandType: CommandType.StoredProcedure);
                return data;
            }
        }

        public static async Task RunProcWithoutReturn(string sql, object? param=null)
        {
            using (var conn = GetConnection())
            {
                await conn.ExecuteAsync(sql, param, commandType: CommandType.StoredProcedure);
            }
        }

        public static async Task<T?> RunProcFirstOrDefault<T>(string sql, object? param = null)
        {
            using (var conn = GetConnection())
            {
                return await conn.QueryFirstOrDefaultAsync<T>(
                    sql,
                    param,
                    commandType: CommandType.StoredProcedure
                );
            }
        }
    }
}
