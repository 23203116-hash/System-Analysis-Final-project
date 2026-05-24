import React from 'react'
import Card from '../components/Card'
import Table from '../components/Table'
import KpiCard from '../components/KpiCard'
import { apiGet } from '../lib/api'

export default function Stock(){
  const columns = [{key:'name',title:'Product'},{key:'stock',title:'Stock'},{key:'category',title:'Category'}]
  const [loading, setLoading] = React.useState(true)
  const [error, setError] = React.useState('')
  const [products, setProducts] = React.useState([])

  React.useEffect(() => {
    let mounted = true
    setLoading(true)
    setError('')
    apiGet('/api/products?take=500')
      .then((items) => {
        if (!mounted) return
        setProducts(items || [])
      })
      .catch((e) => {
        if (!mounted) return
        setError(e.message || 'Failed to load stock')
      })
      .finally(() => {
        if (!mounted) return
        setLoading(false)
      })
    return () => { mounted = false }
  }, [])

  const rows = (products || []).map((p) => ({
    name: p.name,
    stock: p.stockQuantity,
    category: p.category,
  }))

  const lowStockThreshold = 10
  const lowStock = (products || []).filter((p) => Number(p.stockQuantity) <= lowStockThreshold)
  const totalInStock = (products || []).reduce((acc, p) => acc + Number(p.stockQuantity || 0), 0)

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <KpiCard label="Units in stock" value={loading ? '—' : totalInStock} hint="Across all products" />
        <KpiCard label="Low stock" value={loading ? '—' : lowStock.length} hint={`≤ ${lowStockThreshold} units`} tone="danger" />
        <KpiCard label="Products" value={loading ? '—' : products.length} hint="Tracked items" />
      </div>

      <Card>
        <div className="flex items-center justify-between gap-3 mb-4">
          <div>
            <div className="text-sm font-medium">Stock table</div>
            <div className="text-xs text-zinc-500 mt-0.5">Locations and current quantities</div>
          </div>
          <span className="text-xs text-zinc-500">Live view</span>
        </div>
        {error ? <div className="text-sm text-zinc-600 mb-3">{error}</div> : null}
        {loading ? <div className="text-sm text-zinc-500 mb-3">Loading…</div> : null}
        <Table columns={columns} rows={rows} />
      </Card>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <Card>
          <div className="text-sm font-medium">Low-stock alerts</div>
          <div className="mt-4 space-y-3">
            {lowStock.slice(0, 5).map((a) => (
              <div key={a.name} className="flex items-center justify-between rounded-2xl bg-white/40 glass ring-1 ring-black/5 px-4 py-3">
                <div>
                  <div className="text-sm font-medium">{a.name}</div>
                  <div className="text-xs text-zinc-500 mt-0.5">Threshold: {lowStockThreshold}</div>
                </div>
                <div className="text-sm font-semibold text-rose-600">{a.stockQuantity} left</div>
              </div>
            ))}

            {!loading && lowStock.length === 0 ? (
              <div className="text-sm text-zinc-600">No low-stock items.</div>
            ) : null}
          </div>
        </Card>

        <Card>
          <div className="text-sm font-medium">Restock suggestions</div>
          <p className="text-sm text-zinc-600 mt-2">Prioritize items with high weekly velocity.</p>
          <div className="mt-4 space-y-3">
            {lowStock.slice(0, 3).map((s) => (
              <div key={s.name} className="flex items-center justify-between rounded-2xl bg-white/40 glass ring-1 ring-black/5 px-4 py-3">
                <div>
                  <div className="text-sm font-medium">{s.name}</div>
                  <div className="text-xs text-zinc-500 mt-0.5">Supplier: —</div>
                </div>
                <div className="text-sm font-semibold">+{Math.max(0, lowStockThreshold * 2 - Number(s.stockQuantity || 0))}</div>
              </div>
            ))}

            {!loading && lowStock.length === 0 ? (
              <div className="text-sm text-zinc-600">No restock suggestions.</div>
            ) : null}
          </div>
        </Card>
      </div>
    </div>
  )
}
