"use client";

import { useMemo, useState } from "react";
import { CheckCircle, Prohibit } from "@phosphor-icons/react";
import { SANDBOX_PRESETS } from "../lib/constants";
import { extractOtp } from "../lib/otpParser";

export function ParserSandbox() {
  const [input, setInput] = useState(SANDBOX_PRESETS[1].text);
  const [sender, setSender] = useState(SANDBOX_PRESETS[1].sender);
  const [activeId, setActiveId] = useState(SANDBOX_PRESETS[1].id);

  const result = useMemo(() => extractOtp(input, sender), [input, sender]);
  const isRtl = /[\u0600-\u06FF]/.test(input);

  return (
    <div className="flex h-full flex-col justify-between gap-4">
      <div>
        <h3 className="text-lg font-semibold tracking-[-0.02em] text-zinc-900 dark:text-zinc-100">
          Multi-language OTP parser
        </h3>
        <p className="mt-1.5 text-sm leading-relaxed text-zinc-600 dark:text-zinc-400">
          Normalizes Persian and Arabic digits, prioritizes WebOTP tags, and filters out phone numbers, card masks, and bank balance alerts.
        </p>

        <div className="mt-4 flex flex-wrap gap-1.5">
          {SANDBOX_PRESETS.map((preset) => (
            <button
              key={preset.id}
              type="button"
              onClick={() => {
                setInput(preset.text);
                setSender(preset.sender);
                setActiveId(preset.id);
              }}
              className={`cursor-pointer rounded-full px-3 py-1 text-xs font-medium transition-colors active:scale-[0.97] ${
                activeId === preset.id
                  ? "bg-[#0071E3] text-white dark:bg-[#0A84FF]"
                  : "bg-white text-zinc-700 hover:text-zinc-950 dark:bg-zinc-800 dark:text-zinc-300 dark:hover:text-white"
              }`}
            >
              {preset.label}
            </button>
          ))}
        </div>

        <label htmlFor="sms-sandbox" className="sr-only">
          Test SMS message text
        </label>
        <textarea
          id="sms-sandbox"
          rows={3}
          dir={isRtl ? "rtl" : "ltr"}
          value={input}
          onChange={(e) => {
            setInput(e.target.value);
            setActiveId("");
          }}
          placeholder="Paste any English or Persian SMS to test extraction..."
          className="mt-3 w-full resize-none rounded-lg border border-zinc-950/12 bg-white px-3.5 py-2.5 font-mono text-xs leading-relaxed text-zinc-900 placeholder:text-zinc-500 focus:border-[#0071E3] focus:outline-none focus:ring-2 focus:ring-[#0071E3]/20 dark:border-white/12 dark:bg-zinc-950 dark:text-zinc-100 dark:placeholder:text-zinc-500 dark:focus:border-[#0A84FF] dark:focus:ring-[#0A84FF]/25"
        />
      </div>

      <div className="flex items-center justify-between rounded-lg border border-zinc-950/[0.08] bg-white px-3.5 py-2.5 dark:border-white/[0.08] dark:bg-zinc-950">
        {result ? (
          <>
            <div className="flex items-center gap-2 text-xs font-medium text-emerald-700 dark:text-emerald-400">
              <CheckCircle size={16} weight="fill" aria-hidden="true" />
              <span>Extracted code</span>
            </div>
            <span className="font-mono text-base font-semibold tracking-wider tabular-nums text-zinc-900 dark:text-zinc-100">
              {result.displayCode}
            </span>
          </>
        ) : (
          <div className="flex items-center gap-2 text-xs font-medium text-zinc-600 dark:text-zinc-400">
            <Prohibit size={16} weight="regular" aria-hidden="true" />
            <span>Ignored: no verification code detected</span>
          </div>
        )}
      </div>
    </div>
  );
}
