using Domain.Foods;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.TrackingService
{
    public interface ITrackingService
    {
        public Task AddIntakeEntry(Consumable consumable, decimal amount,string? note = null);
        public Task AddIntakeEntry(decimal caloriesBurned,string? note = null);
    }
}
