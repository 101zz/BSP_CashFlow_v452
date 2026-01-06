using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using FarPoint.Win.Spread;

//using Spread.Common.DataStore;
//using Spread.Common.DataStore.Models;
using FarPoint.Win.Spread.CellType;


namespace BSP_cashFlow
{
    public partial class Form5 : Form
    {
        General.DAL dal = new General.DAL();
        DateTime curr_date = DateTime.Today;
        
        public uc_addFund ucAddFund = new uc_addFund();

        DataTable dt_curr_portfolio = new DataTable();
        //DataTable dt_transactions = new DataTable();
        DataTable dt_fund_facts = new DataTable();
        DataTable dt_bank_balnce = new DataTable();
        DataTable dt_normal_liquadity = new DataTable();
        DataTable dt_liquadity_with_fee = new DataTable();
        DataTable dt_report = new DataTable();
        //DataTable dt_transaction_fund_list = new DataTable();
        //DataTable dt_dateBoundry = new DataTable();
        DataTable dt_redeem_pending_paymentDate = new DataTable();//dt_paymentDate
        DataTable dt_release_ready = new DataTable();
        DataTable dt_ig_penlty_funds = new DataTable();

        List<string> f_list = new List<string>();
        int fast_liq_with_fee_start_row = 0;
        DateTime fast_redeem_last_month = DateTime.Now;
        int redeem_fee_part_row = 0;
        int external_fund_row_start = -1;
        int external_fund_last_row = -1;

        Font font_bold = new Font("Segoe UI", 10, FontStyle.Bold);
        Font font_regular = new Font("Segoe UI", 10);

        const int col_to_start = 4;

        public Form5()
        {
            InitializeComponent();

            WindowState = FormWindowState.Maximized;

            lbl_portfolio.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            lbl_portfolio.TextAlign = ContentAlignment.BottomCenter;
            lbl_portfolio.ForeColor = SystemColors.WindowFrame;
            lbl_portfolio.Text = General.Globals.portfolio;

            c1NumEdit_BankBalance.VisibleButtons = C1.Win.C1Input.DropDownControlButtonFlags.None;
            c1NumEdit_BankBalance.FormatType = C1.Win.C1Input.FormatTypeEnum.Currency;
            c1NumEdit_BankBalance.ValueChanged += C1NumEdit_BankBalance_ValueChanged;
        }

        #region Methods
        private void refresh()
        {
            dt_report = new DataTable();
            
            DateTime run_date = DateTime.Today; // DateTime.Today.AddMonths(-1);
            dal.ConnectToDB(General.Globals.AcntConnectionStr);
            DataSet ds = dal.sp_get_cashflow(dal.db_connection, General.Globals.portfolio, run_date, 12);
            dt_curr_portfolio = ds.Tables[0];
            //dt_transactions = ds.Tables[1];
            dt_fund_facts = ds.Tables[2];
            dt_bank_balnce = ds.Tables[3];
            dt_normal_liquadity = ds.Tables[4];
            dt_liquadity_with_fee = ds.Tables[5];
            //dt_transaction_fund_list = ds.Tables[6];
            //dt_dateBoundry = ds.Tables[7];
            dt_redeem_pending_paymentDate = ds.Tables[7]; //dt_paymentDate
            dt_release_ready = ds.Tables[8];
            dt_ig_penlty_funds = ds.Tables[9];

            if (dt_curr_portfolio.Rows.Count == 0)
            {
                MessageBox.Show("account \"" + General.Globals.portfolio + "\" has no active funds", "Attention");
                return;
            }

            if (dt_release_ready.Rows.Count == 0)
            {
                MessageBox.Show("account \"" + General.Globals.portfolio + "\" has no Details", "Attention");
                return;
            }

            int no_fund_facts = 0;
            var curr_funds = dt_curr_portfolio.Select("row_type_num = 0");
            foreach(DataRow r in curr_funds)
            {
                if(dt_fund_facts.Select("fund = '" + r["fund"].ToString() + "'").Count() == 0)
                {
                    no_fund_facts = 1;
                    MessageBox.Show(r["fund"].ToString() + " has no fund facts", "Missing fund facts");
                }
            }
            if (no_fund_facts == 1)
                return;

            string fund_list = string.Empty;
            foreach (DataRow r in dt_redeem_pending_paymentDate.Rows)
            {
                if (r["pay_amnt"] == DBNull.Value)
                    fund_list += r["fund"].ToString() + "\n";                
            }
            if(!string.IsNullOrEmpty(fund_list))
            {
                MessageBox.Show(fund_list, "Misssng data");
                return;
            }
            //==================
            dt_report = dt_bank_balnce.Clone();
            
            foreach (DataRow r in dt_bank_balnce.Rows)
            {
                dt_report.ImportRow(r);
            }

            dt_report.Columns.Add("rep_type", typeof(string));
            dt_report.Columns["rep_type"].SetOrdinal(0);
            dt_report.Rows[0]["rep_type"] = "Portfolio Balance";

            dt_report.Rows.Add(null, 1, "Net Balance");
            dt_report.Rows.Add(null, 1, "Net cash available for fund subsriptions");
            dt_report.Rows.Add(null, 1, "Total Funds Subscriptions");
            dt_report.Rows.Add(null, 1, "Net balance end of month");

            fpSpread.SuspendLayout();
            
            calc_redeem_pending();

            //==================================================
            //              Add NORMAL Liquidity              //
            //==================================================
            DataTable dt = dt_normal_liquadity.Clone();
            foreach (DataRow r in dt_normal_liquadity.Rows)
            {
                dt.ImportRow(r);
            }

            foreach (DataRow r in dt.Rows)
            {
                if (r["row_type"] == DBNull.Value)
                    r["row_type"] = r["fund"];
                else
                    r[col_to_start] = r["rep_type"].ToString() == "redeem_true" ? r[col_to_start] : DBNull.Value;
            }
            dt.Columns.Remove("rep_type");
            dt.Columns.Remove("fund");
            //<==
            dt_report.Rows.Add();
            dt_report.Rows.Add("Portfolio Liquidity");

            foreach (DataRow r in dt.Rows)
                dt_report.ImportRow(r);

            dt_report.Rows.Add(null, 1, "Monthly Cash flow");
            dt_report.Rows.Add(null, 1, "Accumulated Cash Flow");
            dt_report.Rows.Add(null, 1, "Accumulated Cash Flow %");
            //
            //==================================================
            //              Add Liquidity With FEE's          //
            //==================================================
            fast_liq_with_fee_start_row = dt_report.Rows.Count - 1;

            dt = dt_liquadity_with_fee.Clone();
            foreach (DataRow r in dt_liquadity_with_fee.Rows)
            {
                dt.ImportRow(r);
            }

            string fund = string.Empty;
            foreach (DataRow r in dt.Rows)
            {
                if (r["row_type"] == DBNull.Value)
                    r["row_type"] = r["fund"];
                else
                    r[col_to_start] = r["rep_type"].ToString() == "redeem_true" ? r[col_to_start] : DBNull.Value;
                
            }
            dt.Columns.Remove("rep_type");
            dt.Columns.Remove("fund");

            dt_report.Rows.Add();
            dt_report.Rows.Add("Liquidty profile with redemption fee payment");
            
            foreach (DataRow r in dt.Rows)
                dt_report.ImportRow(r);

            dt_report.Rows.Add(null, 1, "Monthly Cash flow");
            dt_report.Rows.Add(null, 1, "Accumulated Cash Flow");
            dt_report.Rows.Add(null, 1, "Accumulated Cash Flow %");
            dt_report.Rows.Add(null, 1, "Redemption fee");



            //====================================
            calc_fifo();
            fill_liquedity();


            //==================================================================================
            //              Add funds With Investors Gate Penalty or With Soft Lockup         //
            //==================================================================================
            string curr_fund = string.Empty;
            f_list.Clear();
            foreach (DataRow r in dt_release_ready.Rows)
            {
                if(r["date_type"].ToString() == "0")
                {
                    if (curr_fund == r["fund"].ToString())
                        continue;
                    curr_fund = r["fund"].ToString();
                    f_list.Add(curr_fund);
                }
            }
            curr_fund = string.Empty;
            foreach(DataRow r in dt_ig_penlty_funds.Rows)
            {
                if (curr_fund == r["fund"].ToString())
                    continue;
                curr_fund = r["fund"].ToString();
                f_list.Add(curr_fund);
            }
            f_list.Sort();
            foreach (string element in f_list)
                dt_report.Rows.Add(null, 0, element);
            //dt_report.Rows.Add(null, 0, r["fund"].ToString());
            //
            dt_report.Rows.Add(null, 1, "Total");
            dt_report.Rows.Add(null, 1, "Net cashflow");
            dt_report.Rows.Add(null, 1, "Accumulated");
            dt_report.Rows.Add(null, 1, "Accumulated %");

            calc_with_fees();

            //===============================================================
            //              set Formula && style columns                  //
            //===============================================================

            dt_report = SortColumnsByDateTime(dt_report);
            fpSpread.DataSource = dt_report;

            set_formula();
            
            set_cols();
            fpSpread.ResumeLayout();
            
        }

