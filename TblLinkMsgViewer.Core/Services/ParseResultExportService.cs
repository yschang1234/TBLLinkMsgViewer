using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.Services;

/// <summary>
/// Serialises a <see cref="TblLinkMessage"/> to JSON or plain-text.
/// </summary>
public class ParseResultExportService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public string ToJson(TblLinkMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var dto = message.AllFields.Select(f => new
        {
            f.Name,
            f.HexValue,
            f.BinaryValue,
            f.DecimalValue,
            f.Description,
            Bits = f.Bits.Select(b => new
            {
                b.BitIndex,
                b.Label,
                b.State,
            }),
        });

        return JsonSerializer.Serialize(dto, JsonOptions);
    }

    public string ToText(TblLinkMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var sb = new StringBuilder();
        sb.AppendLine("=== TBL Link Message ===");
        sb.AppendLine();

        foreach (var field in message.AllFields)
        {
            sb.AppendLine($"[{field.Name}]");
            sb.AppendLine($"  HEX     : {field.HexValue}");
            sb.AppendLine($"  Binary  : {field.BinaryValue}");
            sb.AppendLine($"  Decimal : {field.DecimalValue}");
            sb.AppendLine($"  Desc    : {field.Description}");
            sb.AppendLine("  Bits    :");
            foreach (var bit in field.Bits.OrderByDescending(b => b.BitIndex))
                sb.AppendLine($"    Bit{bit.BitIndex}: {bit.State,-3}  ({bit.Label})");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    public async Task SaveJsonAsync(TblLinkMessage message, string filePath)
    {
        string json = ToJson(message);
        await File.WriteAllTextAsync(filePath, json, Encoding.UTF8);
    }

    public async Task SaveTextAsync(TblLinkMessage message, string filePath)
    {
        string text = ToText(message);
        await File.WriteAllTextAsync(filePath, text, Encoding.UTF8);
    }
}
