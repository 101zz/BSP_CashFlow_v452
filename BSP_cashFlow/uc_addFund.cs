using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BSP_cashFlow
{
    public delegate void SelectFundEventHandler();
    public delegate void CancelSelectFundEventHandler();

    public partial class uc_addFund : UserControl
    {
        public event SelectFundEventHandler SelectFundEvent;
        public event CancelSelectFundEventHandler CancelSelectFundEvent;

        General.DAL dal = new General.DAL();
        DataTable dt_fund_list = new DataTable();
        private string fund;
        string exp;

        public string selected_fund
        {
            get { return fund; }
            set { fund = value; }
        }

        public uc_addFund()
        {
            InitializeComponent();
        }

        private void loadFundCombo()
        {
            dal.ConnectToDB(General.Globals.AcntConnectionStr);
            dt_fund_list = dal.query_get_funds_by_status(dal.db_connection, "approved");
            c1Combo_fundList.DataSource = dt_fund_list;
            c1Combo_fundList.DisplayMember = "fund";
            c1Combo_fundList.ValueMember = "fund";
            //int idx = c1Combo_fundList.FindString(string.Empty);
            //if (idx >= 0)
            //    c1Combo_fundList.SelectedIndex = idx;

            c1Combo_fundList.ColumnHeaders = false;
            c1Combo_fundList.ColumnWidth = 300;
            c1Combo_fundList.MaxDropDownItems = 20;
            c1Combo_fundList.ItemHeight = 20;
        }
        private void close_this()
        {
            this.Parent.Controls.Remove(this);
        }
        public void clear()
        {
            c1Combo_fundList.SelectedIndex = -1;
        }

        private void uc_addFund_Load(object sender, EventArgs e)
        {
            loadFundCombo();
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            if (c1Combo_fundList.SelectedIndex == -1)
            {
                MessageBox.Show("no fund was selected!!!");
                return;
            }
            fund = c1Combo_fundList.SelectedValue.ToString();
            OnSelectFund();
        }

        private void OnSelectFund()
        {
            if (SelectFundEvent != null)
            {
                SelectFundEvent.Invoke();
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            c1Combo_fundList.Text = string.Empty;
            OnCancelSelectFund();
        }
        private void OnCancelSelectFund()
        {
            if (CancelSelectFundEvent != null)
            {
                CancelSelectFundEvent.Invoke();
            }
        }
    }
}