        private void calc_redeem_pending()
        {
            string fund = string.Empty;
            string prev_fund = string.Empty;
            string period = string.Empty;
            DateTime pay_date = DateTime.MinValue;
            DateTime prev_pay_date = DateTime.MaxValue;
            decimal pay_amnt = 0;
            decimal sum_date_amnt = 0;
            int fund_prev_period_sum = 0;
            //decimal curr_total_units = 0;

            foreach (DataRow r in dt_redeem_pending_paymentDate.Rows)
            {
                //dt_curr_portfolio
                fund = r["fund"].ToString();
                //when change in fund - need to reset prev_pay_date
                prev_pay_date = prev_fund == fund ? prev_pay_date : DateTime.MaxValue;
                pay_date = (DateTime)r["pay_date"];
                pay_amnt = decimal.Parse(r["pay_amnt"].ToString());
                //curr_total_units = decimal.Parse(r["curr_total_units"].ToString());
                if (prev_fund == fund)
                {
                    fund_prev_period_sum += (int)Math.Round(pay_amnt, MidpointRounding.ToEven);

                    //if we need to pay in the same date as before ==> we need to sum the payment
                    sum_date_amnt = prev_pay_date == pay_date ? sum_date_amnt + (int)Math.Round(pay_amnt, MidpointRounding.ToEven) : 0;
                    pay_amnt = prev_pay_date == pay_date ? sum_date_amnt : pay_amnt;
                }
                else
                {
                    fund_prev_period_sum = (int)Math.Round(pay_amnt, MidpointRounding.ToEven);
                    sum_date_amnt = pay_amnt;
                }
                                
                var find_fund = dt_normal_liquadity.Select("fund ='" + fund + "'");
                if (find_fund.Count() == 0) //it is just a payment from previous FullRedeem fund
                {
                    DataRow dr = dt_normal_liquadity.NewRow();
                    dr["is_bold"] = 1;
                    dr["fund"] = fund;
                    //dr[4] = 0;

                    //dr[pay_date.ToString("MM/yyyy")] = pay_amnt;

                    dt_normal_liquadity.Rows.InsertAt(dr, 0);

                    dr = dt_normal_liquadity.NewRow();
                    dr["is_bold"] = 0;
                    dr["fund"] = fund;
                    dr["rep_type"] = "redeem_true";
                    dr["row_type"] = "redeem_pend_prev_period";
                    dr[col_to_start] = fund_prev_period_sum;// pay_amnt;
                    dr[pay_date.ToString("MM/yyyy")] = pay_amnt;
                    dt_normal_liquadity.Rows.InsertAt(dr, 1);
                }
                else
                {
                    int idx = dt_normal_liquadity.Rows.IndexOf(find_fund[1]);
                    dt_normal_liquadity.Rows[idx][pay_date.ToString("MM/yyyy")] = pay_amnt;
                    dt_normal_liquadity.Rows[idx][col_to_start] = fund_prev_period_sum;
                    dt_normal_liquadity.Rows[idx]["rep_type"] = "redeem_true";
                }

                //=====================================================
                //          ADD ALSO to Liquadity with fee
                //=====================================================
                
                var find_fee_fund = dt_liquadity_with_fee.Select("fund ='" + fund + "'");
                if (find_fee_fund.Count() == 0) //it is just a payment from previous FullRedeem fund
                {
                    DataRow dr = dt_liquadity_with_fee.NewRow();
                    dr["is_bold"] = 1;
                    dr["fund"] = fund;
                    //dr[4] = 0;

                    //dr[pay_date.ToString("MM/yyyy")] = pay_amnt;

                    dt_liquadity_with_fee.Rows.InsertAt(dr, 0);

                    dr = dt_liquadity_with_fee.NewRow();
                    dr["is_bold"] = 0;
                    dr["fund"] = fund;
                    dr["rep_type"] = "redeem_true";
                    dr["row_type"] = "redeem_pend_prev_period";
                    dr[col_to_start] = fund_prev_period_sum;// pay_amnt;
                    dr[pay_date.ToString("MM/yyyy")] = pay_amnt;
                    dt_liquadity_with_fee.Rows.InsertAt(dr, 1);
                }
                else
                {
                    int idx = dt_liquadity_with_fee.Rows.IndexOf(find_fee_fund[1]);
                    dt_liquadity_with_fee.Rows[idx][pay_date.ToString("MM/yyyy")] = pay_amnt;
                    dt_liquadity_with_fee.Rows[idx][col_to_start] = fund_prev_period_sum;
                    dt_liquadity_with_fee.Rows[idx]["rep_type"] = "redeem_true";
                }
                if (pay_date > fast_redeem_last_month)
                    fast_redeem_last_month = pay_date;
                prev_fund = fund;
                prev_pay_date = pay_date;
            }
        }
        private void calc_fifo()
        {
            DataRow[] buy_rows;
            DataRow[] sell_rows;
            DataRow[] funds_rows;
            string fund;
            List<int> rows2dell = new List<int>();
            int sell_idx = -1;
            int buy_idx = -1;
            DateTime sell_dt;
            double sell_units;
            double buy_units;
            double units;

            funds_rows = dt_curr_portfolio.Select("row_type_num=0");
            foreach (DataRow r_fund in funds_rows)
            {
                fund = r_fund["fund"].ToString();
                sell_rows = dt_release_ready.Select("action = 'Sell' and fund = '" + fund + "'", "action_date asc");
                foreach (DataRow sell_r in sell_rows)
                {
                    sell_idx = dt_release_ready.Rows.IndexOf(sell_r);
                    rows2dell.Add(sell_idx);

                    sell_dt = (DateTime)sell_r["action_date"];
                    sell_units = double.Parse(sell_r["units"].ToString());

                    buy_rows = dt_release_ready.Select("fund = '" + fund + "' and action='Buy' and action_date < '" + sell_dt.ToString() + "'", "action_date asc");
                    foreach (DataRow buy_r in buy_rows)
                    {
                        buy_idx = dt_release_ready.Rows.IndexOf(buy_r);
                        if (rows2dell.Contains(buy_idx))
                            continue;

                        buy_units = double.Parse(buy_r["units"].ToString());
                        units = buy_units - sell_units;
                        if (units > 0.5) //partial Redeem
                        {
                            dt_release_ready.Rows[buy_idx]["units"] = units;
                            break;
                        }
                        else //Full redeem
                        {
                            rows2dell.Add(buy_idx);
                            sell_units = units * (-1);
                            dt_release_ready.Rows[sell_idx]["units"] = units;
                            if (Math.Abs(sell_units) < 0.5) // no units left in this sell
                                break;
                        }
                    }
                }

                //===============================================
                //          FUTURE Sell Transaction
                //===============================================
                //          HERE we do not delete the future sell from the datatable
                var future_sell_rows = dt_redeem_pending_paymentDate.Select("action = 'Sell' and fund = '" + fund + "'", "action_date asc");
                foreach(DataRow future_sell_r in future_sell_rows)
                {                    
                    sell_dt = (DateTime)future_sell_r["action_date"];
                    sell_units = double.Parse(future_sell_r["units"].ToString());

                    buy_rows = dt_release_ready.Select("fund = '" + fund + "' and action='Buy' and action_date < '" + sell_dt.ToString() + "' and units > 0.5", "action_date asc");
                    foreach(DataRow buy_r in buy_rows)
                    {
                        buy_idx = dt_release_ready.Rows.IndexOf(buy_r);
                        if (rows2dell.Contains(buy_idx))
                            continue;

                        buy_units = double.Parse(buy_r["units"].ToString());
                        units = buy_units - sell_units;
                        if (units > 0.5) //partial Redeem
                        {
                            dt_release_ready.Rows[buy_idx]["units"] = units;
                            break;
                        }
                        else //Full redeem
                        {
                            rows2dell.Add(buy_idx);
                            sell_units = units * (-1);
                            
                            if (Math.Abs(sell_units) < 0.5) // no units left in this sell
                                break;
                        }
                    }
                }
            }

            rows2dell = rows2dell.OrderByDescending(i => i).ToList();
            foreach (int i in rows2dell)
            {
                dt_release_ready.Rows.RemoveAt(i);
            }
        }
        private void fill_liquedity()
        {
            DataRow[] funds_rows;
            DataRow[] for_release;
            string fund;
            decimal nav;
            decimal ig_rate;
            DateTime ready_date;
            string redemption_freq;
            int redeem_freq_num;
            string ig_period;
            int quarter_shift;

            Dictionary<DateTime, decimal> dic_pay_map = new Dictionary<DateTime, decimal>();

            // group by all fund's rows "ready to release date" and SUM the units
            DataTable dt_grouped = dt_release_ready.AsEnumerable()
                        .GroupBy(r => new { fund_col = r["fund"], ready_date_col = r["ready_for_realse_dt"] })
                        .Select(g =>
                        {
                            var row = dt_release_ready.NewRow();

                            row["fund"] = g.Key.fund_col;
                            row["units"] = g.Sum(r => decimal.Parse(r["units"].ToString()));
                            row["redeem_freq_num"] = g.Max(r => decimal.Parse(r["redeem_freq_num"].ToString()));
                            row["redemption_freq"] = g.Max(r => r["redemption_freq"].ToString());
                            row["investor_gate_period"] = g.Max(r => r["investor_gate_period"].ToString());
                            row["investor_gate_rate"] = g.Max(r => (r["investor_gate_rate"] == DBNull.Value ? 1 : decimal.Parse(r["investor_gate_rate"].ToString()))); // decimal.TryParse(r["investor_gate_rate"].ToString(), out null_out));
                            row["ready_for_realse_dt"] = g.Key.ready_date_col;
                            row["after_lock_notice_dt"] = g.Max(r => (r["after_lock_notice_dt"] == DBNull.Value ? DateTime.MinValue : DateTime.Parse(r["after_lock_notice_dt"].ToString())));
                            row["nav"] = g.Max(r => decimal.Parse(r["nav"].ToString()));
                            row["quarter_shift"] = g.Max(r => int.Parse(r["quarter_shift"].ToString()));

                            return row;
                        }).CopyToDataTable();


            funds_rows = dt_curr_portfolio.Select("row_type_num=0");
            foreach (DataRow r_fund in funds_rows)
            {
                decimal units = 0;
                fund = r_fund["fund"].ToString();

                var rep_fund = dt_report.Select("row_type = '" + fund + "'");
                if (rep_fund.Count() == 0)
                    continue;
                int rep_row_idx = dt_report.Rows.IndexOf(rep_fund[0]);

                for_release = dt_grouped.Select("fund = '" + fund + "'", "action_date");
                foreach (DataRow r in for_release)
                {
                    nav = decimal.Parse(r["nav"].ToString());
                    units = decimal.Parse(r["units"].ToString());
                    ig_rate = decimal.Parse(r["investor_gate_rate"].ToString());
                    ig_period = r["investor_gate_period"].ToString();
                    //redemption_freq = r["redemption_freq"].ToString();
                    //redeem_freq_num = int.Parse(r["redeem_freq_num"].ToString());
                    ready_date = (DateTime)r["ready_for_realse_dt"]; //after_lock_notice_dt
                    quarter_shift = int.Parse(r["quarter_shift"].ToString());
                    dic_pay_map = get_pay_amnt(fund, ready_date, units, nav, ig_rate, ig_period, quarter_shift); //, redemption_freq, redeem_freq_num
                    foreach (KeyValuePair<DateTime, decimal> entry in dic_pay_map)
                    {
                        if (!dt_report.Columns.Contains(entry.Key.ToString("MM/yyyy")))
                            dt_report.Columns.Add(entry.Key.ToString("MM/yyyy"), typeof(int));

                        if (dt_report.Rows[rep_row_idx + 2][entry.Key.ToString("MM/yyyy")] == DBNull.Value)
                            dt_report.Rows[rep_row_idx + 2][entry.Key.ToString("MM/yyyy")] = (int)Math.Round(entry.Value, MidpointRounding.ToEven);// (int)entry.Value;
                        else
                            dt_report.Rows[rep_row_idx + 2][entry.Key.ToString("MM/yyyy")] = int.Parse(dt_report.Rows[rep_row_idx + 2][entry.Key.ToString("MM/yyyy")].ToString()) + (int)Math.Round(entry.Value, MidpointRounding.ToEven); // (int)entry.Value;
                    }
                }
            }
        }
        private Dictionary<DateTime, decimal> get_pay_amnt(string fund, DateTime ready_date, decimal units, decimal nav, decimal ig_rate, string ig_period, int quarter_shift) //, string redemption_freq, int redeem_freq_num
        {
            int financial_statement_month;
            string period;
            string val_type;
            int val;
            int ends_period;
            decimal pay_amnt;
            decimal curr_units;
            decimal after_rep_pcnt = 0;
            int calc_after_rep = 0;
            decimal pay_units;
            DateTime pay_date = DateTime.MinValue;

            Dictionary<DateTime, decimal> dic_pay_map = new Dictionary<DateTime, decimal>();
            DataView dv = dt_fund_facts.DefaultView;
            dv.RowFilter = "fund = '" + fund + "' and type = 'payout terms' and payout_type <> 'partial_redeem'";
            var ff_pay_terms = dv.ToTable(); // dt_fund_facts.Select("fund = '" + fund + "' and type = 'payout terms'");

            if (ff_pay_terms.Rows.Count == 0)
            {
                MessageBox.Show("'" + fund + "' has no definition for Payout Terms", "Payout Terms");
                //add default payout terms
                ff_pay_terms.Rows.Add(fund, "payout terms", null, null, null, null, null, null, "Day", 0, 1, "Day", 1);
            }

            int holdBackPcntFrom = ff_pay_terms.Rows[0]["holdBackPcntFrom"] == DBNull.Value ? 0 : Convert.ToInt32(ff_pay_terms.Rows[0]["holdBackPcntFrom"].ToString());
            decimal last_unit_payment = 0;
            var ff_after_rep = ff_pay_terms.Select("period = 'after_rep'");
            if (ff_after_rep.Count() > 0)
            {
                calc_after_rep = 1;
                val_type = ff_after_rep[0]["val_type"].ToString();

                if (val_type == "%")
                {
                    after_rep_pcnt = decimal.Parse(ff_after_rep[0]["val"].ToString()) / 100;
                }
                else
                {
                    after_rep_pcnt = 1;
                }
            }

            //curr_units = units - units * after_rep_pcnt;
            if (holdBackPcntFrom == 1)
                curr_units = units - units * after_rep_pcnt;
            else //if(holdBackPcntFrom == 0)
            {
                curr_units = units;
                last_unit_payment = units * ig_rate;
            }

            int i = 0;
            while (curr_units > 1) 
            {
                if (string.IsNullOrEmpty(ig_period))
                {
                    // CALC Redemption Frequancy
                    // THIS WAS CALCULATED IN THE STORED-PROCEDURE

                    //DateTime.DaysInMonth(1980, 08)
                }
                else
                {
                    // CALC according to Investor Gate Frequency
                    if (i == 0) // the pay_date of the firs time was calculated in the stored_procedure
                        i++;
                    else
                    {
                        if (ig_period.ToLower() == "12 months")
                            ready_date = ready_date.AddMonths(12);
                        if (ig_period.ToLower() == "3 months")
                            ready_date = ready_date.AddMonths(3);
                        if (ig_period.ToLower() == "monthly")
                            ready_date = DateTime.DaysInMonth(ready_date.Year, ready_date.Month) > ready_date.Day ? new DateTime(ready_date.Year, ready_date.Month, 1).AddMonths(1).AddDays(-1) : ready_date.AddMonths(1);
                        if (ig_period.ToLower() == "quarterly")
                            ready_date = ready_date.AddMonths(3 - (ready_date.Month) % 3 + quarter_shift); //ready_date.AddMonths(3 - (ready_date.Month - 1) % 3 + quarter_shift).AddDays(-ready_date.Day); //.AddDays(-pay_date.Day + 1);
                    }
                    //ready_date.Date.AddMonths(3 - (ready_date.Month - 1) % 3).AddDays(-ready_date.Day)
                }

                int k = 0;
                // CALC PayOut terms
                foreach (DataRow r in ff_pay_terms.Rows)
                {
                    k++;
                    period = r["period"].ToString();

                    //if (period == "partial_redeem")
                    //    continue;
                    if (period == "after_rep" /*&& ig_rate < 1*/)
                    {
                        //if (k == ff_pay_terms.Rows.Count)
                        //    curr_units = 0;
                        
                        continue;
                    }

                    val_type = r["val_type"].ToString();
                    val = int.Parse(r["val"].ToString());

                    ends_period = r["ends"] == DBNull.Value ? 0 : int.Parse(r["ends"].ToString());
                    //===============
                    if (calc_after_rep == 1 && holdBackPcntFrom == 0)
                    {
                        pay_units = units * ig_rate;
                        curr_units = curr_units - pay_units;
                        if (curr_units < 1) //last_unit_payment
                        {
                            //curr_units = curr_units - curr_units * after_rep_pcnt;
                            pay_units = last_unit_payment - last_unit_payment * after_rep_pcnt;
                        }
                    }
                    else
                    {
                        if (val_type == "%")
                            pay_units = units * val / 100 * ig_rate;
                        else
                            pay_units = units * ig_rate;

                        curr_units = curr_units - pay_units;
                    }
                    ////=============
                    //if (val_type == "%")
                    //    pay_units = units * val / 100 * ig_rate;
                    //else
                    //    pay_units = units * ig_rate;

                    //curr_units = curr_units - pay_units;
                    //if (calc_after_rep == 1 && holdBackPcntFrom == 0 && curr_units <= last_unit_payment)
                    //{
                    //    curr_units = curr_units - curr_units * after_rep_pcnt;
                    //    stop_by_after_rep_pcnt = true;
                    //}
                    //=============
                    if (period.ToLower() == "day")
                        pay_date = ready_date.AddDays(ends_period);
                    if (period.ToLower() == "months")
                        pay_date = ready_date.AddMonths(ends_period);
                    if (period.ToLower() == "year")
                        pay_date = ready_date.AddYears(ends_period);
                    if (period.ToLower() == "full_redeem")
                    {
                        if (val_type.ToLower() == "day")
                            pay_date = ready_date.AddDays(val);
                        if (val_type.ToLower() == "month")
                            pay_date = ready_date.AddMonths(val);
                        if (val_type.ToLower() == "year")
                            pay_date = ready_date.AddYears(val);
                    }
                    if (string.IsNullOrEmpty(period))
                    {
                        MessageBox.Show("No Payout Terms Period is defined for '" + fund + "'", "Payout Terms Period");
                        pay_date = ready_date; //.AddDays(1);
                    }

                    pay_amnt = pay_units * nav;
                    //}
                    if (dic_pay_map.ContainsKey(pay_date))
                        dic_pay_map[pay_date] += pay_amnt;
                    else
                        dic_pay_map.Add(pay_date, pay_amnt);
                }
                
            }

            // CALC After Annual Report - payment
            if (calc_after_rep==1)
            {
                financial_statement_month = int.Parse(ff_after_rep[0]["financial_statement_month"].ToString());
                val_type = ff_after_rep[0]["val_type"].ToString();
                val = int.Parse(ff_after_rep[0]["val"].ToString());

                ends_period = ff_after_rep[0]["ends"] == DBNull.Value || ff_after_rep[0]["ends"].ToString() == string.Empty ? 0 : int.Parse(ff_after_rep[0]["ends"].ToString());

                if (ready_date.Month > financial_statement_month)
                    pay_date = DateTime.Parse((ready_date.Year + 1).ToString() + "-" + financial_statement_month.ToString() + "-1").AddDays(ends_period);
                else
                {
                    pay_date = DateTime.Parse(ready_date.Year.ToString() + "-" + financial_statement_month.ToString() + "-1").AddDays(ends_period);
                    DateTime maxDate = dic_pay_map.Keys.Last();
                    if (pay_date <= maxDate)
                        pay_date = DateTime.Parse((ready_date.Year + 1).ToString() + "-" + financial_statement_month.ToString() + "-1").AddDays(ends_period);
                }

                if (val_type == "%")
                {
                    after_rep_pcnt = decimal.Parse(ff_after_rep[0]["val"].ToString()) / 100; 
                }
                else
                {
                    //set to last day of month
                    pay_date = new DateTime(ready_date.Year, ready_date.Month, 1).AddMonths(1).AddDays(-1);

                    //val = int.Parse(ff_after_rep[0]["val"].ToString());
                    if (val_type.ToLower() == "day")
                        pay_date = pay_date.AddDays(val);
                    if (val_type.ToLower() == "month")
                        pay_date = pay_date.AddMonths(val);
                    if (val_type.ToLower() == "year")
                        pay_date = pay_date.AddYears(val);

                    after_rep_pcnt = 1;
                }

                if (holdBackPcntFrom == 0)
                    pay_amnt = last_unit_payment * nav * after_rep_pcnt;
                else
                    pay_amnt = units * nav * after_rep_pcnt;
                
                if (dic_pay_map.ContainsKey(pay_date))
                    dic_pay_map[pay_date] += pay_amnt;
                else
                    dic_pay_map.Add(pay_date, pay_amnt);
            }

            return dic_pay_map;
        }
        private DataTable SortColumnsByDateTime(DataTable dataTable)
        {
            // Get the DateTime columns' details
            var columnDetails = dataTable.Columns.Cast<DataColumn>()
                //.Where(column => column.DataType == typeof(DateTime))
                .Where(column => column.Ordinal > 2)
                .Select((column, index) => new
                {
                    Index = index,
                    Column = column
                })
                .OrderBy(column => DateTime.Parse(column.Column.ColumnName))
                .ToList();

            // Create a new DataTable with the sorted column order
            DataTable sortedDataTable = new DataTable();

            // Add the "id" and "NAME" columns at the beginning
            sortedDataTable.Columns.Add(dataTable.Columns["rep_type"].ColumnName, typeof(string));
            sortedDataTable.Columns.Add(dataTable.Columns["is_bold"].ColumnName, typeof(int));
            sortedDataTable.Columns.Add(dataTable.Columns["row_type"].ColumnName, typeof(string));

            // Add the sorted DateTime columns
            foreach (var column in columnDetails)
            {
                sortedDataTable.Columns.Add(column.Column.ColumnName, typeof(int));
            }

            // Copy the data from the original DataTable to the sorted DataTable
            foreach (DataRow row in dataTable.Rows)
            {
                DataRow newRow = sortedDataTable.NewRow();
                newRow["rep_type"] = row["rep_type"];
                newRow["is_bold"] = row["is_bold"];
                newRow["row_type"] = row["row_type"];

                foreach (var column in columnDetails)
                {
                    newRow[column.Column.ColumnName] = row[column.Column.ColumnName];
                }

                sortedDataTable.Rows.Add(newRow);
            }

            return sortedDataTable;
        }

