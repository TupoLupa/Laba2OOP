using System;
using System.Windows.Forms;
using Npgsql;

namespace SmartHomeApp
{
    public partial class EditDeviceForm : Form
    {
        private string connectionString;
        private int deviceId;

        public EditDeviceForm(string connStr, int id, string name, string type)
        {
            
            connectionString = connStr;
            deviceId = id;
            InitializeForm(name, type);
        }

        private void InitializeForm(string name, string type)
        {
            this.Text = "Редактировать устройство";
            this.Size = new System.Drawing.Size(400, 250);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            Label lblName = new Label { Text = "Название:", Location = new System.Drawing.Point(20, 20), AutoSize = true };
            TextBox txtName = new TextBox { Name = "txtName", Location = new System.Drawing.Point(20, 45), Size = new System.Drawing.Size(330, 20), Text = name };

            Button btnOk = new Button { Text = "Сохранить", Location = new System.Drawing.Point(80, 100), Size = new System.Drawing.Size(100, 30), DialogResult = DialogResult.OK };
            btnOk.Click += BtnOk_Click;

            Button btnCancel = new Button { Text = "Отмена", Location = new System.Drawing.Point(200, 100), Size = new System.Drawing.Size(100, 30), DialogResult = DialogResult.Cancel };

            this.Controls.AddRange(new Control[] { lblName, txtName, btnOk, btnCancel });
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            try
            {
                string name = ((TextBox)this.Controls["txtName"]).Text;
                if (string.IsNullOrWhiteSpace(name))
                {
                    MessageBox.Show("Введите название!");
                    this.DialogResult = DialogResult.None;
                    return;
                }

                using (NpgsqlConnection conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "UPDATE devices SET name = @name WHERE id = @id";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name);
                        cmd.Parameters.AddWithValue("@id", deviceId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
                this.DialogResult = DialogResult.None;
            }
        }
    }
}