import { Suspense, useMemo, useState, type ReactNode } from 'react'
import { Link, Outlet, useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { Church, ChevronDown, LogOut, Menu, Moon, Repeat, Sun, UserRound, X } from 'lucide-react'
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
import { AppFooter } from './AppFooter'
import { BrandLogo } from './BrandLogo'
import { NAV_ACTIVE_FOR, NAV_ITEMS } from './nav'
import { findActiveNavPath } from './navActive'
import { navIcon } from './navIcons'
import { buildNav, buildSections, isTopNav, type NavGroupNode, type NavLinkNode, type NavNode } from './navTree'

const linkClass = ({ isActive }: { isActive: boolean }) =>
  cn(
    'flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors',
    isActive ? 'bg-primary-100 font-semibold text-primary-700 dark:bg-primary-950 dark:text-primary-200' : 'text-fg-muted hover:bg-surface-muted hover:text-fg',
  )

function Brand({ place }: { place: string }) {
  return (
    <Link id={`lnk${place}Brand`} to="/" aria-label={appConfig.appName}>
      <BrandLogo />
    </Link>
  )
}

/** The id of a sidebar link: `lnk`, the sidebar it is in (`Side` or `Mobile`), `Nav` and the path (`lnkSideNavParishes`; the dashboard is `Home`). */
const navLinkId = (place: string, to: string) => `lnk${place}Nav${toPascalCase(to) || 'Home'}`

function SideLink({ place, node, nested, activePath, onNavigate }: { place: string; node: NavLinkNode; nested?: boolean; activePath?: string; onNavigate?: () => void }) {
  const Icon = navIcon(node.icon)
  const isActive = node.to === activePath
  return (
    <Link id={navLinkId(place, node.to)} to={node.to} onClick={onNavigate} aria-current={isActive ? 'page' : undefined} className={cn(linkClass({ isActive }), nested && 'pl-11')}>
      {!nested && <Icon className="size-5" aria-hidden />}
      {node.label}
    </Link>
  )
}

function SideGroup({ place, node, activePath, onNavigate }: { place: string; node: NavGroupNode; activePath?: string; onNavigate?: () => void }) {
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
      {open && <div className="mt-1 flex flex-col gap-1">{node.children.map((child) => <SideLink key={child.key} place={place} node={child} nested activePath={activePath} onNavigate={onNavigate} />)}</div>}
    </div>
  )
}

/** The menu the API sent with the session (grouped, with section headers); the app's static menu when it sent none. */
function useNavNodes() {
  const menu = useSession((state) => state.menu)
  const nodes = useMemo<NavNode[]>(
    () => (menu.length > 0
      ? buildNav(menu)
      : NAV_ITEMS.flatMap(({ label, to, section }, index): NavNode[] => [
        ...(section && section !== NAV_ITEMS[index - 1]?.section ? [{ type: 'header' as const, key: `section-${section}`, label: section }] : []),
        { type: 'link', key: to, label, to, icon: null },
      ])),
    [menu],
  )
  return { menu, nodes }
}

/** The routes of every link of the menu (the children of its groups included). */
const linkPaths = (nodes: NavNode[]) => nodes.flatMap((node) => (node.type === 'link' ? [node.to] : node.type === 'group' ? node.children.map((child) => child.to) : []))

/** The one menu link that is highlighted for the current page (its own page, a registered `NAV_ACTIVE_FOR` page or an add / edit page of the same feature). */
function useActivePath(nodes: NavNode[]) {
  const { pathname } = useLocation()
  return useMemo(() => findActiveNavPath(pathname, linkPaths(nodes), NAV_ACTIVE_FOR), [pathname, nodes])
}