        private void set_status_bar()
        {
            //fpSpread.VisualStyles = FarPoint.Win.VisualStyles.Off;
            //// Define a new style.
            //StyleInfo darkstyle = new StyleInfo();
            //darkstyle.BackColor = Color.Teal;
            //darkstyle.ForeColor = Color.Yellow;
            //// Apply the new style to the column header of a sheet.
            //fpSpread.ActiveSheet.ColumnHeader.DefaultStyle = darkstyle;

            fpSpread.StatusBarVisible = true;
            //fpSpread.StatusBar.BackColor = Color.LightGray;
            //fpSpread.StatusBar.ZoomSliderColor = Color.Black;
            //fpSpread.StatusBar.ForeColor = Color.Black;
            //fpSpread.StatusBar.ZoomButtonHoverColor = Color.Gold;
            //fpSpread.StatusBar.ZoomSliderTrackColor = Color.DodgerBlue;
            //fpSpread.StatusBar.ZoomSliderHoverColor = Color.BurlyWood;
            
        }
        private void set_cols()
        {
            //// Get the column names and types
            //var columnDetails = dt_report.Columns.Cast<DataColumn>()
            //    //.Where(column => column.ColumnName != "rep_type" && column.ColumnName != "is_bold" && column.ColumnName != "row_type")
            //    .Where(column => column.Ordinal > 2)
            //    .Select((column, index) => new
            //    {
            //        Index = index,
            //        Name = column.ColumnName,
            //        Type = column.DataType
            //    })
            //    .ToList();

            //// Sort the column details based on the DateTime header values
            //var sortedColumns = columnDetails.OrderBy(column => DateTime.Parse(column.Name));

            //int idx = 3;//start with 3 because the Ordinal of the first date column is 3
            //// Reorder the columns in the DataTable based on the sorted column details
            //foreach (var column in sortedColumns)
            //{
            //    dt_report.Columns[column.Index + 3].SetOrdinal(idx);
            //    idx++;
            //}

            #region set CELL Types
            CurrencyCellType objCurrCell = new CurrencyCellType();
            objCurrCell.ShowSeparator = true;
            objCurrCell.FixedPoint = false;
            objCurrCell.MaximumValue = 99999999999;
            //objCurrCell.LeadingZero = LeadingZero.Yes;
            objCurrCell.NegativeRed = true;
            objCurrCell.NegativeFormat = CurrencyNegativeFormat.SignSymbolBefore;
            //objCurrCell.ShowCurrencySymbol = false;
            objCurrCell.CurrencySymbol = "$";

            //fpSpread_Sheet1.Cells[0, col_to_start - 1, dt_report.Rows.Count - 1, dt_report.Columns.Count - 1].CellType = objCurrCell;
            fpSpread_Sheet1.Columns[col_to_start - 1, dt_report.Columns.Count - 1].CellType = objCurrCell;


            NumberCellType objNumCell = new NumberCellType();
            objNumCell.DecimalPlaces = 0;
            //objNumCell.MinimumValue = 1;
            //objNumCell.MaximumValue = 9999;
            objNumCell.ShowSeparator = true;
            //fpSpread.Sheets[0].Columns[col_to_start - 1, dt_report.Columns.Count - 1].CellType = objNumCell;

            DateTimeCellType objDateCell = new DateTimeCellType();
            objDateCell.DateTimeFormat = FarPoint.Win.Spread.CellType.DateTimeFormat.ShortDate;
            //fpSpread_Sheet1.Columns[1].CellType = objDateCell;

            // Create Description column of text cells.
            TextCellType objTextCell = new TextCellType();
            objTextCell.MaxLength = 100;
            //fpSpread_Sheet1.Columns[2].CellType = objTextCell;

            CheckBoxCellType objCheckCell = new CheckBoxCellType();
            objCheckCell.ThreeState = false;
            //fpSpread_Sheet1.Columns[3].CellType = objCheckCell;

            PercentCellType objPcntCell = new PercentCellType();
            objPcntCell.DecimalPlaces = 0;
            //objPcntCell.DecimalSeparator
            //Accumulated Cash Flow %

            var accu_cash_flow_row = dt_report.Select("row_type = 'Accumulated Cash Flow %'");
            int accu_cash_flow_row_idx = dt_report.Rows.IndexOf(accu_cash_flow_row[0]);
            int fast_redeem_accu_cash_flow_row_idx = dt_report.Rows.IndexOf(accu_cash_flow_row[1]);
            fpSpread_Sheet1.Cells[accu_cash_flow_row_idx, col_to_start - 1, accu_cash_flow_row_idx, dt_report.Columns.Count - 1].CellType = objPcntCell;
            //
            fpSpread_Sheet1.Cells[fast_redeem_accu_cash_flow_row_idx, col_to_start - 1, fast_redeem_accu_cash_flow_row_idx, dt_report.Columns[fast_redeem_last_month.ToString("MM/yyyy")].Ordinal].CellType = objPcntCell;
            // total accumulated with fees
            fpSpread_Sheet1.Cells[dt_report.Rows.Count - 1, col_to_start - 1, dt_report.Rows.Count - 1, dt_report.Columns[fast_redeem_last_month.ToString("MM/yyyy")].Ordinal].CellType = objPcntCell;
            #endregion

            //set Alignment
            fpSpread.Sheets[0].Cells[accu_cash_flow_row_idx, col_to_start - 1, accu_cash_flow_row_idx, dt_report.Columns.Count - 1].HorizontalAlignment = CellHorizontalAlignment.Center;
            fpSpread.Sheets[0].Cells[accu_cash_flow_row_idx, col_to_start - 1, accu_cash_flow_row_idx, dt_report.Columns.Count - 1].VerticalAlignment = CellVerticalAlignment.Center;
            //
            fpSpread.Sheets[0].Cells[fast_redeem_accu_cash_flow_row_idx, col_to_start - 1, fast_redeem_accu_cash_flow_row_idx, dt_report.Columns[fast_redeem_last_month.ToString("MM/yyyy")].Ordinal].HorizontalAlignment = CellHorizontalAlignment.Center;
            fpSpread.Sheets[0].Cells[fast_redeem_accu_cash_flow_row_idx, col_to_start - 1, fast_redeem_accu_cash_flow_row_idx, dt_report.Columns[fast_redeem_last_month.ToString("MM/yyyy")].Ordinal].VerticalAlignment = CellVerticalAlignment.Center;
            // total accumulated with fees
            fpSpread.Sheets[0].Cells[dt_report.Rows.Count - 1, col_to_start - 1, dt_report.Rows.Count - 1, dt_report.Columns[fast_redeem_last_month.ToString("MM/yyyy")].Ordinal].HorizontalAlignment = CellHorizontalAlignment.Center;
            fpSpread.Sheets[0].Cells[dt_report.Rows.Count - 1, col_to_start - 1, dt_report.Rows.Count - 1, dt_report.Columns[fast_redeem_last_month.ToString("MM/yyyy")].Ordinal].VerticalAlignment = CellVerticalAlignment.Center;

            // end Alignment

            // set BORDER 
            // Create a new complex border side with two lines.
            FarPoint.Win.ComplexBorderSide bottomborder = new FarPoint.Win.ComplexBorderSide(true, Color.Black, 3, System.Drawing.Drawing2D.DashStyle.Solid, null, new Single[] {0f,0.33f, 0.66f, 1f});

            //Monthly cash Flow -NORMAL Liquadity
            fpSpread.Sheets[0].Cells[accu_cash_flow_row_idx - 3, col_to_start - 1, accu_cash_flow_row_idx, dt_report.Columns.Count - 1].Border = new FarPoint.Win.ComplexBorder(null, null, null, bottomborder);
            //Monthly cash Flow -FAST Liquadity
            fpSpread.Sheets[0].Cells[fast_redeem_accu_cash_flow_row_idx - 3, col_to_start - 1, fast_redeem_accu_cash_flow_row_idx, dt_report.Columns[fast_redeem_last_month.ToString("MM/yyyy")].Ordinal].Border = new FarPoint.Win.ComplexBorder(null, null,null, bottomborder);
            //cash Flow -TOTALS
            fpSpread.Sheets[0].Cells[dt_report.Rows.Count - 5, col_to_start, dt_report.Rows.Count - 1, dt_report.Columns[fast_redeem_last_month.ToString("MM/yyyy")].Ordinal].Border = new FarPoint.Win.ComplexBorder(null, null, null, bottomborder);

            
            int inv_redeem_payment_row = dt_report.Rows.IndexOf(dt_report.Select("row_type = 'Investors Redeem Payment'")[0]);
            fpSpread.Sheets[0].Cells[inv_redeem_payment_row, col_to_start, inv_redeem_payment_row + 1, dt_report.Columns.Count - 1].Border = new FarPoint.Win.LineBorder(Color.Black, 1);

            var sbscrib_amnt = dt_report.Select("row_type = 'subscribe_amnt'");
            int sbscrib_amnt_row_idx = 0;
            foreach(DataRow r in sbscrib_amnt)
            {
                sbscrib_amnt_row_idx = dt_report.Rows.IndexOf(r);
                //we set border to      -    redeem_amnt & subscribe_amnt
                fpSpread.Sheets[0].Cells[sbscrib_amnt_row_idx - 1, col_to_start, sbscrib_amnt_row_idx, dt_report.Columns.Count - 1].Border = new FarPoint.Win.LineBorder(Color.Black, 1);
            }
            //END Border

            fpSpread.Sheets[0].ColumnHeader.Cells[0, (int)dt_report.Columns["row_type"].Ordinal].Value = "";
            fpSpread.Sheets[0].ColumnHeader.Cells[0, (int)dt_report.Columns["rep_type"].Ordinal].Value = "";
            fpSpread.Sheets[0].ColumnHeader.Cells[0, col_to_start - 1].Text = "Current";
            //fpSpread.Sheets[0].ColumnHeader.Columns[0].Label = "aa";

            fpSpread.Sheets[0].Columns[(int)dt_report.Columns["row_type"].Ordinal].Width = 300;
            //============= <<<====

            //fpSpread.Sheets[0].SetColumnVisible((int)dt_report.Columns["is_bold"].Ordinal, false);
            //fpSpread.Sheets[0].SetRowVisible(0, false);
            //Another option is to use the Visible property.
            fpSpread.Sheets[0].Columns[(int)dt_report.Columns["is_bold"].Ordinal].Visible = false;
            //fpSpread.Sheets[0].Rows[1].Visible = true;

            //fpSpread_Sheet1.Columns["is_bold"].Visible = false;

            int row_type_col_idx = dt_report.Columns["row_type"].Ordinal;
            int row_idx = -1;

            fpSpread_Sheet1.Columns[0, dt_report.Columns.Count - 1].Font = font_regular;

            foreach (DataRow r in dt_report.Rows)
            {
                row_idx = dt_report.Rows.IndexOf(r);
                if (r["is_bold"].Equals(1))
                {
                    fpSpread_Sheet1.Cells[row_idx, row_type_col_idx].Font = font_bold;
                }
                else
                    fpSpread_Sheet1.Cells[row_idx, row_type_col_idx].Font = font_regular;
            }
            
        }

