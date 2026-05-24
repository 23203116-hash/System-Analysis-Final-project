import React from 'react'
import Card from './Card'

export default function KpiCard({ label, value, hint, tone = 'default' }) {
  const toneClass =
    tone === 'danger'
      ? 'text-rose-600'
      : tone === 'success'
        ? 'text-emerald-600'
        : 'text-zinc-900'

  return (
    <Card>
      <div className="text-xs text-zinc-500">{label}</div>
      <div className={`text-2xl font-semibold mt-2 tracking-tight ${toneClass}`}>{value}</div>
      {hint ? <div className="text-xs text-zinc-500 mt-1">{hint}</div> : null}
    </Card>
  )
}
