import { Suspense, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { Link, Outlet, useLocation, useMatches, useNavigate, useNavigation } from 'react-router-dom'
import { Church, ChevronDown, KeyRound, LogOut, Menu, Moon, PanelLeftClose, PanelLeftOpen, Repeat, Sun, UserRound, X } from '@app/components/icons/fontAwesome'
import { appConfig } from '@app/config/app.config'
import { useAccountPhoto } from '@app/hooks/useAccountPhoto'
import { useBrandingLogo } from '@app/hooks/useBranding'
import { useDialogFocus } from '@app/hooks/useDialogFocus'
import { useDisclosure } from '@app/hooks/useDisclosure'
import { authService } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'
import { useTheme } from '@app/stores/themeStore'
import { getCfrSignOutTarget } from '@app/utilities/cfrSession'
import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'
import { Avatar, IconButton, MenuDropdown, PageSpinner, Tooltip, type MenuItemDef } from '@app/components/ui'
import { notify } from '@app/components/feedback'
import { AppFooter } from './AppFooter'
import { AppSwitcherSlot } from './AppSwitcherSlot'
import { BrandLogo } from './BrandLogo'
import { NAV_ACTIVE_FOR, NAV_ITEMS } from './nav'
import { findActiveNavPath } from './navActive'
import { navIcon } from './navIcons'
import { buildNav, buildSections, isTopNav, type NavGroupNode, type NavLinkNode, type NavNode } from './navTree'

const linkClass = ({ isActive }: { isActive: boolean }) =>
  cn(
    'relative flex items-center gap-3 rounded-lg px-3 py-1.5 text-sm font-semibold transition-colors duration-150',
    isActive
      ? 'bg-primary-100/80 font-semibold text-primary-700 before:absolute before:inset-y-2 before:left-0 before:w-[3px] before:rounded-full before:bg-primary-600 dark:bg-primary-950 dark:text-primary-200 dark:before:bg-primary-300'
      : 'text-fg-muted hover:bg-line-strong/25 hover:text-fg dark:hover:bg-surface-muted',
  )

function Brand({ place, iconOnly }: { place: string; iconOnly?: boolean }) {
  return (
    <Link id={`lnk${place}Brand`} to="/" aria-label={appConfig.appName}>
      <BrandLogo iconOnly={iconOnly} />
    </Link>
  )
}

/** The id of a sidebar link: `lnk`, the sidebar it is in (`Side` or `Mobile`), `Nav` and the path (`lnkSideNavParishes`; the dashboard is `Home`). */
const navLinkId = (place: string, to: string) => `lnk${place}Nav${toPascalCase(to) || 'Home'}`

function SideLink({ place, node, nested, activePath, onNavigate }: { place: string; node: NavLinkNode; nested?: boolean; activePath?: string; onNavigate?: () => void }) {
  const Icon = navIcon(node.icon)
  const isActive = node.to === activePath
  return (
    <Link id={navLinkId(place, node.to)} to={node.to} onClick={onNavigate} aria-current={isActive ? 'page' : undefined} className={cn(linkClass({ isActive }), nested && 'gap-2.5 py-1 pr-2 pl-2.5 text-[13px] font-normal')}>
      <Icon className={nested ? 'size-4 shrink-0' : 'size-5 shrink-0'} aria-hidden />
      <span className="min-w-0 truncate">{node.label}</span>
    </Link>
  )
}

function SideGroup({ place, node, activePath, onNavigate }: { place: string; node: NavGroupNode; activePath?: string; onNavigate?: () => void }) {
  const active = node.children.some((child) => child.to === activePath)
  const [open, setOpen] = useState(active)
  useEffect(() => {
    if (active) setOpen(true)
  }, [active])
  const Icon = navIcon(node.icon)
  return (
    <div>
      <button
        id={`btn${place}NavGroup${toPascalCase(node.key)}`}
        type="button"
        aria-expanded={open}
        onClick={() => { setOpen((value) => !value) }}
        className={cn('flex w-full items-center gap-3 rounded-lg px-3 py-1.5 text-sm font-semibold transition-colors hover:bg-primary-100/50 dark:hover:bg-surface-muted hover:text-fg', active ? 'text-fg' : 'text-fg-muted')}
      >
        <Icon className="size-5" aria-hidden />
        <span className="flex-1 text-left">{node.label}</span>
        <ChevronDown className={cn('size-4 transition-transform', open && 'rotate-180')} aria-hidden />
      </button>
      {open && <div className="mt-0.5 ml-3 flex flex-col gap-0.5 border-l border-line pl-1">{node.children.map((child) => <SideLink key={child.key} place={place} node={child} nested activePath={activePath} onNavigate={onNavigate} />)}</div>}
    </div>
  )
}

/** The menu the API sent with the session (grouped, with section headers); the app's static menu when it sent none. */
export function useNavNodes() {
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
export function useActivePath(nodes: NavNode[]) {
  const { pathname } = useLocation()
  const matches = useMatches()
  // The catch-all route (`*`, the Not Found page) belongs to no menu link: without this check `/newsletter` lit Newsletters by its name.
  const notFound = matches.at(-1)?.params['*'] !== undefined
  return useMemo(() => (notFound ? undefined : findActiveNavPath(pathname, linkPaths(nodes), NAV_ACTIVE_FOR)), [notFound, pathname, nodes])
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
function SideNav({ place, onNavigate, collapsed = false, onExpand }: { place: string; onNavigate?: () => void; collapsed?: boolean; onExpand?: () => void }) {
  const { menu, nodes } = useNavNodes()
  const staticIcons = new Map(NAV_ITEMS.map(({ to, icon }) => [to, icon]))
  const activePath = useActivePath(nodes)
  return (
    <nav aria-label="Main" className={cn('flex min-h-0 flex-1 flex-col gap-0.5 overflow-x-hidden overflow-y-auto p-3', collapsed && 'items-center px-1')}>
      {nodes.map((node) => {
        if (collapsed) {
          if (node.type === 'header') return <hr key={node.key} className="my-2 w-6 border-line" />
          if (node.type === 'group') {
            const GroupIcon = navIcon(node.icon)
            return (
              <Tooltip key={node.key} text={node.label} side="right">
                <button id={`btn${place}NavGroup${toPascalCase(node.key)}`} type="button" aria-label={node.label} onClick={onExpand} className="flex size-10 items-center justify-center rounded-lg text-fg-muted transition-colors hover:bg-surface-muted hover:text-fg">
                  <GroupIcon className="size-5" aria-hidden />
                </button>
              </Tooltip>
            )
          }
          const LinkIcon = staticIcons.get(node.to) ?? navIcon(node.icon)
          return (
            <Tooltip key={node.key} text={node.label} side="right">
              <Link id={navLinkId(place, node.to)} to={node.to} aria-label={node.label} aria-current={node.to === activePath ? 'page' : undefined} className={cn(linkClass({ isActive: node.to === activePath }), 'size-10 justify-center px-0')}>
                <LinkIcon className="size-5" aria-hidden />
              </Link>
            </Tooltip>
          )
        }
        if (node.type === 'header') return <p key={node.key} className={cn('px-3 pb-1.5 text-xs font-medium uppercase tracking-wider text-fg-muted', nodes.indexOf(node) === 0 ? 'pt-1' : 'pt-5')}>{node.label}</p>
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

const COLLAPSE_KEY = 'cc.sidebarCollapsed'

/** The remembered sidebar state of this browser; expanded when storage is unavailable. */
function readCollapsed(): boolean {
  try {
    return window.localStorage.getItem(COLLAPSE_KEY) === '1'
  } catch {
    return false
  }
}

/** Remembers the sidebar state; a browser without storage simply forgets it. */
function writeCollapsed(value: boolean): void {
  try {
    window.localStorage.setItem(COLLAPSE_KEY, value ? '1' : '0')
  } catch {
    // storage unavailable: the state lasts for this visit only
  }
}

/** App shell with configurable navigation, app-specific header controls, theme, role switch and user menu. */
export function AppLayout({ headerActions }: AppLayoutProps) {
  const topNav = isTopNav(appConfig.navLayout)
  const mobile = useDisclosure()
  const [collapsed, setCollapsed] = useState(readCollapsed)
  const toggleCollapsed = () => {
    setCollapsed((value) => {
      writeCollapsed(!value)
      return !value
    })
  }
  const navigate = useNavigate()
  const navigation = useNavigation()
  const { user, roles, logout, login } = useSession()
  const { mode, toggle } = useTheme()
  const photo = useAccountPhoto()
  const organizationLogo = useBrandingLogo()
  const profilePath = appConfig.profilePath
  const changePasswordPath = appConfig.changePasswordPath
  const drawerRef = useRef<HTMLElement>(null)
  /** The slide-over menu is a real dialog: focus moves in, is trapped and returns to the Open Menu button; Escape closes it (it is navigation, not a form). */
  useDialogFocus(mobile.open, drawerRef, { onEscape: mobile.onClose })
  const closeMenu = mobile.onClose
  useEffect(() => {
    const wide = window.matchMedia('(min-width: 1024px)')
    const onChange = () => { if (wide.matches) closeMenu() }
    wide.addEventListener('change', onChange)
    return () => { wide.removeEventListener('change', onChange) }
  }, [closeMenu])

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

  const passwordItems: MenuItemDef[] = changePasswordPath
    ? [{ key: 'password', id: 'menuItemChangePassword', label: 'Change Password', icon: <KeyRound className="size-4" />, onSelect: () => { void navigate(changePasswordPath) } }]
    : []

  return (
    <div className={cn('flex min-h-dvh flex-col print:pl-0', !topNav && (collapsed ? 'lg:pl-[4.5rem]' : 'lg:pl-72'))}>
      <a
        id="lnkSkipToMain"
        href="#main-content"
        onClick={(e) => { e.preventDefault(); document.getElementById('main-content')?.focus() }}
        className="sr-only focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-[80] focus:rounded-lg focus:bg-primary-600 focus:px-4 focus:py-2 focus:text-sm focus:font-semibold focus:text-white focus:shadow-pop"
      >
        Skip To Main Content
      </a>
      {!topNav && (
        <aside className={cn('fixed inset-y-0 left-0 z-30 hidden flex-col border-r border-line bg-line-strong/15 shadow-[1px_0_6px_rgb(16_24_40/0.04)] dark:bg-surface transition-[width] duration-200 print:hidden lg:flex', collapsed ? 'w-[4.5rem]' : 'w-72')}>
          <div className={cn('flex h-16 shrink-0 items-center border-b border-line/60 bg-white shadow-[0_2px_12px_rgb(16_24_40/0.08)] dark:bg-surface', collapsed ? 'justify-center' : 'px-5')}><Brand place="Side" iconOnly={collapsed} /></div>
          <div className="flex min-h-0 flex-1 flex-col"><SideNav place="Side" collapsed={collapsed} onExpand={toggleCollapsed} /></div>
        </aside>
      )}

      {mobile.open && createPortal(
        <div className="fixed inset-0 z-40 lg:hidden">
          <div className="absolute inset-0 animate-fade-in bg-black/50" onClick={mobile.onClose} aria-hidden />
          <aside ref={drawerRef} id="dlgMainMenu" role="dialog" aria-modal="true" aria-label="Main Menu" tabIndex={-1} className="relative flex h-full w-72 max-w-[85vw] animate-slide-in flex-col bg-surface shadow-pop outline-none">
            <div className="flex h-16 shrink-0 items-center justify-between border-b border-line px-5">
              <Brand place="Mobile" />
              <IconButton id="ibtnCloseMenu" label="Close Menu" size="sm" icon={<X className="size-4" />} onClick={mobile.onClose} />
            </div>
            <SideNav place="Mobile" onNavigate={mobile.onClose} />
          </aside>
        </div>,
        document.body,
      )}

      <div className="sticky top-0 z-20 print:hidden">
        <header className={cn('relative z-30 flex h-16 items-center justify-between gap-3 border-b border-line/60 bg-white px-4 shadow-[0_2px_12px_rgb(16_24_40/0.08)] dark:bg-surface sm:px-6 lg:pr-8', topNav ? 'lg:pl-8' : 'lg:pl-2')}>
          <IconButton id="ibtnOpenMenu" label="Open Menu" icon={<Menu className="size-5" />} onClick={mobile.onOpen} tooltipSide="right" className="lg:hidden" />
          {topNav && <div className="hidden lg:block"><Brand place="Top" /></div>}
          {/* On a phone the organisation chip is hidden, so the header shows the app's mark beside the menu button (the Event app's mobile header). */}
          <div className="shrink-0 sm:hidden"><Brand place="Header" iconOnly /></div>
          {!topNav && <IconButton id="ibtnToggleSidebar" label={collapsed ? 'Expand Sidebar' : 'Collapse Sidebar'} icon={collapsed ? <PanelLeftOpen className="size-5" /> : <PanelLeftClose className="size-5" />} onClick={toggleCollapsed} tooltipSide="right" className="hidden lg:inline-flex" />}
          <div id="txtOrganizationName" className="hidden min-w-0 max-w-80 items-center gap-3 rounded-xl border border-line/70 bg-white px-3 py-1.5 text-sm font-semibold text-fg shadow-[0_1px_6px_rgb(16_24_40/0.06)] sm:flex dark:bg-surface-raised">
            {/* The organization's own logo (`appConfig.branding`) or, when it has none, a church tile. */}
            {organizationLogo
              ? <img id="imgOrganizationLogo" src={organizationLogo} alt="" className="size-9 shrink-0 rounded-lg bg-white object-contain p-0.5 ring-1 ring-line/70" />
              : <span className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-gradient-to-br from-primary-50 to-primary-100 text-primary-700 ring-1 ring-primary-200/60 dark:from-primary-950 dark:to-primary-900 dark:text-primary-300 dark:ring-primary-800"><Church className="size-[1.125rem]" aria-hidden /></span>}
            <span className="min-w-0 truncate leading-tight">{user?.organizationName ?? user?.parishName ?? user?.dioceseName ?? `All ${appConfig.moduleTitle}`}</span>
          </div>
          <div className="ml-auto flex items-center gap-2">
            {headerActions}
            <IconButton id="ibtnToggleTheme" label={mode === 'dark' ? 'Switch To Light Mode' : 'Switch To Dark Mode'} icon={mode === 'dark' ? <Sun className="size-5" /> : <Moon className="size-5" />} onClick={toggle} tooltipSide="left" />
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
              items={[...profileItems, ...passwordItems, ...roleItems, { key: 'out', id: 'menuItemSignOut', label: 'Sign Out', icon: <LogOut className="size-4" />, tone: 'danger', onSelect: () => { const cfrLoginUrl = getCfrSignOutTarget(); logout(); if (cfrLoginUrl) globalThis.location.replace(cfrLoginUrl); else void navigate('/login') } }]}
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
            <AppSwitcherSlot />
          </div>
        </header>
        {topNav && <TopNav />}
      </div>

      <main id="main-content" tabIndex={-1} className="w-full min-w-0 flex-1 px-3 py-3 outline-none sm:px-4 lg:px-4 print:p-0">
        {/* No outer card: the page's own headings and cards sit on the light page background. The shared loader shows while the next page chunk loads and while a page suspends. */}
        <div className="min-w-0">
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
