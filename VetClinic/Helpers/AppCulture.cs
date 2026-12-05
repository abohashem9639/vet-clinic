using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace VetClinic.Helpers;

public static class AppCulture
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>
    /// tr-TR kültürünün kopyası; yalnızca sayı ayırıcıları HTML formlarıyla uyumlu olacak şekilde değiştirilir.
    /// </summary>
    public static CultureInfo Create()
    {
        var culture = (CultureInfo)Turkish.Clone();
        culture.NumberFormat.NumberDecimalSeparator = ".";
        culture.NumberFormat.NumberGroupSeparator = ",";
        return culture;
    }

    /// <summary>Para tutarını Türk formatında gösterir: 6000 → "6.000,00 ₺"</summary>
    public static string ToTl(this decimal amount) => amount.ToString("N2", Turkish) + " ₺";

    /// <summary>Enum değerinin [Display(Name = ...)] etiketini döndürür (örn. Species.Dog → "Köpek").</summary>
    public static string ToDisplayName(this Enum value) =>
        value.GetType().GetMember(value.ToString()).FirstOrDefault()
            ?.GetCustomAttribute<DisplayAttribute>()?.GetName()
        ?? value.ToString();
}
