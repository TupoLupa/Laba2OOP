using Npgsql;
using SmartHomeApp.Domain;
using System;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Drawing;

namespace SmartHomeApp.Data
{
    public class DeviceRepository
    {
        private readonly string _connectionString;


        private void AddPlaceholder(TextBox tb, string hint)
        {
            tb.Text = hint;
            tb.ForeColor = Color.Gray;

            tb.Enter += (s, e) =>
            {
                if (tb.ForeColor == Color.Gray) { tb.Text = ""; tb.ForeColor = Color.Black; }
            };
            tb.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(tb.Text)) { tb.Text = hint; tb.ForeColor = Color.Gray; }
            };
        }


        public DeviceRepository(string connectionString)
        {
            _connectionString = connectionString;
            InitializeDb();
        }




        private void InitializeDb()
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();

            // Нормализованная схема Table-Per-Type (3 таблицы)
            string sql = @"
                CREATE TABLE IF NOT EXISTS devices (
                    id SERIAL PRIMARY KEY,
                    type VARCHAR(50) NOT NULL CHECK(type IN ('SmartSocket', 'Thermostat')),
                    name VARCHAR(100) NOT NULL,
                    is_on BOOLEAN NOT NULL DEFAULT FALSE
                );
                CREATE TABLE IF NOT EXISTS sockets (
                    device_id INTEGER PRIMARY KEY REFERENCES devices(id) ON DELETE CASCADE,
                    power_consumption DOUBLE PRECISION NOT NULL DEFAULT 0.0,
                    connected_device VARCHAR(100) NOT NULL DEFAULT ''
                );
                CREATE TABLE IF NOT EXISTS thermostats (
                    device_id INTEGER PRIMARY KEY REFERENCES devices(id) ON DELETE CASCADE,
                    current_temp DOUBLE PRECISION NOT NULL DEFAULT 20.0,
                    target_temp DOUBLE PRECISION NOT NULL DEFAULT 22.0
                );";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.ExecuteNonQuery();
        }

        // CREATE
        public void Create(SmartDevice device)
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                // RETURNING id заменяет last_insert_rowid()
                string devSql = "INSERT INTO devices (type, name, is_on) VALUES (@type, @name, @is_on) RETURNING id;";
                using var devCmd = new NpgsqlCommand(devSql, conn, tx);
                devCmd.Parameters.AddWithValue("@type", device.GetType().Name);
                devCmd.Parameters.AddWithValue("@name", device.GetName());
                devCmd.Parameters.AddWithValue("@is_on", device.GetIsOn());
                device.Id = (int)devCmd.ExecuteScalar();

                if (device is SmartSocket s)
                {
                    using var sCmd = new NpgsqlCommand("INSERT INTO sockets (device_id, power_consumption, connected_device) VALUES (@id, @p, @d);", conn, tx);
                    sCmd.Parameters.AddWithValue("@id", device.Id);
                    sCmd.Parameters.AddWithValue("@p", s.GetPower());
                    sCmd.Parameters.AddWithValue("@d", s.GetConnectedDevice());
                    sCmd.ExecuteNonQuery();
                }
                else if (device is Thermostat t)
                {
                    using var tCmd = new NpgsqlCommand("INSERT INTO thermostats (device_id, current_temp, target_temp) VALUES (@id, @c, @t);", conn, tx);
                    tCmd.Parameters.AddWithValue("@id", device.Id);
                    tCmd.Parameters.AddWithValue("@c", t.GetCurrentTemp());
                    tCmd.Parameters.AddWithValue("@t", t.GetTargetTemp());
                    tCmd.ExecuteNonQuery();
                }
                tx.Commit();
            }
            catch { tx.Rollback(); throw; }
        }

        // READ
        public List<SmartDevice> ReadAll()
        {
            var list = new List<SmartDevice>();
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            string sql = @"
        SELECT d.id, d.type, d.name, d.is_on, 
               s.power_consumption, s.connected_device, 
               t.current_temp, t.target_temp
        FROM devices d
        LEFT JOIN sockets s ON d.id = s.device_id
        LEFT JOIN thermostats t ON d.id = t.device_id;";

            using var reader = new NpgsqlCommand(sql, conn).ExecuteReader();
            while (reader.Read())
            {
                string type = reader.GetString(1);
                int id = reader.GetInt32(0);
                string name = reader.GetString(2);
                bool isOn = reader.GetBoolean(3);

                if (type == "SmartSocket")
                {
                    SmartSocket s;

                    bool hasPower = !reader.IsDBNull(4);
                    bool hasDevice = !reader.IsDBNull(5);

                    if (hasPower && hasDevice)
                    {
                        //КОНСТРУКТОР С ПАРАМЕТРАМИ
                        s = new SmartSocket(name, reader.GetDouble(4), reader.GetString(5));
                    }
                    else
                    {
                        //КОНСТРУКТОР ПО УМОЛЧАНИЮ
                        s = new SmartSocket();
                        s.SetName(name); // Сохраняем имя из таблицы devices
                    }

                    s.Id = id;
                    if (isOn) s.TurnOn(); else s.TurnOff();
                    list.Add(s);
                }
                else if (type == "Thermostat")
                {
                 
                    Thermostat t;

                    bool hasCurrent = !reader.IsDBNull(6);
                    bool hasTarget = !reader.IsDBNull(7);

                    if (hasCurrent && hasTarget)
                    {
                        //КОНСТРУКТОР С ПАРАМЕТРАМИ
                        t = new Thermostat(name, reader.GetDouble(6), reader.GetDouble(7));
                    }
                    else
                    {
                        //КОНСТРУКТОР ПО УМОЛЧАНИЮ
                        t = new Thermostat();
                        t.SetName(name);
                    }


                    t.Id = id;
                    if (isOn) t.TurnOn(); else t.TurnOff();
                    list.Add(t);
                }
            }
            return list;
        }
        // UPDATE
        public void Update(SmartDevice device)
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                using var devCmd = new NpgsqlCommand("UPDATE devices SET name = @n, is_on = @i WHERE id = @id;", conn, tx);
                devCmd.Parameters.AddWithValue("@n", device.GetName());
                devCmd.Parameters.AddWithValue("@i", device.GetIsOn());
                devCmd.Parameters.AddWithValue("@id", device.Id);
                devCmd.ExecuteNonQuery();

                if (device is SmartSocket s)
                {
                    using var sCmd = new NpgsqlCommand("UPDATE sockets SET power_consumption = @p, connected_device = @d WHERE device_id = @id;", conn, tx);
                    sCmd.Parameters.AddWithValue("@p", s.GetPower());
                    sCmd.Parameters.AddWithValue("@d", s.GetConnectedDevice());
                    sCmd.Parameters.AddWithValue("@id", device.Id);
                    sCmd.ExecuteNonQuery();
                }
                else if (device is Thermostat t)
                {
                    using var tCmd = new NpgsqlCommand("UPDATE thermostats SET current_temp = @c, target_temp = @t WHERE device_id = @id;", conn, tx);
                    tCmd.Parameters.AddWithValue("@c", t.GetCurrentTemp());
                    tCmd.Parameters.AddWithValue("@t", t.GetTargetTemp());
                    tCmd.Parameters.AddWithValue("@id", device.Id);
                    tCmd.ExecuteNonQuery();
                }
                tx.Commit();
            }
            catch { tx.Rollback(); throw; }
        }

        // DELETE
        public void Delete(int id)
        {
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            using var cmd = new NpgsqlCommand("DELETE FROM devices WHERE id = @id;", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }
    }
}