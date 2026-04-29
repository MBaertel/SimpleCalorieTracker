using Domain.Foods;
using Domain.Types;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Infrastructure.Services.WebServices.OpenFoodFacts
{
    public class StagingOFFClient : IOpenFoodFactsClient
    {
        private HttpClient _httpClient;
        private static readonly string _userAgent = "SimpleCalorieTracker/0.0.1-DEV (maximilian.baertel@gmail.com)";
        private static readonly string _baseUrl = "https://world.openfoodfacts.net";
        private static readonly string _productEndpoint = "/api/v2/product";

        public StagingOFFClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<Food?> GetFoodByBarcode(string barcode)
        {
            var request = new HttpRequestMessage(HttpMethod.Get,GetBarcodeUri(barcode));
            request.Headers.Add("User-Agent", _userAgent);
            request.Headers.Authorization = GetAuthenticationHeader();

            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode) return null;

            var responseObject = JsonSerializer.Deserialize<OFFResponse>(response.Content.ReadAsStream());
            if (responseObject == null) return null;

            return responseObject.Product.ToDomain();
        }

        private string GetBarcodeUri(string productCode) =>
            _baseUrl + _productEndpoint + "/" + productCode;

        private AuthenticationHeaderValue GetAuthenticationHeader() =>
            new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes("off:off")));

    }
}
