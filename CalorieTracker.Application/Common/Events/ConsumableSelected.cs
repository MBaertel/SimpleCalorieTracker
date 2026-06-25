using CalorieTracker.Domain.Foods;
using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.Application.Common.Events
{
    public class ConsumableSelected(Consumable selectedConsumable) : EventBase
    {
        public Consumable Consumable { get; } = selectedConsumable;
    }
}
