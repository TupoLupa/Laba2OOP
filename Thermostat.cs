using System;

namespace SmartHomeApp.Domain
{
    public class Thermostat : SmartDevice
    {
        private double _currentTemp;
        private double _targetTemp;

        public Thermostat() : base("Термостат") //конструктор по умолчанию
        {
            _currentTemp = 20.0;
            _targetTemp = 22.0;
        }
        public Thermostat(string name, double current, double target) : base(name) //конструктор с параметрами
        {
            _currentTemp = current;
            _targetTemp = target;
        }

      

        // Геттеры и Сеттеры
        public double GetCurrentTemp() => _currentTemp;
        public void SetCurrentTemp(double temp) => _currentTemp = temp;
        public double GetTargetTemp() => _targetTemp;
        public void SetTargetTemp(double temp) => _targetTemp = temp;

        public override void TurnOff()
        {
            base.TurnOff(); // Целевая температура сохраняется в поле _targetTemp
        }

        public override string PrintStatus() =>
            $"[Термостат] {GetName()} | {(GetIsOn() ? "Активен" : "Отключен")} | Т: {_currentTemp}°C | Цель: {_targetTemp}°C";

        public override string Action()
        {
            if (!GetIsOn()) return "Термостат выключен.";
            double delta = _targetTemp - _currentTemp;
            return $"Разница: {delta:F1}°C\n";
        }

        public void Boost()
        {
            if (GetIsOn()) _targetTemp += 3.0;
        }

        public string SwitchMode(string mode)
        {
            // В оригинале просто выводил в консоль. 
            // В WinForms логичнее вернуть строку для UI или показать MessageBox.
            return $"[Thermostat] Режим переключен на: {mode}";
        }
    }
}