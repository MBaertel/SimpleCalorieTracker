using Domain.Foods;
using Domain.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services.WebServices
{
    public class DefaultOFFClient : IOpenFoodFactsClient
    {
        private HttpClient _httpClient;

        public DefaultOFFClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public Task<Food> GetFoodByBarcode(string barcode)
        {
            throw new NotImplementedException();
        }

        private Food MapResponse(OFFProduct product)
        {
            throw new NotImplementedException();
        }
    }
}
