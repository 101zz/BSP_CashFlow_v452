using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BSP_cashFlow.General
{
    public static class Globals
    {
        private static int _isLocal;
        private static string _MainConnectionStr;
        private static string _MainOleConnectionStr;
        private static string _AcntConnectionStr;
        private static string _HoldingsConnectionStr;
        private static string _docPath;
        private static string _portfolio;
        private static string _user_id;

        public static int IsLocal
        {
            get { return _isLocal; }
            set { _isLocal = value; }
        }

        public static string MainConnectionStr
        {
            get { return _MainConnectionStr; }
            set { _MainConnectionStr = value; }
        }

        public static string AcntConnectionStr
        {
            get { return _AcntConnectionStr; }
            set { _AcntConnectionStr = value; }
        }

        public static string HoldingsConnectionStr
        {
            get { return _HoldingsConnectionStr; }
            set { _HoldingsConnectionStr = value; }
        }

        public static string MainOleConnectionStr
        {
            get { return _MainOleConnectionStr; }
            set { _MainOleConnectionStr = value; }
        }

        public static string DocPath
        {
            get { return _docPath; }
            set { _docPath = value; }
        }

        public static string portfolio
        {
            get { return _portfolio; }
            set { _portfolio = value; }
        }

        public static string user_id
        {
            get { return _user_id; }
            set { _user_id = value; }
        }

    }
}
