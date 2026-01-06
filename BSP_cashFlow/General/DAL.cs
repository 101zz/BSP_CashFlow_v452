using System;
using System.Data;
using System.Data.SqlClient;

namespace BSP_cashFlow.General
{
    class DAL
    {
        //private static string connstr = Globals.MainConnectionStr;
        string connstr = string.Empty;
        string acntConnStr;
        string holdingsConnStr;

        private SqlConnection _conn;
        //public SqlTransaction transaction;

        public DAL()
        {
        }

        public SqlConnection db_connection
        {
            get
            {
                return _conn;
            }
        }
                
        public bool ConnectToDB(string conn)
        {
            connstr = conn;
            if (_conn == null)
                _conn = new SqlConnection(connstr);
            else
            {
                disconnectFromDB();
                _conn = new SqlConnection(connstr);
            }
            
            try
            {
                _conn.Open();
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }

            if (_conn.State == ConnectionState.Open)
                return true;
            else
                return false;
        }
        public void disconnectFromDB()
        {
            try
            {
                _conn.Close();
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }

        public DataSet sp_get_cashflow(SqlConnection conn, string acnt, DateTime from_dt, int months)
        {
            using (SqlCommand sqlcmd = new SqlCommand("proc_cash_flow", conn))
            {
                sqlcmd.CommandType = CommandType.StoredProcedure;
                sqlcmd.Parameters.AddWithValue("@from_dt", from_dt);
                sqlcmd.Parameters.AddWithValue("@acnt_name", acnt);
                sqlcmd.Parameters.AddWithValue("@month_view", months);

                if (conn.State != ConnectionState.Open)
                    conn.Open();

                DataSet ds_result = new DataSet();
                SqlDataAdapter da = new SqlDataAdapter(sqlcmd);
                IDataParameter[] parameters = da.GetFillParameters();
                da.Fill(ds_result);
                return ds_result;
            }
        }
        
        public DataTable query_get_funds_by_status(SqlConnection conn, string status)
        {
            //string queryString = string.Format("SELECT {0} = {0} FROM Administrative where {0} is not null and {0} <> '' and left({0}, 4) <> '#N/A' Group BY {0} order by 1", col);
            string queryString = "select fund = fund_name from hfr_acce_new.dbo.Scheduler where status = @status order by fund"; //'approved'

            SqlCommand sqlcmd = new SqlCommand(queryString, conn);
            sqlcmd.Parameters.AddWithValue("@status", status);

            if (conn.State != ConnectionState.Open)
                conn.Open();

            DataTable dt = new DataTable();
            SqlDataAdapter da = new SqlDataAdapter(sqlcmd);
            da.Fill(dt);

            return dt;
        }
        
    }
}