        private void calc_with_fees()
        {
            DataRow[] funds_rows;
            DataRow[] for_release;
            string fund;
            string ig_period = string.Empty;
            decimal nav;
            decimal ig_rate;
            DateTime ready_date;
            int quarter_shift;
            Dictionary<DateTime, decimal> dic_pay_map = new Dictionary<DateTime, decimal>();

            //fast_redeem_last_month = DateTime.Now;

            foreach (DataRow r in dt_release_ready.Rows)
            {
                int date_type = int.Parse(r["date_type"].ToString());
                if (date_type == 0)
                {
                    DateTime after_red_freq_date = (DateTime)r["after_redeem_freq_date"];
                    DateTime after_notice_date = (DateTime)r["after_notice_date"];
                    if (after_red_freq_date >= after_notice_date)
                        r["ready_for_realse_dt"] = after_red_freq_date;
                    else
                        r["ready_for_realse_dt"] = after_notice_date;
                }
            }

            // group by all fund's rows "ready to release date" and SUM the units
            DataTable dt_grouped = dt_release_ready.AsEnumerable()
                        .GroupBy(r => new { fund_col = r["fund"], ready_date_col = r["ready_for_realse_dt"], date_type = r["date_type"] })
                        .Select(g =>
                        {
                            var row = dt_release_ready.NewRow();

                            row["fund"] = g.Key.fund_col;
                            row["units"] = g.Sum(r => decimal.Parse(r["units"].ToString()));
                            row["redeem_freq_num"] = g.Max(r => decimal.Parse(r["redeem_freq_num"].ToString()));
                            row["redemption_freq"] = g.Max(r => r["redemption_freq"].ToString());
                            row["investor_gate_period"] = g.Max(r => r["investor_gate_period"].ToString());
                            row["investor_gate_rate"] = g.Max(r => (r["investor_gate_rate"] == DBNull.Value ? 1 : decimal.Parse(r["investor_gate_rate"].ToString()))); // decimal.TryParse(r["investor_gate_rate"].ToString(), out null_out));
                            row["ready_for_realse_dt"] = g.Key.ready_date_col;
                            row["after_lock_notice_dt"] = g.Max(r => DateTime.Parse(r["after_lock_notice_dt"].ToString()));
                            row["nav"] = g.Max(r => decimal.Parse(r["nav"].ToString()));
                            row["quarter_shift"] = g.Max(r => int.Parse(r["quarter_shift"].ToString()));
                            row["date_type"] = g.Key.date_type;

                            return row;
                        }).CopyToDataTable();
                        
            funds_rows = dt_curr_portfolio.Select("row_type_num=0");
            foreach (DataRow r_fund in funds_rows)
            {
                decimal units = 0;
                fund = r_fund["fund"].ToString();

                var rep_fund = dt_report.Select("row_type = '" + fund + "'");
                if (rep_fund.Count() <= 1) //we need the fund for the "Fast Liquidty with fee" 
                    continue;
                int rep_row_idx = dt_report.Rows.IndexOf(rep_fund[1]);

                for_release = dt_grouped.Select("fund = '" + fund + "'", "action_date");
                foreach (DataRow r in for_release)
                {
                    nav = decimal.Parse(r["nav"].ToString());
                    units = decimal.Parse(r["units"].ToString());
                    ready_date = (DateTime)r["ready_for_realse_dt"]; //after_lock_notice_dt
                    quarter_shift = int.Parse(r["quarter_shift"].ToString());
                    int have_ig_penalty = dt_ig_penlty_funds.Select("fund = '" + fund + "'").Count();
                    ig_rate = decimal.Parse(r["investor_gate_rate"].ToString());
                    ig_period = r["investor_gate_period"].ToString();
                    dic_pay_map = get_fast_pay(fund, ready_date, units, nav, ig_rate, ig_period, have_ig_penalty, quarter_shift); //, redemption_freq, redeem_freq_num
                    foreach (KeyValuePair<DateTime, decimal> entry in dic_pay_map)
                    {
                        if (!dt_report.Columns.Contains(entry.Key.ToString("MM/yyyy")))
                            dt_report.Columns.Add(entry.Key.ToString("MM/yyyy"), typeof(int));

                        if (dt_report.Rows[rep_row_idx + 2][entry.Key.ToString("MM/yyyy")] == DBNull.Value)
                            dt_report.Rows[rep_row_idx + 2][entry.Key.ToString("MM/yyyy")] = (int)Math.Round(entry.Value, MidpointRounding.ToEven);//(int)entry.Value;
                        else
                            dt_report.Rows[rep_row_idx + 2][entry.Key.ToString("MM/yyyy")] = int.Parse(dt_report.Rows[rep_row_idx + 2][entry.Key.ToString("MM/yyyy")].ToString()) + (int)Math.Round(entry.Value, MidpointRounding.ToEven);//(int)entry.Value;

                        if (entry.Key > fast_redeem_last_month)
                            fast_redeem_last_month = entry.Key;
                    }


                    //=============================================================
                    //                      get the fees
                    //=============================================================
                    if (f_list.Exists(element => element == fund))
                    {
                        var redeem_fee_part = dt_report.Select("row_type = 'Redemption fee'");
                        redeem_fee_part_row = dt_report.Rows.IndexOf(redeem_fee_part[0]);
                        int reedem_fee_fund_row_idx = dt_report.Rows.IndexOf(rep_fund[2]); // we need the Index of the fund in "Redemption fee" part
                        int date_type = int.Parse(r["date_type"].ToString());
                        decimal penalty = 0;
                        if (date_type == 0)
                        {
                            var softlock_list = dt_fund_facts.Select("fund = '" + fund + "' and type = 'soft lockup'");
                            penalty = decimal.Parse(softlock_list[0]["val"].ToString());

                        }
                        else
                        {
                            var ig_penalty_list = dt_ig_penlty_funds.Select("fund = '" + fund + "'");
                            
                            if (ig_penalty_list.Count() > 0)
                            {
                                ig_rate = decimal.Parse(ig_penalty_list[0]["investor_gate_rate"].ToString());
                                penalty = decimal.Parse(ig_penalty_list[0]["val"].ToString());
                                penalty = penalty * (1 - ig_rate);
                            }
                        }
                        if (penalty > 0)
                        {
                            foreach (KeyValuePair<DateTime, decimal> entry in dic_pay_map)
                            {
                                if (dt_report.Rows[reedem_fee_fund_row_idx][entry.Key.ToString("MM/yyyy")] == DBNull.Value)
                                    dt_report.Rows[reedem_fee_fund_row_idx][entry.Key.ToString("MM/yyyy")] = (int)entry.Value * penalty / 100;
                                else
                                    dt_report.Rows[reedem_fee_fund_row_idx][entry.Key.ToString("MM/yyyy")] = int.Parse(dt_report.Rows[reedem_fee_fund_row_idx][entry.Key.ToString("MM/yyyy")].ToString()) * penalty / 100 + (int)entry.Value;
                            }
                        }
                    }
                }
                
            }
        }
        private Dictionary<DateTime, decimal> get_fast_pay(string fund, DateTime ready_date, decimal units, decimal nav, decimal ig_rate, string ig_period, int have_ig_penalty, int quarter_shift)
        {
            int financial_statement_month;
            string period;
            string val_type;
            int val;
            int ends_period;
            int calc_after_rep = 0;
            decimal pay_amnt;
            decimal curr_units;
            decimal after_rep_pcnt = 0;
            int idx = 1;
            decimal pay_units;
            DateTime pay_date = DateTime.MinValue;

            Dictionary<DateTime, decimal> dic_pay_map = new Dictionary<DateTime, decimal>();
            DataView dv = dt_fund_facts.DefaultView;
            dv.RowFilter = "fund = '" + fund + "' and type = 'payout terms' and payout_type <> 'partial_redeem'";
            var ff_pay_terms = dv.ToTable(); // dt_fund_facts.Select("fund = '" + fund + "' and type = 'payout terms'");
            if (ff_pay_terms.Rows.Count == 0)
            {
                //add default payout terms
                ff_pay_terms.Rows.Add(fund, "payout terms", null, null, null, null, null, null, "Day", 0, 1, "Day", 1);
            }

            int holdBackPcntFrom = ff_pay_terms.Rows[0]["holdBackPcntFrom"] == DBNull.Value ? 0 : Convert.ToInt32(ff_pay_terms.Rows[0]["holdBackPcntFrom"].ToString());
            decimal last_unit_payment = 0;
            var ff_after_rep = ff_pay_terms.Select("period = 'after_rep'");
            if (ff_after_rep.Count() > 0)
            {
                calc_after_rep = 1;
                val_type = ff_after_rep[0]["val_type"].ToString();

                if (val_type == "%")
                {
                    after_rep_pcnt = decimal.Parse(ff_after_rep[0]["val"].ToString()) / 100;
                }
                else
                {
                    after_rep_pcnt = 1;
                }
            }
            //curr_units = units - units * after_rep_pcnt;
            if (holdBackPcntFrom == 1)
                curr_units = units - units * after_rep_pcnt;
            else //if(holdBackPcntFrom == 0)
            {
                curr_units = units;
                last_unit_payment = units * ig_rate;
            }

            int i = 0;
            while (curr_units > 1)
            {
                //if fund have Investors Gate period and Investors Gate Level - but NOT ig penalty ==> calc the pay date according to ig period and level
                if (!string.IsNullOrEmpty(ig_period) && have_ig_penalty == 0)
                {
                    // CALC according to Investor Gate Frequency
                    if (i == 0) // the pay_date of the firs time was calculated in the stored_procedure
                        i++;
                    else
                    {
                        if (ig_period.ToLower() == "12 months")
                            ready_date = ready_date.AddMonths(12);
                        if (ig_period.ToLower() == "3 months")
                            ready_date = ready_date.AddMonths(3);
                        if (ig_period.ToLower() == "monthly")
                            ready_date = DateTime.DaysInMonth(ready_date.Year, ready_date.Month) > ready_date.Day ? new DateTime(ready_date.Year, ready_date.Month, 1).AddMonths(1).AddDays(-1) : ready_date.AddMonths(1);
                        if (ig_period.ToLower() == "quarterly")
                            ready_date = ready_date.AddMonths(3 - (ready_date.Month) % 3 + quarter_shift); //ready_date.AddMonths(3 - (ready_date.Month - 1) % 3 + quarter_shift).AddDays(-ready_date.Day); //.AddDays(-pay_date.Day + 1);
                    }
                    //ready_date.Date.AddMonths(3 - (ready_date.Month - 1) % 3).AddDays(-ready_date.Day)
                }

                int k = 0;
                // CALC PayOut terms
                foreach (DataRow r in ff_pay_terms.Rows)
                {
                    k++;
                    period = r["period"].ToString();

                    if (period == "partial_redeem")
                        continue;
                    if (period == "after_rep")
                    {
                        //if (k == ff_pay_terms.Rows.Count)
                        //    curr_units = 0;

                        continue;
                    }

                    val_type = r["val_type"].ToString();
                    val = int.Parse(r["val"].ToString());

                    ends_period = r["ends"] == DBNull.Value ? 0 : int.Parse(r["ends"].ToString());
                    //===============================
                    if (calc_after_rep == 1 && holdBackPcntFrom == 0)
                    {
                        pay_units = units * ig_rate;
                        curr_units = curr_units - pay_units;
                        if (curr_units < 1) //last_unit_payment
                        {
                            //curr_units = curr_units - curr_units * after_rep_pcnt;
                            pay_units = last_unit_payment - last_unit_payment * after_rep_pcnt;
                        }
                    }
                    else
                    {
                        if (val_type == "%")
                            pay_units = units * val / 100 * ig_rate;
                        else
                            pay_units = units * ig_rate;

                        curr_units = curr_units - pay_units;
                    }
                    //==================================
                    //if (val_type == "%")
                    //    pay_units = units * val / 100 * ig_rate;
                    //else
                    //    pay_units = units * ig_rate;
                    //curr_units = curr_units - pay_units;

                    if (period.ToLower() == "day")
                        pay_date = ready_date.AddDays(ends_period);
                    if (period.ToLower() == "months")
                        pay_date = ready_date.AddMonths(ends_period);
                    if (period.ToLower() == "year")
                        pay_date = ready_date.AddYears(ends_period);
                    if (period.ToLower() == "full_redeem")
                    {
                        if (val_type.ToLower() == "day")
                            pay_date = ready_date.AddDays(val);
                        if (val_type.ToLower() == "month")
                            pay_date = ready_date.AddMonths(val);
                        if (val_type.ToLower() == "year")
                            pay_date = ready_date.AddYears(val);
                    }

                    if (string.IsNullOrEmpty(period))
                    {
                        pay_date = ready_date; //.AddDays(1);
                    }

                    pay_amnt = pay_units * nav;
                    //}
                    if (dic_pay_map.ContainsKey(pay_date))
                        dic_pay_map[pay_date] += pay_amnt;
                    else
                        dic_pay_map.Add(pay_date, pay_amnt);
                }
                idx++;
            }

            // CALC After Annual Report - payment
            if (calc_after_rep == 1)
            {
                financial_statement_month = int.Parse(ff_after_rep[0]["financial_statement_month"].ToString());
                val_type = ff_after_rep[0]["val_type"].ToString();
                val = int.Parse(ff_after_rep[0]["val"].ToString());

                ends_period = ff_after_rep[0]["ends"] == DBNull.Value || ff_after_rep[0]["ends"].ToString() == string.Empty ? 0 : int.Parse(ff_after_rep[0]["ends"].ToString());

                if (ready_date.Month > financial_statement_month)
                    pay_date = DateTime.Parse((ready_date.Year + 1).ToString() + "-" + financial_statement_month.ToString() + "-1").AddDays(ends_period);
                else
                    pay_date = DateTime.Parse(ready_date.Year.ToString() + "-" + financial_statement_month.ToString() + "-1").AddDays(ends_period);

                if (val_type == "%")
                {
                    after_rep_pcnt = decimal.Parse(ff_after_rep[0]["val"].ToString()) / 100;
                }
                else
                {
                    //set to last day of month
                    pay_date = new DateTime(ready_date.Year, ready_date.Month, 1).AddMonths(1).AddDays(-1);

                    //val = int.Parse(ff_after_rep[0]["val"].ToString());
                    if (val_type.ToLower() == "day")
                        pay_date = pay_date.AddDays(val);
                    if (val_type.ToLower() == "month")
                        pay_date = pay_date.AddMonths(val);
                    if (val_type.ToLower() == "year")
                        pay_date = pay_date.AddYears(val);

                    after_rep_pcnt = 1;
                }

                if (holdBackPcntFrom == 0)
                    pay_amnt = last_unit_payment * nav * after_rep_pcnt;
                else
                    pay_amnt = units * nav * after_rep_pcnt;

                //pay_amnt = units * nav * after_rep_pcnt;
                
                if (dic_pay_map.ContainsKey(pay_date))
                    dic_pay_map[pay_date] += pay_amnt;
                else
                    dic_pay_map.Add(pay_date, pay_amnt);
            }

            return dic_pay_map;
        }

