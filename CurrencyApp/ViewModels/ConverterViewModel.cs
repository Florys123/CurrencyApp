using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CurrencyApp.Models;
using CurrencyApp.Services;

namespace CurrencyApp.ViewModels;

// Связывает интерфейс (XAML) и данные (API).
public class ConverterViewModel : INotifyPropertyChanged
{
    // Ссылка на сервис, который умеет скачивать курсы из интернета
    private readonly CurrencyService _service = new();

    // Здесь хранятся текущие загруженные данные 
    private CurrencyResponse _currentData;

    // Коллекция валют для выпадающих списков (Picker в XAML).
    public ObservableCollection<ValuteInfo> Currencies { get; } = new();

    // Валюта 
    private ValuteInfo _fromCurrency;
    public ValuteInfo FromCurrency
    {
        get => _fromCurrency;
        set
        {
            _fromCurrency = value;
            OnPropertyChanged(); 
            SaveSettings(); 
            Recalculate(1);     
        }
    }

    // Валюта "В" 
    private ValuteInfo _toCurrency;
    public ValuteInfo ToCurrency
    {
        get => _toCurrency;
        set
        {
            _toCurrency = value;
            OnPropertyChanged();
            SaveSettings();
            Recalculate(1);
        }
    }

    // Число в левом поле 
    private string _fromValue = "1";
    public string FromValue
    {
        get => _fromValue;
        set
        {
            _fromValue = value;
            OnPropertyChanged();
            SaveSettings();
            Recalculate(1); 
        }
    }

    // Число в правом поле 
    private string _toValue = string.Empty;
    public string ToValue
    {
        get => _toValue;
        set
        {
            _toValue = value;
            OnPropertyChanged();
            SaveSettings();
            Recalculate(2); 
        }
    }

    // Выбранная дата
    private DateTime _selectedDate = DateTime.Today;
    public DateTime SelectedDate
    {
        get => _selectedDate;
        set
        {
            _selectedDate = value;
            OnPropertyChanged();
            SaveSettings();
            LoadDataAsync(); 
        }
    }

    //  На какую дату взят курс / ошибки
    private string _statusMessage = "Загрузка...";
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    // Команда для кнопки "Обновить"
    public ICommand RefreshCommand { get; }

    // КОНСТРУКТОР 
    public ConverterViewModel()
    {
        // Привязываем кнопку к методу загрузки 
        RefreshCommand = new Command(async () => await LoadDataAsync());

        // Восстанавливаем сохраненные данные из памяти устройства 
        _selectedDate = Preferences.Default.Get("SavedDate", DateTime.Today);
        _fromValue = Preferences.Default.Get("SavedFromValue", "1");
        _toValue = Preferences.Default.Get("SavedToValue", "");

        // Запускаем первую загрузку при старте
        _ = LoadDataAsync();
    }

    // Сохранение текущих настроек в память 
    private void SaveSettings()
    {
        Preferences.Default.Set("SavedDate", SelectedDate);
        Preferences.Default.Set("SavedFromValue", FromValue);
        Preferences.Default.Set("SavedToValue", ToValue);

        // Сохраняем коды валют 
        if (FromCurrency != null) Preferences.Default.Set("SavedFromCurrency", FromCurrency.CharCode);
        if (ToCurrency != null) Preferences.Default.Set("SavedToCurrency", ToCurrency.CharCode);
    }

    // Загрузка данных из интернета
    private async Task LoadDataAsync()
    {
        StatusMessage = "Загрузка курсов...";
        try
        {
            // Стучимся в сервис. Он вернет данные и РЕАЛЬНУЮ дату 
            var (data, actualDate) = await _service.GetRatesAsync(SelectedDate);
            _currentData = data;

            // Очищаем старый список и заполняем новым
            Currencies.Clear();
            foreach (var item in data.Valute.Values)
            {
                Currencies.Add(item);
            }

            // Восстанавливаем валюты, которые пользователь выбирал в прошлый раз
            string savedFrom = Preferences.Default.Get("SavedFromCurrency", "USD");
            string savedTo = Preferences.Default.Get("SavedToCurrency", "RUB");

            // Ищем в новом списке те валюты, что были сохранены. Если их нет, ставим по умолчанию
            FromCurrency = Currencies.FirstOrDefault(c => c.CharCode == savedFrom) ?? Currencies.FirstOrDefault(c => c.CharCode == "USD") ?? Currencies.First();
            ToCurrency = Currencies.FirstOrDefault(c => c.CharCode == savedTo) ?? Currencies.FirstOrDefault(c => c.CharCode == "RUB") ?? Currencies.Last();

            // Формируем подсказку на экране
            if (actualDate.Date != SelectedDate.Date)
                StatusMessage = $"Курс на {actualDate:dd MMMM yyyy} (ближайший)"; // Если дата съехала 
            else
                StatusMessage = $"Курс на {actualDate:dd MMMM yyyy}"; // Если дата точная

            // Делаем пересчет после загрузки новых курсов
            Recalculate(1);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка: {ex.Message}";
        }
    }

    // Главная математика пересчета
    private void Recalculate(int source)
    {
        if (_currentData == null || FromCurrency == null || ToCurrency == null) return;

        try
        {
            // Вычисляем стоимость 1 единицы валюты в рублях 
            double rateFrom = FromCurrency.Value / FromCurrency.Nominal;
            double rateTo = ToCurrency.Value / ToCurrency.Nominal;

            if (source == 1)
            {
                // Пересчет слева направо: (Введенное число * Курс_Откуда) / Курс_Куда
                if (double.TryParse(FromValue, out double valFrom))
                {
                    double result = (valFrom * rateFrom) / rateTo;
                    _toValue = Math.Round(result, 4).ToString();

                    // Обновляем интерфейс 
                    OnPropertyChanged(nameof(ToValue));

                    // Сохраняем результат в память 
                    Preferences.Default.Set("SavedToValue", _toValue);
                }
            }
            else
            {
                // Пересчет справа налево: 
                if (double.TryParse(ToValue, out double valTo))
                {
                    double result = (valTo * rateTo) / rateFrom;
                    _fromValue = Math.Round(result, 4).ToString();

                    OnPropertyChanged(nameof(FromValue));
                    Preferences.Default.Set("SavedFromValue", _fromValue);
                }
            }
        }
        catch {}
    }

    // Механизм оповещения интерфейса об изменениях
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}