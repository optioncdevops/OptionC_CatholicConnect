import { Suspense, useMemo, useState, type ReactNode } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { ChevronDown, LogOut, Menu, Moon, Repeat, Sun, UserRound, X } from 'lucide-react'
import { appConfig } from '@app/config/app.config'
import { useAccountPhoto } from '@app/hooks/useAccountPhoto'
import { useDisclosure } from '@app/hooks/useDisclosure'
import { authService } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'
import { useTheme } from '@app/stores/themeStore'
import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'
import { Avatar, IconButton, MenuDropdown, PageSpinner, type MenuItemDef } from '@app/components/ui'
import { notify } from '@app/components/feedback'
import { NAV_ITEMS } from './nav'
import { navIcon } from './navIcons'
import { buildNav, buildSections, isTopNav, type NavGroupNode, type NavLinkNode, type NavNode } from './navTree'

const linkClass = ({ isActive }: { isActive: boolean }) =>
  cn(
    'flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors',
    isActive ? 'bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-200' : 'text-fg-muted hover:bg-surface-muted hover:text-fg',
  )

function Brand({ place }: { place: string }) {
  return (
    <Link id={`lnk${place}Brand`} to="/" className="flex items-center gap-2.5 font-bold tracking-tight text-fg">
      <span className="flex size-8 items-center justify-center rounded-lg bg-primary-700 text-white">
        <svg viewBox="0 0 32 32" className="size-5" aria-hidden><path d="M14 5h4v7h7v4h-7v11h-4V16H7v-4h7z" fill="currentColor" /></svg>
      </span>
      {appConfig.appName}
    </Link>
  )
}

/** The id of a sidebar link: `lnk`, the sidebar it is in (`Side` or `Mobile`), `Nav` and the path (`lnkSideNavParishes`; the dashboard is `Home`). */
const navLinkId = (place: string, to: string) => `lnk${place}Nav${toPascalCase(to) || 'Home'}`

function SideLink({ place, node, nested, onNavigate }: { place: string; node: NavLinkNode; nested?: boolean; onNavigate?: () => void }) {
  const Icon = navIcon(node.icon)
  return (
    <NavLink id={navLinkId(place, node.to)} to={node.to} end={node.to === '/'} onClick={onNavigate} className={(state) => cn(linkClass(state), nested && 'pl-11')}>
      {!nested && <Icon className="size-5" aria-hidden />}
      {node.label}
    </NavLink>
  )
}

function SideGroup({ place, node, onNavigate }: { place: string; node: NavGroupNode; onNavigate?: () => void }) {
  const [open, setOpen] = useState(true)
  const Icon = navIcon(node.icon)
  return (
    <div>
      <button
        id={`btn${place}NavGroup${toPascalCase(node.key)}`}
        type="button"
        aria-expanded={open}
        onClick={() => { setOpen((value) => !value) }}
        className="flex w-full items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium text-fg-muted transition-colors hover:bg-surface-muted hover:text-fg"
      >
        <Icon className="size-5" aria-hidden />
        <span className="flex-1 text-left">{node.label}</span>
        <ChevronDown className={cn('size-4 transition-transform', open && 'rotate-180')} aria-hidden />
      </button>
      {open && <div className="mt-1 flex flex-col gap-1">{node.children.map((child) => <SideLink key={child.key} place={place} node={child} nested onNavigate={onNavigate} />)}</div>}
    </div>
  )
}

/** The menu the API sent with the session (grouped, with section headers); the app's static menu when it sent none. */
function useNavNodes() {
  const menu = useSession((state) => state.menu)
  const nodes = useMemo<NavNode[]>(
    () => (menu.length > 0 ? buildNav(menu) : NAV_ITEMS.map(({ label, to }) => ({ type: 'link', key: to, label, to, icon: null }))),
    [menu],
  )
  return { menu, nodes }
}

/** True when the current path is the link's page or a page under it. */
const isCurrent = (pathname: string, to: string) => (to === '/' ? pathname === '/' : pathname === to || pathname.startsWith(`${to}/`))

/** The menu as a bar under the top bar (large screens, `appConfig.navLayout` 'top'): each section header opens a dropdown of its pages; links before the first header stand alone. */
function TopNav() {
  const { nodes } = useNavNodes()
  const navigate = useNavigate()
  const { pathname } = useLocation()
  return (
    <nav aria-label="Main" className="hidden flex-wrap items-center gap-1 border-b border-line bg-surface px-4 py-1.5 sm:px-6 lg:flex">
      {buildSections(nodes).map((section) => {
        if (!section.label) {
          return section.links.map((link) => {
            const Icon = navIcon(link.icon)
            return (
              <NavLink key={link.key} id={navLinkId('Top', link.to)} to={link.to} end={link.to === '/'} className={linkClass}>
                <Icon className="size-5" aria-hidden />
                {link.label}
              </NavLink>
            )
          })
        }
        const active = section.links.some((link) => isCurrent(pathname, link.to))
        const items: MenuItemDef[] = section.links.map((link) => {
          const Icon = navIcon(link.icon)
          return { key: link.key, id: navLinkId('Top', link.to), label: link.label, icon: <Icon className="size-4" aria-hidden />, onSelect: () => { void navigate(link.to) } }
        })
        return (
          <MenuDropdown
            key={section.key}
            id={`menuTopNav${toPascalCase(section.label)}`}
            align="left"
            items={items}
            render={(props) => (
              <button id={`btnTopNav${toPascalCase(section.label)}`} type="button" className={cn(linkClass({ isActive: active }), 'gap-1.5')} {...props}>
                {section.label}
                <ChevronDown className="size-4" aria-hidden />
              </button>
            )}
          />
        )
      })}
    </nav>
  )
}

