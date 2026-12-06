import { useEffect, useState } from "react";
import { motion, useReducedMotion } from "motion/react";
import {
  ArrowUpRight,
  DownloadSimple,
  GithubLogo,
  LockSimple,
  Usb,
  WifiHigh,
} from "@phosphor-icons/react";
import { Navbar } from "./components/Navbar";
import { InteractiveDemo } from "./components/InteractiveDemo";
import { ParserSandbox } from "./components/ParserSandbox";
import { SetupGuide } from "./components/SetupGuide";
import { RELEASE_ZIP_URL, REPO_URL } from "./lib/constants";

export function App() {
  const reduceMotion = useReducedMotion();
  const [dark, setDark] = useState<boolean>(() => {
    if (typeof document === "undefined") return false;
    return document.documentElement.classList.contains("dark");
  });

  useEffect(() => {
    const root = document.documentElement;
    if (dark) root.classList.add("dark");
    else root.classList.remove("dark");
    try {
      localStorage.setItem("otp-bridge-theme", dark ? "dark" : "light");
    } catch {
      // ignore storage restrictions
    }
  }, [dark]);

  const reveal = {
    initial: reduceMotion ? false : { opacity: 0, y: 14 },
    whileInView: { opacity: 1, y: 0 },
    viewport: { once: true, amount: "some" as const },
    transition: { duration: 0.45, ease: [0.16, 1, 0.3, 1] as const },
  };

  return (
    <div className="min-h-[100dvh] bg-[#FAFAFA] text-zinc-900 transition-colors duration-200 dark:bg-[#09090B] dark:text-zinc-100">
      <Navbar dark={dark} onToggleTheme={() => setDark((d) => !d)} />

      <main>
        {/* 1. Asymmetric Split Hero */}
        <section className="mx-auto flex min-h-[calc(100dvh-4rem)] max-w-6xl items-center px-4 py-12 sm:px-6 lg:px-8 lg:py-16">
          <div className="grid w-full grid-cols-1 items-center gap-12 lg:grid-cols-12 lg:gap-10">
            <motion.div
              initial={reduceMotion ? false : { opacity: 0, y: 14 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.5, ease: [0.16, 1, 0.3, 1] }}
              className="lg:col-span-6"
            >
              <h1 className="text-3xl font-semibold leading-[1.08] tracking-[-0.035em] text-zinc-950 sm:text-4xl lg:text-[2.85rem] dark:text-zinc-50">
                iPhone SMS codes,
                <br className="hidden sm:inline" /> one click on Windows.
              </h1>

              <p className="mt-5 max-w-[44ch] text-base leading-relaxed text-zinc-600 sm:text-lg dark:text-zinc-400">
                Receive verification texts on your iPhone and paste them into any Windows app over your local network.
              </p>

              <div className="mt-8 flex flex-wrap items-center gap-3">
                <a
                  href={RELEASE_ZIP_URL}
                  className="inline-flex h-11 items-center gap-2 whitespace-nowrap rounded-full bg-[#0071E3] px-5 text-sm font-medium text-white transition-colors hover:bg-[#0077ED] active:scale-[0.98] dark:bg-[#0A84FF] dark:hover:bg-[#2997FF]"
                >
                  <DownloadSimple size={17} weight="bold" aria-hidden="true" />
                  <span>Download for Windows</span>
                </a>

                <a
                  href={REPO_URL}
                  target="_blank"
                  rel="noreferrer"
                  className="inline-flex h-11 items-center gap-2 whitespace-nowrap rounded-full border border-zinc-950/12 bg-white px-5 text-sm font-medium text-zinc-900 transition-colors hover:bg-zinc-100 active:scale-[0.98] dark:border-white/12 dark:bg-zinc-900 dark:text-zinc-100 dark:hover:bg-zinc-800"
                >
                  <GithubLogo size={17} weight="regular" aria-hidden="true" />
                  <span>View on GitHub</span>
                </a>
              </div>
            </motion.div>

            <motion.div
              initial={reduceMotion ? false : { opacity: 0, y: 18 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.55, delay: 0.08, ease: [0.16, 1, 0.3, 1] }}
              className="lg:col-span-6"
            >
              <InteractiveDemo />
            </motion.div>
          </div>
        </section>

        {/* 2. Studio Desk Visual + 3 Borderless Typographic Pillars */}
        <section
          id="how-it-works"
          className="scroll-mt-20 border-t border-zinc-950/[0.07] py-24 sm:py-28 dark:border-white/[0.07]"
        >
          <div className="mx-auto max-w-6xl px-4 sm:px-6 lg:px-8">
            <motion.div {...reveal} className="max-w-2xl">
              <h2 className="text-3xl font-semibold tracking-[-0.03em] text-zinc-950 sm:text-4xl dark:text-zinc-50">
                Built for local speed, not cloud accounts.
              </h2>
              <p className="mt-3 text-base leading-relaxed text-zinc-600 dark:text-zinc-400">
                Apple locks SMS AutoFill to macOS. OTP Bridge closes that gap with a tiny Windows listener and a standard iOS Shortcut.
              </p>
            </motion.div>

            <motion.figure {...reveal} className="mt-10 overflow-hidden rounded-2xl border border-zinc-950/[0.08] bg-zinc-200 dark:border-white/[0.08] dark:bg-zinc-900">
              <img
                src="/desk-setup.jpg"
                alt="iPhone connected via braided USB-C cable to a Windows laptop on a matte slate desk"
                width={1600}
                height={900}
                loading="eager"
                className="aspect-video w-full object-cover"
              />
            </motion.figure>

            <div className="mt-12 grid grid-cols-1 gap-8 border-t border-zinc-950/[0.08] pt-10 md:grid-cols-3 md:gap-10 dark:border-white/[0.08]">
              <div>
                <h3 className="text-base font-semibold tracking-[-0.015em] text-zinc-900 dark:text-zinc-100">
                  Local only
                </h3>
                <p className="mt-2 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
                  Codes travel directly over USB hotspot or local Wi-Fi with a per-device token. Nothing touches a third-party server or gets written to disk.
                </p>
              </div>

              <div>
                <h3 className="text-base font-semibold tracking-[-0.015em] text-zinc-900 dark:text-zinc-100">
                  Clipboard untouched
                </h3>
                <p className="mt-2 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
                  Types ASCII digits through Win32 Unicode input so your real clipboard stays intact, even across English and Persian keyboard layouts.
                </p>
              </div>

              <div>
                <h3 className="text-base font-semibold tracking-[-0.015em] text-zinc-900 dark:text-zinc-100">
                  Focus preserved
                </h3>
                <p className="mt-2 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
                  The floating bar never steals window focus. Click Paste directly over your browser, bank portal, or terminal, or drag it anywhere on screen.
                </p>
              </div>
            </div>
          </div>
        </section>

        {/* 3. Asymmetric 4-Cell Bento Grid */}
        <section
          id="details"
          className="scroll-mt-20 border-t border-zinc-950/[0.07] py-24 sm:py-28 dark:border-white/[0.07]"
        >
          <div className="mx-auto max-w-6xl px-4 sm:px-6 lg:px-8">
            <motion.div {...reveal} className="max-w-2xl">
              <h2 className="text-3xl font-semibold tracking-[-0.03em] text-zinc-950 sm:text-4xl dark:text-zinc-50">
                Small surface, careful details.
              </h2>
            </motion.div>

            <div className="mt-10 grid grid-cols-1 gap-5 lg:grid-cols-12">
              {/* Cell 1: 7 cols, tinted surface, interactive parser sandbox */}
              <motion.div
                {...reveal}
                className="rounded-2xl border border-zinc-950/[0.08] bg-zinc-100/85 p-6 sm:p-7 lg:col-span-7 dark:border-white/[0.08] dark:bg-zinc-900/75"
              >
                <ParserSandbox />
              </motion.div>

              {/* Cell 2: 5 cols, elevated card with real binary footprint */}
              <motion.div
                {...reveal}
                className="flex flex-col justify-between rounded-2xl border border-zinc-950/[0.08] bg-white p-6 sm:p-7 lg:col-span-5 dark:border-white/[0.08] dark:bg-[#121216]"
              >
                <div>
                  <p className="font-mono text-5xl font-semibold tracking-[-0.04em] tabular-nums text-zinc-950 sm:text-6xl dark:text-zinc-50">
                    56 KB
                  </p>
                  <h3 className="mt-4 text-lg font-semibold tracking-[-0.02em] text-zinc-900 dark:text-zinc-100">
                    Single native Windows binary
                  </h3>
                  <p className="mt-2 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
                    Compiles in under a second with the built-in Windows compiler. No Electron, no external runtime installer, and zero background telemetry.
                  </p>
                </div>

                <div className="mt-6 flex flex-wrap gap-2 text-xs text-zinc-600 dark:text-zinc-400">
                  <span className="rounded-full border border-zinc-950/10 bg-zinc-50 px-3 py-1 font-mono dark:border-white/10 dark:bg-zinc-900">
                    WPF + Win32
                  </span>
                  <span className="rounded-full border border-zinc-950/10 bg-zinc-50 px-3 py-1 font-mono dark:border-white/10 dark:bg-zinc-900">
                    PerMonitorV2 DPI
                  </span>
                  <span className="rounded-full border border-zinc-950/10 bg-zinc-50 px-3 py-1 font-mono dark:border-white/10 dark:bg-zinc-900">
                    Auto-expires in 120s
                  </span>
                </div>
              </motion.div>

              {/* Cell 3: 5 cols, keyboard shortcut surface */}
              <motion.div
                {...reveal}
                className="flex flex-col justify-between rounded-2xl border border-zinc-950/[0.08] bg-white p-6 sm:p-7 lg:col-span-5 dark:border-white/[0.08] dark:bg-[#121216]"
              >
                <div className="flex items-center gap-2 py-2" aria-label="Control Alt V shortcut">
                  {["Ctrl", "Alt", "V"].map((key) => (
                    <kbd
                      key={key}
                      className="inline-flex h-12 min-w-12 items-center justify-center rounded-lg border border-zinc-950/15 bg-zinc-50 px-3.5 font-mono text-sm font-semibold text-zinc-900 shadow-[0_2px_0_rgba(24,24,27,0.1)] dark:border-white/15 dark:bg-zinc-900 dark:text-zinc-100 dark:shadow-[0_2px_0_rgba(255,255,255,0.08)]"
                    >
                      {key}
                    </kbd>
                  ))}
                </div>

                <div className="mt-6">
                  <h3 className="text-lg font-semibold tracking-[-0.02em] text-zinc-900 dark:text-zinc-100">
                    Hands stay on the keyboard
                  </h3>
                  <p className="mt-2 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
                    Hit the global hotkey as soon as the pill appears. OTP Bridge waits for modifier keys to release before typing each digit at 35 ms cadence for split 6-box browser inputs.
                  </p>
                </div>
              </motion.div>

              {/* Cell 4: 7 cols, tinted network compatibility tile */}
              <motion.div
                {...reveal}
                className="flex flex-col justify-between rounded-2xl border border-zinc-950/[0.08] bg-zinc-100/85 p-6 sm:p-7 lg:col-span-7 dark:border-white/[0.08] dark:bg-zinc-900/75"
              >
                <div>
                  <h3 className="text-lg font-semibold tracking-[-0.02em] text-zinc-900 dark:text-zinc-100">
                    Works over USB tether, Wi-Fi, and desktop VPNs
                  </h3>
                  <p className="mt-2 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
                    Built and tested for wired iPhone Personal Hotspot (<code className="font-mono text-xs">172.20.10.x</code>), Bonjour <code className="font-mono text-xs">.local</code> hostnames, and VPN LAN sharing without opening your PC to the public internet.
                  </p>
                </div>

                <div className="mt-6 grid grid-cols-1 gap-3 sm:grid-cols-3">
                  <div className="flex items-center gap-2.5 rounded-lg border border-zinc-950/[0.07] bg-white px-3.5 py-3 text-xs font-medium text-zinc-800 dark:border-white/[0.07] dark:bg-zinc-950 dark:text-zinc-200">
                    <Usb size={16} weight="regular" className="shrink-0 text-[#0071E3] dark:text-[#0A84FF]" aria-hidden="true" />
                    <span>USB Hotspot</span>
                  </div>
                  <div className="flex items-center gap-2.5 rounded-lg border border-zinc-950/[0.07] bg-white px-3.5 py-3 text-xs font-medium text-zinc-800 dark:border-white/[0.07] dark:bg-zinc-950 dark:text-zinc-200">
                    <WifiHigh size={16} weight="regular" className="shrink-0 text-[#0071E3] dark:text-[#0A84FF]" aria-hidden="true" />
                    <span>Local Wi-Fi</span>
                  </div>
                  <div className="flex items-center gap-2.5 rounded-lg border border-zinc-950/[0.07] bg-white px-3.5 py-3 text-xs font-medium text-zinc-800 dark:border-white/[0.07] dark:bg-zinc-950 dark:text-zinc-200">
                    <LockSimple size={16} weight="regular" className="shrink-0 text-[#0071E3] dark:text-[#0A84FF]" aria-hidden="true" />
                    <span>Token Auth</span>
                  </div>
                </div>
              </motion.div>
            </div>
          </div>
        </section>

        {/* 4. Interactive Setup Guide */}
        <div className="border-t border-zinc-950/[0.07] dark:border-white/[0.07]">
          <SetupGuide />
        </div>

        {/* 5. Minimal Open-Source Closing Band */}
        <section className="border-t border-zinc-950/[0.07] py-24 dark:border-white/[0.07]">
          <div className="mx-auto max-w-3xl px-4 text-center sm:px-6 lg:px-8">
            <h2 className="text-3xl font-semibold tracking-[-0.03em] text-zinc-950 sm:text-4xl dark:text-zinc-50">
              Free, open source, and yours to inspect.
            </h2>
            <p className="mx-auto mt-3 max-w-[46ch] text-base leading-relaxed text-zinc-600 dark:text-zinc-400">
              Read every line of the C# source, run the 22 parser tests yourself, or download the prebuilt Windows zip.
            </p>
            <div className="mt-8 flex flex-wrap items-center justify-center gap-3">
              <a
                href={RELEASE_ZIP_URL}
                className="inline-flex h-11 items-center gap-2 whitespace-nowrap rounded-full bg-[#0071E3] px-5 text-sm font-medium text-white transition-colors hover:bg-[#0077ED] active:scale-[0.98] dark:bg-[#0A84FF] dark:hover:bg-[#2997FF]"
              >
                <DownloadSimple size={17} weight="bold" aria-hidden="true" />
                <span>Download for Windows</span>
              </a>

              <a
                href={REPO_URL}
                target="_blank"
                rel="noreferrer"
                className="inline-flex h-11 items-center gap-2 whitespace-nowrap rounded-full border border-zinc-950/12 bg-white px-5 text-sm font-medium text-zinc-900 transition-colors hover:bg-zinc-100 active:scale-[0.98] dark:border-white/12 dark:bg-zinc-900 dark:text-zinc-100 dark:hover:bg-zinc-800"
              >
                <GithubLogo size={17} weight="regular" aria-hidden="true" />
                <span>View on GitHub</span>
                <ArrowUpRight size={14} weight="bold" aria-hidden="true" />
              </a>
            </div>
          </div>
        </section>
      </main>

      <footer className="border-t border-zinc-950/[0.07] py-8 dark:border-white/[0.07]">
        <div className="mx-auto flex max-w-6xl flex-col items-center justify-between gap-4 px-4 text-xs text-zinc-500 sm:flex-row sm:px-6 lg:px-8 dark:text-zinc-400">
          <p>OTP Bridge · MIT License</p>
          <div className="flex items-center gap-5">
            <a
              href={REPO_URL}
              target="_blank"
              rel="noreferrer"
              className="transition-colors hover:text-zinc-950 dark:hover:text-zinc-100"
            >
              GitHub
            </a>
            <a
              href="https://github.com/mahdiElmi"
              target="_blank"
              rel="noreferrer"
              className="transition-colors hover:text-zinc-950 dark:hover:text-zinc-100"
            >
              Mahdi Elmi
            </a>
          </div>
        </div>
      </footer>
    </div>
  );
}
