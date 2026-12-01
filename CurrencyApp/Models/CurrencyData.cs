using System.Text.Json.Serialization;

namespace CurrencyApp.Models;

// Описание одной валюты, которую присылает сайт ЦБ
public class ValuteInfo
{
    [JsonPropertyName("CharCode")]
    public string CharCode { get; set; }

    [JsonPropertyName("Nominal")]
    public int Nominal { get; set; }

    [JsonPropertyName("Name")]
    public string Name { get; set; }

    [JsonPropertyName("Value")]
    public double Value { get; set; }

    // Это свойство нужно только для красивого отображения в выпадающем списке
    public string DisplayName => $"{Name} ({CharCode})";
}

// Корневой класс, в который находится весь ответ от API
public class CurrencyResponse
{
    [JsonPropertyName("Date")]
    public DateTime Date { get; set; }

    [JsonPropertyName("Valute")]
    public Dictionary<string, ValuteInfo> Valute { get; set; }
}