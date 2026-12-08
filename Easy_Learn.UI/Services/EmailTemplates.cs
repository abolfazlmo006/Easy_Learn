using System.Net;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// Builder for the site's HTML email templates.
    /// Email HTML must be table-based with inline styles, because email clients
    /// (Gmail, Outlook, ...) do not support external CSS or modern CSS.
    /// </summary>
    public static class EmailTemplates
    {
        public static string ConfirmEmail(string fullName, string confirmationUrl)
        {
            // The user's name comes from user input; it is encoded before being placed in HTML
            // so special characters (like < > &) don't break the email template.
            var safeName = WebUtility.HtmlEncode(fullName);

            return Build(
                preheader: "لینک تایید حساب کاربری شما در EasyLearn",
                icon: "✉️",
                headline: "فعال‌سازی حساب کاربری",
                greeting: string.IsNullOrWhiteSpace(safeName) ? "سلام کاربر عزیز،" : $"سلام {safeName} عزیز،",
                description: "به خانواده <b>EasyLearn</b> خوش اومدی! 🎉 برای فعال شدن حساب کاربریت و شروع یادگیری، فقط کافیه آدرس ایمیلت رو با دکمه زیر تایید کنی:",
                buttonLabel: "تایید ایمیل",
                buttonUrl: confirmationUrl,
                notice: "اگر شما در EasyLearn ثبت‌نام نکرده‌اید، این ایمیل را نادیده بگیرید.");
        }

        public static string ResetPassword(string resetUrl)
        {
            return Build(
                preheader: "لینک بازیابی رمز عبور حساب شما در EasyLearn",
                icon: "🔑",
                headline: "بازنشانی رمز عبور",
                greeting: "سلام کاربر عزیز،",
                description: "درخواست بازیابی رمز عبور برای حساب کاربری شما در <b>EasyLearn</b> ثبت شد. برای انتخاب رمز عبور جدید، روی دکمه زیر بزن:",
                buttonLabel: "انتخاب رمز عبور جدید",
                buttonUrl: resetUrl,
                notice: "اگر شما چنین درخواستی نداده‌اید، نگران نباش؛ حساب شما امن است و این ایمیل را نادیده بگیرید.");
        }

        /// <summary>
        /// Shared template for both emails; only the texts and the link differ.
        /// </summary>
        private static string Build(
            string preheader, string icon, string headline, string greeting,
            string description, string buttonLabel, string buttonUrl, string notice)
        {
            return $@"
<!DOCTYPE html>
<html lang='fa' dir='rtl'>
<head>
    <meta charset='UTF-8' />
    <meta name='viewport' content='width=device-width, initial-scale=1.0' />
    <title>{headline}</title>
    <!-- Vazirmatn font: both methods together - clients that strip <link> (e.g. Gmail) use @import;
         clients that do not support web fonts (e.g. desktop Outlook) fall back to Tahoma. -->
    <link href='https://cdn.jsdelivr.net/gh/rastikerdar/vazirmatn@v33.003/Vazirmatn-font-face.css' rel='stylesheet' type='text/css' />
    <style>
        @import url('https://fonts.googleapis.com/css2?family=Vazirmatn:wght@400;500;700&display=swap');
    </style>
</head>
<body style='margin:0;padding:0;background-color:#eef2ff;direction:rtl;'>
    <div style='display:none;max-height:0;overflow:hidden;mso-hide:all;'>{preheader}</div>
    <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' style='background-color:#eef2ff;'>
        <tr>
            <td align='center' style='padding:32px 12px;'>
                <table role='presentation' width='600' cellpadding='0' cellspacing='0' border='0' style='width:600px;max-width:100%;background-color:#ffffff;border-radius:16px;overflow:hidden;direction:rtl;'>
                    <!-- Header with brand gradient -->
                    <tr>
                        <td align='center' style='background-color:#4f46e5;background-image:linear-gradient(135deg,#4f46e5 0%,#6366f1 55%,#818cf8 100%);padding:30px 20px;'>
                            <div style='font-family:Vazirmatn,Tahoma,Arial,sans-serif;font-size:24px;font-weight:bold;color:#ffffff;letter-spacing:1px;'>EasyLearn</div>
                            <div style='font-family:Vazirmatn,Tahoma,Arial,sans-serif;font-size:12px;color:rgba(255,255,255,0.85);margin-top:6px;'>آموزش برنامه‌نویسی، به زبان ساده</div>
                        </td>
                    </tr>
                    <!-- Icon inside a circle -->
                    <tr>
                        <td align='center' style='padding:32px 40px 0 40px;'>
                            <table role='presentation' cellpadding='0' cellspacing='0' border='0'>
                                <tr>
                                    <td align='center' width='64' height='64' style='width:64px;height:64px;background-color:#e0e7ff;border-radius:32px;font-size:28px;text-align:center;line-height:64px;'>{icon}</td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                    <!-- Main text -->
                    <tr>
                        <td style='padding:18px 40px 0 40px;font-family:Vazirmatn,Tahoma,Arial,sans-serif;'>
                            <h1 style='margin:0 0 14px 0;font-size:20px;font-weight:bold;color:#1e1b4b;text-align:center;'>{headline}</h1>
                            <p style='margin:0;font-size:14px;line-height:2;color:#475569;text-align:right;'>{greeting}</p>
                            <p style='margin:10px 0 0 0;font-size:14px;line-height:2;color:#475569;text-align:right;'>{description}</p>
                        </td>
                    </tr>
                    <!-- Primary button -->
                    <tr>
                        <td align='center' style='padding:28px 40px 8px 40px;'>
                            <table role='presentation' cellpadding='0' cellspacing='0' border='0'>
                                <tr>
                                    <td align='center' style='background-color:#4f46e5;border-radius:12px;'>
                                        <a href='{buttonUrl}' style='display:inline-block;padding:14px 44px;font-family:Vazirmatn,Tahoma,Arial,sans-serif;font-size:15px;font-weight:bold;color:#ffffff;text-decoration:none;border-radius:12px;'>{buttonLabel}</a>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                    <!-- Fallback link for clients that do not render the button -->
                    <tr>
                        <td align='center' style='padding:14px 40px 0 40px;font-family:Vazirmatn,Tahoma,Arial,sans-serif;'>
                            <p style='margin:0 0 6px 0;font-size:12px;color:#94a3b8;'>اگر دکمه بالا کار نکرد، این لینک را در مرورگر کپی کن:</p>
                            <p style='margin:0;font-size:11px;color:#6366f1;direction:ltr;word-break:break-all;'>{buttonUrl}</p>
                        </td>
                    </tr>
                    <!-- Info box -->
                    <tr>
                        <td style='padding:26px 40px 0 40px;'>
                            <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' style='background-color:#eef2ff;border-radius:10px;'>
                                <tr>
                                    <td style='padding:14px 18px;font-family:Vazirmatn,Tahoma,Arial,sans-serif;font-size:12px;line-height:2;color:#4f46e5;'>
                                        ⏳ این لینک فقط برای مدت محدودی معتبر است؛ اگر منقضی شد، دوباره درخواست بده.<br />
                                        {notice}
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                    <!-- Footer -->
                    <tr>
                        <td style='padding-top:30px;'>
                            <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' style='background-color:#f8fafc;'>
                                <tr>
                                    <td align='center' style='padding:18px 20px;font-family:Vazirmatn,Tahoma,Arial,sans-serif;font-size:11px;line-height:2;color:#94a3b8;'>
                                        این ایمیل به‌صورت خودکار ارسال شده است؛ به آن پاسخ ندهید.<br />
                                        © EasyLearn — تمامی حقوق محفوظ است.
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";
        }
    }
}
