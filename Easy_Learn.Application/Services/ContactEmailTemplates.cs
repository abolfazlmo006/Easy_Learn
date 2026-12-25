using System.Net;

namespace Easy_Learn.Application.Services
{
    /// <summary>
    /// Table-based RTL Persian HTML email templates for the Contact Me workflow.
    /// Every dynamic value is HTML-encoded before interpolation.
    /// </summary>
    public static class ContactEmailTemplates
    {
        public static string AdminNotification(ContactMessageEntity message)
        {
            var safeName = WebUtility.HtmlEncode(message.FullName);
            var safeEmail = WebUtility.HtmlEncode(message.Email);
            var safePhone = string.IsNullOrWhiteSpace(message.Phone)
                ? "ثبت نشده"
                : WebUtility.HtmlEncode(message.Phone);
            var safeSubject = WebUtility.HtmlEncode(message.Subject);
            var safeBody = EncodeMultiline(message.Message);

            var content = $@"
                <p style='margin:0 0 12px 0;font-size:14px;line-height:1.9;color:#334155;'>
                    یک پیام جدید از طریق فرم <b>تماس با ما</b> در ایزی‌لرن ثبت شد:
                </p>
                <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' style='background-color:#f5efe3;border-radius:10px;border:1px solid #e6ddcc;margin-bottom:16px;'>
                    <tr>
                        <td style='padding:14px 18px;font-family:Vazirmatn,Tahoma,Arial,sans-serif;font-size:13px;line-height:2;color:#14213d;'>
                            <div><strong>نام فرستنده:</strong> {safeName}</div>
                            <div><strong>ایمیل:</strong> <span dir='ltr'>{safeEmail}</span></div>
                            <div><strong>شماره تماس:</strong> <span dir='ltr'>{safePhone}</span></div>
                            <div><strong>موضوع:</strong> {safeSubject}</div>
                        </td>
                    </tr>
                </table>
                <div style='padding:16px 18px;background-color:#fffdf7;border:1px solid #e6ddcc;border-right:4px solid #0f766e;border-radius:8px;font-size:14px;line-height:2;color:#14213d;'>
                    {safeBody}
                </div>";

            return Wrap(
                preheader: $"پیام تماس جدید از {safeName}",
                headline: "پیام جدید در فرم تماس با ما",
                bodyHtml: content,
                footerNote: "برای پاسخ مستقیم به فرستنده، وارد پنل مدیریت (بخش پیام‌های تماس) شوید.");
        }

        public static string AdminReply(string recipientName, string originalSubject, string replyBody)
        {
            var safeName = WebUtility.HtmlEncode(recipientName);
            var safeSubject = WebUtility.HtmlEncode(originalSubject);
            var safeReply = EncodeMultiline(replyBody);

            var content = $@"
                <p style='margin:0 0 10px 0;font-size:14px;line-height:2;color:#334155;'>
                    سلام {safeName} عزیز،
                </p>
                <p style='margin:0 0 14px 0;font-size:14px;line-height:2;color:#334155;'>
                    پاسخ تیم پشتیبانی <b>ایزی‌لرن</b> به پیام شما با موضوع <strong>«{safeSubject}»</strong>:
                </p>
                <div style='padding:16px 18px;background-color:#f0fdfa;border:1px solid #99f6e4;border-right:4px solid #0f766e;border-radius:8px;font-size:14px;line-height:2;color:#14213d;'>
                    {safeReply}
                </div>";

            return Wrap(
                preheader: $"پاسخ به پیام شما: {safeSubject}",
                headline: "پاسخ پشتیبانی ایزی‌لرن",
                bodyHtml: content,
                footerNote: "اگر پرسش دیگری دارید، می‌توانید از طریق فرم تماس با ما در سایت با ما در ارتباط باشید.");
        }

        private static string EncodeMultiline(string text)
        {
            var encoded = WebUtility.HtmlEncode(text ?? string.Empty);
            return encoded.Replace("\r\n", "<br />").Replace("\n", "<br />");
        }

        private static string Wrap(string preheader, string headline, string bodyHtml, string footerNote)
        {
            return $@"
<!DOCTYPE html>
<html lang='fa' dir='rtl'>
<head>
    <meta charset='UTF-8' />
    <meta name='viewport' content='width=device-width, initial-scale=1.0' />
    <title>{headline}</title>
</head>
<body style='margin:0;padding:0;background-color:#faf6ee;direction:rtl;'>
    <div style='display:none;max-height:0;overflow:hidden;mso-hide:all;'>{preheader}</div>
    <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' style='background-color:#faf6ee;'>
        <tr>
            <td align='center' style='padding:32px 12px;'>
                <table role='presentation' width='600' cellpadding='0' cellspacing='0' border='0' style='width:600px;max-width:100%;background-color:#ffffff;border:1px solid #e6ddcc;border-radius:14px;overflow:hidden;direction:rtl;'>
                    <tr>
                        <td align='center' style='background-color:#0f766e;padding:24px 20px;'>
                            <div style='font-family:Vazirmatn,Tahoma,Arial,sans-serif;font-size:22px;font-weight:bold;color:#ffffff;'>EasyLearn</div>
                            <div style='font-family:Vazirmatn,Tahoma,Arial,sans-serif;font-size:12px;color:#ccfbf1;margin-top:4px;'>پلتفرم آموزش آنلاین برنامه‌نویسی</div>
                        </td>
                    </tr>
                    <tr>
                        <td style='padding:26px 32px;font-family:Vazirmatn,Tahoma,Arial,sans-serif;text-align:right;'>
                            <h1 style='margin:0 0 16px 0;font-size:19px;font-weight:bold;color:#14213d;'>{headline}</h1>
                            {bodyHtml}
                        </td>
                    </tr>
                    <tr>
                        <td style='padding:14px 32px 24px 32px;font-family:Vazirmatn,Tahoma,Arial,sans-serif;font-size:12px;line-height:1.8;color:#64748b;border-top:1px solid #e6ddcc;'>
                            {footerNote}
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
