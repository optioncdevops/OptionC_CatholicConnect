import { Suspense } from 'react'
import { Link, NavLink, Outlet, useNavigate, useNavigation } from 'react-router-dom'
import { LogOut, Menu, Moon, Sun, X } from 'lucide-react'
import { appConfig } from '@app/config/app.config'
import { useDisclosure } from '@app/hooks/useDisclosure'
import { useSession } from '@app/stores/sessionStore'
import { useTheme } from '@app/stores/themeStore'
import { cn } from '@app/utilities/cn'
import { Avatar, IconButton, MenuDropdown, PageSpinner } from '@app/components/ui'
import { NAV_ITEMS } from './nav'

function Brand() {
  return (
    <Link to="/" className="flex items-center gap-2.5 font-bold tracking-tight text-fg">
      <span className="flex size-8 items-center justify-center rounded-lg bg-primary-700 text-white">
        <svg viewBox="0 0 32 32" className="size-5" aria-hidden><path d="M14 5h4v7h7v4h-7v11h-4V16H7v-4h7z" fill="currentColor" /></svg>
      </span>
      {appConfig.appName}
    </Link>
  )
}

function SideNav({ onNavigate }: { onNavigate?: () => void }) {
  return (
    <nav aria-label="Main" className="flex flex-col gap-1 p-3">
      {NAV_ITEMS.map(({ label, to, icon: Icon }) => (
        <NavLink
          key={to}
          to={to}
          end={to === '/'}
          onClick={onNavigate}
          className={({ isActive }) =>
            cn(
              'flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors',
              isActive ? 'bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-200' : 'text-fg-muted hover:bg-surface-muted hover:text-fg',
            )
          }
        >
          <Icon className="size-5" aria-hidden />
          {label}
        </NavLink>
      ))}
    </nav>
  )
}

/** App shell: fixed sidebar on a large screen, slide-over menu on a phone, top bar with theme switch and user menu. */
export function AppLayout() {
  const mobile = useDisclosure()
  const navigate = useNavigate()
  const navigation = useNavigation()
  const { user, logout } = useSession()
  const { mode, toggle } = useTheme()

  return (
    <div className="min-h-dvh lg:pl-64">
      <aside className="fixed inset-y-0 left-0 z-30 hidden w-64 border-r border-line bg-surface lg:block">
        <div className="flex h-16 items-center border-b border-line px-5"><Brand /></div>
        <SideNav />
      </aside>

      {mobile.open && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <div className="absolute inset-0 animate-fade-in bg-black/50" onClick={mobile.onClose} aria-hidden />
          <aside className="relative h-full w-64 animate-slide-in bg-surface shadow-pop">
            <div className="flex h-16 items-center justify-between border-b border-line px-5">
              <Brand />
              <IconButton label="Close Menu" size="sm" icon={<X className="size-4" />} onClick={mobile.onClose} />
            </div>
            <SideNav onNavigate={mobile.onClose} />
          </aside>
        </div>
      )}

      <header className="sticky top-0 z-20 flex h-16 items-center justify-between gap-3 border-b border-line bg-surface/85 px-4 backdrop-blur sm:px-6">
        <IconButton label="Open Menu" icon={<Menu className="size-5" />} onClick={mobile.onOpen} className="lg:hidden" />
        <div className="ml-auto flex items-center gap-1">
          <IconButton label={mode === 'dark' ? 'Switch To Light Theme' : 'Switch To Dark Theme'} icon={mode === 'dark' ? <Sun className="size-5" /> : <Moon className="size-5" />} onClick={toggle} />
          <MenuDropdown
            header={user && <><p className="text-sm font-semibold text-fg">{user.name}</p><p className="text-xs text-fg-muted">{user.email}</p></>}
            items={[{ key: 'out', label: 'Sign Out', icon: <LogOut className="size-4" />, tone: 'danger', onSelect: () => { logout(); void navigate('/login') } }]}
            render={(props) => (
              <button type="button" aria-label="Account Menu" className="rounded-full" {...props}>
                <Avatar name={user?.name ?? 'Guest'} size="sm" />
              </button>
            )}
          />
        </div>
      </header>

      <main className="mx-auto w-full max-w-7xl space-y-6 p-4 sm:p-6">
        {/* The shared loader shows while the next page chunk loads and while a page suspends. */}
        {navigation.state === 'loading' ? <PageSpinner /> : (
          <Suspense fallback={<PageSpinner />}>
            <Outlet />
          </Suspense>
        )}
      </main>
    </div>
  )
}
