export interface ParsedOtp {
  code: string;
  displayCode: string;
  sourceLabel: string;
  confidence: number;
}

const OTP_KEYWORDS = [
  "verification",
  "verify",
  "passcode",
  "one-time",
  "one time",
  "onetime",
  "otp",
  "2fa",
  "mfa",
  "security code",
  "login code",
  "sign-in code",
  "sign in code",
  "confirmation code",
  "confirm code",
  "auth code",
  "authentication",
  "access code",
  "code",
  "pin",
  "token",
  "secret",
  "temporary password",
  "login",
  "sign in",
  "log in",
  "کد تایید",
  "کد تأیید",
  "کد ورود",
  "رمز پویا",
  "رمز دوم",
  "رمز یکبار",
  "رمز یک‌بار",
  "رمز عبور",
  "کد فعال",
  "کد امنیتی",
  "احراز هویت",
  "اعتبارسنجی",
  "کد",
  "رمز",
];

const STRONG_OTP_KEYWORDS = [
  "verification",
  "passcode",
  "one-time",
  "one time",
  "otp",
  "2fa",
  "security code",
  "login code",
  "confirmation code",
  "auth code",
  "کد تایید",
  "کد تأیید",
  "کد ورود",
  "رمز پویا",
  "رمز دوم",
  "رمز یکبار",
  "رمز یک‌بار",
  "کد فعال",
  "کد امنیتی",
];

const NON_OTP_TRANSACTION_WORDS = [
  "debited",
  "credited",
  "balance",
  "withdrawn",
  "deposited",
  "charged",
  "invoice",
  "receipt",
  "shipment",
  "tracking",
  "delivered",
  "برداشت",
  "واریز",
  "مانده",
  "موجودی",
  "انتقال وجه",
  "تراکنش موفق",
  "خرید موفق",
  "پرداخت قبض",
  "شارژ",
  "بسته اینترنت",
];

export function normalizeDigits(input: string): string {
  let out = "";
  for (let i = 0; i < input.length; i++) {
    const code = input.charCodeAt(i);
    if (code >= 0x06f0 && code <= 0x06f9) {
      out += String.fromCharCode(48 + (code - 0x06f0));
    } else if (code >= 0x0660 && code <= 0x0669) {
      out += String.fromCharCode(48 + (code - 0x0660));
    } else if (
      code === 0x200f ||
      code === 0x200e ||
      code === 0x202a ||
      code === 0x202b ||
      code === 0x202c
    ) {
      continue;
    } else {
      out += input[i];
    }
  }
  return out;
}

export function formatDisplayCode(code: string): string {
  if (/^\d{6}$/.test(code)) {
    return `${code.slice(0, 3)} ${code.slice(3, 6)}`;
  }
  if (/^\d{8}$/.test(code)) {
    return `${code.slice(0, 4)} ${code.slice(4, 8)}`;
  }
  return code;
}

function containsAny(text: string, needles: string[]): boolean {
  return needles.some((n) => text.includes(n));
}

function maskMatches(input: string, regex: RegExp): string {
  return input.replace(regex, (m) => " ".repeat(m.length));
}

function isLikelyYear(code: string): boolean {
  if (code.length !== 4) return false;
  const n = Number.parseInt(code, 10);
  return (n >= 1990 && n <= 2035) || (n >= 1380 && n <= 1425);
}