        private int find_row_idx_by_val(DataTable dt, int start_row, int end_row, string val)
        {
            int idx = -1;
            for(int i = start_row; i < end_row; i++)
            {
                var row = dt.Rows[i];
                if(row["row_type"].ToString()==val)
                {
                    idx = i;
                    break;
                }
            }
            return idx;
        }
        private int AcntSum()
        {
            decimal sum = 0;
            
            foreach (DataRow r in dt_curr_portfolio.Rows)
            {
                if (int.Parse(r["row_type_num"].ToString()) == 0)
                {
                    sum += decimal.Parse(r["total_fund_amnt"].ToString(), System.Globalization.NumberStyles.Float);
                }
            }
            return (int)sum;
        }
        private void set_formula()
        {
            var redeem_proceeds = dt_report.Select("row_type = 'Redemption Proceeds'");
            int redeem_proceeds_row_idx = dt_report.Rows.IndexOf(redeem_proceeds[0]);
            var net_bal = dt_report.Select("row_type = 'Net Balance'");
            int net_bal_row_idx = dt_report.Rows.IndexOf(net_bal[0]);
            var net_cash_for_subscribe = dt_report.Select("row_type = 'Net cash available for fund subsriptions'");
            int net_cash_for_subscribe_row_idx = dt_report.Rows.IndexOf(net_cash_for_subscribe[0]);
            var total_subscribe = dt_report.Select("row_type = 'Total Funds Subscriptions'");
            int total_subscribe_row_idx = dt_report.Rows.IndexOf(total_subscribe[0]);
            var net_bal_eom = dt_report.Select("row_type = 'Net balance end of month'");
            int net_bal_eom_row_idx = dt_report.Rows.IndexOf(net_bal_eom[0]);
            var bank_bal_row = dt_report.Select("row_type = 'Bank Balance'");
            int bank_bal_row_idx = dt_report.Rows.IndexOf(bank_bal_row[0]);
            var monthly_cash_flow_row = dt_report.Select("row_type = 'Monthly Cash flow'");
            int monthly_cash_flow_row_idx = dt_report.Rows.IndexOf(monthly_cash_flow_row[0]);

            string formula_redeem_proceed = "0";
            string formula_net_balance = "0";
            string formula_subscribe_amnt = "0";
            string formula_monthly_cash_flow = "0";
            //

            int sum_acnt = AcntSum();
            sum_acnt = sum_acnt == 0 ? 1 : sum_acnt;
            dt_report.Rows[monthly_cash_flow_row_idx][col_to_start - 1] = sum_acnt;

            // Set formula for calculating balance.
            fpSpread.Sheets[0].ReferenceStyle = FarPoint.Win.Spread.Model.ReferenceStyle.R1C1;
            int i;
            int accepted_pending;
            //========================================================================================================
            //              calc formula only until "Liquidty profile with redemption fee payment"                  //
            //========================================================================================================
            for (i = 0; i <= fast_liq_with_fee_start_row - 1; i++)
            {
                //if (fpSpread.Sheets[0].Cells[i, col_to_start - 2].Value.ToString() == "redeem_pend_prev_period")
                //    formula_redeem_proceed += " + R[" + (i - 5).ToString() + "]C";
                if (dt_report.Rows[i]["row_type"].Equals("redeem_pend_prev_period") || dt_report.Rows[i]["row_type"].Equals("redeem_amnt"))
                    formula_redeem_proceed += " + R[" + (i - redeem_proceeds_row_idx).ToString() + "]C";

                if (dt_report.Rows[i]["row_type"].Equals("subscribe_amnt"))
                {
                    formula_subscribe_amnt += " + R[" + (i - total_subscribe_row_idx).ToString() + "]C";
                }

                if (dt_report.Rows[i]["row_type"].Equals("balance_potent_redeems"))
                {
                    accepted_pending = dt_report.Rows[i - 1][col_to_start -1] == DBNull.Value ? 0 : int.Parse(dt_report.Rows[i - 1][col_to_start - 1].ToString());
                    dt_report.Rows[i][col_to_start - 1] = int.Parse(dt_report.Rows[i - 2][col_to_start - 1].ToString()) - accepted_pending;
                    formula_monthly_cash_flow += " + R[" + (i - monthly_cash_flow_row_idx).ToString() + "]C + R[" + (i - (monthly_cash_flow_row_idx) - 1).ToString() + "]C";
                }
            }

            //"Net Balance"
            formula_net_balance = "R[-6]C + R[-5]C - R[-4]C + R[-3]C - R[-2]C"; //"R[-6]C + R[-1]C - R[-5]C + R[-4]C - R[-3]C";

            //========================================================================================================+
            //              calc formula FROM "Liquidty profile with redemption fee payment" row                     //
            //========================================================================================================+
            int fast_monthly_cash_flow_row_idx = dt_report.Rows.IndexOf(monthly_cash_flow_row[1]);
            dt_report.Rows[fast_monthly_cash_flow_row_idx][col_to_start - 1] = sum_acnt;
            string formula_fast_monthly_cash_flow = "0";
            int fast_accepted_pending;

            for (i = fast_liq_with_fee_start_row + 1; i <= fpSpread.ActiveSheet.RowCount - 1; i++)
            {
                if (dt_report.Rows[i]["row_type"].Equals("balance_potent_redeems"))
                {
                    fast_accepted_pending = dt_report.Rows[i - 1][col_to_start - 1] == DBNull.Value ? 0 : int.Parse(dt_report.Rows[i - 1][col_to_start - 1].ToString());
                    dt_report.Rows[i][col_to_start - 1] = int.Parse(dt_report.Rows[i - 2][col_to_start - 1].ToString()) - fast_accepted_pending;
                    formula_fast_monthly_cash_flow += " + R[" + (i - fast_monthly_cash_flow_row_idx).ToString() + "]C + R[" + (i - fast_monthly_cash_flow_row_idx - 1).ToString() + "]C";
                }
            }

            //================= update fees total
            string formula_fees_total = "0";
            if (redeem_fee_part_row > 0)
            {
                for (i = redeem_fee_part_row + 1; i < dt_report.Rows.Count - 4; i++)
                {
                    formula_fees_total += " + R[" + (redeem_fee_part_row - i).ToString() + "]C";
                }
            }
            

            //==========================================================================================================
            //                              add formula to all relevant columns                                       //
            //==========================================================================================================

            for (int c = col_to_start; c < fpSpread.ActiveSheet.ColumnCount; c++)
            {                
                fpSpread.Sheets[0].Cells[redeem_proceeds_row_idx, c].Formula = formula_redeem_proceed;
                fpSpread.Sheets[0].Cells[net_bal_row_idx, c].Formula = formula_net_balance;
                fpSpread.Sheets[0].Cells[total_subscribe_row_idx, c].Formula = formula_subscribe_amnt;
                fpSpread.Sheets[0].Cells[net_cash_for_subscribe_row_idx, c].Formula = "R[-2]C + R[-1]C";
                fpSpread.Sheets[0].Cells[net_bal_eom_row_idx, c].Formula = "R[-2]C - R[-1]C";

                fpSpread.Sheets[0].Cells[bank_bal_row_idx, c].Formula = c == col_to_start ? "RC[-1]" : "R[9]C[-1]";
                
                        //Monthly Cash flow
                fpSpread.Sheets[0].Cells[monthly_cash_flow_row_idx, c].Formula = formula_monthly_cash_flow;
                        //Accumulated Cash Flow
                fpSpread.Sheets[0].Cells[monthly_cash_flow_row_idx + 1, c].Formula = c == col_to_start ? "R[-1]C" : "R[-1]C + RC[-1]";
                        //Accumulated Cash Flow %
                fpSpread.Sheets[0].Cells[monthly_cash_flow_row_idx + 2, c].Formula = "R[-1]C / " + sum_acnt.ToString();

                if (c > dt_report.Columns[fast_redeem_last_month.ToString("MM/yyyy")].Ordinal)
                    continue;
                        //Monthly Cash flow - "Liquidty profile with redemption fee payment"
                fpSpread.Sheets[0].Cells[fast_monthly_cash_flow_row_idx, c].Formula = formula_fast_monthly_cash_flow;
                        //Accumulated Cash Flow - "Liquidty profile with redemption fee payment"
                fpSpread.Sheets[0].Cells[fast_monthly_cash_flow_row_idx + 1, c].Formula = c == col_to_start ? "R[-1]C" : "R[-1]C + RC[-1]";
                        //Accumulated Cash Flow % - "Liquidty profile with redemption fee payment"
                fpSpread.Sheets[0].Cells[fast_monthly_cash_flow_row_idx + 2, c].Formula = "R[-1]C / " + sum_acnt.ToString();

                        //Total Fees
                fpSpread.Sheets[0].Cells[dt_report.Rows.Count - 4, c].Formula = formula_fees_total;
                        //NET CASH Flow
                fpSpread.Sheets[0].Cells[dt_report.Rows.Count - 3, c].Formula = "R[" + (fast_monthly_cash_flow_row_idx - (dt_report.Rows.Count - 3)).ToString() + "]C - R[-1]C";
                        //Accumulated 
                fpSpread.Sheets[0].Cells[dt_report.Rows.Count - 2, c].Formula = c == col_to_start ? "R[-1]C" : "R[-1]C + RC[-1]";
                        //Accumulated % 
                fpSpread.Sheets[0].Cells[dt_report.Rows.Count - 1, c].Formula = "R[-1]C / " + sum_acnt.ToString();
            }
        }

