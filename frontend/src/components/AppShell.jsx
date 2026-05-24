import React from 'react'
import { Outlet, useLocation, useNavigate } from 'react-router-dom'
import Sidebar from './Sidebar'
import TopBar from './TopBar'
import { signOut } from '../lib/auth'

const routeMeta = {
  '/dashboard': { title: 'Dashboard', subtitle: 'Overview of inventory and sales' },
  '/products': { title: 'Product Management', subtitle: 'Catalog, pricing, and availability' },
  '/stock': { title: 'Stock Tracking', subtitle: 'Levels, locations, and low-stock alerts' },
  '/sales': { title: 'Sales Monitoring', subtitle: 'Trends, invoices, and performance' },
  '/suppliers': { title: 'Supplier Management', subtitle: 'Contacts and restock pipeline' },
  '/notifications': { title: 'Notifications', subtitle: 'Alerts and important events' },
}

function getMeta(pathname) {
  return routeMeta[pathname] || { title: 'Grocery Inventory', subtitle: '' }
}

export default function AppShell() {
  const [open, setOpen] = React.useState(false)
  const location = useLocation()
  const navigate = useNavigate()
  const meta = getMeta(location.pathname)

  return (
    <div className="min-h-screen bg-gradient-to-b from-white via-zinc-50 to-zinc-100">
      <div className="flex">
        <Sidebar
          open={open}
          onClose={() => setOpen(false)}
          onLogout={() => {
            signOut()
            navigate('/login', { replace: true })
          }}
        />

        <div className="flex-1 min-w-0">
          <TopBar
            title={meta.title}
            subtitle={meta.subtitle}
            onMenu={() => setOpen(true)}
          />

          <main className="px-6 py-6">
            <Outlet />
          </main>
        </div>
      </div>
    </div>
  )
}
