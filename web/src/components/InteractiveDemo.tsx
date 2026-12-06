"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { AnimatePresence, motion, useReducedMotion } from "motion/react";
import {
  ArrowCounterClockwise,
  ChatCircleDots,
  Check,
  Copy,
  PaperPlaneTilt,
  X,
} from "@phosphor-icons/react";
import { DEMO_PRESETS, type SmsDemoPreset } from "../lib/constants";
import { extractOtp, type ParsedOtp } from "../lib/otpParser";

const TOTAL_TTL_MS = 18000;

export function InteractiveDemo() {
  const reduceMotion = useReducedMotion();
  const [selectedPreset, setSelectedPreset] = useState<SmsDemoPreset>(DEMO_PRESETS[0]);
  const [digits, setDigits] = useState<string[]>(["", "", "", "", "", ""]);
  const [activeOtp, setActiveOtp] = useState<ParsedOtp | null>(null);
  const [pillState, setPillState] = useState<"idle" | "pasting" | "pasted">("idle");
  const [copiedCode, setCopiedCode] = useState(false);
  const [verified, setVerified] = useState(false);
  const [hoveringPill, setHoveringPill] = useState(false);
  const [ttlProgress, setTtlProgress] = useState(1);

  const timersRef = useRef<number[]>([]);
  const clearAllTimers = useCallback(() => {
    for (const id of timersRef.current) {
      window.clearTimeout(id);
    }
    timersRef.current = [];
  }, []);

  const triggerSms = useCallback(
    (preset: SmsDemoPreset) => {
      clearAllTimers();
      setSelectedPreset(preset);
      setDigits(["", "", "", "", "", ""]);
      setVerified(false);
      setCopiedCode(false);
      setPillState("idle");
      setTtlProgress(1);
      const parsed = extractOtp(preset.text, preset.sender);
      setActiveOtp(parsed);
    },
    [clearAllTimers],
  );

  // Trigger the first live demo pill cleanly after mount
  useEffect(() => {
    const id = window.setTimeout(() => {
      triggerSms(DEMO_PRESETS[0]);
    }, 450);
    return () => {
      window.clearTimeout(id);
      clearAllTimers();
    };
  }, [triggerSms, clearAllTimers]);

  // Countdown bar for active pill (pauses on hover, uses scaleX for GPU compositing)
  useEffect(() => {
    if (!activeOtp || pillState !== "idle" || hoveringPill) return;
    const stepMs = 100;
    const interval = window.setInterval(() => {
      setTtlProgress((prev) => {
        const next = prev - stepMs / TOTAL_TTL_MS;
        if (next <= 0) {
          setActiveOtp(null);
          return 0;
        }
        return next;
      });
    }, stepMs);
    return () => window.clearInterval(interval);
  }, [activeOtp, pillState, hoveringPill]);

  const handlePaste = useCallback(() => {
    if (!activeOtp || pillState !== "idle") return;
    clearAllTimers();
    setPillState("pasting");
    setDigits(["", "", "", "", "", ""]);
    setVerified(false);

    const chars = activeOtp.code.slice(0, 6).split("");
    chars.forEach((ch, idx) => {
      const id = window.setTimeout(
        () => {
          setDigits((prev) => {
            const next = [...prev];
            next[idx] = ch;
            return next;
          });
        },
        reduceMotion ? 0 : idx * 42,
      );
      timersRef.current.push(id);
    });

    const finishDelay = reduceMotion ? 60 : chars.length * 42 + 80;
    const pastedId = window.setTimeout(() => {
      setPillState("pasted");
      setVerified(true);
    }, finishDelay);
    timersRef.current.push(pastedId);

    const hideId = window.setTimeout(() => {
      setActiveOtp(null);
      setPillState("idle");
    }, finishDelay + 620);
    timersRef.current.push(hideId);
  }, [activeOtp, pillState, clearAllTimers, reduceMotion]);

  // Let desktop visitors test the real Ctrl+Alt+V shortcut right inside the hero demo
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.ctrlKey && e.altKey && e.key.toLowerCase() === "v" && activeOtp) {
        e.preventDefault();
        handlePaste();
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [activeOtp, handlePaste]);

  const handleCopy = useCallback(() => {
    if (!activeOtp) return;
    navigator.clipboard?.writeText(activeOtp.code).catch(() => {});
    setCopiedCode(true);
    const id = window.setTimeout(() => setCopiedCode(false), 1100);
    timersRef.current.push(id);
  }, [activeOtp]);

  const handleReset = useCallback(() => {
    triggerSms(selectedPreset);
  }, [selectedPreset, triggerSms]);

  const springTransition = reduceMotion
    ? { duration: 0.15 }
    : { type: "spring" as const, bounce: 0, duration: 0.42 };

  return (
    <div className="relative flex flex-col rounded-2xl border border-zinc-950/[0.09] bg-zinc-100/80 p-5 sm:p-6 dark:border-white/[0.09] dark:bg-zinc-900/70">
      {/* Preset switcher bar */}
      <div className="flex flex-wrap items-center justify-between gap-2 pb-5">
        <div className="flex flex-wrap items-center gap-1.5" role="group" aria-label="Sample SMS messages">
          {DEMO_PRESETS.map((preset) => {
            const active = selectedPreset.id === preset.id;
            return (
              <button
                key={preset.id}
                type="button"
                onClick={() => triggerSms(preset)}
                className={`cursor-pointer rounded-full px-3 py-1 text-xs font-medium transition-colors active:scale-[0.97] ${
                  active
                    ? "bg-zinc-900 text-white dark:bg-zinc-100 dark:text-zinc-950"
                    : "bg-white/80 text-zinc-600 hover:text-zinc-950 dark:bg-zinc-800/80 dark:text-zinc-400 dark:hover:text-zinc-100"
                }`}
              >
                {preset.label}
              </button>
            );
          })}
        </div>

        <button
          type="button"
          onClick={handleReset}
          className="inline-flex cursor-pointer items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-medium text-[#0071E3] transition-colors hover:bg-[#0071E3]/10 active:scale-[0.97] dark:text-[#0A84FF] dark:hover:bg-[#0A84FF]/15"
        >
          {activeOtp ? (
            <>
              <ArrowCounterClockwise size={13} weight="bold" aria-hidden="true" />
              <span>Replay</span>
            </>
          ) : (
            <>
              <PaperPlaneTilt size={13} weight="bold" aria-hidden="true" />
              <span>Simulate SMS</span>
            </>
          )}
        </button>
      </div>

      {/* Realistic interactive verification input surface */}
      <div className="rounded-2xl border border-zinc-950/[0.08] bg-white p-5 sm:p-6 dark:border-white/[0.08] dark:bg-[#141418]">
        <div className="flex items-start justify-between gap-4">
          <div>
            <p className="text-sm font-medium text-zinc-900 dark:text-zinc-100">
              Enter 6-digit verification code
            </p>
            <p className="mt-0.5 text-xs text-zinc-500 dark:text-zinc-400">
              Click Paste on the floating bar below or press{" "}
              <kbd className="rounded border border-zinc-300 bg-zinc-100 px-1.5 py-0.5 font-mono text-[11px] text-zinc-700 dark:border-zinc-700 dark:bg-zinc-800 dark:text-zinc-200">
                Ctrl+Alt+V
              </kbd>
            </p>
          </div>

          {verified && (
            <motion.span
              initial={reduceMotion ? false : { opacity: 0, scale: 0.92 }}
              animate={{ opacity: 1, scale: 1 }}
              transition={springTransition}
              className="inline-flex shrink-0 items-center gap-1 rounded-full bg-emerald-500/12 px-2.5 py-1 text-xs font-medium text-emerald-700 dark:bg-emerald-400/15 dark:text-emerald-300"
            >
              <Check size={13} weight="bold" aria-hidden="true" />
              <span>Verified</span>
            </motion.span>
          )}
        </div>

        {/* 6 separate OTP digit cells */}
        <div className="mt-5 grid grid-cols-6 gap-2 sm:gap-2.5" aria-label="Verification code fields">
          {digits.map((digit, idx) => {
            const isNextActive =
              !verified &&
              digits.findIndex((d) => d === "") === idx;
            return (
              <div
                key={idx}
                className={`flex h-12 items-center justify-center rounded-lg border font-mono text-lg font-semibold tabular-nums transition-colors sm:h-14 sm:text-xl ${
                  verified
                    ? "border-emerald-500/50 bg-emerald-500/[0.06] text-emerald-700 dark:border-emerald-400/40 dark:text-emerald-300"
                    : digit
                      ? "border-[#0071E3]/60 bg-[#0071E3]/[0.04] text-zinc-900 dark:border-[#0A84FF]/60 dark:text-zinc-100"
                      : isNextActive
                        ? "border-[#0071E3] bg-white text-zinc-900 ring-2 ring-[#0071E3]/20 dark:border-[#0A84FF] dark:bg-zinc-950 dark:text-zinc-100 dark:ring-[#0A84FF]/25"
                        : "border-zinc-950/12 bg-zinc-50 text-zinc-400 dark:border-white/10 dark:bg-zinc-900/70"
                }`}
              >
                {digit || (isNextActive ? <span className="h-5 w-[1.5px] bg-[#0071E3] dark:bg-[#0A84FF]" /> : "")}
              </div>
            );
          })}
        </div>

        {/* Incoming SMS preview snippet */}
        <div
          dir={selectedPreset.rtl ? "rtl" : "ltr"}
          className="mt-4 rounded-lg border border-zinc-950/[0.06] bg-zinc-50 px-3.5 py-2.5 text-xs leading-relaxed text-zinc-600 dark:border-white/[0.06] dark:bg-zinc-900/60 dark:text-zinc-400"
        >
          <span className="whitespace-pre-line font-mono text-[11.5px]">{selectedPreset.text}</span>
        </div>
      </div>

      {/* Reserved dock area for the live floating OTP Bridge pill (prevents CLS) */}
      <div className="relative mt-5 flex min-h-[78px] items-center justify-center">
        <AnimatePresence mode="wait">
          {activeOtp ? (
            <motion.div
              key={`${selectedPreset.id}-${activeOtp.code}`}
              initial={reduceMotion ? { opacity: 0 } : { opacity: 0, y: 14, scale: 0.98 }}
              animate={{ opacity: 1, y: 0, scale: 1 }}
              exit={reduceMotion ? { opacity: 0 } : { opacity: 0, y: 10, scale: 0.98 }}
              transition={springTransition}
              onMouseEnter={() => setHoveringPill(true)}
              onMouseLeave={() => setHoveringPill(false)}
              className="frosted-pill relative w-full max-w-[356px] overflow-hidden rounded-[22px] border border-white/[0.16] text-white"
            >
              <div className="flex items-center justify-between gap-3 px-3 py-2.5">
                <button
                  type="button"
                  onClick={handlePaste}
                  className="flex min-w-0 flex-1 cursor-pointer items-center gap-3 text-left"
                >
                  <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-[11px] bg-gradient-to-b from-[#40D664] to-[#20A244] text-white shadow-sm">
                    <ChatCircleDots size={19} weight="fill" aria-hidden="true" />
                  </span>
                  <span className="min-w-0">
                    <span className="block truncate text-[11px] text-zinc-400">
                      From Messages · {activeOtp.sourceLabel}
                    </span>
                    <span className="block font-mono text-[19px] font-semibold leading-tight tracking-wide tabular-nums text-white">
                      {activeOtp.displayCode}
                    </span>
                  </span>
                </button>

                <div className="flex shrink-0 items-center gap-1.5">
                  <button
                    type="button"
                    onClick={handlePaste}
                    disabled={pillState !== "idle"}
                    className={`inline-flex h-8 cursor-pointer items-center gap-1 rounded-full px-3.5 text-xs font-semibold text-white transition-colors active:scale-[0.96] ${
                      pillState === "pasted"
                        ? "bg-[#30D158]"
                        : "bg-[#0A84FF] hover:bg-[#2997FF]"
                    }`}
                  >
                    {pillState === "pasted" ? (
                      <>
                        <Check size={13} weight="bold" aria-hidden="true" />
                        <span>Pasted</span>
                      </>
                    ) : (
                      <span>Paste</span>
                    )}
                  </button>

                  <button
                    type="button"
                    onClick={handleCopy}
                    aria-label="Copy code"
                    className="flex h-7 w-7 cursor-pointer items-center justify-center rounded-full bg-white/10 text-zinc-200 transition-colors hover:bg-white/20 active:scale-[0.95]"
                  >
                    {copiedCode ? (
                      <Check size={13} weight="bold" aria-hidden="true" />
                    ) : (
                      <Copy size={13} weight="regular" aria-hidden="true" />
                    )}
                  </button>

                  <button
                    type="button"
                    onClick={() => setActiveOtp(null)}
                    aria-label="Dismiss pill"
                    className="flex h-7 w-7 cursor-pointer items-center justify-center rounded-full text-zinc-400 transition-colors hover:bg-white/15 hover:text-white active:scale-[0.95]"
                  >
                    <X size={13} weight="bold" aria-hidden="true" />
                  </button>
                </div>
              </div>

              {/* GPU-composited shrinking TTL hairline */}
              <div className="h-[2.5px] w-full bg-white/[0.07]">
                <div
                  className={`h-full w-full origin-left transition-colors ${
                    pillState === "pasted" ? "bg-[#30D158]" : "bg-[#0A84FF]/80"
                  }`}
                  style={{ transform: `scaleX(${Math.max(0, Math.min(1, ttlProgress))})` }}
                />
              </div>
            </motion.div>
          ) : (
            <motion.button
              key="empty-trigger"
              type="button"
              initial={reduceMotion ? { opacity: 0 } : { opacity: 0, y: 6 }}
              animate={{ opacity: 1, y: 0 }}
              exit={{ opacity: 0 }}
              transition={springTransition}
              onClick={handleReset}
              className="inline-flex cursor-pointer items-center gap-2 rounded-full border border-zinc-950/12 bg-white px-4 py-2 text-xs font-medium text-zinc-700 transition-colors hover:border-zinc-950/25 hover:text-zinc-950 active:scale-[0.98] dark:border-white/12 dark:bg-zinc-900 dark:text-zinc-300 dark:hover:border-white/25 dark:hover:text-white"
            >
              <PaperPlaneTilt size={14} weight="regular" aria-hidden="true" />
              <span>Send another sample SMS</span>
            </motion.button>
          )}
        </AnimatePresence>
      </div>
    </div>
  );
}
