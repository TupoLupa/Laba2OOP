using System;

namespace SmartHomeApp.Domain
{
    // Базовый абстрактный класс
    public abstract class SmartDevice
    {
        public int Id { get; set; } // Служебное поле для связи с БД
        private string _name;
        private bool _isOn;

        protected SmartDevice(string name)
        {
            _name = name;
            _isOn = false;
        }

        // Геттеры и Сеттеры
        public string GetName() => _name;
        public void SetName(string newName) => _name = newName;
        public bool GetIsOn() => _isOn;

        public virtual void TurnOn() => _isOn = true;
        public virtual void TurnOff() => _isOn = false;

        // Абстрактные методы
        public abstract string PrintStatus();
        public abstract string Action();
    }
}