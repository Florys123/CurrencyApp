using System.Globalization;
using System.Text.Json;
using CurrencyApp.Models;

namespace CurrencyApp.Services;

public class CurrencyService
{
    private readonly HttpClient _httpClient = new();

    public CurrencyService()
    {
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0");
    }

    // Главный метод. 
    public async Task<(CurrencyResponse Data, DateTime ActualDate)> GetRatesAsync(DateTime selectedDate)
    {
        // Запоминаем дату, которую выбрал пользователь 
        DateTime currentDate = selectedDate.Date;

        // Переменная для хранения текста последней ошибки, если ничего не найдем
        string lastError = "Неизвестная ошибка";

        // Цикл поиска: делаем максимум 15 попыток 
        for (int i = 0; i < 15; i++)
        {
            string baseUrl = "https://www.cbr-xml-daily.ru";

            string url = currentDate >= DateTime.Today
                ? baseUrl + "/daily_json.js"
                : baseUrl + "/archive/" + currentDate.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) + "/daily_json.js";

            try
            {
                // Отправляем запрос по ссылке. 
                var response = await _httpClient.GetAsync(url);

                // Проверяем, что сервер ответил успешно 
                if (response.IsSuccessStatusCode)
                {
                    // Превращаем скачанный файл в обычный текст
                    var json = await response.Content.ReadAsStringAsync();

                    // Проверяем, что файл начинается с фигурной скобки.
                    if (json.TrimStart().StartsWith("{"))
                    {
                        // Превращаем текст JSON в удобные C#-объекты 
                        var data = JsonSerializer.Deserialize<CurrencyResponse>(json);

                        // Если данные не пустые и в них есть валюты
                        if (data?.Valute != null && data.Valute.Count > 0)
                        {
                            // Сайт ЦБ не присылает рубль. Добавляем его вручную.
                            data.Valute["RUB"] = new ValuteInfo
                            {
                                CharCode = "RUB",
                                Name = "Российский рубль",
                                Nominal = 1,
                                Value = 1
                            };

                            // Возвращаем успешный результат и РЕАЛЬНУЮ дату
                            return (data, currentDate);
                        }
                    }
                    else
                    {
                        // Если файл не JSON, запоминаем ошибку
                        lastError = $"Вернулся не JSON. URL: {url}";
                    }
                }
                else
                {
                    // Если сервер ответил ошибкой, запоминаем её
                    lastError = $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase}) для {url}";
                }
            }
            catch (Exception ex)
            {
                // Если пропал интернет или произошел сбой сети, запоминаем ошибку
                lastError = $"Сеть: {ex.Message} ({url})";
            }

            // Отнимаем 1 день и цикл повторяется заново.
            currentDate = currentDate.AddDays(-1);
        }

        // Если 15 попыток не увенчались успехом, выбрасываем ошибку, которую поймает ViewModel и покажет на экране
        throw new Exception(lastError);
    }
}