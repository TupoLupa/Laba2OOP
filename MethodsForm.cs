using Npgsql;
using SmartHomeApp.Domain;
using System;
using System.Windows.Forms;

namespace SmartHomeApp
{
    public partial class MethodsForm : Form
    {
        private string connectionString;
        private int deviceId;
        private string deviceType;
        private readonly ToolTip _toolTip = new ToolTip();
        private string _currentMode = "Авто";

        public MethodsForm(string connStr, int id, string type)
        {
            connectionString = connStr;
            deviceId = id;
            deviceType = type;
            InitializeForm();
            
        }




        private void InitializeForm()
        {
            this.Text = "Методы устройства";
            this.Size = new System.Drawing.Size(400, 400);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            // Настройки ToolTip
            _toolTip.AutoPopDelay = 5000;
            _toolTip.InitialDelay = 300;
            _toolTip.ReshowDelay = 100;
            _toolTip.ShowAlways = true;
            _toolTip.ToolTipIcon = ToolTipIcon.Info;
            _toolTip.ToolTipTitle = "Описание метода";

            FlowLayoutPanel panel = new FlowLayoutPanel
            {
                Location = new System.Drawing.Point(20, 20),
                Size = new System.Drawing.Size(340, 300),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };

            // === Кнопка 1: Вкл/Выкл ===
            Button btnToggle = new Button { Text = "Включить/Выключить", Size = new System.Drawing.Size(320, 40), Margin = new Padding(5) };
            btnToggle.Click += (s, e) => ToggleDevice();
            _toolTip.SetToolTip(btnToggle, "Включает или выключает устройство.\nМеняет состояние is_on в БД."); // ← Подсказка здесь
            panel.Controls.Add(btnToggle);

            // === Кнопка 2: Action ===
            Button btnAction = new Button { Text = "Выполнить Action", Size = new System.Drawing.Size(320, 40), Margin = new Padding(5) };
            btnAction.Click += (s, e) => ExecuteAction();

            if (deviceType.Contains("розетка") || deviceType == "SmartSocket")
            {
                _toolTip.SetToolTip(btnAction,
                    "Розетка: учёт энергии");
            }
            else
            {
                _toolTip.SetToolTip(btnAction,
                    "Термостат: проверка режима");
            }
            panel.Controls.Add(btnAction);

            if (deviceType.Contains("розетка") || deviceType == "SmartSocket")
            {
                // === Кнопка 3: Диагностика ===
                Button btnDiagnose = new Button { Text = "Диагностика", Size = new System.Drawing.Size(320, 40), Margin = new Padding(5) };
                btnDiagnose.Click += (s, e) => Diagnose();
                _toolTip.SetToolTip(btnDiagnose, "Проверка состояния.\nПредупреждение при нагрузке >3500 Вт.");
                panel.Controls.Add(btnDiagnose);

                // === Кнопка 4: Сброс ===
                Button btnReset = new Button { Text = "Сбросить счётчик", Size = new System.Drawing.Size(320, 40), Margin = new Padding(5) };
                btnReset.Click += (s, e) => ResetEnergy();
                _toolTip.SetToolTip(btnReset, "Сбрасывает потребление энергии в 0 Вт.");
                panel.Controls.Add(btnReset);
            }
            else
            {
                // === Кнопка 5: Boost ===
                {
                    Button btnBoost = new Button { Text = "Boost (+3°C)", Size = new System.Drawing.Size(320, 40), Margin = new Padding(5) };
                    btnBoost.Click += (s, e) => Boost();
                    _toolTip.SetToolTip(btnBoost, "Быстрый нагрев: повышает целевую температуру на +3°C.");
                    panel.Controls.Add(btnBoost);

                    Button btnSwitchMode = new Button
                    {
                        Text = "Режим: Авто", // Начальное состояние
                        Size = new System.Drawing.Size(320, 40),
                        Margin = new Padding(5)
                    };

                    btnSwitchMode.Click += (s, e) =>
                    {
                        //Переключаем режим
                        _currentMode = _currentMode == "Авто" ? "Комфорт" : "Авто";

                        //Обновляем текст кнопки, чтобы было видно текущий режим
                        btnSwitchMode.Text = $"Режим: {_currentMode}";

                        //Выводим сообщение (как в оригинальном C++ switchMode)
                        MessageBox.Show($"[Thermostat] Режим переключен на: {_currentMode}",
                                        "Смена режима", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    };

                    // Подсказка для кнопки
                    _toolTip.SetToolTip(btnSwitchMode,
                        " Переключение режима\n• По умолчанию: Авто\n• Каждое нажатие меняет на Комфорт и обратно");

                    panel.Controls.Add(btnSwitchMode);
                }
            }

            // === Кнопка Закрыть ===
            Button btnClose = new Button { Text = "Закрыть", Size = new System.Drawing.Size(320, 40), Margin = new Padding(5), DialogResult = DialogResult.Cancel };
            _toolTip.SetToolTip(btnClose, "Закрыть окно");
            panel.Controls.Add(btnClose);

            this.Controls.Add(panel);
        }

        private void ToggleDevice()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "UPDATE devices SET is_on = NOT is_on WHERE id = @id";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", deviceId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Состояние изменено!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void ExecuteAction()
        {
            SmartDevice device = null;

            using (var conn = new NpgsqlConnection(connectionString))
            {
                conn.Open();

                var cmd = new NpgsqlCommand(
                    "SELECT d.type, d.name, d.is_on, " +
                    "s.power_consumption, s.connected_device, " +
                    "t.current_temp, t.target_temp " +
                    "FROM devices d " +
                    "LEFT JOIN sockets s ON d.id = s.device_id " +
                    "LEFT JOIN thermostats t ON d.id = t.device_id " +
                    "WHERE d.id = @id", conn);

                cmd.Parameters.AddWithValue("@id", deviceId);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string type = reader.GetString(0);
                        string name = reader.GetString(1);
                        bool isOn = reader.GetBoolean(2);

                        if (type == "SmartSocket")
                        {
                            device = new SmartSocket(
                                name,
                                reader.GetDouble(3),
                                reader.GetString(4));

                            if (isOn) device.TurnOn();
                        }
                        else if (type == "Thermostat")
                        {
                            //Термостат: читаем current_temp (индекс 5) и target_temp (индекс 6)
                            device = new Thermostat(
                                name,
                                reader.GetDouble(5),  // current_temp
                                reader.GetDouble(6)); // target_temp

                            if (isOn) device.TurnOn();
                        }
                    }
                }
            }
            if (device != null)
                MessageBox.Show(device.Action(), "Результат", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                MessageBox.Show("Устройство не найдено.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void Diagnose()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT power_consumption, connected_device FROM sockets WHERE device_id = @id";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", deviceId);
                        using (NpgsqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                double power = reader.GetDouble(0);
                                string device = reader.GetString(1);
                                string msg = $"Подключено: {device}\nМощность: {power} Вт\n";
                                if (power > 3500) msg += "\n⚠️ ПРЕДУПРЕЖДЕНИЕ: Превышение нормы!";
                                MessageBox.Show(msg, "Диагностика");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void ResetEnergy()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "UPDATE sockets SET power_consumption = 0 WHERE device_id = @id; UPDATE devices SET is_on = FALSE WHERE id = @id;";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", deviceId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Счётчик сброшен!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }


        private void Boost()
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "UPDATE thermostats SET target_temp = target_temp + 3 WHERE device_id = @id";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", deviceId);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Температура увеличена на 3°C!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }
    }
}