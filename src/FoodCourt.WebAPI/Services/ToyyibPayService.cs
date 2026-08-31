using Microsoft.Extensions.Options;
using System.Text.Json;
using FoodCourt.WebAPI.Options;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Services
{
    public class ToyyibPayService
    {
        private readonly HttpClient _httpClient;
        private readonly ToyyibPayOptions _options;

        public ToyyibPayService(HttpClient httpClient, IOptions<ToyyibPayOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public async Task<(bool Success, string? BillCode, string? PaymentUrl)> CreateBillAsync(Order order, string returnUrl, string callbackUrl)
        {
            if (string.IsNullOrEmpty(_options.SecretKey) || string.IsNullOrEmpty(_options.CategoryCode))
            {
                return (false, null, null);
            }

            var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(_options.SecretKey), "userSecretKey");
            formData.Add(new StringContent(_options.CategoryCode), "categoryCode");
            formData.Add(new StringContent($"FoodCourt Order {order.OrderId}"), "billName");
            formData.Add(new StringContent($"Payment for Order #{order.OrderId} at Table {order.Table?.TableNumber ?? "Unknown"}"), "billDescription");
            formData.Add(new StringContent("1"), "billPriceSetting");
            formData.Add(new StringContent("1"), "billPayorInfo");
            
            // Convert to cents
            long amountInCents = (long)(order.TotalAmount * 100);
            formData.Add(new StringContent(amountInCents.ToString()), "billAmount");
            
            formData.Add(new StringContent(returnUrl), "billReturnUrl");
            formData.Add(new StringContent(callbackUrl), "billCallbackUrl");
            formData.Add(new StringContent(order.OrderId.ToString()), "billExternalReferenceNo");
            
            // Dummy payor info to satisfy billPayorInfo=1
            formData.Add(new StringContent("Customer"), "billTo");
            formData.Add(new StringContent("customer@example.com"), "billEmail");
            formData.Add(new StringContent("0123456789"), "billPhone");

            try
            {
                var response = await _httpClient.PostAsync($"{_options.BaseUrl}/index.php/api/createBill", formData);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseString = await response.Content.ReadAsStringAsync();
                    var jsonResponse = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(responseString);
                    
                    if (jsonResponse != null && jsonResponse.Count > 0 && jsonResponse[0].ContainsKey("BillCode"))
                    {
                        var billCode = jsonResponse[0]["BillCode"];
                        var paymentUrl = $"{_options.BaseUrl}/{billCode}";
                        return (true, billCode, paymentUrl);
                    }
                }
                
                return (false, null, null);
            }
            catch
            {
                return (false, null, null);
            }
        }

        public async Task<bool> VerifyPaymentAsync(string billCode)
        {
            if (string.IsNullOrEmpty(_options.SecretKey) || string.IsNullOrEmpty(_options.CategoryCode))
            {
                return false;
            }

            var formData = new MultipartFormDataContent();
            formData.Add(new StringContent(_options.SecretKey), "userSecretKey");
            formData.Add(new StringContent(billCode), "billCode");

            try
            {
                var response = await _httpClient.PostAsync($"{_options.BaseUrl}/index.php/api/getBillTransactions", formData);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseString = await response.Content.ReadAsStringAsync();
                    
                    // The API returns an array of transaction objects if paid.
                    // For example: [{"billpaymentStatus":"1"}]
                    // If it returns an empty array or no successful status, it's not paid.
                    if (responseString.Contains("\"billpaymentStatus\":\"1\""))
                    {
                        return true;
                    }
                }
                
                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
