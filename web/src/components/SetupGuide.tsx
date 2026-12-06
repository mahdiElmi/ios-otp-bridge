"use client";

import { useState } from "react";
import { motion, useReducedMotion } from "motion/react";
import {
  Check,
  Copy,
  DeviceMobile,
  Laptop,
  ShieldCheck,
  WifiHigh,
} from "@phosphor-icons/react";
import { RELEASE_ZIP_URL } from "../lib/constants";

type IosVersion = "ios26" | "ios18";

function CopyChip({ value, label }: { value: string; label?: string }) {
  const [copied, setCopied] = useState(false);

  const onCopy = () => {
    navigator.clipboard?.writeText(value).catch(() => {});
    setCopied(true);
    window.setTimeout(() => setCopied(false), 1200);
  };

  return (
    <button
      type="button"
      onClick={onCopy}
      className="group inline-flex max-w-full cursor-pointer items-center gap-2 rounded-lg border border-zinc-950/10 bg-zinc-100 px-3 py-1.5 font-mono text-xs text-zinc-800 transition-colors hover:border-zinc-950/20 hover:bg-zinc-200/70 active:scale-[0.98] dark:border-white/10 dark:bg-zinc-900 dark:text-zinc-200 dark:hover:border-white/20 dark:hover:bg-zinc-800"
      title={`Copy ${label ?? value}`}
    >
      <span className="truncate">{value}</span>
      <span className="shrink-0 text-zinc-500 transition-colors group-hover:text-zinc-900 dark:text-zinc-400 dark:group-hover:text-white">
        {copied ? (
          <Check size={13} weight="bold" aria-hidden="true" />
        ) : (
          <Copy size={13} weight="regular" aria-hidden="true" />
        )}
      </span>
    </button>
  );
}

