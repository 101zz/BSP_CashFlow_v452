using C1.CalcEngine;
using C1.Win.C1FlexGrid;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BSP_cashFlow
{
    //Custom FlexGrid implementing IDataSheet
    public class ExcelFlexGrid : C1FlexGrid, IDataSheet
    {
        public object GetValue(int col, int row) => Rows[row + 1][col + 1];
    }

    //Custom DataTable implementing IDataSheet
    public class SheetTable : DataTable, IDataSheet
    {

        public object GetValue(int col, int row)
        {
            return Rows[row][col];
        }

        public string Name
        {
            get { return TableName; }
            set { TableName = value; }
        }

        //public string Name
        //{
        //    get => TableName;
        //    set => TableName = value;

        //}
    }
}



