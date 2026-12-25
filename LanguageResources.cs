using System.Collections.Generic;

namespace ARMCaffeine
{
    public static class LanguageResources
    {
        // Lista de idiomas suportados (nome exibido no menu)
        public static readonly List<string> SupportedLanguages = new()
        {
            "English",
            "Español",
            "Português (Brasil)",
            "Português (Portugal)",
            "Italiano",
            "日本語",       // Japanese
            "Deutsch",     // German
            "中文",         // Chinese
            "한국어",       // Korean
            "हिन्दी"       // Hindi
        };

        // Dicionário de traduções
        private static readonly Dictionary<string, Dictionary<string, string>> translations = new()
        {
            ["English"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "Keep PC awake",
                ["BatteryOption"] = "On battery",
                ["ChargingOption"] = "On charger",
                ["StartupOption"] = "Start with Windows",
                ["ExitOption"] = "Exit",
                ["LanguageOption"] = "Language"
            },
            ["Español"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "Mantener PC encendido",
                ["BatteryOption"] = "Con batería",
                ["ChargingOption"] = "Con cargador",
                ["StartupOption"] = "Iniciar con Windows",
                ["ExitOption"] = "Salir",
                ["LanguageOption"] = "Idioma"
            },
            ["Português (Brasil)"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "Manter PC ligado",
                ["BatteryOption"] = "Na bateria",
                ["ChargingOption"] = "No carregador",
                ["StartupOption"] = "Iniciar com o Windows",
                ["ExitOption"] = "Fechar",
                ["LanguageOption"] = "Idioma"
            },
            ["Português (Portugal)"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "Manter PC ligado",
                ["BatteryOption"] = "Na bateria",
                ["ChargingOption"] = "No carregador",
                ["StartupOption"] = "Iniciar com o Windows",
                ["ExitOption"] = "Sair",
                ["LanguageOption"] = "Idioma"
            },
            ["Italiano"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "Mantieni il PC acceso",
                ["BatteryOption"] = "A batteria",
                ["ChargingOption"] = "Con caricatore",
                ["StartupOption"] = "Avvia con Windows",
                ["ExitOption"] = "Chiudi",
                ["LanguageOption"] = "Lingua"
            },
            ["日本語"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "PCをスリープさせない",
                ["BatteryOption"] = "バッテリー使用時",
                ["ChargingOption"] = "充電中",
                ["StartupOption"] = "Windowsと一緒に起動",
                ["ExitOption"] = "終了",
                ["LanguageOption"] = "言語"
            },
            ["Deutsch"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "PC wach halten",
                ["BatteryOption"] = "Mit Batterie",
                ["ChargingOption"] = "Mit Ladegerät",
                ["StartupOption"] = "Mit Windows starten",
                ["ExitOption"] = "Beenden",
                ["LanguageOption"] = "Sprache"
            },
            ["中文"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "保持电脑唤醒",
                ["BatteryOption"] = "电池供电",
                ["ChargingOption"] = "充电中",
                ["StartupOption"] = "随Windows启动",
                ["ExitOption"] = "退出",
                ["LanguageOption"] = "语言"
            },
            ["한국어"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "PC 깨우기 유지",
                ["BatteryOption"] = "배터리 사용",
                ["ChargingOption"] = "충전 중",
                ["StartupOption"] = "Windows와 함께 시작",
                ["ExitOption"] = "종료",
                ["LanguageOption"] = "언어"
            },
            ["हिन्दी"] = new Dictionary<string, string>
            {
                ["KeepAwakeHeader"] = "पीसी को जागृत रखें",
                ["BatteryOption"] = "बैटरी पर",
                ["ChargingOption"] = "चार्जर पर",
                ["StartupOption"] = "Windows के साथ शुरू करें",
                ["ExitOption"] = "बंद करें",
                ["LanguageOption"] = "भाषा"
            }
        };

        // Método para traduzir
        public static string Translate(string key, string language)
        {
            if (translations.TryGetValue(language, out var dict) && dict.TryGetValue(key, out var value))
                return value;

            // fallback para inglês, e para a própria chave se ela não existir
            return translations["English"].TryGetValue(key, out var fallback) ? fallback : key;
        }
    }
}
