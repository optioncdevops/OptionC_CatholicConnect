import type { LucideIcon } from 'lucide-react'
import { BookOpen, Briefcase, Church, Globe, House, IdCard, LayoutDashboard, Landmark, School, UserCheck, Users } from 'lucide-react'
import type { MenuAccessRight, MenuEntry } from '@app/types/session'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
  /** Section title shown above the first item of the section in the sidebar. */
  section?: string
}

/** One page of the portal's static menu: its route, icon name (`navIcons.ts`) and the right of each role (1 Provincial, 2 Local Superior); a role without a right does not see it. */
interface PortalMenuItem {
  featureId: number
  title: string
  routePath: string
  icon: string
  section: string
  rights: Readonly<Partial<Record<number, MenuAccessRight>>>
}

/**
 * The static menu of the Congregation portal by role (README 10.2): Dashboard, Dioceses, Houses, Members, Formation, Assignments, Away & Abroad, Works, Parishes,
 * Users (Provincial), My Profile. A Local Superior sees only the screens of the own house (README 10.1): Houses and Members to update, Formation and Away & Abroad to
 * edit, Assignments read only; adding, transferring and assigning members stay with the Provincial. The API checks every right again (the server is authoritative).
 */
const PORTAL_MENU: readonly PortalMenuItem[] = Object.freeze([
  { featureId: 1, title: 'Dashboard', routePath: '/', icon: 'LayoutDashboard', section: 'Overview', rights: { 1: 1, 2: 1 } },
  { featureId: 2, title: 'Dioceses', routePath: '/dioceses', icon: 'Landmark', section: 'Congregation', rights: { 1: 2 } },
  { featureId: 3, title: 'Houses', routePath: '/houses', icon: 'House', section: 'Congregation', rights: { 1: 1, 2: 1 } },
  { featureId: 4, title: 'Members', routePath: '/members', icon: 'Users', section: 'Congregation', rights: { 1: 1, 2: 1 } },
  { featureId: 5, title: 'Formation', routePath: '/formation', icon: 'BookOpen', section: 'Congregation', rights: { 1: 1, 2: 1 } },
  { featureId: 6, title: 'Assignments', routePath: '/assignments', icon: 'Briefcase', section: 'Congregation', rights: { 1: 1, 2: 2 } },
  { featureId: 7, title: 'Away & Abroad', routePath: '/away-and-abroad', icon: 'Globe', section: 'Congregation', rights: { 1: 1, 2: 1 } },
  { featureId: 8, title: 'Works', routePath: '/works', icon: 'School', section: 'Congregation', rights: { 1: 1 } },
  { featureId: 9, title: 'Parishes', routePath: '/parishes', icon: 'Church', section: 'Congregation', rights: { 1: 1 } },
  { featureId: 10, title: 'Users', routePath: '/users', icon: 'UserCheck', section: 'Administration', rights: { 1: 1 } },
  { featureId: 11, title: 'My Profile', routePath: '/profile', icon: 'IdCard', section: 'Administration', rights: { 1: 1, 2: 1 } },
])

const ROLE_NAMES: Readonly<Record<number, string>> = Object.freeze({ 1: 'Provincial', 2: 'Local Superior' })

/** The display name of a portal role ('' for a role the portal does not know). */
export const roleName = (role: number): string => ROLE_NAMES[role] ?? ''

/** The menu of a role as the shared layout reads it (`buildNav`, `useFeatureAccess`): a section header before the first page of each section. */
export const menuForRole = (role: number): MenuEntry[] => {
  const pages = PORTAL_MENU.filter((item) => item.rights[role] !== undefined)
  const sections = [...new Set(pages.map((item) => item.section))]
  return sections.flatMap((section, sectionIndex): MenuEntry[] => [
    { featureId: 100 + sectionIndex, parentId: null, title: section, kind: 0, routePath: null, icon: null, sortOrder: (sectionIndex + 1) * 100, accessRight: 2 },
    ...pages
      .filter((item) => item.section === section)
      .map((item): MenuEntry => ({
        featureId: item.featureId, parentId: null, title: item.title, kind: 1, routePath: item.routePath, icon: item.icon, sortOrder: (sectionIndex + 1) * 100 + item.featureId, accessRight: item.rights[role] ?? 2,
      })),
  ])
}

/** The routes of the menu pages (the pages ask `useFeatureAccess` with these). */
export const PORTAL_PATHS = Object.freeze({
  dashboard: '/',
  dioceses: '/dioceses',
  houses: '/houses',
  members: '/members',
  formation: '/formation',
  assignments: '/assignments',
  absences: '/away-and-abroad',
  works: '/works',
  parishes: '/parishes',
  users: '/users',
  profile: '/profile',
} as const)

const ICONS: Readonly<Record<string, LucideIcon>> = { LayoutDashboard, Landmark, House, Users, BookOpen, Briefcase, Globe, School, Church, UserCheck, IdCard }

/** The full static menu (the Provincial's), used by the layout only when no session menu is stored. */
export const NAV_ITEMS: NavItem[] = PORTAL_MENU.map((item) => ({ label: item.title, to: item.routePath, icon: ICONS[item.icon] ?? LayoutDashboard, section: item.section }))
