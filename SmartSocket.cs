using System;

namespace SmartHomeApp.Domain
{
    public class SmartSocket : SmartDevice
    {
        private double _powerConsumption;
        private string _connectedDevice;

        public SmartSocket() : base("Розетка") //конструктор по умолчанию
        {
            _powerConsumption = 0.0;
            _connectedDevice = "Не подключено";
        }
        public SmartSocket(string name, double power, string device) : base(name) //конструктор с параметрами
        {
            _powerConsumption = power;
            _connectedDevice = device;
        }

        // Геттеры и Сеттеры
        public double GetPower() => _powerConsumption;
        public void SetPower(double power) => _powerConsumption = power;
        public string GetConnectedDevice() => _connectedDevice;
        public void SetConnectedDevice(string device) => _connectedDevice = device;

        public override string PrintStatus() =>
            $"[Розетка] {GetName()} | {(GetIsOn() ? "ВКЛ" : "ВЫКЛ")} | Подключено: {_connectedDevice} | {_powerConsumption} Вт";

        public override string Action()
        {
            if (!GetIsOn()) return "Ошибка: розетка выключена.";

            //потребление за 1 час в кВт·ч и стоимость (тариф 5.5 руб/кВт·ч)
            double kwh = _powerConsumption / 1000.0; // перевод Вт в кВт·ч
            double cost = kwh * 5.5;
            return $"Время симуляции: 1 час\n" +
           $"Потреблено: {kwh:F3} кВт·ч\n" +
           $"Стоимость: {cost:F2} руб.\n";
        }

        // Собственные методы
        public string Diagnose()
        {
            if (!GetIsOn()) return "Розетка выключена.";
            if (_powerConsumption == 0.0) return "Предупреждение: потребление 0 Вт.";
            if (_powerConsumption > 3500.0) return $"ОПАСНОСТЬ: перегрузка! {_powerConsumption} Вт";
            return $"Норма. Потребление: {_powerConsumption} Вт";
        }

        public void ResetEnergy() => _powerConsumption = 0.0;
    }
}