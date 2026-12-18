using System.Text;
using ZXing;
using ZXing.Common;
using ZXing.QrCode.Internal;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 產生手機相機可辨識的 Wi-Fi 連線 QR Code（WIFI: 格式）。
/// 只在記憶體中產生，不寫檔案、不寫 log。
/// </summary>
public static class WifiQr
{
    public sealed record QrBitmap(int Width, int Height, byte[] Pixels, int Stride);

    public static string Escape(string? value)
    {
        var text = value ?? "";
        var sb = new StringBuilder(text.Length + 8);
        foreach (var ch in text)
        {
            if (ch is '\\' or ';' or ',' or ':' or '"') sb.Append('\\');
            sb.Append(ch);
        }
        return sb.ToString();
    }

    public static bool IsOpenSecurity(string? security)
    {
        var text = (security ?? "").Trim();
        if (text.Length == 0) return false;
        var upper = text.ToUpperInvariant();
        return upper.Contains("OPEN") || upper == "NONE" || upper.Contains("NOPASS") ||
               text.Contains("開放") || text.Contains("不加密") || text.Contains("無密碼");
    }

    /// <summary>回傳空字串代表目前沒有可用的 QR Code（停用、未設 SSID 或讀不到密碼）。</summary>
    public static string BuildPayload(string? ssid, string? password, bool enabled, string? security)
    {
        if (!enabled) return "";
        var name = (ssid ?? "").Trim();
        if (name.Length == 0) return "";
        if (IsOpenSecurity(security))
            return "WIFI:T:nopass;S:" + Escape(name) + ";;";
        if (string.IsNullOrEmpty(password)) return "";
        return "WIFI:T:WPA;S:" + Escape(name) + ";P:" + Escape(password) + ";;";
    }

    public static QrBitmap? Render(string payload, int size = 336)
    {
        if (string.IsNullOrWhiteSpace(payload)) return null;
        try
        {
            var options = new EncodingOptions
            {
                Width = size,
                Height = size,
                Margin = 4,
                PureBarcode = false,
                Hints =
                {
                    [EncodeHintType.CHARACTER_SET] = "UTF-8",
                    [EncodeHintType.ERROR_CORRECTION] = ErrorCorrectionLevel.M
                }
            };
            var writer = new BarcodeWriterPixelData
            {
                Format = BarcodeFormat.QR_CODE,
                Options = options
            };
            var data = writer.Write(payload);
            if (data.Width <= 0 || data.Height <= 0 || data.Pixels.Length < data.Width * data.Height * 4)
                return null;
            return new QrBitmap(data.Width, data.Height, data.Pixels, data.Width * 4);
        }
        catch
        {
            return null;
        }
    }
}