function scoreCandidate(
  scrubbed: string,
  lower: string,
  index: number,
  length: number,
  code: string,
  hasStrong: boolean,
): number {
  let score = 20;
  if (hasStrong) score += 20;
  if (code.length === 6) score += 18;
  else if (code.length === 5) score += 14;
  else if (code.length === 4) score += 10;
  else if (code.length === 7 || code.length === 8) score += 8;

  const before = lower.slice(Math.max(0, index - 48), index);
  const after = lower.slice(index + length, Math.min(lower.length, index + length + 32));

  if (containsAny(before, STRONG_OTP_KEYWORDS)) score += 35;
  else if (containsAny(before, OTP_KEYWORDS)) score += 22;
  if (containsAny(after, OTP_KEYWORDS)) score += 12;

  const tightBefore = before.trimEnd();
  if (
    tightBefore.endsWith(":") ||
    tightBefore.endsWith("=") ||
    tightBefore.endsWith("is") ||
    tightBefore.endsWith("است")
  ) {
    score += 12;
  }

  const lineStart = index === 0 || scrubbed[index - 1] === "\n" || scrubbed[index - 1] === "\r";
  const lineEnd =
    index + length >= scrubbed.length ||
    scrubbed[index + length] === "\n" ||
    scrubbed[index + length] === "\r";
  if (lineStart && lineEnd) score += 18;

  if (/^\s*(?:min|minute|minutes|sec|second|seconds|hour|hours|دقیقه|ثانیه|ساعت|روز)/i.test(after)) {
    score -= 45;
  }

  if (/(?:card|acct|account|ending in|کارت|حساب|شماره)\s*[:#-]?$/i.test(before)) {
    score -= 35;
  }

  return score;
}

export function extractOtp(rawText: string, sender = ""): ParsedOtp | null {
  if (!rawText.trim()) return null;

  const normalized = normalizeDigits(rawText).trim();
  const lower = normalized.toLowerCase();
  const cleanSender = sender.trim().slice(0, 24);

  const webOtp = /@([a-zA-Z0-9.-]+\.[a-zA-Z]{2,})\s+#([A-Za-z0-9-]{4,10})/m.exec(normalized);
  if (webOtp) {
    const code = webOtp[2].replace(/-/g, "");
    if (code.length >= 4 && code.length <= 8) {
      return {
        code,
        displayCode: formatDisplayCode(code),
        sourceLabel: cleanSender || webOtp[1],
        confidence: 100,
      };
    }
  }

  const googleMatch = /(?<![A-Za-z0-9])G-(\d{4,8})(?!\d)/.exec(normalized);
  if (googleMatch) {
    return {
      code: googleMatch[1],
      displayCode: formatDisplayCode(googleMatch[1]),
      sourceLabel: cleanSender || "Google",
      confidence: 95,
    };
  }

  const compact = normalized.replace(/[\s-]+/g, "");
  if (/^\d{4,8}$/.test(compact) && normalized.length <= 12) {
    return {
      code: compact,
      displayCode: formatDisplayCode(compact),
      sourceLabel: cleanSender,
      confidence: 80,
    };
  }

  const hasAnyOtpWord = containsAny(lower, OTP_KEYWORDS);
  const hasStrongOtpWord = containsAny(lower, STRONG_OTP_KEYWORDS);
  const hasTransactionWord = containsAny(lower, NON_OTP_TRANSACTION_WORDS);

  if (hasTransactionWord && !hasStrongOtpWord) return null;
  if (!hasAnyOtpWord) return null;

  let scrubbed = normalized;
  scrubbed = maskMatches(scrubbed, /https?:\/\/\S+|www\.\S+/gi);
  scrubbed = maskMatches(
    scrubbed,
    /\d{4}[\s-]?[*xX]{2,8}[\s-]?\d{4}|\b\d{12,19}\b|\b\d{4}-\d{4}-\d{4}-\d{4}\b/g,
  );
  scrubbed = maskMatches(
    scrubbed,
    /(?:\+\d{1,3}[\s-]?)?(?:09\d{9}|0\d{2,3}[\s-]?\d{7,8}|\b\d{3}[-.\s]\d{3}[-.\s]\d{4}\b)/g,
  );
  scrubbed = maskMatches(scrubbed, /\b\d{2,4}[/.-]\d{1,2}[/.-]\d{1,4}\b/g);
  scrubbed = maskMatches(scrubbed, /\b\d{1,2}:\d{2}(?::\d{2})?\b/g);
  scrubbed = maskMatches(scrubbed, /\b\d{1,3}(?:,\d{3})+\b/g);
  scrubbed = maskMatches(
    scrubbed,
    /(?:\$|€|£|USD|EUR|GBP|IRR|IRT)\s*\d[\d,.]*|\d[\d,.]*\s*(?:ریال|تومان|تومن|rial|toman|usd|eur|gbp)/gi,
  );

  const candidates: Array<{ code: string; score: number; index: number }> = [];

  for (const m of scrubbed.matchAll(/(?<![A-Za-z0-9])(\d{3})[-\s](\d{3})(?!\d)/g)) {
    const idx = m.index ?? 0;
    const code = m[1] + m[2];
    const score = scoreCandidate(scrubbed, lower, idx, m[0].length, code, hasStrongOtpWord) + 12;
    candidates.push({ code, score, index: idx });
  }

  for (const m of scrubbed.matchAll(/(?<!\d)(\d{4,8})(?!\d)/g)) {
    const idx = m.index ?? 0;
    const code = m[1];
    const score = scoreCandidate(scrubbed, lower, idx, m[0].length, code, hasStrongOtpWord);
    if (isLikelyYear(code) && score < 55) continue;
    candidates.push({ code, score, index: idx });
  }

  if (candidates.length === 0) return null;

  candidates.sort((a, b) => b.score - a.score || a.index - b.index);
  const best = candidates[0];
  if (best.score < 30) return null;

  return {
    code: best.code,
    displayCode: formatDisplayCode(best.code),
    sourceLabel: cleanSender,
    confidence: Math.min(100, best.score),
  };
}
