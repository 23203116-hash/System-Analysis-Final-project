import React from 'react'
import { NavLink } from 'react-router-dom'
import clsx from 'clsx'
import { Bell, LayoutDashboard, LineChart, LogOut, Package, Truck, Warehouse } from 'lucide-react'
import Button from './Button'

const links = [
  { to: '/dashboard', label: 'Dashboard', icon: LayoutDashboard },
  { to: '/products', label: 'Products', icon: Package },
  { to: '/stock', label: 'Stock Tracking', icon: Warehouse },
  { to: '/sales', label: 'Sales Monitoring', icon: LineChart },
  { to: '/suppliers', label: 'Suppliers', icon: Truck },
  { to: '/notifications', label: 'Notifications', icon: Bell },
]

export default function Sidebar({ open = false, onClose, onLogout }) {
  return (
    <>
      {/* Mobile overlay */}
      <div
        className={clsx(
          'fixed inset-0 z-40 bg-black/20 backdrop-blur-[2px] transition-smooth md:hidden',
          open ? 'opacity-100 pointer-events-auto' : 'opacity-0 pointer-events-none'
        )}
        onClick={onClose}
      />

      <aside
        className={clsx(
          'fixed z-50 inset-y-0 left-0 w-[18rem] p-5 md:p-6 glass shadow-soft ring-1 ring-black/5',
          'transition-smooth md:static md:translate-x-0 md:min-h-screen',
          open ? 'translate-x-0' : '-translate-x-full md:translate-x-0'
        )}
      >
        <div className="flex items-start justify-between">
          <div>
            <div className="text-[22px] font-semibold tracking-tight">
              Grocery<span className="text-zinc-400">.</span>
            </div>
            <div className="text-xs text-zinc-500 mt-1">Inventory Management</div>
          </div>
          <button
            type="button"
            className="md:hidden rounded-lg px-2 py-1 text-zinc-500 hover:bg-black/5 transition-smooth"
            onClick={onClose}
            aria-label="Close sidebar"
          >
            ✕
          </button>
        </div>

        <nav className="mt-8 space-y-1">
          {links.map((l) => {
            const Icon = l.icon
            return (
              <NavLink
                key={l.to}
                to={l.to}
                onClick={onClose}
                className={({ isActive }) =>
                  clsx(
                    'flex items-center gap-3 px-3 py-2 rounded-xl text-sm transition-smooth',
                    isActive
                      ? 'bg-black/5 text-zinc-950 ring-1 ring-black/10'
                      : 'text-zinc-600 hover:bg-black/5 hover:text-zinc-900'
                  )
                }
              >
                <Icon size={18} className="opacity-80" />
                <span>{l.label}</span>
              </NavLink>
            )
          })}
        </nav>

        <div className="mt-10">
          <Button
            variant="secondary"
            className="w-full justify-between"
            onClick={onLogout}
            type="button"
          >
            <span>Logout</span>
            <LogOut size={16} className="opacity-70" />
          </Button>
          <div className="mt-4 text-[11px] text-zinc-500">Premium dashboard UI</div>
        </div>
      </aside>
    </>
  )
}
