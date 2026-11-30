import type { MenuEntry, SessionUser } from '@app/types/session'
import { useSession } from '@app/stores/sessionStore'
import { nowStamp } from './clock'
import { db, nextId } from './db'
import type { AuditAction, MenuKey, PermissionGroup, Seminarian, Seminary, StaffMember } from './model'

/**
 * Who is signed in and what they may use: the prototype's stand-in for the rights the Seminary API will send with the session. The sidebar is
 * built from the menu here (Phase 0 role matrix, narrowed by the ticks on User Rights), and the mock controllers check the same rules again.
 */

//#region Accounts
/** A person who can sign in: a staff member with a role, or a seminarian with an account. `key` is `staff-{id}` or `seminarian-{id}`. */
export interface Account {
  key: string
  kind: 'staff' | 'seminarian'
  refId: number
  name: string
  email: string
  roleLabel: string
  seminaryIds: number[]
}

export const staffName = (staff: Pick<StaffMember, 'title' | 'firstName' | 'lastName'>): string => [staff.title, staff.firstName, staff.lastName].filter(Boolean).join(' ')
export const seminarianName = (person: Pick<Seminarian, 'title' | 'firstName' | 'lastName'>): string => [person.title, person.firstName, person.lastName].filter(Boolean).join(' ')

/** The role as the top bar shows it: "Admin", "Formator", "Formator And Faculty". */
export const roleLabelOf = (staff: StaffMember): string => (staff.roles.length > 0 ? staff.roles.join(' And ') : 'No Role Yet')

/** Every person who can sign in today: staff with a role whose access has started and not ended, and seminarians with an account. */
export function signInAccounts(today: string): Account[] {
  const staff = db.staff
    .filter((member) => member.roles.length > 0 && member.startDate <= today && (member.endDate === null || member.endDate >= today))
    .map((member): Account => ({ key: `staff-${String(member.id)}`, kind: 'staff', refId: member.id, name: staffName(member), email: member.email, roleLabel: roleLabelOf(member), seminaryIds: member.seminaryIds }))
  const seminarians = db.seminarians
    .filter((person) => person.hasAccount)
    .map((person): Account => ({ key: `seminarian-${String(person.id)}`, kind: 'seminarian', refId: person.id, name: seminarianName(person), email: person.email, roleLabel: 'Seminarian', seminaryIds: [person.seminaryId] }))
  return [...staff, ...seminarians]
}
//#endregion

//#region Current User
const session = () => useSession.getState()

/** The id of the seminary the user is working in (0 before a seminary is chosen). */
export const currentSeminaryId = (): number => session().user?.dioceseId ?? 0

export const currentSeminary = (): Seminary | undefined => db.seminaries.find((seminary) => seminary.id === currentSeminaryId())

/** The staff record of the signed-in user, or undefined for a seminarian. */
export function currentStaff(): StaffMember | undefined {
  const key = session().user?.id ?? ''
  return key.startsWith('staff-') ? db.staff.find((member) => `staff-${String(member.id)}` === key) : undefined
}

/** The seminarian record of the signed-in user, or undefined for staff. */
export function currentSeminarian(): Seminarian | undefined {
  const key = session().user?.id ?? ''
  return key.startsWith('seminarian-') ? db.seminarians.find((person) => `seminarian-${String(person.id)}` === key) : undefined
}

export const isAdmin = (staff: StaffMember | undefined): boolean => staff?.roles.includes('Admin') ?? false

/** An Admin holding the permission group (`Administration` or `Formation Decisions`). */
export const hasGroup = (staff: StaffMember | undefined, group: PermissionGroup): boolean => isAdmin(staff) && (staff?.groups.includes(group) ?? false)

/** The name of the signed-in user for an activity entry or an audit row. */
export const currentUserName = (): string => session().user?.name ?? 'System'
//#endregion

//#region Menu
interface MenuDef {
  key: MenuKey | 'myHome' | 'myFormation' | 'myEvaluations' | 'myAcademics'
  featureId: number
  title: string
  route: string | null
  icon: string
}

