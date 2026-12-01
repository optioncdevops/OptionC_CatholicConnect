import { Suspense, type ReactNode } from 'react'
import { KeyRound, LogIn, LogOut, Moon, Sun } from '@app/components/icons/fontAwesome'
import { NavLink, Outlet, useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { appConfig } from '@app/config/app.config'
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
  /** The sign-in page of the Sign In button. */
  signInPath: string
  /** The participant token; `null` while nobody is signed in. */
  token: string | null
  /** The signed-in participant, shown in the account menu. */
  user: { name: string; email: string } | null
  /** Ends the participant session. */
  onSignOut: () => void
}

/** The pages a Member Login returns to: the event's page and the list of events (other pages, such as the sign-up page, send a member to Find Events). */
const RETURN_PAGES = ['/registration', '/sharing', '/find-events'] as const

const linkClass = ({ isActive }: { isActive: boolean }) =>
  cn('rounded-lg px-3 py-2 text-sm font-medium transition-colors', isActive ? 'bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-200' : 'text-fg-muted hover:bg-surface-muted hover:text-fg')

/**
 * The shell of the public pages (landing, sign-in, bookings) of the participant, who has a session of their own, so it takes the token, the user and Sign Out as properties: a header with the brand, the links, the theme switch and either Sign In or the participant's account menu
 * (Change Password, Sign Out); no sidebar and no staff menu. The page renders below, with the shared loader while a route chunk loads.
 */
export function PortalLayout({ nav, signedInActions, changePasswordPath, signInPath, token, user, onSignOut }: PortalLayoutProps) {
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const { mode, toggle } = useTheme()
  const links = nav.filter((item) => !item.requiresAuth || token)

  return (
    <div className="min-h-dvh bg-gradient-to-b from-primary-50 via-page to-page dark:from-page dark:via-page">
      <header className="sticky top-0 z-20 print:hidden border-b border-line bg-surface/90 shadow-card backdrop-blur">
        <div className="mx-auto flex h-16 w-full max-w-6xl items-center gap-3 px-4 sm:px-6">
          <span id="txtBrand" className="flex items-center gap-2 font-semibold text-fg">
            <span className="flex size-9 items-center justify-center rounded-xl bg-gradient-to-br from-primary-600 to-primary-800 text-white shadow-card">
              <svg viewBox="0 0 32 32" className="size-5" aria-hidden><path d="M14 5h4v7h7v4h-7v11h-4V16H7v-4h7z" fill="currentColor" /></svg>
            </span>
            <span className="hidden sm:inline">{appConfig.moduleTitle}</span>
          </span>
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
                  { key: 'out', id: 'menuItemSignOut', label: 'Sign Out', icon: <LogOut className="size-4" />, tone: 'danger', onSelect: () => { onSignOut(); void navigate(signInPath) } },
                ]}
                render={(props) => (
                  <button id="btnAccountMenu" type="button" aria-label="Account Menu" className="rounded-full" {...props}>
                    <Avatar name={user?.name ?? 'Guest'} size="sm" />
                  </button>
                )}
              />
            ) : (
              <Button id="btnSignIn" size="sm" startIcon={<LogIn className="size-4" />} onClick={() => { void navigate(signInPath, RETURN_PAGES.some((page) => location.pathname.startsWith(page)) ? { state: { from: `${location.pathname}${location.search}` } } : undefined) }}>Member Login</Button>
            )}
          </div>
        </div>
      </header>

      <main className="mx-auto w-full max-w-6xl p-4 sm:p-6 lg:py-8">
        <div className="min-w-0 space-y-6 print:p-0">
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
