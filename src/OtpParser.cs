using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace OtpBridge
{
    public class OtpResult
    {
        public string Code { get; set; }
        public string DisplayCode { get; set; }
        public string SourceLabel { get; set; }
        public DateTime ReceivedAtUtc { get; set; }
        public int Confidence { get; set; }
    }

    public static class OtpParser
    {
        private static readonly string[] OtpKeywords = new string[]
        {
            // English
            "verification", "verify", "passcode", "one-time", "one time", "onetime",
            "otp", "2fa", "mfa", "security code", "login code", "sign-in code", "sign in code",
            "confirmation code", "confirm code", "auth code", "authentication", "access code",
            "code", "pin", "token", "secret", "temporary password", "login", "sign in", "log in",
            // Persian / Farsi
            "کد تایید", "کد تأیید", "کد ورود", "رمز پویا", "رمز دوم", "رمز یکبار", "رمز یک‌بار",
            "رمز عبور", "کد فعال", "کد امنیتی", "احراز هویت", "اعتبارسنجی", "کد", "رمز"
        };

        private static readonly string[] StrongOtpKeywords = new string[]
        {
            "verification", "passcode", "one-time", "one time", "otp", "2fa", "security code",
            "login code", "confirmation code", "auth code", "کد تایید", "کد تأیید", "کد ورود",
            "رمز پویا", "رمز دوم", "رمز یکبار", "رمز یک‌بار", "کد فعال", "کد امنیتی"
        };

        private static readonly string[] NonOtpTransactionWords = new string[]
        {
            // English banking/shipping alerts without OTP
            "debited", "credited", "balance", "withdrawn", "deposited", "charged",
            "invoice", "receipt", "shipment", "tracking", "delivered",
            // Persian banking/transaction alerts
            "برداشت", "واریز", "مانده", "موجودی", "انتقال وجه", "تراکنش موفق", "خرید موفق",
            "پرداخت قبض", "شارژ", "بسته اینترنت"
        };

        private static readonly Regex WebOtpRegex = new Regex(
            @"@([a-zA-Z0-9.-]+\.[a-zA-Z]{2,})\s+#([A-Za-z0-9-]{4,10})",
            RegexOptions.Compiled | RegexOptions.Multiline);

        private static readonly Regex GooglePrefixRegex = new Regex(
            @"(?<![A-Za-z0-9])G-(\d{4,8})(?!\d)",
            RegexOptions.Compiled);

        private static readonly Regex UrlRegex = new Regex(
            @"https?://\S+|www\.\S+",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex DateRegex = new Regex(
            @"\b\d{2,4}[/\-.]\d{1,2}[/\-.]\d{1,4}\b",
            RegexOptions.Compiled);

        private static readonly Regex TimeRegex = new Regex(
            @"\b\d{1,2}:\d{2}(?::\d{2})?\b",
            RegexOptions.Compiled);

        private static readonly Regex PhoneRegex = new Regex(
            @"(?:\+\d{1,3}[\s-]?)?(?:09\d{9}|0\d{2,3}[\s-]?\d{7,8}|\b\d{3}[-.\s]\d{3}[-.\s]\d{4}\b)",
            RegexOptions.Compiled);

        private static readonly Regex MaskedCardRegex = new Regex(
            @"\d{4}[\s-]?[\*xX]{2,8}[\s-]?\d{4}|\b\d{12,19}\b|\b\d{4}-\d{4}-\d{4}-\d{4}\b",
            RegexOptions.Compiled);

        private static readonly Regex CommaMoneyRegex = new Regex(
            @"\b\d{1,3}(?:,\d{3})+\b",
            RegexOptions.Compiled);

        private static readonly Regex CurrencyAdjacentRegex = new Regex(
            @"(?:\$|€|£|USD|EUR|GBP|IRR|IRT)\s*\d[\d,\.]*|\d[\d,\.]*\s*(?:ریال|تومان|تومن|rial|toman|usd|eur|gbp|تومان\b)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex HyphenSpaceOtpRegex = new Regex(
            @"(?<![A-Za-z0-9])(\d{3})[-\s](\d{3})(?!\d)",
            RegexOptions.Compiled);

        private static readonly Regex PlainDigitsRegex = new Regex(
            @"(?<!\d)(\d{4,8})(?!\d)",
            RegexOptions.Compiled);

        private static readonly Regex LabelledAlnumRegex = new Regex(
            @"(?:code|otp|pin|passcode|کد|رمز)[^\r\n0-9A-Za-z]{0,16}([A-Z0-9]{5,8})\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static string NormalizeDigits(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            StringBuilder sb = new StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c >= '\u06F0' && c <= '\u06F9') // Persian digits ۰-۹
                {
                    sb.Append((char)('0' + (c - '\u06F0')));
                }
                else if (c >= '\u0660' && c <= '\u0669') // Arabic-Indic digits ٠-٩
                {
                    sb.Append((char)('0' + (c - '\u0660')));
                }
                else if (c == '\u200C' || c == '\u200F' || c == '\u200E' || c == '\u202A' || c == '\u202B' || c == '\u202C')
                {
                    // Normalize directional marks / ZWNJ subtly: keep ZWNJ for Persian words, strip bidi markers
                    if (c == '\u200C') sb.Append(c);
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        public static OtpResult Extract(string rawText, string sender)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return null;

            string normalized = NormalizeDigits(rawText).Trim();
            string lower = normalized.ToLowerInvariant();
            string cleanSender = CleanSender(sender);

            // 1. Standard WebOTP / Apple Domain-Bound SMS format: "@domain.com #123456"
            Match webOtp = WebOtpRegex.Match(normalized);
            if (webOtp.Success)
            {
                string domain = webOtp.Groups[1].Value;
                string code = webOtp.Groups[2].Value.Replace("-", "");
                if (code.Length >= 4 && code.Length <= 8)
                {
                    return BuildResult(code, string.IsNullOrEmpty(cleanSender) ? domain : cleanSender, 100);
                }
            }

            // 2. Google G-123456 format
            Match gMatch = GooglePrefixRegex.Match(normalized);
            if (gMatch.Success)
            {
                return BuildResult(gMatch.Groups[1].Value, string.IsNullOrEmpty(cleanSender) ? "Google" : cleanSender, 95);
            }

            // 3. Bare numeric SMS (e.g., message is literally "482910" or "482 910")
            string compact = Regex.Replace(normalized, @"[\s\-]+", "");
            if (Regex.IsMatch(compact, @"^\d{4,8}$") && normalized.Length <= 12)
            {
                return BuildResult(compact, cleanSender, 80);
            }

            bool hasAnyOtpWord = ContainsAny(lower, OtpKeywords);
            bool hasStrongOtpWord = ContainsAny(lower, StrongOtpKeywords);
            bool hasTransactionWord = ContainsAny(lower, NonOtpTransactionWords);

            // Reject pure bank transaction / balance notifications unless an explicit OTP word is present
            if (hasTransactionWord && !hasStrongOtpWord)
            {
                return null;
            }

            // If message has NO OTP keywords at all, reject (prevents popping on random texts with numbers like "meet at 1400")
            if (!hasAnyOtpWord)
            {
                return null;
            }

            // Mask out known non-OTP numeric patterns while preserving character indices
            string scrubbed = normalized;
            scrubbed = MaskMatches(scrubbed, UrlRegex);
            scrubbed = MaskMatches(scrubbed, MaskedCardRegex);
            scrubbed = MaskMatches(scrubbed, PhoneRegex);
            scrubbed = MaskMatches(scrubbed, DateRegex);
            scrubbed = MaskMatches(scrubbed, TimeRegex);
            scrubbed = MaskMatches(scrubbed, CommaMoneyRegex);
            scrubbed = MaskMatches(scrubbed, CurrencyAdjacentRegex);

            // Collect candidate codes and score them
            List<Candidate> candidates = new List<Candidate>();

            // Hyphenated or space-split 6-digit OTPs (e.g. "482-910" or "482 910")
            foreach (Match m in HyphenSpaceOtpRegex.Matches(scrubbed))
            {
                string code = m.Groups[1].Value + m.Groups[2].Value;
                int score = ScoreCandidate(scrubbed, lower, m.Index, m.Length, code, hasStrongOtpWord) + 12;
                candidates.Add(new Candidate { Code = code, Score = score, Index = m.Index });
            }

            // Standard 4-8 digit numbers
            foreach (Match m in PlainDigitsRegex.Matches(scrubbed))
            {
                string code = m.Groups[1].Value;
                // Skip obvious calendar years (1990-2035 or Persian 1380-1420) unless right next to colon/OTP word
                int score = ScoreCandidate(scrubbed, lower, m.Index, m.Length, code, hasStrongOtpWord);
                if (IsLikelyYear(code) && score < 55)
                {
                    continue;
                }
                candidates.Add(new Candidate { Code = code, Score = score, Index = m.Index });
            }

            // Alphanumeric codes explicitly after "code:" / "otp:" (must contain at least one digit)
            if (candidates.Count == 0)
            {
                foreach (Match m in LabelledAlnumRegex.Matches(scrubbed))
                {
                    string val = m.Groups[1].Value;
                    if (Regex.IsMatch(val, @"\d") && Regex.IsMatch(val, @"[A-Za-z]"))
                    {
                        candidates.Add(new Candidate { Code = val, Score = 65, Index = m.Index });
                    }
                }
            }

            if (candidates.Count == 0) return null;

            candidates.Sort(delegate(Candidate a, Candidate b)
            {
                int cmp = b.Score.CompareTo(a.Score);
                if (cmp != 0) return cmp;
                return a.Index.CompareTo(b.Index);
            });

            Candidate best = candidates[0];
            if (best.Score < 30) return null;

            return BuildResult(best.Code, cleanSender, Math.Min(100, best.Score));
        }

        private static int ScoreCandidate(string scrubbed, string lower, int index, int length, string code, bool hasStrongOtpWord)
        {
            int score = 20;

            if (hasStrongOtpWord) score += 20;

            // Preferred OTP lengths
            if (code.Length == 6) score += 18;
            else if (code.Length == 5) score += 14;
            else if (code.Length == 4) score += 10;
            else if (code.Length == 7 || code.Length == 8) score += 8;

            // Proximity to OTP keywords before the candidate (strongest signal)
            int windowStart = Math.Max(0, index - 48);
            string before = lower.Substring(windowStart, index - windowStart);
            int windowEnd = Math.Min(lower.Length, index + length + 32);
            string after = lower.Substring(index + length, windowEnd - (index + length));

            if (ContainsAny(before, StrongOtpKeywords)) score += 35;
            else if (ContainsAny(before, OtpKeywords)) score += 22;

            if (ContainsAny(after, OtpKeywords)) score += 12;

            // Immediately preceded by ":", "-", "is ", "=" or newline
            string tightBefore = before.TrimEnd();
            if (tightBefore.EndsWith(":") || tightBefore.EndsWith("=") || tightBefore.EndsWith("is") || tightBefore.EndsWith("است"))
            {
                score += 12;
            }

            // Standing on its own line is a huge signal in Persian & English OTPs
            bool lineStart = (index == 0) || scrubbed[index - 1] == '\n' || scrubbed[index - 1] == '\r';
            bool lineEnd = (index + length >= scrubbed.Length) || scrubbed[index + length] == '\n' || scrubbed[index + length] == '\r';
            if (lineStart && lineEnd)
            {
                score += 18;
            }

            // Penalize numbers followed by "minutes", "seconds", "دقیقه", "ثانیه", "روز" (expiry duration)
            if (Regex.IsMatch(after, @"^\s*(?:min|minute|minutes|sec|second|seconds|hour|hours|دقیقه|ثانیه|ساعت|روز)", RegexOptions.IgnoreCase))
            {
                score -= 45;
            }

            // Penalize if preceded by "card", "account", "شماره کارت", "حساب"
            if (Regex.IsMatch(before, @"(?:card|acct|account|ending in|کارت|حساب|شماره)\s*[:#\-]?\s*$", RegexOptions.IgnoreCase))
            {
                score -= 35;
            }

            return score;
        }

        private static bool IsLikelyYear(string code)
        {
            if (code.Length != 4) return false;
            int n;
            if (!int.TryParse(code, out n)) return false;
            return (n >= 1990 && n <= 2035) || (n >= 1380 && n <= 1425);
        }

        private static bool ContainsAny(string text, string[] needles)
        {
            for (int i = 0; i < needles.Length; i++)
            {
                if (text.IndexOf(needles[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static string MaskMatches(string input, Regex regex)
        {
            return regex.Replace(input, delegate(Match m)
            {
                return new string(' ', m.Length);
            });
        }

        private static string CleanSender(string sender)
        {
            if (string.IsNullOrWhiteSpace(sender)) return "";
            string s = sender.Trim();
            if (s.Length > 24) s = s.Substring(0, 24).Trim();
            return s;
        }

        public static string FormatDisplayCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            if (code.Length == 6 && Regex.IsMatch(code, @"^\d{6}$"))
            {
                return code.Substring(0, 3) + " " + code.Substring(3, 3);
            }
            if (code.Length == 8 && Regex.IsMatch(code, @"^\d{8}$"))
            {
                return code.Substring(0, 4) + " " + code.Substring(4, 4);
            }
            return code;
        }

        private static OtpResult BuildResult(string code, string sourceLabel, int confidence)
        {
            return new OtpResult
            {
                Code = code,
                DisplayCode = FormatDisplayCode(code),
                SourceLabel = sourceLabel ?? "",
                ReceivedAtUtc = DateTime.UtcNow,
                Confidence = confidence
            };
        }

        private class Candidate
        {
            public string Code;
            public int Score;
            public int Index;
        }
    }
}
