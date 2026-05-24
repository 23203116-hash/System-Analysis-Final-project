import React from 'react'
import clsx from 'clsx'

export default function Button({
  children,
  variant = 'primary',
  size = 'md',
  className,
  ...rest
}) {
  const base = 'inline-flex items-center justify-center rounded-xl font-medium transition-smooth focus-ring disabled:opacity-50 disabled:cursor-not-allowed'

  const sizes = {
    sm: 'h-9 px-3 text-sm',
    md: 'h-10 px-4 text-sm',
    lg: 'h-11 px-5 text-sm'
  }

  const variants = {
    primary: 'bg-zinc-900 text-white hover:bg-zinc-800 active:bg-zinc-900/95 shadow-soft',
    secondary: 'bg-white/70 text-zinc-900 ring-1 ring-black/10 hover:bg-white/85 active:bg-white/70',
    ghost: 'bg-transparent text-zinc-700 hover:bg-black/5 active:bg-black/10'
  }

  return (
    <button className={clsx(base, sizes[size], variants[variant], className)} {...rest}>
      {children}
    </button>
  )
}
