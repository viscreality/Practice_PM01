using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PharmacyStockPP
{
    public partial class Form1 : Form
    {
        private TextBox txtName;
        private TextBox txtBatch;
        private NumericUpDown numQty;
        private DateTimePicker dtpExpire;
        private Button btnAdd;
        private Button btnWriteOff;
        private Button btnCheckExpired;
        private DataGridView dgvStock;
        private Label lblSummary;

        private DataTable stockTable;
        private string filePath = "pharmacy_stock_pp.xml";

        public Form1()
        {
            BuildInterface();
            InitTable();
            RefreshGrid();
        }

        private void BuildInterface()
        {
            this.Text = "АИС Аптека — складской учёт и сроки годности (ПП.01)";
            this.Size = new Size(780, 480);
            this.StartPosition = FormStartPosition.CenterScreen;

            Label lblName = new Label { Text = "Препарат:", Location = new Point(20, 18), AutoSize = true };
            txtName = new TextBox { Location = new Point(20, 38), Width = 200 };

            Label lblBatch = new Label { Text = "Серия / партия:", Location = new Point(235, 18), AutoSize = true };
            txtBatch = new TextBox { Location = new Point(235, 38), Width = 140 };

            Label lblQty = new Label { Text = "Остаток (уп.):", Location = new Point(390, 18), AutoSize = true };
            numQty = new NumericUpDown
            {
                Location = new Point(390, 38),
                Width = 100,
                Minimum = 0,
                Maximum = 1000,
                Value = 10
            };

            Label lblExp = new Label { Text = "Годен до:", Location = new Point(505, 18), AutoSize = true };
            dtpExpire = new DateTimePicker
            {
                Location = new Point(505, 38),
                Width = 150,
                Format = DateTimePickerFormat.Short
            };

            btnAdd = new Button
            {
                Text = "Приход партии",
                Location = new Point(20, 78),
                Size = new Size(140, 32)
            };
            btnAdd.Click += BtnAdd_Click;

            btnWriteOff = new Button
            {
                Text = "Списать 1 уп.",
                Location = new Point(170, 78),
                Size = new Size(130, 32)
            };
            btnWriteOff.Click += BtnWriteOff_Click;

            btnCheckExpired = new Button
            {
                Text = "Проверить сроки",
                Location = new Point(310, 78),
                Size = new Size(145, 32)
            };
            btnCheckExpired.Click += BtnCheckExpired_Click;

            lblSummary = new Label
            {
                Text = "Позиций: 0",
                Location = new Point(475, 85),
                AutoSize = true,
                Font = new Font(this.Font, FontStyle.Bold)
            };

            dgvStock = new DataGridView
            {
                Location = new Point(20, 125),
                Size = new Size(720, 295),
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            this.Controls.AddRange(new Control[]
            {
                lblName, txtName, lblBatch, txtBatch, lblQty, numQty,
                lblExp, dtpExpire, btnAdd, btnWriteOff, btnCheckExpired,
                lblSummary, dgvStock
            });
        }

        private void InitTable()
        {
            stockTable = new DataTable("Stock");
            DataColumn idCol = new DataColumn("Id", typeof(int));
            idCol.AutoIncrement = true;
            idCol.AutoIncrementSeed = 1;
            idCol.AutoIncrementStep = 1;

            stockTable.Columns.Add(idCol);
            stockTable.Columns.Add("Препарат", typeof(string));
            stockTable.Columns.Add("Серия", typeof(string));
            stockTable.Columns.Add("Остаток", typeof(int));
            stockTable.Columns.Add("Годен до", typeof(DateTime));
            stockTable.Columns.Add("Статус", typeof(string));

            if (File.Exists(filePath))
            {
                stockTable.ReadXml(filePath);
            }
            else
            {
                stockTable.Rows.Add(null, "Нурофен 200 мг", "NR-204", 24, DateTime.Today.AddMonths(8), GetStatus(DateTime.Today.AddMonths(8)));
                stockTable.Rows.Add(null, "Амоксиклав 625 мг", "AM-118", 9, DateTime.Today.AddDays(14), GetStatus(DateTime.Today.AddDays(14)));
                stockTable.Rows.Add(null, "Супрастин 25 мг", "SP-072", 3, DateTime.Today.AddDays(-5), GetStatus(DateTime.Today.AddDays(-5)));
                SaveTable();
            }
        }

        // Расчёт статуса партии относительно текущей даты (порог предупреждения — 30 дней)
        private string GetStatus(DateTime expireDate)
        {
            if (expireDate.Date < DateTime.Today) return "Просрочен";
            if ((expireDate.Date - DateTime.Today).TotalDays <= 30) return "Истекает срок";
            return "В норме";
        }

        // Сохранение таблицы партий и её схемы в локальный XML-файл
        private void SaveTable()
        {
            stockTable.WriteXml(filePath, XmlWriteMode.WriteSchema);
        }

        // Пересчёт статусов, обновление DataGridView и сводного счётчика
        private void RefreshGrid()
        {
            int expired = 0;
            foreach (DataRow row in stockTable.Rows)
            {
                DateTime exp = Convert.ToDateTime(row["Годен до"]);
                string status = GetStatus(exp);
                row["Статус"] = status;
                if (status == "Просрочен") expired++;
            }

            dgvStock.DataSource = null;
            dgvStock.DataSource = stockTable;
            lblSummary.Text = "Позиций: " + stockTable.Rows.Count + " | Просрочено: " + expired;
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            string name = txtName.Text.Trim();
            string batch = txtBatch.Text.Trim();
            int qty = (int)numQty.Value;
            DateTime exp = dtpExpire.Value.Date;

            if (name == "" || batch == "")
            {
                MessageBox.Show("Заполните название препарата и номер серии.", "Проверка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            stockTable.Rows.Add(null, name, batch, qty, exp, GetStatus(exp));
            SaveTable();
            RefreshGrid();
            txtName.Clear();
            txtBatch.Clear();
        }

        private void BtnWriteOff_Click(object sender, EventArgs e)
        {
            if (dgvStock.CurrentRow == null) return;

            int idx = dgvStock.CurrentRow.Index;
            int current = Convert.ToInt32(stockTable.Rows[idx]["Остаток"]);
            if (current <= 0)
            {
                MessageBox.Show("Остаток по выбранной партии уже равен нулю.", "Списание", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            stockTable.Rows[idx]["Остаток"] = current - 1;
            SaveTable();
            RefreshGrid();
        }

        private void BtnCheckExpired_Click(object sender, EventArgs e)
        {
            int expired = 0;
            int soon = 0;
            foreach (DataRow row in stockTable.Rows)
            {
                string st = row["Статус"].ToString();
                if (st == "Просрочен") expired++;
                else if (st == "Истекает срок") soon++;
            }

            MessageBox.Show(
                "Просроченных партий: " + expired + Environment.NewLine +
                "Истекает срок (до 30 дней): " + soon,
                "Контроль сроков годности",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }
    }
}
