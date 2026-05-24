import React from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import Card from '../components/Card'
import Button from '../components/Button'
import { signIn } from '../lib/auth'

export default function Login(){
  const navigate = useNavigate()
  const location = useLocation()
  const from = location.state?.from || '/dashboard'

  function onSubmit(e) {
    e.preventDefault()
    signIn()
    navigate(from, { replace: true })
  }

  return (
    <div className="min-h-screen grid place-items-center px-6 py-10 bg-gradient-to-b from-white via-zinc-50 to-zinc-100">
      <div className="w-full max-w-md">
        <div className="text-center mb-6">
          <div className="text-3xl font-semibold tracking-tight">Grocery<span className="text-zinc-400">.</span></div>
          <div className="text-sm text-zinc-500 mt-1">Premium Inventory Dashboard</div>
        </div>

        <Card className="p-6">
          <h2 className="text-lg font-semibold tracking-tight">Sign in</h2>
          <p className="text-sm text-zinc-500 mt-1">Use your credentials to continue.</p>

          <form className="mt-6 space-y-4" onSubmit={onSubmit}>
            <div>
              <label className="block text-xs font-medium text-zinc-600 mb-2">Email</label>
              <input
                required
                type="email"
                placeholder="admin@example.com"
                className="w-full h-11 rounded-xl bg-white/70 glass ring-1 ring-black/10 px-4 text-sm placeholder:text-zinc-400 focus-ring"
              />
            </div>
            <div>
              <label className="block text-xs font-medium text-zinc-600 mb-2">Password</label>
              <input
                required
                type="password"
                placeholder="••••••••"
                className="w-full h-11 rounded-xl bg-white/70 glass ring-1 ring-black/10 px-4 text-sm placeholder:text-zinc-400 focus-ring"
              />
            </div>

            <div className="pt-2">
              <Button type="submit" className="w-full">Sign In</Button>
            </div>
          </form>

          <div className="mt-5 text-xs text-zinc-500">
            Demo mode: any email/password works.
          </div>
        </Card>
      </div>
    </div>
  )
}
