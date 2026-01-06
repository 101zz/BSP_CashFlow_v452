namespace BSP_cashFlow
{
    partial class uc_addFund
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(uc_addFund));
            this.panel1 = new System.Windows.Forms.Panel();
            this.c1Combo_fundList = new C1.Win.C1List.C1Combo();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnOK = new System.Windows.Forms.Button();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.c1Combo_fundList)).BeginInit();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.btnCancel);
            this.panel1.Controls.Add(this.btnOK);
            this.panel1.Controls.Add(this.c1Combo_fundList);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel1.Location = new System.Drawing.Point(0, 0);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(310, 33);
            this.panel1.TabIndex = 0;
            // 
            // c1Combo_fundList
            // 
            this.c1Combo_fundList.Caption = "";
            this.c1Combo_fundList.CharacterCasing = System.Windows.Forms.CharacterCasing.Normal;
            this.c1Combo_fundList.DeadAreaBackColor = System.Drawing.Color.Empty;
            this.c1Combo_fundList.Images.Add(((System.Drawing.Image)(resources.GetObject("c1Combo_fundList.Images"))));
            this.c1Combo_fundList.Location = new System.Drawing.Point(3, 6);
            this.c1Combo_fundList.MatchEntryTimeout = ((long)(2000));
            this.c1Combo_fundList.MaxDropDownItems = ((short)(5));
            this.c1Combo_fundList.MaxLength = 32767;
            this.c1Combo_fundList.MouseCursor = System.Windows.Forms.Cursors.Default;
            this.c1Combo_fundList.Name = "c1Combo_fundList";
            this.c1Combo_fundList.RowSubDividerColor = System.Drawing.Color.DarkGray;
            this.c1Combo_fundList.Size = new System.Drawing.Size(241, 21);
            this.c1Combo_fundList.TabIndex = 0;
            this.c1Combo_fundList.Text = "c1Combo1";
            this.c1Combo_fundList.PropBag = resources.GetString("c1Combo_fundList.PropBag");
            // 
            // btnCancel
            // 
            this.btnCancel.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.btnCancel.Image = global::BSP_cashFlow.Properties.Resources.cancel;
            this.btnCancel.Location = new System.Drawing.Point(278, 5);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(29, 23);
            this.btnCancel.TabIndex = 5;
            this.btnCancel.Tag = "Cancel";
            this.btnCancel.UseVisualStyleBackColor = true;
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnOK
            // 
            this.btnOK.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.btnOK.Image = global::BSP_cashFlow.Properties.Resources.ok;
            this.btnOK.Location = new System.Drawing.Point(249, 5);
            this.btnOK.Name = "btnOK";
            this.btnOK.Size = new System.Drawing.Size(28, 23);
            this.btnOK.TabIndex = 4;
            this.btnOK.Tag = "OK";
            this.btnOK.UseVisualStyleBackColor = true;
            this.btnOK.Click += new System.EventHandler(this.btnOK_Click);
            // 
            // uc_addFund
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.panel1);
            this.Name = "uc_addFund";
            this.Size = new System.Drawing.Size(310, 33);
            this.Load += new System.EventHandler(this.uc_addFund_Load);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.c1Combo_fundList)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panel1;
        private C1.Win.C1List.C1Combo c1Combo_fundList;
        private System.Windows.Forms.Button btnOK;
        private System.Windows.Forms.Button btnCancel;
    }
}