const STAFF_MENU: MenuDef[] = [
  { key: 'dashboard', featureId: 1, title: 'Dashboard', route: '/', icon: 'LayoutDashboard' },
  { key: 'admissions', featureId: 2, title: 'Admissions', route: '/admissions', icon: 'UserPlus' },
  { key: 'seminarians', featureId: 3, title: 'Seminarians', route: '/seminarians', icon: 'UsersRound' },
  { key: 'formation', featureId: 4, title: 'Formation', route: '/formation', icon: 'ListChecks' },
  { key: 'evaluations', featureId: 5, title: 'Evaluations', route: '/evaluations', icon: 'ClipboardCheck' },
  { key: 'academics', featureId: 6, title: 'Academics', route: '/academics', icon: 'GraduationCap' },
  { key: 'internships', featureId: 7, title: 'Internships', route: '/internships', icon: 'Briefcase' },
  { key: 'milestones', featureId: 8, title: 'Milestones', route: '/milestones', icon: 'BookMarked' },
  { key: 'reports', featureId: 9, title: 'Reports', route: '/reports', icon: 'FileText' },
]

const ADMINISTRATION_PAGES = [
  { featureId: 11, title: 'Seminary Profile', route: '/seminary-profile' },
  { featureId: 12, title: 'Staff And Rights', route: '/staff-rights' },
  { featureId: 13, title: 'Settings', route: '/settings' },
  { featureId: 14, title: 'Audit Log', route: '/audit-log' },
]

const SEMINARIAN_MENU: MenuDef[] = [
  { key: 'myHome', featureId: 20, title: 'My Home', route: '/my-home', icon: 'House' },
  { key: 'myFormation', featureId: 21, title: 'My Formation', route: '/my-formation', icon: 'ListChecks' },
  { key: 'myEvaluations', featureId: 22, title: 'My Evaluations', route: '/my-evaluations', icon: 'ClipboardCheck' },
  { key: 'myAcademics', featureId: 23, title: 'My Academics', route: '/my-academics', icon: 'GraduationCap' },
]

/** The menus a non-Admin role may only read: Faculty reads the seminarians (summary), a Formator views the internships. */
const readOnlyFor = (staff: StaffMember, key: MenuKey): boolean =>
  (key === 'seminarians' && !staff.roles.includes('Formator')) || (key === 'internships' && !isAdmin(staff))

const entry = (def: MenuDef, sortOrder: number, accessRight: 1 | 2 = 1): MenuEntry =>
  ({ featureId: def.featureId, parentId: null, title: def.title, kind: 1, routePath: def.route, icon: def.icon, sortOrder, accessRight })

/**
 * The sidebar of a staff member: an Admin has every menu (Administration only with the Administration group); a Formator or Faculty member has the
 * menus ticked for them on User Rights (filled from the Phase 0 role matrix when the person is added).
 */
function staffMenu(staff: StaffMember): MenuEntry[] {
  const admin = isAdmin(staff)
  const menu = STAFF_MENU.filter((def) => admin || staff.menuRights.includes(def.key as MenuKey))
    .map((def, index) => entry(def, index + 1, !admin && readOnlyFor(staff, def.key as MenuKey) ? 2 : 1))
  if (hasGroup(staff, 'Administration')) {
    menu.push({ featureId: 10, parentId: null, title: 'Administration', kind: 1, routePath: null, icon: 'Settings', sortOrder: 50, accessRight: 1 })
    ADMINISTRATION_PAGES.forEach((page, index) => menu.push({ featureId: page.featureId, parentId: 10, title: page.title, kind: 2, routePath: page.route, icon: null, sortOrder: 51 + index, accessRight: 1 }))
  }
  return menu
}

/** The menu of an account in a seminary. */
export function menuOf(account: Account): MenuEntry[] {
  if (account.kind === 'seminarian') return SEMINARIAN_MENU.map((def, index) => entry(def, index + 1))
  const staff = db.staff.find((member) => member.id === account.refId)
  return staff ? staffMenu(staff) : []
}

/** The session user the top bar shows: the seminary is kept in `dioceseId` / `dioceseName` (the shared "Organization" box). */
export function sessionUserOf(account: Account, seminary: Seminary | undefined): SessionUser {
  return { id: account.key, name: account.name, email: account.email, role: account.roleLabel, dioceseId: seminary?.id, dioceseName: seminary?.name }
}
//#endregion

//#region Audit
/** Writes a row of the Audit Log for the signed-in user (the permission group they used, when they used one). */
export function writeAudit(action: AuditAction, record: string, details: string, group: PermissionGroup | '-' = '-'): void {
  const staff = currentStaff()
  db.audit.unshift({
    id: nextId(db.audit), seminaryId: currentSeminaryId(), at: nowStamp(), user: currentUserName(),
    role: staff ? roleLabelOf(staff) : 'Seminarian', group, action, record, details,
  })
}
//#endregion
