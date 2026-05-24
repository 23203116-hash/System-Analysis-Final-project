import React from 'react'
import Card from '../components/Card'
import KpiCard from '../components/KpiCard'
import { apiGet } from '../lib/api'
import {Chart as ChartJS, CategoryScale, LinearScale, PointElement, LineElement, Tooltip, Legend} from 'chart.js'
import { Line } from 'react-chartjs-2'

ChartJS.register(CategoryScale, LinearScale, PointElement, LineElement, Tooltip, Legend)

export default function Dashboard(){
  const ink = 'rgb(var(--ink))'
  const inkSoft = 'rgb(var(--ink) / 0.08)'

  const [loading, setLoading] = React.useState(true)
  const [error, setError] = React.useState('')
  const [summary, setSummary] = React.useState(null)

  React.useEffect(() => {
    let mounted = true
    setLoading(true)
    setError('')
    apiGet('/api/dashboard/summary')
      .then((data) => {
        if (!mounted) return
        setSummary(data)
      })
      .catch((e) => {
        if (!mounted) return
        setError(e.message || 'Failed to load dashboard')
      })
      .finally(() => {
        if (!mounted) return
        setLoading(false)
      })

    return () => {
      mounted = false
    }
  }, [])

  const data = {
    labels: summary?.salesLabels || ['Mon','Tue','Wed','Thu','Fri','Sat','Sun'],
    datasets:[{label:'Sales',data: summary?.salesSeries || [0,0,0,0,0,0,0],borderColor:ink,backgroundColor:inkSoft,tension:0.35,pointRadius:0,borderWidth:2,fill:true}]
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-semibold">Dashboard</h1>
          <p className="text-sm text-gray-500">Overview of inventory and sales</p>
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <KpiCard label="Total Products" value={loading ? '—' : (summary?.totalProducts ?? 0)} hint="Active catalog items" />
        <KpiCard label="Stock Value" value={loading ? '—' : `Tk ${Number(summary?.stockValue ?? 0).toFixed(2)}`} hint="Estimated retail value" />
        <KpiCard label="Low Stock Alerts" value={loading ? '—' : (summary?.lowStockCount ?? 0)} hint="Needs restock" tone="danger" />
      </div>

      {error ? (
        <Card>
          <div className="text-sm font-medium">Dashboard unavailable</div>
          <div className="text-sm text-zinc-600 mt-1">{error}</div>
          <div className="text-xs text-zinc-500 mt-3">Make sure the ASP.NET backend is running (default: http://localhost:5133).</div>
        </Card>
      ) : null}

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <Card className="h-80">
          <div className="flex items-center justify-between">
            <h3 className="text-sm text-zinc-600">Sales (last 7 days)</h3>
            <span className="text-xs text-zinc-500">Updated just now</span>
          </div>
          <div className="mt-4 h-56">
            <Line
              data={data}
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
          <h3 className="text-sm text-zinc-600">Recent Activity</h3>
          <div className="mt-4 space-y-3">
            {(summary?.recentSales || []).map((s) => (
              <div key={s.invoiceNumber} className="flex items-center justify-between rounded-2xl bg-white/40 glass ring-1 ring-black/5 px-4 py-3">
                <div className="min-w-0">
                  <div className="text-sm font-medium truncate">Sale created • {s.invoiceNumber}</div>
                  <div className="text-xs text-zinc-500 mt-0.5 truncate">{s.customerName} • {s.paymentMethod}</div>
                </div>
                <div className="text-sm font-semibold">Tk {Number(s.grandTotal).toFixed(2)}</div>
              </div>
            ))}

            {(summary?.lowStockItems || []).map((i) => (
              <div key={i.productId} className="flex items-center justify-between rounded-2xl bg-white/40 glass ring-1 ring-black/5 px-4 py-3">
                <div className="min-w-0">
                  <div className="text-sm font-medium truncate">Low stock • {i.productName}</div>
                  <div className="text-xs text-zinc-500 mt-0.5">Threshold {i.threshold}</div>
                </div>
                <div className="text-sm font-semibold text-rose-600">{i.stockQuantity} left</div>
              </div>
            ))}

            {!loading && (summary?.recentSales?.length ?? 0) === 0 && (summary?.lowStockItems?.length ?? 0) === 0 ? (
              <div className="text-sm text-zinc-600">No activity yet.</div>
            ) : null}
          </div>
        </Card>
      </div>
    </div>
  )
}
