using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;

namespace QRTest.Services;

public class QrService
{
    public string GenerateQrBase64(string data)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);
        byte[] qrCodeAsPngByteArr = qrCode.GetGraphic(20);
        return Convert.ToBase64String(qrCodeAsPngByteArr);
    }
}
