import { ChatCircleDots, DownloadSimple, GithubLogo, Moon, Sun } from "@phosphor-icons/react";
import { RELEASE_ZIP_URL, REPO_URL } from "../lib/constants";

interface NavbarProps {
  dark: boolean;
  onToggleTheme: () => void;
}

export function Navbar({ dark, onToggleTheme }: NavbarProps) {
  return (
    <header className="frosted-nav sticky top-0 z-40 h-16 border-b border-zinc-950/[0.07] dark:border-white/[0.08]">
      <div className="mx-auto flex h-full max-w-6xl items-center justify-between px-4 sm:px-6 lg:px-8">
        <a
          href="#"
          className="flex shrink-0 items-center gap-2.5 text-[15px] font-semibold tracking-[-0.02em] text-zinc-900 dark:text-zinc-100"
        >
          <span className="flex h-7 w-7 items-center justify-center rounded-lg bg-[#0071E3] text-white dark:bg-[#0A84FF]">
            <ChatCircleDots size={16} weight="fill" aria-hidden="true" />
          </span>
          <span>OTP Bridge</span>
        </a>

        <nav className="hidden items-center gap-7 text-sm text-zinc-600 md:flex dark:text-zinc-400">
          <a
            href="#how-it-works"
            className="transition-colors hover:text-zinc-950 dark:hover:text-zinc-100"
          >
            How it works
          </a>
          <a
            href="#details"
            className="transition-colors hover:text-zinc-950 dark:hover:text-zinc-100"
          >
            Details
          </a>
          <a
            href="#setup"
            className="transition-colors hover:text-zinc-950 dark:hover:text-zinc-100"
          >
            Setup guide
          </a>
        </nav>

        <div className="flex shrink-0 items-center gap-2">
          <button
            type="button"
            onClick={onToggleTheme}
            aria-label={dark ? "Switch to light mode" : "Switch to dark mode"}
            className="flex h-9 w-9 cursor-pointer items-center justify-center rounded-full border border-zinc-950/10 text-zinc-700 transition-colors hover:bg-zinc-950/[0.04] active:scale-[0.97] dark:border-white/10 dark:text-zinc-300 dark:hover:bg-white/[0.06]"
          >
            {dark ? (
              <Sun size={16} weight="regular" aria-hidden="true" />
            ) : (
              <Moon size={16} weight="regular" aria-hidden="true" />
            )}
          </button>

          <a
            href={REPO_URL}
            target="_blank"
            rel="noreferrer"
            aria-label="View source on GitHub"
            className="flex h-9 w-9 items-center justify-center rounded-full border border-zinc-950/10 text-zinc-700 transition-colors hover:bg-zinc-950/[0.04] active:scale-[0.97] dark:border-white/10 dark:text-zinc-300 dark:hover:bg-white/[0.06]"
          >
            <GithubLogo size={17} weight="regular" aria-hidden="true" />
          </a>

          <a
            href={RELEASE_ZIP_URL}
            className="inline-flex h-9 items-center gap-1.5 whitespace-nowrap rounded-full bg-[#0071E3] px-3.5 text-sm font-medium text-white transition-colors hover:bg-[#0077ED] active:scale-[0.98] sm:px-4 dark:bg-[#0A84FF] dark:hover:bg-[#2997FF]"
          >
            <DownloadSimple size={15} weight="bold" aria-hidden="true" />
            <span className="hidden sm:inline">Download for Windows</span>
            <span className="sm:hidden">Download</span>
          </a>
        </div>
      </div>
    </header>
  );
}
