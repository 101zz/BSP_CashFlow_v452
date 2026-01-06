using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Configuration;

namespace BSP_cashFlow
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            string portfolio = string.Empty;
            string connStr = string.Empty;
            string user_id = string.Empty;
            int argsLen = args.Length;
            if (argsLen > 0)
            {
                //string my_args = string.Empty;
                //foreach (string item in args)
                //    my_args += item + "\n";
                //MessageBox.Show(my_args);
                user_id = args[0];
                portfolio = args[1];
                connStr = args[2];
            }
            else
            {
                portfolio = "BSP FoF MS"; // "BSP FoF MS"; //"BSP LS FoF"; // "BSP FoF MS"; // "IY Consolidated";// "BSP FoF MS"; // "bsp st fof";  //"bsp fusion fof"; //"bsp ar fof lp class f"; // "bsp st fof";  //"bsp fof ms"; //"bsp fof quattro"; //"zvika_test"; 
                user_id = "zvika";
                connStr = "server=SRV2012\\SQLEXPRESS;Database=accounts;User Id=sa;Password=Funds11;Timeout=600;"; //"server=SRV2012\\SQLEXPRESS;Database=hfr_acce_new;User Id=sa;Password=Funds11;Timeout=600;";                          
                
            }
            
            set_globals(user_id, portfolio, connStr);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            //Application.Run(new Form1());
            //Application.Run(new Form2());
            //Application.Run(new Form3());
            //Application.Run(new Form4());
            Application.Run(new Form5());
        }

        static private void set_globals(string user_id, string portfolio, string conn_str)
        {
            int isLocal = int.Parse(@ConfigurationManager.AppSettings["IsLocal"]);
            General.Globals.IsLocal = isLocal;
            
            General.Globals.user_id = user_id;
            General.Globals.portfolio = portfolio;
            General.Globals.AcntConnectionStr = conn_str;
            //General.Globals.MainConnectionStr = conn_str;
            if (isLocal == 1)
            {
                //General.Globals.MainConnectionStr = ConfigurationManager.ConnectionStrings["LocalMainDBConnection"].ConnectionString;
                //General.Globals.MainOleConnectionStr = ConfigurationManager.ConnectionStrings["LocalOleMainDBConnection"].ConnectionString;
                //General.Globals.AcntConnectionStr = ConfigurationManager.ConnectionStrings["LocalAcntDBConnection"].ConnectionString;
                //General.Globals.HoldingsConnectionStr = ConfigurationManager.ConnectionStrings["LocalHoldingsDBConnection"].ConnectionString;
                General.Globals.DocPath = @ConfigurationManager.AppSettings["LocalDocPath"];

            }
            else
            {
                //General.Globals.MainConnectionStr = ConfigurationManager.ConnectionStrings["MainDBConnection"].ConnectionString;
                //General.Globals.MainOleConnectionStr = ConfigurationManager.ConnectionStrings["MainOleDBConnection"].ConnectionString;
                //General.Globals.AcntConnectionStr = ConfigurationManager.ConnectionStrings["AcntDBConnection"].ConnectionString;
                //General.Globals.HoldingsConnectionStr = ConfigurationManager.ConnectionStrings["HoldingsDBConnection"].ConnectionString;
                General.Globals.DocPath = @ConfigurationManager.AppSettings["DocPath"];

            }

        }
    }
}

