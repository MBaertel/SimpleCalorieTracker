using Domain.Enum;
using Domain.Types;
using Infrastructure.Services.WebServices.OpenFoodFacts;
using Microsoft.EntityFrameworkCore.Query.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tests.Infrastructure.Mocking;

namespace Tests.Infrastructure
{
    [TestClass]
    public class OpenFoodFactsClientTests
    {
        [TestMethod]
        public async Task GetProductMockTest()
        {
            var client = new MockOFFClient();

            var barcode = "3274080005003";
            var nutrients = new Nutrition(0, 0, 0, 0, 0, 0.00275m,0);
            var name = "Eau De Source";
            var description = "Eau De Source";

            var product = await client.GetFoodByBarcode(barcode);

            Assert.AreEqual(name, product.Name);
            Assert.AreEqual(description, product.Description);
            Assert.AreEqual(nutrients.Salt, product.NutritionPer100g.Salt, 0.005m);
        }
    }
}
