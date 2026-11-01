using Microsoft.Extensions.Logging;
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
        private readonly ILogger<ToyyibPayService> _logger;

        public ToyyibPayService(HttpClient httpClient, IOptions<ToyyibPayOptions> options, ILogger<ToyyibPayService> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<(bool Success, string? BillCode, string? PaymentUrl, string? ErrorMessage)> CreateBillAsync(Order order, string returnUrl, string callbackUrl)
        {
            if (string.IsNullOrEmpty(_options.SecretKey) || string.IsNullOrEmpty(_options.CategoryCode))
            {
                return (false, null, null, "ToyyibPay credentials are not configured in User Secrets or appsettings.");
            }

            // Bill name: up to 30 chars
            string billName = $"FoodCourt Order {order.OrderId}";
            if (billName.Length > 30) billName = billName.Substring(0, 30);

            // Bill description: up to 100 chars
            string tableLabel = order.Table?.TableNumber ?? (order.TableId > 0 ? order.TableId.ToString() : "Counter");
            string billDesc = $"Payment for Order #{order.OrderId} (Table {tableLabel})";
            if (billDesc.Length > 100) billDesc = billDesc.Substring(0, 100);

            // Convert to cents
            long amountInCents = (long)(order.TotalAmount * 100);

            // Dynamic customer payor info
            string rawName = order.Customer?.Username ?? (!string.IsNullOrWhiteSpace(order.Table?.TableNumber) ? $"Table {order.Table.TableNumber}" : "FoodCourt Customer");
            string payorName = System.Text.RegularExpressions.Regex.Replace(rawName, @"[^\w\s-]", "").Trim();
            if (string.IsNullOrWhiteSpace(payorName)) payorName = "FoodCourt Customer";
            if (payorName.Length > 50) payorName = payorName.Substring(0, 50);

            string cleanUser = order.Customer != null ? System.Text.RegularExpressions.Regex.Replace(order.Customer.Username, @"[^a-zA-Z0-9]", "").ToLowerInvariant() : "";
            string payorEmail = !string.IsNullOrWhiteSpace(cleanUser) ? $"{cleanUser}@foodcourt.com" : "customer@foodcourt.com";
            string payorPhone = "0123456789";

            var postData = new Dictionary<string, string>
            {
                { "userSecretKey", _options.SecretKey },
                { "categoryCode", _options.CategoryCode },
                { "billName", billName },
                { "billDescription", billDesc },
                { "billPriceSetting", "1" },
                { "billPayorInfo", "1" },
                { "billAmount", amountInCents.ToString() },
                { "billReturnUrl", returnUrl },
                { "billCallbackUrl", callbackUrl },
                { "billExternalReferenceNo", order.OrderId.ToString() },
                { "billTo", payorName },
                { "billEmail", payorEmail },
                { "billPhone", payorPhone },
                { "enableEwallet", "1" }
            };

            var content = new FormUrlEncodedContent(postData);

            try
            {
                var baseUrl = _options.BaseUrl.TrimEnd('/');
                var response = await _httpClient.PostAsync($"{baseUrl}/index.php/api/createBill", content);
                var responseString = await response.Content.ReadAsStringAsync();
                var trimmedResponse = responseString.Trim();

                if (response.IsSuccessStatusCode)
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(trimmedResponse);
                        if (doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() > 0)
                        {
                            var first = doc.RootElement[0];
                            if (first.TryGetProperty("BillCode", out var codeProp))
                            {
                                var billCode = codeProp.GetString();
                                if (!string.IsNullOrEmpty(billCode))
                                {
                                    var paymentUrl = $"{baseUrl}/{billCode}";
                                    return (true, billCode, paymentUrl, null);
                                }
                            }

                            if (first.TryGetProperty("msg", out var msgProp))
                            {
                                return (false, null, null, msgProp.GetString());
                            }
                        }
                    }
                    catch
                    {
                        var jsonResponse = JsonSerializer.Deserialize<List<Dictionary<string, string>>>(trimmedResponse);
                        if (jsonResponse != null && jsonResponse.Count > 0)
                        {
                            if (jsonResponse[0].TryGetValue("BillCode", out var billCode) && !string.IsNullOrEmpty(billCode))
                            {
                                var paymentUrl = $"{baseUrl}/{billCode}";
                                return (true, billCode, paymentUrl, null);
                            }
                            if (jsonResponse[0].TryGetValue("msg", out var msg))
                            {
                                return (false, null, null, msg);
                            }
                        }
                    }
                }

                string safeError = trimmedResponse.Replace(_options.SecretKey, "[REDACTED]");
                return (false, null, null, $"Gateway response: {safeError}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception calling ToyyibPay createBill for Order #{OrderId}", order.OrderId);
                return (false, null, null, ex.Message);
            }
        }

        public async Task<bool> VerifyPaymentAsync(string billCode)
        {
            if (string.IsNullOrEmpty(_options.SecretKey) || string.IsNullOrEmpty(billCode))
            {
                return false;
            }

            var postData = new Dictionary<string, string>
            {
                { "userSecretKey", _options.SecretKey },
                { "billCode", billCode }
            };

            var content = new FormUrlEncodedContent(postData);

            try
            {
                var baseUrl = _options.BaseUrl.TrimEnd('/');
                var response = await _httpClient.PostAsync($"{baseUrl}/index.php/api/getBillTransactions", content);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseString = await response.Content.ReadAsStringAsync();
                    var trimmedResponse = responseString.Trim();
                    
                    try
                    {
                        using var doc = JsonDocument.Parse(trimmedResponse);
                        if (doc.RootElement.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var elem in doc.RootElement.EnumerateArray())
                            {
                                if (elem.TryGetProperty("billpaymentStatus", out var statusProp))
                                {
                                    var statusVal = statusProp.ValueKind == JsonValueKind.Number ? statusProp.GetInt32().ToString() : statusProp.GetString();
                                    if (statusVal == "1")
                                    {
                                        return true;
                                    }
                                }
                            }
                        }
                    }
                    catch
                    {
                        if (trimmedResponse.Contains("\"billpaymentStatus\":\"1\"") || trimmedResponse.Contains("\"billpaymentStatus\":1"))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying payment with ToyyibPay for BillCode {BillCode}", billCode);
                return false;
            }
        }
    }
}
