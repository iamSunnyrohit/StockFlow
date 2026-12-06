import { useQuery } from '@tanstack/react-query'
import api from '../services/api'
import { useAuth } from '../auth/useAuth'
import type { Role } from '../types/auth'

interface HealthResponse {
  status: string
  application: string
  version: string
}

const capabilities: Record<Role, string[]> = {
  Viewer: ['View every screen and report', 'No changes'],
  Manager: [
    'Everything a Viewer can do',
    'Create and edit products, suppliers, warehouses and orders',
    'Confirm, receive, fulfil and cancel orders',
    'Receive and issue stock, and transfer between warehouses',
  ],
  Admin: [
    'Everything a Manager can do',
    'Deactivate records',
    'Adjust stock counts',
    'Manage users',
  ],
}

export default function DashboardPage() {
  const { user } = useAuth()
  const role = user?.roles[0]

  const health = useQuery({
    queryKey: ['health'],
    queryFn: async () => (await api.get<HealthResponse>('/api/health')).data,
    refetchInterval: 30_000,
  })

  return (
    <div className="mx-auto max-w-5xl">
      <p className="text-sm font-semibold tracking-widest text-blue-400">
        STOCKFLOW / INVENTORY MANAGEMENT
      </p>
      <h1 className="mt-2 text-3xl font-bold">
        Welcome, {user?.fullName.split(' ')[0]}
      </h1>
      <p className="mt-2 text-slate-400">
        Stock totals, low-stock alerts and order activity arrive in the next
        milestone.
      </p>

      <section className="mt-8 grid gap-5 md:grid-cols-2">
        <div className="rounded-xl border border-slate-800 bg-slate-900 p-6">
          <h2 className="mb-4 text-lg font-semibold">Backend connection</h2>

          {health.isPending ? (
            <p className="text-slate-400">Checking API…</p>
          ) : health.isError ? (
            <p className="text-red-400">Unable to connect to StockFlow API.</p>
          ) : (
            <div>
              <p className="font-semibold text-green-400">● Connected</p>
              <p className="mt-2 text-slate-400">{health.data.application}</p>
              <p className="mt-1 text-sm text-slate-500">
                Version {health.data.version}
              </p>
            </div>
          )}
        </div>

        <div className="rounded-xl border border-slate-800 bg-slate-900 p-6">
          <h2 className="mb-1 text-lg font-semibold">Your access</h2>
          <p className="mb-3 text-sm font-semibold text-blue-300">{role}</p>

          <ul className="list-inside list-disc space-y-1 text-sm text-slate-400">
            {role &&
              capabilities[role].map((item) => <li key={item}>{item}</li>)}
          </ul>
        </div>
      </section>
    </div>
  )
}
