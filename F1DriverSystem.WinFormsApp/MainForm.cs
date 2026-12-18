using System;
using System.Collections.Generic;
using System.Windows.Forms;
using F1DriverSystem.Core;

namespace F1DriverSystem.WinFormsApp
{
    /// <summary>Показывает гонщиков и передаёт действия пользователя внедрённой бизнес-логике.</summary>
    public partial class MainForm : Form
    {
        private readonly ILogic logic;

        /// <summary>Инициализирует форму с внедрённой бизнес-логикой и загружает список гонщиков.</summary>
        public MainForm(ILogic logic)
        {
            this.logic = logic ?? throw new ArgumentNullException(nameof(logic));
            InitializeComponent();
            cmbFilterTeam.Items.Clear();
            cmbFilterTeam.Items.AddRange(new object[] { "Mercedes", "Ferrari", "McLaren", "Red Bull Racing", "Racing Bulls", "Alpine", "Haas F1 Team", "Audi", "Williams", "Aston Martin", "Cadillac" });
            cmbFilterTeam.DropDownStyle = ComboBoxStyle.DropDown;
            RefreshGrid(logic.GetAllDrivers());
        }

        /// <summary>Обновляет таблицу гонщиков.</summary>
        private void RefreshGrid(List<Driver> drivers)
        {
            dataGridViewDrivers.DataSource = null;
            dataGridViewDrivers.DataSource = drivers;
            dataGridViewDrivers.ReadOnly = true;
            dataGridViewDrivers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            if (dataGridViewDrivers.Columns["Id"] != null) dataGridViewDrivers.Columns["Id"].HeaderText = "ID";
            if (dataGridViewDrivers.Columns["Name"] != null) dataGridViewDrivers.Columns["Name"].HeaderText = "Гонщик";
            if (dataGridViewDrivers.Columns["Team"] != null) dataGridViewDrivers.Columns["Team"].HeaderText = "Команда";
            if (dataGridViewDrivers.Columns["Points"] != null) dataGridViewDrivers.Columns["Points"].HeaderText = "Очки";
        }

        /// <summary>Возвращает выбранного гонщика или null.</summary>
        private Driver GetSelectedDriver()
        {
            if (dataGridViewDrivers.CurrentRow == null) return null;
            return dataGridViewDrivers.CurrentRow.DataBoundItem as Driver;
        }

        /// <summary>Открывает диалог добавления гонщика.</summary>
        private void btnAdd_Click(object sender, EventArgs e)
        {
            using (EditDriverForm form = new EditDriverForm(null))
                if (form.ShowDialog() == DialogResult.OK)
                {
                    logic.AddDriver(form.DriverName, form.Team, form.Points);
                    RefreshGrid(logic.GetAllDrivers());
                }
        }

        /// <summary>Открывает диалог редактирования выбранного гонщика.</summary>
        private void btnEdit_Click(object sender, EventArgs e)
        {
            Driver selected = GetSelectedDriver();
            if (selected == null) { MessageBox.Show("Выберите гонщика."); return; }
            using (EditDriverForm form = new EditDriverForm(selected))
                if (form.ShowDialog() == DialogResult.OK)
                {
                    logic.UpdateDriver(selected.Id, form.DriverName, form.Team, form.Points);
                    RefreshGrid(logic.GetAllDrivers());
                }
        }

        /// <summary>Удаляет выбранного гонщика.</summary>
        private void btnDelete_Click(object sender, EventArgs e)
        {
            Driver selected = GetSelectedDriver();
            if (selected == null) { MessageBox.Show("Выберите гонщика."); return; }
            logic.DeleteDriver(selected.Id);
            RefreshGrid(logic.GetAllDrivers());
        }

        /// <summary>Показывает гонщиков указанной команды.</summary>
        private void btnFilter_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(cmbFilterTeam.Text))
            { MessageBox.Show("Введите название команды."); return; }
            RefreshGrid(logic.GetDriversByTeam(cmbFilterTeam.Text));
        }

        /// <summary>Сбрасывает фильтр команды.</summary>
        private void btnResetFilter_Click(object sender, EventArgs e)
        {
            RefreshGrid(logic.GetAllDrivers());
        }

        /// <summary>Показывает среднее количество очков.</summary>
        private void btnCalculateAvg_Click(object sender, EventArgs e)
        {
            lblAvgPoints.Text = "Среднее количество очков: " + logic.CalculateAveragePoints().ToString("F2");
        }
    }
}
