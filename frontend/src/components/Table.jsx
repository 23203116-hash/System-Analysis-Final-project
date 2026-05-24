import React from 'react'

export default function Table({columns,rows}){
  return (
    <div className="overflow-x-auto glass rounded-2xl ring-1 ring-black/5">
      <table className="min-w-full table-auto">
        <thead>
          <tr className="text-left text-xs font-medium text-zinc-500">
            {columns.map(c=> <th key={c.key} className="px-4 py-3">{c.title}</th>)}
          </tr>
        </thead>
        <tbody>
          {rows.map((r,i)=> (
            <tr key={i} className="border-t border-black/5 hover:bg-white/30 transition-smooth">
              {columns.map(c=> <td key={c.key} className="px-4 py-3 text-sm text-zinc-800">{r[c.key]}</td>)}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