        private bool check_fund_in_portfolio(string fund)
        {
            //we check dt_report, because we want to know if added also in the external funds
            var fund_cntr = dt_report.Select("row_type = '" + fund + "'");
            if (fund_cntr.Count() > 0)
                return true;
            else
                return false;
        }
        private void add_external_fund(string fund)
        {
            if (external_fund_row_start == -1)
            {
                DataRow new_r = dt_report.NewRow();
                new_r["rep_type"] = "External Funds";

                var last_portfolio_row = dt_report.Select("row_type = 'Monthly Cash flow'")[0];
                external_fund_row_start = dt_report.Rows.IndexOf(last_portfolio_row);
                external_fund_last_row = external_fund_row_start;
                dt_report.Rows.InsertAt(new_r, external_fund_row_start);

                fast_liq_with_fee_start_row++;
                redeem_fee_part_row++;
            }

            DataRow new_row = dt_report.NewRow();
            new_row["is_bold"] = 1;
            new_row["row_type"] = fund;
            dt_report.Rows.InsertAt(new_row, external_fund_last_row + 1);

            external_fund_last_row++;
            fast_liq_with_fee_start_row++;
            redeem_fee_part_row++;

            //===========    SET BOLD
            int row_type_col_idx = dt_report.Columns["row_type"].Ordinal;
            fpSpread_Sheet1.Cells[external_fund_last_row, row_type_col_idx].Font = font_bold;
            //=======================
            new_row = dt_report.NewRow();
            new_row["row_type"] = "subscribe_amnt";
            dt_report.Rows.InsertAt(new_row, external_fund_last_row + 1);

            external_fund_last_row++;
            fast_liq_with_fee_start_row++;
            redeem_fee_part_row++;

            //===========   SET BORDER
            fpSpread.Sheets[0].Cells[external_fund_last_row, col_to_start, external_fund_last_row, dt_report.Columns.Count - 1].Border = new FarPoint.Win.LineBorder(Color.Black, 1);
            //========================
            fpSpread.SuspendLayout();
            set_formula();
            
            //set_cols();
            fpSpread.ResumeLayout();
        }
        #endregion

