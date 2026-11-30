import { currentSeminaryId, currentStaff, hasGroup, isAdmin, roleLabelOf, staffName, writeAudit } from '../access'
import { TODAY } from '../clock'
import { db, nextId } from '../db'
import type { MenuKey, PermissionGroup, StaffMember, StaffRole } from '../model'
import { ok, refuse } from '../respond'

export type StaffStatus = 'Active' | 'Ended' | 'Future'

/** A row of the staff list: the record with its name, role and access status worked out. */
export interface StaffRow extends StaffMember {
  name: string
  roleLabel: string
  status: StaffStatus
}

export interface StaffInput {
  directoryId: number | null
  title: string
  firstName: string
  lastName: string
  email: string
  phone: string
  roles: StaffRole[]
  groups: PermissionGroup[]
  confidential: boolean
  startDate: string
  endDate: string | null
}

/** A person already in Catholic Connect (Add Staff can pick one instead of typing the name). */
export interface DirectoryPerson {
  id: number
  title: string
  firstName: string
  lastName: string
  email: string
  phone: string
}

/** The menus of the User Rights matrix (Administration is the Admin's own and is not ticked per person). */
export const RIGHT_MENUS: MenuKey[] = ['dashboard', 'admissions', 'seminarians', 'formation', 'evaluations', 'academics', 'internships', 'milestones', 'reports']

/** One row of User Rights: an Admin always has full permissions; any other staff member has the ticked menus and, separately, the Confidential Documents right. */
export interface UserRightRow {
  staffId: number
  name: string
  roleLabel: string
  admin: boolean
  rights: MenuKey[]
  confidential: boolean
}

export interface UserRightInput {
  staffId: number
  rights: MenuKey[]
  confidential: boolean
}

const DEFAULT_RIGHTS: Record<StaffRole, MenuKey[]> = {
  Admin: RIGHT_MENUS,
  Formator: ['dashboard', 'seminarians', 'formation', 'evaluations', 'internships', 'milestones', 'reports'],
  Faculty: ['dashboard', 'seminarians', 'evaluations', 'academics', 'milestones'],
}

/** The ticks a new role starts with: the Phase 0 role matrix. */
const defaultRights = (roles: StaffRole[]): MenuKey[] => RIGHT_MENUS.filter((key) => roles.some((role) => DEFAULT_RIGHTS[role].includes(key)))

export const statusOf = (member: Pick<StaffMember, 'startDate' | 'endDate'>): StaffStatus =>
  member.startDate > TODAY ? 'Future' : member.endDate !== null && member.endDate < TODAY ? 'Ended' : 'Active'

const ofSeminary = () => db.staff.filter((member) => member.seminaryIds.includes(currentSeminaryId()))

const toRow = (member: StaffMember): StaffRow => ({ ...member, name: staffName(member), roleLabel: roleLabelOf(member), status: statusOf(member) })

const canAdminister = () => hasGroup(currentStaff(), 'Administration')

export const staffApi = {
  list: () => ok(ofSeminary().map(toRow).sort((a, b) => a.lastName.localeCompare(b.lastName))),

  directory: () => ok<DirectoryPerson[]>(db.directory),

  save: (id: number | null, input: StaffInput) => {
    if (!canAdminister()) return refuse(403, 'You Need The Administration Group To Change Staff.')
    const email = input.email.trim().toLowerCase()
    if (db.staff.some((member) => member.id !== id && member.email.toLowerCase() === email && member.seminaryIds.includes(currentSeminaryId()))) return refuse(409, 'A Staff Member With This Email Already Exists.')
    const groups = input.roles.includes('Admin') ? input.groups : []
    if (id === null) {
      const member: StaffMember = {
        id: nextId(db.staff), title: input.title, firstName: input.firstName, lastName: input.lastName, email: input.email, phone: input.phone, roles: input.roles, groups,
        confidential: input.confidential, startDate: input.startDate, endDate: input.endDate, source: 'Added Here', seminaryIds: [currentSeminaryId()], menuRights: defaultRights(input.roles), courses: [],
      }
      db.staff.push(member)
      writeAudit('Create', `Staff · ${staffName(member)}`, `Added as ${roleLabelOf(member)}; invitation sent.`, 'Administration')
      return ok(member.id, 'Saved Successfully.')
    }
    const member = db.staff.find((item) => item.id === id)
    if (!member) return refuse(404, 'No Record Found.')
    if (member.id === currentStaff()?.id && !input.groups.includes('Administration')) return refuse(400, 'You Cannot Remove Your Own Administration Group.')
    const rolesChanged = member.roles.join() !== input.roles.join()
    Object.assign(member, { title: input.title, firstName: input.firstName, lastName: input.lastName, email: input.email, phone: input.phone, roles: input.roles, groups, confidential: input.confidential, startDate: input.startDate, endDate: input.endDate })
    if (rolesChanged) member.menuRights = defaultRights(input.roles)
    writeAudit('Edit', `Staff · ${staffName(member)}`, rolesChanged ? `Role set to ${roleLabelOf(member)}.` : 'Staff details changed.', 'Administration')
    return ok(member.id, 'Updated Successfully.')
  },

  endAccess: (id: number) => {
    if (!canAdminister()) return refuse(403, 'You Need The Administration Group To Change Staff.')
    const member = db.staff.find((item) => item.id === id)
    if (!member) return refuse(404, 'No Record Found.')
    if (member.id === currentStaff()?.id) return refuse(400, 'You Cannot End Your Own Access.')
    member.endDate = TODAY
    writeAudit('Edit', `Staff · ${staffName(member)}`, 'Access ended today.', 'Administration')
    return ok(null, 'Access Ended Successfully.')
  },

  resendInvitation: (id: number) => {
    const member = db.staff.find((item) => item.id === id)
    return member ? ok(null, 'Invitation Sent Successfully.') : refuse(404, 'No Record Found.')
  },

  rights: () => ok<UserRightRow[]>(ofSeminary()
    .filter((member) => member.roles.length > 0 && statusOf(member) !== 'Ended')
    .map((member) => ({ staffId: member.id, name: staffName(member), roleLabel: roleLabelOf(member), admin: isAdmin(member), rights: isAdmin(member) ? RIGHT_MENUS : member.menuRights.filter((key) => RIGHT_MENUS.includes(key)), confidential: member.confidential }))),

  saveRights: (rows: UserRightInput[]) => {
    if (!canAdminister()) return refuse(403, 'You Need The Administration Group To Change User Rights.')
    rows.forEach((row) => {
      const member = db.staff.find((item) => item.id === row.staffId)
      if (!member || isAdmin(member)) return
      member.menuRights = row.rights
      member.confidential = row.confidential
    })
    writeAudit('Edit', 'Staff And Rights · User Rights', 'User rights saved; they apply at the next sign-in.', 'Administration')
    return ok(null, 'Saved Successfully.')
  },
}
