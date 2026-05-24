using System;
using System.Drawing;
using System.Windows.Forms;
using Npgsql;
using SmartHomeApp.Domain;

namespace SmartHomeApp
{
    public partial class AddDeviceForm : Form
    {
        private readonly string _connStr;
        private ComboBox cmbType;
        private TextBox txtName, txtPower, txtDevice, txtCurrent, txtTarget;

        public AddDeviceForm(string connStr)
        {
            _connStr = connStr;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Добавить устройство";
            this.Size = new Size(420, 320);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            cmbType = new ComboBox { Location = new Point(20, 40), Size = new Size(360, 21), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbType.Items.AddRange(new object[] { "Умная розетка", "Термостат" });
            cmbType.SelectedIndex = 0;

            txtName = new TextBox { Location = new Point(20, 85), Size = new Size(360, 20) };

            Label lblPower = new Label { Text = "Мощность (Вт):", Location = new Point(20, 120), AutoSize = true };
            txtPower = new TextBox { Location = new Point(20, 140), Size = new Size(160, 20), Text = "0" };
            Label lblDevice = new Label { Text = "Подключено:", Location = new Point(200, 120), AutoSize = true };
            txtDevice = new TextBox { Location = new Point(200, 140), Size = new Size(180, 20), Text = "Не подключено" };

            Label lblCurrent = new Label { Text = "Текущая t°C:", Location = new Point(20, 120), AutoSize = true, Visible = false };
            txtCurrent = new TextBox { Location = new Point(20, 140), Size = new Size(160, 20), Text = "20", Visible = false };
            Label lblTarget = new Label { Text = "Целевая t°C:", Location = new Point(200, 120), AutoSize = true, Visible = false };
            txtTarget = new TextBox { Location = new Point(200, 140), Size = new Size(160, 20), Text = "22", Visible = false };

            Button btnOk = new Button { Text = "Добавить", Location = new Point(80, 210), Size = new Size(100, 30), BackColor = Color.FromArgb(255, 255, 255), ForeColor = Color.Black };
            Button btnCancel = new Button { Text = "Отмена", Location = new Point(220, 210), Size = new Size(100, 30), DialogResult = DialogResult.Cancel };

            this.Controls.AddRange(new Control[] { cmbType, txtName, lblPower, txtPower, lblDevice, txtDevice, lblCurrent, txtCurrent, lblTarget, txtTarget, btnOk, btnCancel });

            cmbType.SelectedIndexChanged += (s, e) =>
            {
                bool isSocket = cmbType.SelectedIndex == 0;
                lblPower.Visible = txtPower.Visible = lblDevice.Visible = txtDevice.Visible = isSocket;
                lblCurrent.Visible = txtCurrent.Visible = lblTarget.Visible = txtTarget.Visible = !isSocket;
            };

            btnOk.Click += BtnOk_Click;
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            try
            {
                string type = cmbType.SelectedIndex == 0 ? "SmartSocket" : "Thermostat";
                string name = txtName.Text.Trim();

                //Если имя пустое → используем конструктор по умолчанию
                if (string.IsNullOrWhiteSpace(name))
                {
                    DialogResult confirm = MessageBox.Show(
                        "Название не указано. Создать устройство со значениями по умолчанию?",
                        "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (confirm != DialogResult.Yes) { this.DialogResult = DialogResult.None; return; }
                    name = type == "SmartSocket" ? "Розетка" : "Термостат";
                }

                using (var conn = new NpgsqlConnection(_connStr))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        var cmdDev = new NpgsqlCommand("INSERT INTO devices (type, name, is_on) VALUES (@t, @n, false) RETURNING id;", conn, tx);
                        cmdDev.Parameters.AddWithValue("@t", type);
                        cmdDev.Parameters.AddWithValue("@n", name);
                        int devId = Convert.ToInt32(cmdDev.ExecuteScalar());

                        if (type == "SmartSocket")
                        {
                            double power = 0.0; double.TryParse(txtPower?.Text, out power);
                            string device = string.IsNullOrWhiteSpace(txtDevice?.Text) ? "Не подключено" : txtDevice.Text;
                            var cmdS = new NpgsqlCommand("INSERT INTO sockets (device_id, power_consumption, connected_device) VALUES (@id, @p, @d);", conn, tx);
                            cmdS.Parameters.AddWithValue("@id", devId);
                            cmdS.Parameters.AddWithValue("@p", power);
                            cmdS.Parameters.AddWithValue("@d", device);
                            cmdS.ExecuteNonQuery();
                        }
                        else
                        {
                            double current = 20.0, target = 22.0;
                            double.TryParse(txtCurrent?.Text, out current);
                            double.TryParse(txtTarget?.Text, out target);
                            var cmdT = new NpgsqlCommand("INSERT INTO thermostats (device_id, current_temp, target_temp) VALUES (@id, @c, @t);", conn, tx);
                            cmdT.Parameters.AddWithValue("@id", devId);
                            cmdT.Parameters.AddWithValue("@c", current);
                            cmdT.Parameters.AddWithValue("@t", target);
                            cmdT.ExecuteNonQuery();
                        }
                        tx.Commit();
                    }
                }
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); this.DialogResult = DialogResult.None; }
        }
    }
}