/** The menu as a vertical list (the sidebar of a large screen, and the slide-over menu of a phone). */
function SideNav({ place, onNavigate }: { place: string; onNavigate?: () => void }) {
  const { menu, nodes } = useNavNodes()
  const staticIcons = new Map(NAV_ITEMS.map(({ to, icon }) => [to, icon]))
  return (
    <nav aria-label="Main" className="flex flex-col gap-1 overflow-y-auto p-3">
      {nodes.map((node) => {
        if (node.type === 'header') return <p key={node.key} className="px-3 pb-1 pt-4 text-xs font-semibold uppercase tracking-wide text-fg-subtle">{node.label}</p>
        if (node.type === 'group') return <SideGroup key={node.key} place={place} node={node} onNavigate={onNavigate} />
        const StaticIcon = staticIcons.get(node.to)
        if (menu.length === 0 && StaticIcon) {
          return (
            <NavLink key={node.key} id={navLinkId(place, node.to)} to={node.to} end={node.to === '/'} onClick={onNavigate} className={linkClass}>
              <StaticIcon className="size-5" aria-hidden />
              {node.label}
            </NavLink>
          )
        }
        return <SideLink key={node.key} place={place} node={node} onNavigate={onNavigate} />
      })}
    </nav>
  )
}

export interface AppLayoutProps {
  /** Controls shown in the top bar before the theme switch (for example, Parish notifications). */
  headerActions?: ReactNode
}

/** App shell with configurable navigation, app-specific header controls, theme, role switch and user menu. */
export function AppLayout({ headerActions }: AppLayoutProps) {
  const topNav = isTopNav(appConfig.navLayout)
  const mobile = useDisclosure()
  const navigate = useNavigate()
  const navigation = useNavigation()
  const { user, roles, logout, login } = useSession()
  const { mode, toggle } = useTheme()
  const photo = useAccountPhoto()
  const profilePath = appConfig.profilePath

  const switchRole = async (roleId: number) => {
    try {
      const result = await authService.switchRole(roleId)
      login(result.data.token, result.data.user, result.data.roles, result.data.menu)
      notify.result('Switch Role', result)
      void navigate('/')
    } catch (error) {
      notify.failure('Switch Role', error)
    }
  }

  const roleItems: MenuItemDef[] = roles
    .filter((role) => role.roleId !== user?.roleId)
    .map((role) => ({ key: `role-${String(role.roleId)}`, id: `menuItemSwitchRole${String(role.roleId)}`, label: `Switch To ${role.roleName}`, icon: <Repeat className="size-4" />, onSelect: () => { void switchRole(role.roleId) } }))

  const profileItems: MenuItemDef[] = profilePath
    ? [{ key: 'profile', id: 'menuItemProfile', label: 'Profile', icon: <UserRound className="size-4" />, onSelect: () => { void navigate(profilePath) } }]
    : []

  return (
    <div className={cn('min-h-dvh', !topNav && 'lg:pl-64')}>
      {!topNav && (
        <aside className="fixed inset-y-0 left-0 z-30 hidden w-64 flex-col border-r border-line bg-surface lg:flex">
          <div className="flex h-16 shrink-0 items-center border-b border-line px-5"><Brand place="Side" /></div>
          <SideNav place="Side" />
        </aside>
      )}

      {mobile.open && (
        <div className="fixed inset-0 z-40 lg:hidden">
          <div className="absolute inset-0 animate-fade-in bg-black/50" onClick={mobile.onClose} aria-hidden />
          <aside className="relative flex h-full w-64 animate-slide-in flex-col bg-surface shadow-pop">
            <div className="flex h-16 shrink-0 items-center justify-between border-b border-line px-5">
              <Brand place="Mobile" />
              <IconButton id="ibtnCloseMenu" label="Close Menu" size="sm" icon={<X className="size-4" />} onClick={mobile.onClose} />
            </div>
            <SideNav place="Mobile" onNavigate={mobile.onClose} />
          </aside>
        </div>
      )}

      <div className="sticky top-0 z-20">
        <header className="flex h-16 items-center justify-between gap-3 border-b border-line bg-surface/85 px-4 backdrop-blur sm:px-6">
          <IconButton id="ibtnOpenMenu" label="Open Menu" icon={<Menu className="size-5" />} onClick={mobile.onOpen} className="lg:hidden" />
          {topNav && <div className="hidden lg:block"><Brand place="Top" /></div>}
          <div className="ml-auto flex items-center gap-1">
            {headerActions}
            <IconButton id="ibtnToggleTheme" label={mode === 'dark' ? 'Switch To Light Theme' : 'Switch To Dark Theme'} icon={mode === 'dark' ? <Sun className="size-5" /> : <Moon className="size-5" />} onClick={toggle} />
            <MenuDropdown
              id="menuAccount"
              header={user && (
                <>
                  <p className="text-sm font-semibold text-fg">{user.name}</p>
                  <p className="text-xs text-fg-muted">{user.email}</p>
                  {(user.parishName ?? user.dioceseName) && <p className="text-xs text-fg-muted">{user.role} - {user.parishName ?? user.dioceseName}</p>}
                </>
              )}
              items={[...profileItems, ...roleItems, { key: 'out', id: 'menuItemSignOut', label: 'Sign Out', icon: <LogOut className="size-4" />, tone: 'danger', onSelect: () => { logout(); void navigate('/login') } }]}
              render={(props) => (
                <button id="btnAccountMenu" type="button" aria-label="Account Menu" className="rounded-full" {...props}>
                  <Avatar name={user?.name ?? 'Guest'} src={photo} size="sm" />
                </button>
              )}
            />
          </div>
        </header>
        {topNav && <TopNav />}
      </div>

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
