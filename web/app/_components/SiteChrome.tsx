import Link from "next/link";
import { ApiStatusBadge } from "./ApiStatusBadge";

const NAV_LINKS = [
  { href: "/", label: "Home" },
  { href: "/translate", label: "Translate" },
  { href: "/dashboard", label: "Dashboard" },
  { href: "/judging", label: "Judging" },
  { href: "/help", label: "Help" },
] as const;

export function SiteNav() {
  return (
    <header className="sticky top-0 z-10 border-b border-zinc-200 bg-white/80 backdrop-blur dark:border-zinc-800 dark:bg-black/70">
      <div className="mx-auto flex max-w-6xl items-center justify-between px-6 py-3">
        <Link href="/" className="flex items-center gap-3">
          <div className="h-8 w-8 rounded-lg bg-gradient-to-br from-blue-500 to-purple-600" />
          <span className="text-base font-semibold tracking-tight">
            Cloud Translator
          </span>
        </Link>
        <nav className="flex items-center gap-1 text-sm">
          {NAV_LINKS.map((link) => (
            <Link
              key={link.href}
              href={link.href}
              className="rounded-md px-3 py-1.5 text-zinc-600 transition-colors hover:bg-zinc-100 hover:text-zinc-900 dark:text-zinc-300 dark:hover:bg-zinc-900 dark:hover:text-zinc-50"
            >
              {link.label}
            </Link>
          ))}
          <span className="ml-2 hidden sm:inline-flex">
            <ApiStatusBadge />
          </span>
        </nav>
      </div>
    </header>
  );
}

export function SiteFooter() {
  return (
    <footer className="border-t border-zinc-200 px-6 py-6 text-center text-xs text-zinc-500 dark:border-zinc-800">
      Cloud Translator · skeleton build · MIT licensed
    </footer>
  );
}
