using Domain.Foods;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.WebServices
{
    public interface IOpenFoodFactsClient
    {
        Task<Food> GetFoodByBarcode(string barcode);
    }
}