        #region Events
        private void Form5_Load(object sender, EventArgs e)
        {
            set_status_bar();
            //fpSpread.DataSource = dt_report;
            refresh();
        }

        private void C1NumEdit_BankBalance_ValueChanged(object sender, EventArgs e)
        {
            fpSpread.Sheets[0].Cells[0, col_to_start - 1].Value = c1NumEdit_BankBalance.Value;
        }

        private void btn_refresh_Click(object sender, EventArgs e)
        {
            refresh();
        }

        private void btn_excel_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog1 = new SaveFileDialog();
            saveFileDialog1.Filter = "Excel Files|*.xls;*.xlsx;*.xlsm";
            saveFileDialog1.Title = "Save to Excel File";
            saveFileDialog1.InitialDirectory = @"C:\";
            //saveFileDialog1.CheckFileExists = true;
            saveFileDialog1.CheckPathExists = true;
            saveFileDialog1.RestoreDirectory = true;
            saveFileDialog1.FilterIndex = 2;
            saveFileDialog1.DefaultExt = "xlsx";
            saveFileDialog1.ShowDialog();

            //set the EditorValue to string to export the string
            //comboCell.EditorValue = EditorValue.String;

            // Save spread data to an Excel file (.xlsx).
            //fpSpread.SaveExcel("C:\\tmp 2\\excelfile.xlsx", FarPoint.Excel.ExcelSaveFlags.UseOOXMLFormat | FarPoint.Excel.ExcelSaveFlags.Exchangeable | FarPoint.Excel.ExcelSaveFlags.SaveBothCustomRowAndColumnHeaders);
            fpSpread.Sheets[0].ColumnHeader.Cells[0, (int)dt_report.Columns["rep_type"].Ordinal].Value = General.Globals.portfolio;
            try
            {
                fpSpread.SaveExcel(saveFileDialog1.FileName, FarPoint.Excel.ExcelSaveFlags.UseOOXMLFormat | FarPoint.Excel.ExcelSaveFlags.SaveBothCustomRowAndColumnHeaders); //"C:\\tmp 2\\excelfile.xlsx"
            }
            catch (Exception err)
            {
                MessageBox.Show(err.Message + "\nthe file is probably open, close it and then try again");
            }
            fpSpread.Sheets[0].ColumnHeader.Cells[0, (int)dt_report.Columns["rep_type"].Ordinal].Value = "";
        }

