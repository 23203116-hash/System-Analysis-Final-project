import React from 'react'
import Card from '../components/Card'
import Table from '../components/Table'
import Button from '../components/Button'
import { apiGet } from '../lib/api'

export default function Suppliers(){
  const columns = [
    { key: 'name', title: 'Supplier' },
    { key: 'contact', title: 'Contact' },
    { key: 'lead', title: 'Lead Time' },
    { key: 'status', title: 'Status' },
  ]

  const [loading, setLoading] = React.useState(true)
  const [error, setError] = React.useState('')
  const [suppliers, setSuppliers] = React.useState([])

  React.useEffect(() => {
    let mounted = true
    setLoading(true)
    setError('')
    apiGet('/api/suppliers')
      .then((items) => {
        if (!mounted) return
        setSuppliers(items || [])
      })
      .catch((e) => {
        if (!mounted) return
        setError(e.message || 'Failed to load suppliers')
      })
      .finally(() => {
        if (!mounted) return
        setLoading(false)
      })

    return () => {
      mounted = false
    }
  }, [])

  const rows = suppliers.map((s) => ({
    name: s.name,
    contact: s.contact,
    lead: s.leadTime,
    status: s.status,
  }))

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <Card className="lg:col-span-2">
          <div className="flex items-center justify-between gap-3 mb-4">
            <div>
              <div className="text-sm font-medium">Suppliers</div>
              <div className="text-xs text-zinc-500 mt-0.5">Contacts and lead times</div>
            </div>
            <Button type="button">Add Supplier</Button>
          </div>
          <Table columns={columns} rows={rows} />
          {error ? <div className="text-sm text-zinc-600 mt-3">{error}</div> : null}
          {loading ? <div className="text-sm text-zinc-500 mt-3">Loading…</div> : null}
        </Card>

        <Card>
          <div className="text-sm font-medium">Quick contact</div>
          <p className="text-sm text-zinc-600 mt-2">Send a restock note with minimal clicks.</p>

          <div className="mt-5 space-y-3">
            <input
              className="h-11 w-full rounded-xl bg-white/70 glass ring-1 ring-black/10 px-4 text-sm placeholder:text-zinc-400 focus-ring"
              placeholder="Supplier email"
              type="email"
            />
            <textarea
              className="w-full min-h-[110px] rounded-xl bg-white/70 glass ring-1 ring-black/10 px-4 py-3 text-sm placeholder:text-zinc-400 focus-ring"
              placeholder="Message"
            />
            <Button type="button" className="w-full">Send</Button>
          </div>
        </Card>
      </div>
    </div>
  )
}
