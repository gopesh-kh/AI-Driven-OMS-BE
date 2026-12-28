using System.Globalization;
using System.Net;

namespace Inventory.Api.Helpers;

/// <summary>Reusable HTML email templates with automatic HTML encoding.</summary>
public static class EmailTemplates
{
    private static string Wrap(string heading, string bodyHtml) => $"""
        <!DOCTYPE html>
        <html lang="en">
        <body style="font-family:Segoe UI,Arial,sans-serif;background:#f8fafc;color:#0f172a;padding:24px;">
          <div style="max-width:560px;margin:0 auto;background:#ffffff;border:1px solid #e2e8f0;border-radius:12px;padding:24px;">
            <h2 style="margin:0 0 12px;font-size:20px;color:#0f172a;">{WebUtility.HtmlEncode(heading)}</h2>
            {bodyHtml}
            <hr style="border:none;border-top:1px solid #e2e8f0;margin:20px 0;" />
            <p style="margin:0;font-size:12px;color:#64748b;">Inventory OMS transactional notification.</p>
          </div>
        </body>
        </html>
        """;

    /// <summary>Renders a 4-digit password reset OTP notification.</summary>
    public static string PasswordReset(string resetOtp)
    {
        var encodedOtp = WebUtility.HtmlEncode(resetOtp);
        return Wrap(
            "Your password reset OTP",
            $"""
            <p style="font-size:14px;line-height:1.6;">Enter this 4-digit OTP to choose a new password for your account. It expires in 10 minutes.</p>
            <p style="font-size:32px;font-weight:700;letter-spacing:10px;text-align:center;background:#f1f5f9;padding:16px;border-radius:10px;margin:16px 0;">{encodedOtp}</p>
            <p style="font-size:13px;color:#475569;">If you did not request a password reset, you can safely ignore this email.</p>
            """);
    }

    /// <summary>Renders a low-stock alert notification.</summary>
    public static string LowStockAlert(string productName, string sku, long onHand, long reorderPoint)
    {
        var culture = CultureInfo.InvariantCulture;
        return Wrap(
            "Low stock alert",
            $"""
            <p style="font-size:14px;line-height:1.6;">
              <strong>{WebUtility.HtmlEncode(productName)}</strong> ({WebUtility.HtmlEncode(sku)}) is below its reorder level.
            </p>
            <p style="font-size:14px;">On hand: <strong>{onHand.ToString(culture)}</strong> &middot; Reorder point: <strong>{reorderPoint.ToString(culture)}</strong></p>
            """);
    }

    /// <summary>Renders a purchase order approval notification.</summary>
    public static string PurchaseOrderApproval(string orderCode, string supplierName, decimal totalAmount)
    {
        var total = totalAmount.ToString("N2", CultureInfo.InvariantCulture);
        return Wrap(
            "Purchase order awaiting approval",
            $"""
            <p style="font-size:14px;line-height:1.6;">
              Order <strong>{WebUtility.HtmlEncode(orderCode)}</strong> for <strong>{WebUtility.HtmlEncode(supplierName)}</strong>
              requires administrator approval.
            </p>
            <p style="font-size:14px;">Total value: <strong>${WebUtility.HtmlEncode(total)}</strong></p>
            """);
    }
}
