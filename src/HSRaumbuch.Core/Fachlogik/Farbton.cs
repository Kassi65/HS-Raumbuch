using System.Text.RegularExpressions;

namespace HubeSoft.Raumbuch.Fachlogik;

/// <summary>Näherungswerte gängiger RAL-Töne für die Anzeige am Bildschirm. Nicht für die Bemusterung.</summary>
public static partial class Farbton
{
    private static readonly Dictionary<string, string> Ral = new()
    {
        ["1000"] = "#cdba88", ["1001"] = "#d0b084", ["1003"] = "#f9a800", ["1007"] = "#e88c00", ["1013"] = "#e3d9c6", ["1014"] = "#ddc49a", ["1015"] = "#e6d2b5", ["1018"] = "#faca30", ["1021"] = "#f6b600", ["1023"] = "#f7b500",
        ["2000"] = "#da6e00", ["2004"] = "#e75b12", ["3000"] = "#a72920", ["3002"] = "#9b2423", ["3003"] = "#861a22", ["3020"] = "#bb1e10",
        ["5002"] = "#00387b", ["5005"] = "#005387", ["5010"] = "#004f7c", ["5012"] = "#0089b6", ["5015"] = "#007cb0", ["5024"] = "#6093ac",
        ["6001"] = "#366735", ["6005"] = "#0f4336", ["6011"] = "#6c7c59", ["6018"] = "#48a43f", ["6019"] = "#b7d9b1", ["6021"] = "#8a9977", ["6029"] = "#006f3d",
        ["7001"] = "#8c969d", ["7004"] = "#9b9b9b", ["7011"] = "#52595d", ["7012"] = "#575d5e", ["7015"] = "#50545a", ["7016"] = "#383e42", ["7021"] = "#2f3234", ["7022"] = "#4c4a44", ["7024"] = "#45494e", ["7030"] = "#919089",
        ["7032"] = "#b5b0a1", ["7035"] = "#c5c7c4", ["7036"] = "#979392", ["7037"] = "#7a7b7a", ["7038"] = "#b0b0a9", ["7039"] = "#6b665e", ["7040"] = "#989ea1", ["7042"] = "#8e9291", ["7044"] = "#b7b3a8", ["7045"] = "#8d9295", ["7046"] = "#7f868a", ["7047"] = "#c8c8c7",
        ["8001"] = "#9d622b", ["8003"] = "#7e4b26", ["8011"] = "#5a3826", ["8014"] = "#49392d", ["8017"] = "#442f29",
        ["9001"] = "#e9e0d2", ["9002"] = "#d7d5cb", ["9003"] = "#ecece7", ["9005"] = "#0e0e10", ["9006"] = "#a1a1a0", ["9007"] = "#878581", ["9010"] = "#f1ede1", ["9011"] = "#27292b", ["9016"] = "#f1f0ea", ["9018"] = "#c8cbc4"
    };

    /// <summary>Farbe als #rrggbb oder null, wenn die Angabe nicht bekannt ist.</summary>
    public static string? Von(string? text) => text is null ? null
        : Hex().Match(text) is { Success: true } h ? h.Value.ToLowerInvariant()
        : Nummer().Match(text) is { Success: true } m ? Ral.GetValueOrDefault(m.Groups[1].Value) : null;

    [GeneratedRegex("#[0-9a-fA-F]{6}\\b")] private static partial Regex Hex();
    [GeneratedRegex(@"(?:^|RAL)\s*(\d{4})\b", RegexOptions.IgnoreCase)] private static partial Regex Nummer();
}
