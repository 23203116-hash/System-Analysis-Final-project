import React from 'react'
import Card from '../components/Card'
import Table from '../components/Table'
import { apiGet } from '../lib/api'
import { Chart as ChartJS, CategoryScale, LinearScale, BarElement, Tooltip, Legend } from 'chart.js'
import { Bar } from 'react-chartjs-2'

ChartJS.register(CategoryScale, LinearScale, BarElement, Tooltip, Legend)

export default function Sales(){
  const ink = 'rgb(var(--ink))'
  const inkSoft = 'rgb(var(--ink) / 0.12)'

  const [loading, setLoading] = React.useState(true)
  const [error, setError] = React.useState('')
  const [series, setSeries] = React.useState({ labels: ['Week 1', 'Week 2', 'Week 3', 'Week 4'], values: [0, 0, 0, 0] })
  const [invoices, setInvoices] = React.useState([])
  const [search, setSearch] = React.useState('')

  React.useEffect(() => {
    let mounted = true
    setLoading(true)
    setError('')

    Promise.all([
      apiGet('/api/sales/revenue-weeks?weeks=4'),
      apiGet('/api/sales/recent?take=20'),
    ])
      .then(([rev, recent]) => {
        if (!mounted) return
        setSeries({ labels: rev?.labels || [], values: rev?.values || [] })
        setInvoices(recent || [])
      })
      .catch((e) => {
        if (!mounted) return
        setError(e.message || 'Failed to load sales')
      })
      .finally(() => {
        if (!mounted) return
        setLoading(false)
      })

    return () => {
      mounted = false
    }
  }, [])

  const chartData = {
    labels: series.labels,
    datasets: [
      {
        label: 'Revenue',
        data: series.values,
        backgroundColor: inkSoft,
        borderColor: ink,
        borderWidth: 1,
        borderRadius: 10,
      },
    ],
  }

  const columns = [
    { key: 'invoice', title: 'Invoice' },
    { key: 'customer', title: 'Customer' },
    { key: 'method', title: 'Payment' },
    { key: 'total', title: 'Total' },
  ]
  const filtered = invoices.filter((s) => {
    const q = search.trim().toLowerCase()
    if (!q) return true
    return (
      String(s.invoiceNumber || '').toLowerCase().includes(q) ||
      String(s.customerName || '').toLowerCase().includes(q) ||
      String(s.paymentMethod || '').toLowerCase().includes(q)
    )
  })

  const rows = filtered.map((s) => ({
    invoice: s.invoiceNumber,
    customer: s.customerName,
    method: s.paymentMethod,
    total: `Tk ${Number(s.grandTotal).toFixed(2)}`,
  }))

  const todayTotal = invoices
    .filter((s) => new Date(s.saleDate).toDateString() === new Date().toDateString())
    .reduce((acc, s) => acc + Number(s.grandTotal || 0), 0)

  const weekTotal = (series.values || []).reduce((acc, v) => acc + Number(v || 0), 0)

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <Card className="h-80">
          <div className="flex items-center justify-between">
            <div>
              <div className="text-sm font-medium">Revenue</div>
              <div className="text-xs text-zinc-500 mt-0.5">Last 4 weeks</div>
            </div>
            <span className="text-xs text-zinc-500">Auto</span>
          </div>
          <div className="mt-4 h-56">
            <Bar
              data={chartData}
              options={{
                responsive: true,
                maintainAspectRatio: false,
                plugins: { legend: { display: false } },
                scales: {
                  x: { grid: { display: false }, ticks: { color: 'rgb(var(--muted))' } },
                  y: { grid: { color: 'rgb(0 0 0 / 0.04)' }, ticks: { color: 'rgb(var(--muted))' } },
                },
              }}
            />
          </div>
        </Card>

        <Card>
          <div className="text-sm font-medium">Summary</div>
          <div className="mt-4 space-y-3">
            <div className="flex items-center justify-between rounded-2xl bg-white/40 glass ring-1 ring-black/5 px-4 py-3">
              <span className="text-sm text-zinc-600">Today</span>
              <span className="text-sm font-semibold">{loading ? '—' : `Tk ${todayTotal.toFixed(2)}`}</span>
            </div>
            <div className="flex items-center justify-between rounded-2xl bg-white/40 glass ring-1 ring-black/5 px-4 py-3">
              <span className="text-sm text-zinc-600">This week</span>
              <span className="text-sm font-semibold">{loading ? '—' : `Tk ${weekTotal.toFixed(2)}`}</span>
            </div>
            <div className="flex items-center justify-between rounded-2xl bg-white/40 glass ring-1 ring-black/5 px-4 py-3">
              <span className="text-sm text-zinc-600">Refunds</span>
              <span className="text-sm font-semibold text-zinc-700">Tk 0</span>
            </div>
          </div>
        </Card>
      </div>

      <Card>
        <div className="flex items-center justify-between gap-3 mb-4">
          <div>
            <div className="text-sm font-medium">Recent invoices</div>
            <div className="text-xs text-zinc-500 mt-0.5">Latest sales activity</div>
          </div>
          <input
            className="h-10 w-full sm:w-72 rounded-xl bg-white/70 glass ring-1 ring-black/10 px-4 text-sm placeholder:text-zinc-400 focus-ring"
            placeholder="Search invoices"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>
        {error ? <div className="text-sm text-zinc-600 mb-3">{error}</div> : null}
        {loading ? <div className="text-sm text-zinc-500 mb-3">Loading…</div> : null}
        <Table columns={columns} rows={rows} />
      </Card>
    </div>
  )
}
