import { Suspense, type ReactNode } from 'react'
import { KeyRound, LogIn, LogOut, Moon, Sun } from 'lucide-react'
import { Link, NavLink, Outlet, useNavigate, useNavigation } from 'react-router-dom'
import { appConfig } from '@app/config/app.config'
import { useSession } from '@app/stores/sessionStore'
import { useTheme } from '@app/stores/themeStore'
import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'
import { Avatar, Button, IconButton, MenuDropdown, PageSpinner } from '../ui'

/** One link of the portal header. */
export interface PortalNavItem {
  label: string
  to: string
  /** Shown only while a participant is signed in. */
  requiresAuth?: boolean
}

export interface PortalLayoutProps {
  /** The links of the header, in order. */
  nav: readonly PortalNavItem[]
  /** Controls shown left of the account menu while a participant is signed in (for example the notification bell). */
  signedInActions?: ReactNode
  /** The change password page of the account menu. */
  changePasswordPath: string
}

const linkClass = ({ isActive }: { isActive: boolean }) =>
  cn('rounded-lg px-3 py-2 text-sm font-medium transition-colors', isActive ? 'bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-200' : 'text-fg-muted hover:bg-surface-muted hover:text-fg')

/**
 * The shell of the public portal: a header with the brand, the links, the theme switch and either Sign In or the participant's account menu
 * (Change Password, Sign Out); no sidebar and no staff menu. The page renders below, with the shared loader while a route chunk loads.
 */
export function PortalLayout({ nav, signedInActions, changePasswordPath }: PortalLayoutProps) {
  const navigate = useNavigate()
  const navigation = useNavigation()
  const { token, user, logout } = useSession()
  const { mode, toggle } = useTheme()
  const links = nav.filter((item) => !item.requiresAuth || token)

  return (
    <div className="min-h-dvh">
      <header className="sticky top-0 z-20 print:hidden border-b border-line bg-surface/85 backdrop-blur">
        <div className="mx-auto flex h-16 w-full max-w-6xl items-center gap-3 px-4 sm:px-6">
          <Link id="lnkBrand" to="/" className="flex items-center gap-2 font-semibold text-fg">
            <span className="flex size-8 items-center justify-center rounded-lg bg-primary-700 text-white">
              <svg viewBox="0 0 32 32" className="size-5" aria-hidden><path d="M14 5h4v7h7v4h-7v11h-4V16H7v-4h7z" fill="currentColor" /></svg>
            </span>
            <span className="hidden sm:inline">{appConfig.moduleTitle}</span>
          </Link>
          <nav aria-label="Main" className="flex items-center gap-1 overflow-x-auto">
            {links.map((item) => (
              <NavLink key={item.to} id={`lnk${toPascalCase(item.label)}`} to={item.to} end={item.to === '/'} className={linkClass}>{item.label}</NavLink>
            ))}
          </nav>
          <div className="ml-auto flex items-center gap-1">
            <IconButton id="ibtnToggleTheme" label={mode === 'dark' ? 'Switch To Light Theme' : 'Switch To Dark Theme'} icon={mode === 'dark' ? <Sun className="size-5" /> : <Moon className="size-5" />} onClick={toggle} />
            {token && signedInActions}
            {token ? (
              <MenuDropdown
                id="menuAccount"
                header={user && (
                  <>
                    <p className="text-sm font-semibold text-fg">{user.name}</p>
                    <p className="text-xs text-fg-muted">{user.email}</p>
                  </>
                )}
                items={[
                  { key: 'password', id: 'menuItemChangePassword', label: 'Change Password', icon: <KeyRound className="size-4" />, onSelect: () => { void navigate(changePasswordPath) } },
                  { key: 'out', id: 'menuItemSignOut', label: 'Sign Out', icon: <LogOut className="size-4" />, tone: 'danger', onSelect: () => { logout(); void navigate('/') } },
                ]}
                render={(props) => (
                  <button id="btnAccountMenu" type="button" aria-label="Account Menu" className="rounded-full" {...props}>
                    <Avatar name={user?.name ?? 'Guest'} size="sm" />
                  </button>
                )}
              />
            ) : (
              <Button id="btnSignIn" size="sm" startIcon={<LogIn className="size-4" />} onClick={() => { void navigate(appConfig.signInPath) }}>Sign In</Button>
            )}
          </div>
        </div>
      </header>

      <main className="mx-auto w-full max-w-6xl space-y-6 p-4 sm:p-6">
        {/* The main card of every page, as in `AppLayout`: the title band (PageHeader), then the page's own cards and tables. */}
        <div className="min-w-0 space-y-6 rounded-2xl border border-line bg-surface p-4 shadow-card sm:p-5 dark:bg-surface-raised print:rounded-none print:border-0 print:p-0 print:shadow-none">
          {navigation.state === 'loading' ? <PageSpinner /> : (
            <Suspense fallback={<PageSpinner />}>
              <Outlet />
            </Suspense>
          )}
        </div>
      </main>
    </div>
  )
}
