import React from 'react'
export default function Card({children,className=''}){
  return (
    <div className={`glass p-5 rounded-2xl shadow-soft ring-1 ring-black/5 transition-smooth hover:-translate-y-0.5 ${className}`}>
      {children}
    </div>
  )
}
