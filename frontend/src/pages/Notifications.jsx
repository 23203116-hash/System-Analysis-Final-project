import React from 'react'
import Card from '../components/Card'
import { apiGet } from '../lib/api'

function toneClass(tone) {
  if (tone === 'warning') return 'bg-amber-500/10 text-amber-800 ring-1 ring-amber-500/15'
  if (tone === 'success') return 'bg-emerald-500/10 text-emerald-800 ring-1 ring-emerald-500/15'
  return 'bg-sky-500/10 text-sky-800 ring-1 ring-sky-500/15'
}

export default function Notifications() {
  const [loading, setLoading] = React.useState(true)
  const [error, setError] = React.useState('')
  const [alerts, setAlerts] = React.useState([])

  React.useEffect(() => {
    let mounted = true
    setLoading(true)
    setError('')
    apiGet('/api/notifications')
      .then((items) => {
        if (!mounted) return
        setAlerts(items || [])
      })
      .catch((e) => {
        if (!mounted) return
        setError(e.message || 'Failed to load notifications')
      })
      .finally(() => {
        if (!mounted) return
        setLoading(false)
      })
    return () => { mounted = false }
  }, [])

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <Card>
          <div className="text-sm font-medium">Today</div>
          <div className="mt-4 space-y-3">
            {error ? <div className="text-sm text-zinc-600">{error}</div> : null}
            {loading ? <div className="text-sm text-zinc-500">Loading…</div> : null}
            {alerts.map((a) => (
              <div key={a.title} className="flex items-start justify-between gap-4 rounded-2xl bg-white/40 glass ring-1 ring-black/5 p-4">
                <div className="min-w-0">
                  <div className="text-sm font-medium truncate">{a.title}</div>
                  <div className="text-sm text-zinc-600 mt-1">{a.detail}</div>
                </div>
                <div className="flex flex-col items-end gap-2">
                  <span className={`text-[11px] px-2 py-1 rounded-full ${toneClass(a.tone)}`}>Alert</span>
                  <span className="text-xs text-zinc-500">{a.time}</span>
                </div>
              </div>
            ))}
          </div>
        </Card>

        <Card>
          <div className="text-sm font-medium">Preferences</div>
          <p className="text-sm text-zinc-600 mt-2">Keep notifications minimal and actionable.</p>
          <div className="mt-5 space-y-3">
            <label className="flex items-center justify-between gap-3 rounded-2xl bg-white/40 glass ring-1 ring-black/5 p-4">
              <div>
                <div className="text-sm font-medium">Low stock alerts</div>
                <div className="text-xs text-zinc-500 mt-0.5">Notify when products fall below threshold.</div>
              </div>
              <input type="checkbox" defaultChecked className="rounded focus-ring" />
            </label>
            <label className="flex items-center justify-between gap-3 rounded-2xl bg-white/40 glass ring-1 ring-black/5 p-4">
              <div>
                <div className="text-sm font-medium">Supplier updates</div>
                <div className="text-xs text-zinc-500 mt-0.5">Delivery confirmations and delays.</div>
              </div>
              <input type="checkbox" defaultChecked className="rounded focus-ring" />
            </label>
            <label className="flex items-center justify-between gap-3 rounded-2xl bg-white/40 glass ring-1 ring-black/5 p-4">
              <div>
                <div className="text-sm font-medium">Sales anomalies</div>
                <div className="text-xs text-zinc-500 mt-0.5">Spikes or drops worth investigating.</div>
              </div>
              <input type="checkbox" defaultChecked className="rounded focus-ring" />
            </label>
          </div>
        </Card>
      </div>
    </div>
  )
}