export function SetupGuide() {
  const [iosVersion, setIosVersion] = useState<IosVersion>("ios26");
  const reduceMotion = useReducedMotion();

  return (
    <section id="setup" className="scroll-mt-20 py-24 sm:py-28">
      <div className="mx-auto max-w-6xl px-4 sm:px-6 lg:px-8">
        <div className="max-w-2xl">
          <h2 className="text-3xl font-semibold tracking-[-0.03em] text-zinc-900 sm:text-4xl dark:text-zinc-100">
            Up and running in three minutes.
          </h2>
          <p className="mt-3 text-base leading-relaxed text-zinc-600 dark:text-zinc-400">
            No App Store install, no jailbreak, and no cloud account. Run the Windows tray app once, then pair a single Apple Shortcuts automation.
          </p>
        </div>

        <div className="mt-12 grid grid-cols-1 gap-8 lg:grid-cols-12">
          {/* Left column: Windows setup (3 compact blocks) */}
          <div className="flex flex-col gap-6 lg:col-span-5">
            <div className="rounded-2xl border border-zinc-950/[0.08] bg-white p-6 dark:border-white/[0.08] dark:bg-[#121216]">
              <div className="flex items-center gap-3">
                <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-[#0071E3]/10 text-[#0071E3] dark:bg-[#0A84FF]/15 dark:text-[#0A84FF]">
                  <Laptop size={18} weight="regular" aria-hidden="true" />
                </span>
                <h3 className="text-base font-semibold tracking-[-0.015em] text-zinc-900 dark:text-zinc-100">
                  Run on Windows
                </h3>
              </div>
              <p className="mt-3 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
                Unzip the release package and double-click <code className="font-mono text-xs text-zinc-800 dark:text-zinc-200">OtpBridge.exe</code>. On first launch it generates a random 32-character secret token in <code className="font-mono text-xs text-zinc-800 dark:text-zinc-200">config.json</code>.
              </p>
              <div className="mt-4 flex flex-wrap items-center gap-3">
                <a
                  href={RELEASE_ZIP_URL}
                  className="inline-flex h-9 items-center rounded-full bg-[#0071E3] px-4 text-xs font-medium text-white transition-colors hover:bg-[#0077ED] active:scale-[0.98] dark:bg-[#0A84FF] dark:hover:bg-[#2997FF]"
                >
                  Download for Windows
                </a>
                <span className="text-xs text-zinc-500 dark:text-zinc-400">
                  Or build from source with <code className="font-mono">.\build.ps1</code>
                </span>
              </div>
            </div>

            <div className="rounded-2xl border border-zinc-950/[0.08] bg-white p-6 dark:border-white/[0.08] dark:bg-[#121216]">
              <div className="flex items-center gap-3">
                <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-[#0071E3]/10 text-[#0071E3] dark:bg-[#0A84FF]/15 dark:text-[#0A84FF]">
                  <ShieldCheck size={18} weight="regular" aria-hidden="true" />
                </span>
                <h3 className="text-base font-semibold tracking-[-0.015em] text-zinc-900 dark:text-zinc-100">
                  Allow local traffic
                </h3>
              </div>
              <p className="mt-3 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
                Windows treats USB hotspots as Public networks by default. Right-click the green tray icon and select <strong className="font-medium text-zinc-900 dark:text-zinc-100">Allow Windows Firewall (Admin)</strong> to open TCP port 47821 only for your local subnet and USB tether.
              </p>
              <div className="mt-4">
                <CopyChip value=".\allow-firewall.ps1" label="firewall command" />
              </div>
            </div>

            <div className="rounded-2xl border border-zinc-950/[0.08] bg-white p-6 dark:border-white/[0.08] dark:bg-[#121216]">
              <div className="flex items-center gap-3">
                <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-[#0071E3]/10 text-[#0071E3] dark:bg-[#0A84FF]/15 dark:text-[#0A84FF]">
                  <WifiHigh size={18} weight="regular" aria-hidden="true" />
                </span>
                <h3 className="text-base font-semibold tracking-[-0.015em] text-zinc-900 dark:text-zinc-100">
                  Verify the link from Safari
                </h3>
              </div>
              <p className="mt-3 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
                Open your Bonjour address in iPhone Safari while tethered or on the same Wi-Fi. You should see <code className="font-mono text-xs text-zinc-800 dark:text-zinc-200">{`{"ok":true}`}</code>. If a mobile VPN intercepts <code className="font-mono text-xs">.local</code> DNS, use the direct IP from the tray menu instead.
              </p>
              <div className="mt-4">
                <CopyChip value="http://YOUR-PC.local:47821/ping" label="ping URL" />
              </div>
            </div>
          </div>

          {/* Right column: iPhone Shortcuts Automation guide with iOS 26 / iOS 17-18 tabs */}
          <div className="rounded-2xl border border-zinc-950/[0.08] bg-white p-6 sm:p-8 lg:col-span-7 dark:border-white/[0.08] dark:bg-[#121216]">
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
              <div className="flex items-center gap-3">
                <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-[#0071E3]/10 text-[#0071E3] dark:bg-[#0A84FF]/15 dark:text-[#0A84FF]">
                  <DeviceMobile size={18} weight="regular" aria-hidden="true" />
                </span>
                <h3 className="text-base font-semibold tracking-[-0.015em] text-zinc-900 dark:text-zinc-100">
                  Configure the iPhone Shortcut
                </h3>
              </div>

              {/* Segmented iOS version switcher */}
              <div
                role="tablist"
                aria-label="iOS version instructions"
                className="inline-flex self-start rounded-full border border-zinc-950/10 bg-zinc-100 p-1 dark:border-white/10 dark:bg-zinc-900"
              >
                {(
                  [
                    { id: "ios26", label: "iOS 26" },
                    { id: "ios18", label: "iOS 17-18" },
                  ] as const
                ).map((tab) => {
                  const selected = iosVersion === tab.id;
                  return (
                    <button
                      key={tab.id}
                      type="button"
                      role="tab"
                      aria-selected={selected}
                      onClick={() => setIosVersion(tab.id)}
                      className={`relative cursor-pointer rounded-full px-3.5 py-1 text-xs font-medium transition-colors ${
                        selected
                          ? "text-white"
                          : "text-zinc-600 hover:text-zinc-950 dark:text-zinc-400 dark:hover:text-zinc-100"
                      }`}
                    >
                      {selected && (
                        <motion.span
                          layoutId="ios-version-tab"
                          transition={
                            reduceMotion
                              ? { duration: 0 }
                              : { type: "spring", bounce: 0, duration: 0.35 }
                          }
                          className="absolute inset-0 rounded-full bg-[#0071E3] dark:bg-[#0A84FF]"
                        />
                      )}
                      <span className="relative z-10">{tab.label}</span>
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Trigger configuration */}
            <div className="mt-6 space-y-6 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
              <div>
                <h4 className="font-medium text-zinc-900 dark:text-zinc-100">
                  Create the Message trigger
                </h4>
                {iosVersion === "ios26" ? (
                  <ol className="mt-2.5 list-decimal space-y-2 pl-5">
                    <li>
                      Open <strong className="font-medium text-zinc-900 dark:text-zinc-100">Shortcuts</strong>, switch to the <strong className="font-medium text-zinc-900 dark:text-zinc-100">Automation</strong> tab, tap <code className="font-mono text-xs">+</code>, and choose <strong className="font-medium text-zinc-900 dark:text-zinc-100">Message</strong>.
                    </li>
                    <li>
                      Tap the blue <strong className="font-medium text-zinc-900 dark:text-zinc-100">Sender</strong> label on the first row and change it to <strong className="font-medium text-zinc-900 dark:text-zinc-100">Message</strong>, then tap <code className="font-mono text-xs">-</code> on the duplicate row so Sender is no longer required.
                    </li>
                    <li>
                      Type a single space (<code className="font-mono text-xs">" "</code>) into <strong className="font-medium text-zinc-900 dark:text-zinc-100">Message contains</strong> to catch both English and Persian texts.
                    </li>
                    <li>
                      Tap the blue <code className="font-mono text-xs">&gt;</code> circle next to <strong className="font-medium text-zinc-900 dark:text-zinc-100">where</strong> and make sure <strong className="font-medium text-zinc-900 dark:text-zinc-100">Automation</strong> is ON and <strong className="font-medium text-zinc-900 dark:text-zinc-100">Confirm Before Run</strong> is OFF.
                    </li>
                  </ol>
                ) : (
                  <ol className="mt-2.5 list-decimal space-y-2 pl-5">
                    <li>
                      Open <strong className="font-medium text-zinc-900 dark:text-zinc-100">Shortcuts</strong>, switch to the <strong className="font-medium text-zinc-900 dark:text-zinc-100">Automation</strong> tab, tap <code className="font-mono text-xs">+</code>, and choose <strong className="font-medium text-zinc-900 dark:text-zinc-100">Message</strong>.
                    </li>
                    <li>
                      Leave <strong className="font-medium text-zinc-900 dark:text-zinc-100">Sender</strong> blank and type a single space (<code className="font-mono text-xs">" "</code>) into <strong className="font-medium text-zinc-900 dark:text-zinc-100">Message Contains</strong>.
                    </li>
                    <li>
                      Select <strong className="font-medium text-zinc-900 dark:text-zinc-100">Run Immediately</strong>, turn <strong className="font-medium text-zinc-900 dark:text-zinc-100">Notify When Run</strong> OFF, then tap <strong className="font-medium text-zinc-900 dark:text-zinc-100">Next</strong> and <strong className="font-medium text-zinc-900 dark:text-zinc-100">New Blank Automation</strong>.
                    </li>
                  </ol>
                )}
              </div>

              <div className="border-t border-zinc-950/[0.07] pt-5 dark:border-white/[0.08]">
                <h4 className="font-medium text-zinc-900 dark:text-zinc-100">
                  Add the HTTP POST action
                </h4>
                <ol className="mt-2.5 list-decimal space-y-2 pl-5">
                  <li>
                    Optional for wired hotspot users: add <strong className="font-medium text-zinc-900 dark:text-zinc-100">Get Battery Status</strong> (switch to <strong className="font-medium text-zinc-900 dark:text-zinc-100">Is Connected to Charger</strong>) wrapped in an <strong className="font-medium text-zinc-900 dark:text-zinc-100">If</strong> block so the shortcut stays completely silent when unplugged.
                  </li>
                  <li>
                    Add <strong className="font-medium text-zinc-900 dark:text-zinc-100">Get Contents of URL</strong> inside the block and set <strong className="font-medium text-zinc-900 dark:text-zinc-100">Method</strong> to <code className="font-mono text-xs">POST</code>:
                    <div className="mt-2.5 flex flex-wrap gap-2">
                      <CopyChip value="http://YOUR-PC.local:47821/otp" label="endpoint URL" />
                      <CopyChip value="X-OTP-Token" label="header name" />
                    </div>
                  </li>
                  <li>
                    Paste your secret token (from tray menu, <strong className="font-medium text-zinc-900 dark:text-zinc-100">Copy Secret Token</strong>) as the value for the <code className="font-mono text-xs">X-OTP-Token</code> header.
                  </li>
                  <li>
                    Set <strong className="font-medium text-zinc-900 dark:text-zinc-100">Request Body</strong> to <strong className="font-medium text-zinc-900 dark:text-zinc-100">JSON</strong> and add two Text fields: <code className="font-mono text-xs">text</code> mapped to <strong className="font-medium text-zinc-900 dark:text-zinc-100">Shortcut Input (Content)</strong>, and optional <code className="font-mono text-xs">sender</code> mapped to <strong className="font-medium text-zinc-900 dark:text-zinc-100">Shortcut Input (Sender)</strong>.
                  </li>
                  <li>
                    Tap the info icon (<code className="font-mono text-xs">i</code>), confirm <strong className="font-medium text-zinc-900 dark:text-zinc-100">Allow Running When Locked</strong> is enabled, and tap <strong className="font-medium text-zinc-900 dark:text-zinc-100">Always Allow</strong> once on the first run.
                  </li>
                </ol>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
