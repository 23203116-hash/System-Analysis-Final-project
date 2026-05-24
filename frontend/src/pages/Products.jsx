import React from 'react'
import Table from '../components/Table'
import Card from '../components/Card'
import Button from '../components/Button'
import { apiGet } from '../lib/api'

const columns = [{key:'name',title:'Name'},{key:'stock',title:'Stock'},{key:'price',title:'Price'}]

export default function Products(){
  const [query, setQuery] = React.useState('')
  const [loading, setLoading] = React.useState(true)
  const [error, setError] = React.useState('')
  const [rows, setRows] = React.useState([])

  React.useEffect(() => {
    let mounted = true
    setLoading(true)
    setError('')

    const url = query.trim() ? `/api/products?search=${encodeURIComponent(query.trim())}` : '/api/products'
    apiGet(url)
      .then((items) => {
        if (!mounted) return
        setRows(
          (items || []).map((p) => ({
            name: p.name,
            stock: p.stockQuantity,
            price: `Tk ${Number(p.unitPrice).toFixed(2)}`,
          }))
        )
      })
      .catch((e) => {
        if (!mounted) return
        setError(e.message || 'Failed to load products')
      })
      .finally(() => {
        if (!mounted) return
        setLoading(false)
      })

    return () => {
      mounted = false
    }
  }, [query])

  return (
    <div className="space-y-6">
      <Card>
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 mb-4">
          <input
            placeholder="Search products"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            className="h-10 w-full sm:w-80 rounded-xl bg-white/70 glass ring-1 ring-black/10 px-4 text-sm placeholder:text-zinc-400 focus-ring"
          />
          <Button type="button">Add Product</Button>
        </div>

        {error ? <div className="text-sm text-zinc-600 mb-3">{error}</div> : null}
        {loading ? <div className="text-sm text-zinc-500 mb-3">Loading…</div> : null}
        <Table columns={columns} rows={rows} />
      </Card>
    </div>
  )
}
