import { useState } from 'react'
import { NavLink, Outlet } from 'react-router-dom'
import { Boxes, LogOut, Menu } from 'lucide-react'
import { useAuth } from '../auth/useAuth'
import { navItems } from './navigation'

export default function AppShell() {
  const { user, logout, hasRole } = useAuth()
  const [menuOpen, setMenuOpen] = useState(false)

  const items = navItems.filter(
    (item) => !item.roles || hasRole(...item.roles),
  )

  return (
    <div className="flex min-h-screen bg-slate-950 text-slate-100">
      {menuOpen && (
        <div
          className="fixed inset-0 z-30 bg-black/60 md:hidden"
          onClick={() => setMenuOpen(false)}
        />
      )}

      <aside
        className={`fixed inset-y-0 left-0 z-40 w-64 border-r border-slate-800 bg-slate-900 transition-transform md:static md:translate-x-0 ${
          menuOpen ? 'translate-x-0' : '-translate-x-full'
        }`}
      >
        <div className="flex items-center gap-2 px-6 py-5">
          <Boxes className="h-6 w-6 text-blue-400" />
          <span className="text-lg font-bold tracking-wide">StockFlow</span>
        </div>

        <nav className="space-y-1 px-3">
          {items.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/'}
              onClick={() => setMenuOpen(false)}
              className={({ isActive }) =>
                `flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
                  isActive
                    ? 'bg-blue-500/15 text-blue-300'
                    : 'text-slate-400 hover:bg-slate-800 hover:text-slate-100'
                }`
              }
            >
              <item.icon className="h-4 w-4" />
              {item.label}
            </NavLink>
          ))}
        </nav>
      </aside>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex items-center justify-between border-b border-slate-800 px-4 py-3 md:px-8">
          <button
            type="button"
            aria-label="Open menu"
            className="rounded-lg p-2 text-slate-400 hover:bg-slate-800 md:hidden"
            onClick={() => setMenuOpen(true)}
          >
            <Menu className="h-5 w-5" />
          </button>

          <div className="ml-auto flex items-center gap-4">
            <div className="text-right">
              <p className="text-sm font-medium">{user?.fullName}</p>
              <p className="text-xs text-slate-500">{user?.email}</p>
            </div>

            <span className="rounded-full border border-blue-500/40 bg-blue-500/10 px-2.5 py-0.5 text-xs font-semibold text-blue-300">
              {user?.roles[0]}
            </span>

            <button
              type="button"
              onClick={logout}
              className="flex items-center gap-2 rounded-lg border border-slate-700 px-3 py-1.5 text-sm text-slate-300 transition-colors hover:bg-slate-800"
            >
              <LogOut className="h-4 w-4" />
              Sign out
            </button>
          </div>
        </header>

        <main className="flex-1 p-4 md:p-8">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
