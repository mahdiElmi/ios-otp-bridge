export const REPO_URL = "https://github.com/mahdiElmi/ios-otp-bridge";
export const RELEASE_ZIP_URL =
  "https://github.com/mahdiElmi/ios-otp-bridge/releases/latest/download/OtpBridge-v1.0.0-win.zip";
export const RELEASES_URL = "https://github.com/mahdiElmi/ios-otp-bridge/releases/latest";

export const Z_INDEX = {
  nav: 40,
  floatingPill: 20,
} as const;

export interface SmsDemoPreset {
  id: string;
  label: string;
  sender: string;
  text: string;
  rtl?: boolean;
}

export const DEMO_PRESETS: SmsDemoPreset[] = [
  {
    id: "github",
    label: "GitHub",
    sender: "GitHub",
    text: "Your GitHub verification code is 482910.\n@github.com #482910",
  },
  {
    id: "google",
    label: "Google",
    sender: "Google",
    text: "G-591024 is your Google verification code. Do not share it.",
  },
  {
    id: "blu",
    label: "Blu Bank (Persian)",
    sender: "Blu Bank",
    text: "بلوبانک\nرمز پویا: ۶۱۹۲۰۴\nکارت: 6219-8619-****-1234\nمبلغ: 1,500,000 ریال",
    rtl: true,
  },
];

export interface SandboxPreset {
  id: string;
  label: string;
  text: string;
  sender: string;
  rtl?: boolean;
}

export const SANDBOX_PRESETS: SandboxPreset[] = [
  {
    id: "english",
    label: "Stripe 2FA",
    sender: "Stripe",
    text: "Your Stripe security code is 603-819. Valid for 5 minutes.",
  },
  {
    id: "persian",
    label: "Persian Bank",
    sender: "Blu Bank",
    text: "رمز یکبار مصرف شما برای تراکنش مبلغ ۲۵۰۰۰۰۰ ریال:\n۷۳۹۱۰۴\nمدت اعتبار 120 ثانیه",
    rtl: true,
  },
  {
    id: "webotp",
    label: "WebOTP",
    sender: "Snapp",
    text: "اسنپ\nکد ورود: ۱۲۳۴۵۶\n@snapp.ir #۱۲۳۴۵۶",
    rtl: true,
  },
  {
    id: "ignore",
    label: "Balance Alert",
    sender: "Bank",
    text: "برداشت از حساب: 2,500,000 ریال\nمانده: 14,320,000 ریال\n1405/09/15",
    rtl: true,
  },
];