/** The menu as a bar under the top bar (large screens, `appConfig.navLayout` 'top'): each section header opens a dropdown of its pages; links before the first header stand alone. */
function TopNav() {
  const { nodes } = useNavNodes()
  const navigate = useNavigate()
  const activePath = useActivePath(nodes)
  return (
    <nav aria-label="Main" className="relative z-20 hidden flex-wrap items-center gap-1 border-b border-line bg-surface px-4 py-1.5 sm:px-6 lg:flex">
      {buildSections(nodes).map((section) => {
        if (!section.label) {
          return section.links.map((link) => {
            const Icon = navIcon(link.icon)
            return (
              <Link key={link.key} id={navLinkId('Top', link.to)} to={link.to} aria-current={link.to === activePath ? 'page' : undefined} className={linkClass({ isActive: link.to === activePath })}>
                <Icon className="size-5" aria-hidden />
                {link.label}
              </Link>
            )
          })
        }
        const active = section.links.some((link) => link.to === activePath)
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
  const activePath = useActivePath(nodes)
  return (
    <nav aria-label="Main" className="flex flex-col gap-1 overflow-y-auto p-3">
      {nodes.map((node) => {
        if (node.type === 'header') return <p key={node.key} className="px-3 pb-1 pt-4 text-xs font-semibold uppercase tracking-wide text-fg-subtle">{node.label}</p>
        if (node.type === 'group') return <SideGroup key={node.key} place={place} node={node} activePath={activePath} onNavigate={onNavigate} />
        const StaticIcon = staticIcons.get(node.to)
        if (menu.length === 0 && StaticIcon) {
          return (
            <Link key={node.key} id={navLinkId(place, node.to)} to={node.to} onClick={onNavigate} aria-current={node.to === activePath ? 'page' : undefined} className={linkClass({ isActive: node.to === activePath })}>
              <StaticIcon className="size-5" aria-hidden />
              {node.label}
            </Link>
          )
        }
        return <SideLink key={node.key} place={place} node={node} activePath={activePath} onNavigate={onNavigate} />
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
    <div className={cn('flex min-h-dvh flex-col print:pl-0', !topNav && 'lg:pl-64')}>
      {!topNav && (
        <aside className="fixed inset-y-0 left-0 z-30 hidden w-64 print:hidden flex-col border-r border-line bg-gradient-to-b from-surface via-surface to-primary-50 lg:flex dark:to-surface">
          <div className="flex h-16 shrink-0 items-center px-5"><Brand place="Side" /></div>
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

      <div className="sticky top-0 z-20 print:hidden">
        <header className="relative z-30 flex h-16 items-center justify-between gap-3 border-b border-line bg-surface/85 px-4 backdrop-blur sm:px-6 lg:px-8">
          <IconButton id="ibtnOpenMenu" label="Open Menu" icon={<Menu className="size-5" />} onClick={mobile.onOpen} className="lg:hidden" />
          {topNav && <div className="hidden lg:block"><Brand place="Top" /></div>}
          <div className="hidden min-w-0 max-w-72 items-center gap-2 rounded-xl border border-line bg-surface px-3 py-1 text-sm font-semibold text-fg shadow-card sm:flex">
            <Church className="size-5 shrink-0 text-primary-600 dark:text-primary-300" aria-hidden />
            <span className="flex min-w-0 flex-col leading-tight">
              <span className="text-xs font-medium text-fg-muted">Organization</span>
              <span className="truncate">{user?.organizationName ?? user?.parishName ?? user?.dioceseName ?? `All ${appConfig.moduleTitle}`}</span>
            </span>
          </div>
          <div className="ml-auto flex items-center gap-2">
            {headerActions}
            <IconButton id="ibtnToggleTheme" label={mode === 'dark' ? 'Switch To Light Mode' : 'Switch To Dark Mode'} icon={mode === 'dark' ? <Sun className="size-5" /> : <Moon className="size-5" />} onClick={toggle} />
            <MenuDropdown
              id="menuAccount"
              header={user && (
                <>
                  <p className="text-sm font-semibold text-fg">{user.name}</p>
                  <p className="text-xs text-fg-muted">{user.email}</p>
                  <dl className="mt-2 space-y-0.5 text-xs">
                    <div className="flex gap-1.5"><dt className="text-fg-muted">Role</dt><dd className="font-medium text-fg">{user.role}</dd></div>
                    {(user.organizationName ?? user.parishName ?? user.dioceseName) && <div className="flex gap-1.5"><dt className="text-fg-muted">Organization</dt><dd className="font-medium text-fg">{user.organizationName ?? user.parishName ?? user.dioceseName}</dd></div>}
                  </dl>
                </>
              )}
              items={[...profileItems, ...roleItems, { key: 'out', id: 'menuItemSignOut', label: 'Sign Out', icon: <LogOut className="size-4" />, tone: 'danger', onSelect: () => { logout(); void navigate('/login') } }]}
              render={(props) => (
                <button id="btnAccountMenu" type="button" aria-label="Account Menu" className="flex items-center gap-2 rounded-full" {...props}>
                  <span className="hidden text-right leading-tight md:block">
                    <span className="block text-sm font-semibold text-fg">{user?.name ?? 'Guest'}</span>
                    {user?.role && <span className="block text-xs text-fg-muted">{user.role}</span>}
                  </span>
                  <Avatar name={user?.name ?? 'Guest'} src={photo} size="sm" />
                </button>
              )}
            />
          </div>
        </header>
        {topNav && <TopNav />}
      </div>

      <main className="w-full min-w-0 flex-1 px-4 py-4 sm:px-6 sm:py-6 lg:px-8 print:p-0">
        {/* The main card of every page: the title band (PageHeader), then the page's own cards and tables. The shared loader shows while the next page chunk loads and while a page suspends. */}
        <div className="min-w-0 rounded-2xl border border-line bg-surface p-4 shadow-card sm:p-5 dark:bg-surface-raised print:rounded-none print:border-0 print:p-0 print:shadow-none">
          {navigation.state === 'loading' ? <PageSpinner /> : (
            <Suspense fallback={<PageSpinner />}>
              <Outlet />
            </Suspense>
          )}
        </div>
      </main>
      <AppFooter className="border-t border-line print:hidden" />
    </div>
  )
}
