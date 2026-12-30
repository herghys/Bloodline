using System.Globalization;
using System.Resources;

namespace FamilyBuilder.Services;

public class LocalizationService
{
    private readonly ResourceManager _rm = new("FamilyBuilder.Resources.SharedResource", typeof(LocalizationService).Assembly);
    private CultureInfo _culture = new("en");

    public string CurrentLang => _culture.TwoLetterISOLanguageName == "id" ? "id" : "en";

    public string this[string key] =>
        _rm.GetString(key, _culture) ?? key;

    public string this[string key, params object[] args]
    {
        get
        {
            var template = _rm.GetString(key, _culture) ?? key;
            return string.Format(_culture, template, args);
        }
    }

    public void SetLanguage(string lang)
    {
        var code = lang == "id" ? "id" : "en";
        _culture = new CultureInfo(code);
        CultureInfo.DefaultThreadCurrentCulture = _culture;
        CultureInfo.DefaultThreadCurrentUICulture = _culture;
    }
}
