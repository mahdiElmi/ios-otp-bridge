using System;
using OtpBridge;

public class OtpParserTests
{
    private static int _passed = 0;
    private static int _failed = 0;

    public static int Main()
    {
        // Standard English OTPs
        Expect("Your verification code is 482910.", "482910", "English basic 6-digit");
        Expect("Use 839 201 to sign in to your account.", "839201", "Space-split 6-digit");
        Expect("Your login code is 412-908. Expires in 10 minutes.", "412908", "Hyphen-split + expiry");
        Expect("G-591024 is your Google verification code.", "591024", "Google G- prefix");
        Expect("Your GitHub code is 123456\n\n@github.com #123456", "123456", "WebOTP domain-bound");
        Expect("Discord security code: 749201. Do not share.", "749201", "Discord style");
        Expect("Your 2FA code for Stripe is 603-819. Valid for 5 minutes.", "603819", "Stripe hyphenated");
        Expect("OTP: 9482", "9482", "4-digit OTP");
        Expect("482910", "482910", "Bare numeric SMS");

        // Persian / Farsi OTPs (both ASCII and Persian digits)
        Expect("کد تایید ورود شما: ۴۸۲۹۱۰\nاعتبار تا ۲ دقیقه", "482910", "Persian digits + expiry");
        Expect("بلوبانک\nرمز پویا: 619204\nکارت: 6219-8619-****-1234\nمبلغ: 1,500,000 ریال", "619204", "Persian bank dynamic password with card & amount");
        Expect("دیجی‌کالا\nکد تایید شما: 58391\nاین کد را در اختیار دیگران قرار ندهید.", "58391", "Persian 5-digit Digikala");
        Expect("اسنپ\nکد ورود: ۱۲۳۴۵۶\n@snapp.ir #۱۲۳۴۵۶", "123456", "Persian WebOTP");
        Expect("رمز یکبار مصرف شما برای تراکنش مبلغ ۲۵۰۰۰۰۰ ریال:\n739104\nمدت اعتبار 120 ثانیه", "739104", "Persian dynamic OTP on own line with amount");
        Expect("کد فعال سازی: 904812\nتاریخ 1405/09/15 ساعت 14:30", "904812", "Persian OTP with Jalali date and time");

        // False positives — MUST return null!
        ExpectNull("برداشت از حساب: 2,500,000 ریال\nمانده: 14,320,000 ریال\n1405/09/15", "Persian bank withdrawal alert");
        ExpectNull("واریز به حساب 1234567890 مبلغ 500000 تومان\nموجودی: 12000000 تومان", "Persian bank deposit alert");
        ExpectNull("Your card ending in 4821 was charged $49.99 at Amazon.", "English card charge alert");
        ExpectNull("Hey, let's meet at 1430 near exit 4", "Casual chat with numbers");
        ExpectNull("Call me back at 09123456789 tonight", "Phone number SMS");
        ExpectNull("Your package tracking number is 88492012", "Tracking number without OTP");

        // Display formatting
        string disp = OtpParser.FormatDisplayCode("482910");
        if (disp == "482 910") _passed++;
        else { _failed++; Console.WriteLine("FAIL FormatDisplayCode: got '" + disp + "'"); }

        Console.WriteLine("Tests complete: " + _passed + " passed, " + _failed + " failed.");
        return _failed == 0 ? 0 : 1;
    }

    private static void Expect(string sms, string expected, string name)
    {
        OtpResult res = OtpParser.Extract(sms, "");
        if (res != null && res.Code == expected)
        {
            _passed++;
        }
        else
        {
            _failed++;
            Console.WriteLine("FAIL [" + name + "]: expected '" + expected + "', got '" + (res == null ? "NULL" : res.Code) + "'");
        }
    }

    private static void ExpectNull(string sms, string name)
    {
        OtpResult res = OtpParser.Extract(sms, "");
        if (res == null)
        {
            _passed++;
        }
        else
        {
            _failed++;
            Console.WriteLine("FAIL [" + name + "]: expected NULL, got '" + res.Code + "' (conf " + res.Confidence + ")");
        }
    }
}