        private void btn_add_Click(object sender, EventArgs e)
        {
            //using (frm_approved_list form2 = new frm_approved_list())
            //{
            //    if (form2.ShowDialog() == DialogResult.OK)
            //    {
            //        if (!string.IsNullOrEmpty(form2.fund_name))
            //        {
            //            string fund = form2.fund_name;
            //            if (check_fund_in_portfolio(fund))
            //            {
            //                MessageBox.Show("fund '" + fund + "' allready exists in portfolio");
            //                return;
            //            }
            //            else
            //                add_external_fund(fund);
            //        }
            //    }
            //}
            //================================================================
            if (!panel1.Controls.Contains(ucAddFund))
            {
                panel1.Controls.Add(ucAddFund);
                //ucAddFund.Dock = DockStyle.Fill;
                int x = btn_add.Location.X + btn_add.Width - ucAddFund.Width + 5;
                ucAddFund.Location = new Point(x, btn_excel.Location.Y - 5);
                //ucAddFund.BringToFront();

                ucAddFund.SelectFundEvent += UcAddFund_SelectFundEvent;
                ucAddFund.CancelSelectFundEvent += UcAddFund_CancelSelectFundEvent;

            }
            ucAddFund.BringToFront();
        }
        private void UcAddFund_CancelSelectFundEvent()
        {
            ucAddFund.SelectFundEvent -= UcAddFund_SelectFundEvent;
            ucAddFund.CancelSelectFundEvent -= UcAddFund_CancelSelectFundEvent;

            panel1.Controls.Remove(ucAddFund);
        }

        private void UcAddFund_SelectFundEvent()
        {
            if (string.IsNullOrEmpty(ucAddFund.selected_fund))
                return;
            if (check_fund_in_portfolio(ucAddFund.selected_fund))
            {
                MessageBox.Show("fund '" + ucAddFund.selected_fund + "' allready exists in portfolio");
                return;
            }
            add_external_fund(ucAddFund.selected_fund);
        }

        #endregion

    }
}
