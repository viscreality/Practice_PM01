using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PharmacyApp
{
    public partial class Form1 : Form
    {
        private ComboBox cmbMedicine;
        private NumericUpDown numCount;
        private CheckBox chkRecipe;
        private CheckBox chkCard;
        private Button btnSell;
        private Button btnUpdate;
        private Button btnDelete;
        private DataGridView dgvSales;
        private Label lblTotal;

        private DataTable salesTable;
        private string dbFile = "pharmacy_db.xml";
        private string logFile = "pharmacy.log";

        public Form1()
        {
            BuildForm();
            InitDatabase();
            LoadData();
            WriteLog("INFO", "Приложение запущено");
        }

        private void WriteLog(string level, string message)
        {
            try
            {
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + level + "] " + message + Environment.NewLine;
                File.AppendAllText(logFile, line);
            }
            catch { }
        }

        private void BuildForm()
        {
            this.Text = "Аптека — отпуск препаратов (Release)";
            this.Size = new Size(720, 460);
            this.StartPosition = FormStartPosition.CenterScreen;

            Label lblMed = new Label { Text = "Препарат:", Location = new Point(20, 20), AutoSize = true };
            cmbMedicine = new ComboBox
            {
                Location = new Point(20, 42),
                Width = 230,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbMedicine.Items.AddRange(new object[]
            {
                "Нурофен (320 руб.)",
                "Амоксиклав [Рецепт] (540 руб.)",
                "Супрастин (210 руб.)"
            });
            cmbMedicine.SelectedIndex = 0;

            Label lblCnt = new Label { Text = "Количество:", Location = new Point(270, 20), AutoSize = true };
            numCount = new NumericUpDown
            {
                Location = new Point(270, 42),
                Width = 90,
                Minimum = 1,
                Maximum = 20,
                Value = 1
            };

            chkRecipe = new CheckBox { Text = "Есть рецепт", Location = new Point(380, 44), AutoSize = true };
            chkCard = new CheckBox { Text = "Карта скидок (-10%)", Location = new Point(495, 44), AutoSize = true };

            btnSell = new Button
            {
                Text = "Добавить (Create)",
                Location = new Point(20, 82),
                Size = new Size(145, 32)
            };
            btnSell.Click += BtnSell_Click;

            btnUpdate = new Button
            {
                Text = "Изменить кол-во (Update)",
                Location = new Point(175, 82),
                Size = new Size(175, 32)
            };
            btnUpdate.Click += BtnUpdate_Click;

            btnDelete = new Button
            {
                Text = "Удалить (Delete)",
                Location = new Point(360, 82),
                Size = new Size(135, 32)
            };
            btnDelete.Click += BtnDelete_Click;

            lblTotal = new Label
            {
                Text = "Выручка: 0 руб.",
                Location = new Point(510, 89),
                AutoSize = true,
                Font = new Font(this.Font, FontStyle.Bold)
            };

            dgvSales = new DataGridView
            {
                Location = new Point(20, 130),
                Size = new Size(660, 270),
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            this.Controls.AddRange(new Control[]
            {
                lblMed, cmbMedicine, lblCnt, numCount, chkRecipe, chkCard,
                btnSell, btnUpdate, btnDelete, lblTotal, dgvSales
            });
        }

        private void InitDatabase()
        {
            salesTable = new DataTable("Sales");
            DataColumn idCol = new DataColumn("Id", typeof(int));
            idCol.AutoIncrement = true;
            idCol.AutoIncrementSeed = 1;
            idCol.AutoIncrementStep = 1;

            salesTable.Columns.Add(idCol);
            salesTable.Columns.Add("Препарат", typeof(string));
            salesTable.Columns.Add("Цена", typeof(double));
            salesTable.Columns.Add("Кол-во", typeof(int));
            salesTable.Columns.Add("Скидка", typeof(string));
            salesTable.Columns.Add("Итого", typeof(double));

            if (File.Exists(dbFile))
            {
                salesTable.ReadXml(dbFile);
            }
        }

        private void SaveDatabase()
        {
            salesTable.WriteXml(dbFile, XmlWriteMode.WriteSchema);
        }

        private void LoadData()
        {
            dgvSales.DataSource = null;
            dgvSales.DataSource = salesTable;

            double allSum = 0;
            foreach (DataRow row in salesTable.Rows)
            {
                allSum += Convert.ToDouble(row["Итого"]);
            }
            lblTotal.Text = "Выручка: " + allSum + " руб.";
        }

        private void BtnSell_Click(object sender, EventArgs e)
        {
            int index = cmbMedicine.SelectedIndex;
            int count = (int)numCount.Value;

            if (index == 1 && !chkRecipe.Checked)
            {
                WriteLog("WARN", "Отказ в отпуске Амоксиклава: не предъявлен рецепт");
                MessageBox.Show("Для покупки Амоксиклава требуется рецепт врача!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string name = "Нурофен";
            double price = 320;

            if (index == 1)
            {
                name = "Амоксиклав";
                price = 540;
            }
            else if (index == 2)
            {
                name = "Супрастин";
                price = 210;
            }

            double total = price * count;
            if (chkCard.Checked) total *= 0.9;

            salesTable.Rows.Add(null, name, price, count, chkCard.Checked ? "10%" : "Нет", total);
            SaveDatabase();
            LoadData();
            WriteLog("INFO", "Оформлена продажа: " + name + ", кол-во: " + count + ", сумма: " + total + " руб.");
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (dgvSales.CurrentRow == null) return;

            int rowIndex = dgvSales.CurrentRow.Index;
            DataRow row = salesTable.Rows[rowIndex];

            double price = Convert.ToDouble(row["Цена"]);
            string discount = row["Скидка"].ToString();
            int newCount = (int)numCount.Value;

            double newTotal = price * newCount;
            if (discount == "10%") newTotal *= 0.9;

            row["Кол-во"] = newCount;
            row["Итого"] = newTotal;

            SaveDatabase();
            LoadData();
            WriteLog("INFO", "Изменена запись Id=" + row["Id"] + ", новое кол-во: " + newCount);
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvSales.CurrentRow == null) return;

            int rowIndex = dgvSales.CurrentRow.Index;
            object id = salesTable.Rows[rowIndex]["Id"];
            salesTable.Rows.RemoveAt(rowIndex);

            SaveDatabase();
            LoadData();
            WriteLog("INFO", "Удалена запись Id=" + id);
        }
    }
}
