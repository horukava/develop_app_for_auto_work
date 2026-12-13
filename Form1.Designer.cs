namespace NIR
{
    partial class Form1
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

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            label1 = new Label();
            comboBox1 = new ComboBox();
            buttonOpen = new Button();
            dataGridView1 = new DataGridView();
            labelId = new Label();
            textBoxId = new TextBox();
            labelFullName = new Label();
            textBoxFullName = new TextBox();
            labelBase = new Label();
            textBoxBase = new TextBox();
            labelGroup = new Label();
            textBoxGroup = new TextBox();
            labelTeacherId = new Label();
            textBoxTeacherId = new TextBox();
            labelTheme = new Label();
            textBoxTheme = new TextBox();
            buttonAdd = new Button();
            buttonUpdate = new Button();
            buttonDelete = new Button();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(12, 12);
            label1.Name = "label1";
            label1.Size = new Size(102, 15);
            label1.TabIndex = 0;
            label1.Text = "Фильтр по группе";
            label1.Click += label1_Click;
            // 
            // comboBox1
            // 
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox1.FormattingEnabled = true;
            comboBox1.Location = new Point(120, 9);
            comboBox1.Name = "comboBox1";
            comboBox1.Size = new Size(220, 23);
            comboBox1.TabIndex = 1;
            comboBox1.SelectedIndexChanged += comboBox1_SelectedIndexChanged;
            // 
            // buttonOpen
            // 
            buttonOpen.Location = new Point(355, 8);
            buttonOpen.Name = "buttonOpen";
            buttonOpen.Size = new Size(95, 24);
            buttonOpen.TabIndex = 2;
            buttonOpen.Text = "Обновить";
            buttonOpen.UseVisualStyleBackColor = true;
            buttonOpen.Click += button1_Click;
            // 
            // dataGridView1
            // 
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Location = new Point(12, 48);
            dataGridView1.MultiSelect = false;
            dataGridView1.Name = "dataGridView1";
            dataGridView1.ReadOnly = true;
            dataGridView1.RowHeadersWidth = 51;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.Size = new Size(625, 470);
            dataGridView1.TabIndex = 3;
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
            // 
            // labelId
            // 
            labelId.AutoSize = true;
            labelId.Location = new Point(655, 48);
            labelId.Name = "labelId";
            labelId.Size = new Size(45, 15);
            labelId.TabIndex = 4;
            labelId.Text = "number";
            // 
            // textBoxId
            // 
            textBoxId.Location = new Point(655, 66);
            textBoxId.Name = "textBoxId";
            textBoxId.ReadOnly = true;
            textBoxId.Size = new Size(250, 23);
            textBoxId.TabIndex = 5;
            // 
            // labelFullName
            // 
            labelFullName.AutoSize = true;
            labelFullName.Location = new Point(655, 102);
            labelFullName.Name = "labelFullName";
            labelFullName.Size = new Size(47, 15);
            labelFullName.TabIndex = 6;
            labelFullName.Text = "namest";
            // 
            // textBoxFullName
            // 
            textBoxFullName.Location = new Point(655, 120);
            textBoxFullName.Name = "textBoxFullName";
            textBoxFullName.Size = new Size(250, 23);
            textBoxFullName.TabIndex = 7;
            // 
            // labelBase
            // 
            labelBase.AutoSize = true;
            labelBase.Location = new Point(655, 156);
            labelBase.Name = "labelBase";
            labelBase.Size = new Size(31, 15);
            labelBase.TabIndex = 8;
            labelBase.Text = "base";
            // 
            // textBoxBase
            // 
            textBoxBase.Location = new Point(655, 174);
            textBoxBase.Name = "textBoxBase";
            textBoxBase.Size = new Size(250, 23);
            textBoxBase.TabIndex = 9;
            // 
            // labelGroup
            // 
            labelGroup.AutoSize = true;
            labelGroup.Location = new Point(655, 210);
            labelGroup.Name = "labelGroup";
            labelGroup.Size = new Size(43, 15);
            labelGroup.TabIndex = 10;
            labelGroup.Text = "groupst";
            // 
            // textBoxGroup
            // 
            textBoxGroup.Location = new Point(655, 228);
            textBoxGroup.Name = "textBoxGroup";
            textBoxGroup.Size = new Size(250, 23);
            textBoxGroup.TabIndex = 11;
            // 
            // labelTeacherId
            // 
            labelTeacherId.AutoSize = true;
            labelTeacherId.Location = new Point(655, 264);
            labelTeacherId.Name = "labelTeacherId";
            labelTeacherId.Size = new Size(56, 15);
            labelTeacherId.TabIndex = 12;
            labelTeacherId.Text = "teacherid";
            // 
            // textBoxTeacherId
            // 
            textBoxTeacherId.Location = new Point(655, 282);
            textBoxTeacherId.Name = "textBoxTeacherId";
            textBoxTeacherId.Size = new Size(250, 23);
            textBoxTeacherId.TabIndex = 13;
            // 
            // labelTheme
            // 
            labelTheme.AutoSize = true;
            labelTheme.Location = new Point(655, 318);
            labelTheme.Name = "labelTheme";
            labelTheme.Size = new Size(41, 15);
            labelTheme.TabIndex = 14;
            labelTheme.Text = "theme";
            // 
            // textBoxTheme
            // 
            textBoxTheme.Location = new Point(655, 336);
            textBoxTheme.Multiline = true;
            textBoxTheme.Name = "textBoxTheme";
            textBoxTheme.Size = new Size(250, 72);
            textBoxTheme.TabIndex = 15;
            // 
            // buttonAdd
            // 
            buttonAdd.Location = new Point(655, 426);
            buttonAdd.Name = "buttonAdd";
            buttonAdd.Size = new Size(250, 28);
            buttonAdd.TabIndex = 16;
            buttonAdd.Text = "Добавить";
            buttonAdd.UseVisualStyleBackColor = true;
            buttonAdd.Click += buttonAdd_Click;
            // 
            // buttonUpdate
            // 
            buttonUpdate.Location = new Point(655, 460);
            buttonUpdate.Name = "buttonUpdate";
            buttonUpdate.Size = new Size(250, 28);
            buttonUpdate.TabIndex = 17;
            buttonUpdate.Text = "Изменить";
            buttonUpdate.UseVisualStyleBackColor = true;
            buttonUpdate.Click += buttonUpdate_Click;
            // 
            // buttonDelete
            // 
            buttonDelete.Location = new Point(655, 494);
            buttonDelete.Name = "buttonDelete";
            buttonDelete.Size = new Size(250, 28);
            buttonDelete.TabIndex = 18;
            buttonDelete.Text = "Удалить";
            buttonDelete.UseVisualStyleBackColor = true;
            buttonDelete.Click += buttonDelete_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(926, 533);
            Controls.Add(buttonDelete);
            Controls.Add(buttonUpdate);
            Controls.Add(buttonAdd);
            Controls.Add(textBoxTheme);
            Controls.Add(labelTheme);
            Controls.Add(textBoxTeacherId);
            Controls.Add(labelTeacherId);
            Controls.Add(textBoxGroup);
            Controls.Add(labelGroup);
            Controls.Add(textBoxBase);
            Controls.Add(labelBase);
            Controls.Add(textBoxFullName);
            Controls.Add(labelFullName);
            Controls.Add(textBoxId);
            Controls.Add(labelId);
            Controls.Add(dataGridView1);
            Controls.Add(buttonOpen);
            Controls.Add(comboBox1);
            Controls.Add(label1);
            Margin = new Padding(3, 2, 3, 2);
            Name = "Form1";
            Text = "students CRUD";
            Load += Form1_Load;
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label label1;
        private ComboBox comboBox1;
        private Button buttonOpen;
        private DataGridView dataGridView1;
        private Label labelId;
        private TextBox textBoxId;
        private Label labelFullName;
        private TextBox textBoxFullName;
        private Label labelBase;
        private TextBox textBoxBase;
        private Label labelGroup;
        private TextBox textBoxGroup;
        private Label labelTeacherId;
        private TextBox textBoxTeacherId;
        private Label labelTheme;
        private TextBox textBoxTheme;
        private Button buttonAdd;
        private Button buttonUpdate;
        private Button buttonDelete;
    }
}
