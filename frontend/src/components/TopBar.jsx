import React from 'react'
import { Menu, Search } from 'lucide-react'

export default function TopBar({ title, subtitle, onMenu }) {
  return (
    <header className="sticky top-0 z-30 -mx-6 px-6 py-4 bg-zinc-50/70 backdrop-blur-xl border-b border-black/5">
      <div className="flex items-center justify-between gap-4">
        <div className="flex items-center gap-3 min-w-0">
          <button
            type="button"
            onClick={onMenu}
            className="md:hidden h-10 w-10 inline-flex items-center justify-center rounded-xl glass ring-1 ring-black/5 hover:bg-white/80 transition-smooth"
            aria-label="Open sidebar"
          >
            <Menu size={18} className="text-zinc-700" />
          </button>

          <div className="min-w-0">
            <div className="text-xl font-semibold tracking-tight truncate">{title}</div>
            {subtitle ? (
              <div className="text-xs text-zinc-500 mt-0.5 truncate">{subtitle}</div>
            ) : null}
          </div>
        </div>

        <div className="hidden sm:flex items-center gap-3">
          <div className="relative">
            <Search size={16} className="absolute left-3 top-1/2 -translate-y-1/2 text-zinc-500" />
            <input
              className="h-10 w-64 rounded-xl bg-white/70 glass ring-1 ring-black/5 pl-9 pr-3 text-sm placeholder:text-zinc-400 focus-ring"
              placeholder="Search products, suppliers…"
            />
          </div>
          <div className="h-10 px-3 rounded-xl glass ring-1 ring-black/5 text-sm text-zinc-700 flex items-center">
            Admin
          </div>
        </div>
      </div>
    </header>
  )
}
