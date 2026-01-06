using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using C1.Win.C1FlexGrid;

namespace BSP_cashFlow
{
    public partial class frm_approved_list : Form
    {
        General.DAL dal = new General.DAL();
        DataTable dt_result = new DataTable();
        string fund = string.Empty;

        public string fund_name
        {
            get { return fund; }
        }

        public frm_approved_list()
        {
            InitializeComponent();

            _flex.DoubleClick += _flex_DoubleClick;
            _flex.MouseMove += _flex_MouseMove;
        }

        private void _flex_MouseMove(object sender, MouseEventArgs e)
        {
            if (dt_result.Rows.Count == 0)
                return;
            int curr_col = _flex.MouseCol;
            int curr_row = _flex.MouseRow;

            if (curr_col > 0)
            {
                string tip = _flex.Rows[curr_row][curr_col].ToString();
                if (tip != toolTip1.GetToolTip(_flex))
                {
                    toolTip1.SetToolTip(_flex, tip);
                }
                else
                {
                    toolTip1.SetToolTip(_flex, string.Empty);
                }
            }
            
        }

        private void refresh()
        {
            dal.ConnectToDB(General.Globals.AcntConnectionStr);
            dt_result = dal.query_get_funds_by_status(dal.db_connection, "approved");
            _flex.DataSource = dt_result;

            set_flex_cols();
        }

        private void StyleGrid(C1FlexGrid fg)
        {
            fg.Dock = DockStyle.Fill;
            fg.AllowEditing = false;
            
            fg.DrawMode = DrawModeEnum.OwnerDraw;

            fg.SelectionMode = SelectionModeEnum.Row;//.RowRange;

            fg.FocusRect = FocusRectEnum.None;

            fg.ForeColor = Color.FromArgb(255, 0, 0, 0);
            fg.Font = new Font("Segoe UI", 9f); //new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Pixel);

            fg.Styles.Fixed.BackColor = Color.CadetBlue; // Color.FromArgb(255, 0, 174, 219);
            fg.Styles.Fixed.ForeColor = Color.White;
            fg.Styles.Normal.Border.Color = Color.LightGray;
            fg.Rows.DefaultSize = 26;
            

            fg.Styles.Fixed.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            
            fg.Styles.Frozen.BackColor = Color.White;
            fg.Styles.Frozen.ForeColor = Color.Black;
            
            fg.Styles.Fixed.WordWrap = true;
            fg.BorderStyle = C1.Win.C1FlexGrid.Util.BaseControls.BorderStyleEnum.None;
            fg.Styles.EmptyArea.BackColor = Color.White;

            fg.Cols.Grid.BorderStyle = C1.Win.C1FlexGrid.Util.BaseControls.BorderStyleEnum.FixedSingle;

            fg.Styles.Highlight.BackColor = Color.White; // fg.Styles.Focus.BackColor;
            fg.Styles.Highlight.ForeColor = Color.Black; // fg.Styles.Focus.ForeColor;
                        
        }

        private void set_flex_cols()
        {
            _flex.Styles.Fixed.TextAlign = C1.Win.C1FlexGrid.TextAlignEnum.CenterTop;
            _flex.Styles.Fixed.Font = new Font("Arial", 9, FontStyle.Bold);
            _flex.Styles.Normal.TextAlign = C1.Win.C1FlexGrid.TextAlignEnum.CenterCenter;

            //_flex.Cols.Frozen = 2;
            
            _flex.Cols["fund"].Caption = "Fund";
            _flex.Cols["fund"].Width = _flex.Width;
                        
            //this is what in DataGridView is called dgv.RowHeadersVisible
            _flex.Cols[0].Visible = false;


        }

        private void frm_approved_list_Load(object sender, EventArgs e)
        {
            StyleGrid(_flex);
            refresh();
        }

        private void _flex_DoubleClick(object sender, EventArgs e)
        {
            int row = _flex.MouseRow;
            if (row <= 0)
                return;

            fund = _flex.Rows[row]["fund"].ToString();
            DialogResult = DialogResult.OK;
        }

    }
}
