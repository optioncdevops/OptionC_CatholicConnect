import { currentSeminarian, currentStaff, roleLabelOf, writeAudit } from '../access'
import { ok, refuse } from '../respond'

export interface MyProfile {
  title: string
  firstName: string
  lastName: string
  email: string
  phone: string
  role: string
}

export interface MyProfileInput {
  firstName: string
  lastName: string
  phone: string
}

export const profileApi = {
  get: () => {
    const staff = currentStaff()
    if (staff) return ok<MyProfile>({ title: staff.title, firstName: staff.firstName, lastName: staff.lastName, email: staff.email, phone: staff.phone, role: roleLabelOf(staff) })
    const person = currentSeminarian()
    if (person) return ok<MyProfile>({ title: person.title, firstName: person.firstName, lastName: person.lastName, email: person.email, phone: '', role: 'Seminarian' })
    return refuse(401, 'Your Session Has Ended. Please Sign In Again.')
  },
  save: (input: MyProfileInput) => {
    const staff = currentStaff()
    if (staff) Object.assign(staff, input)
    const person = currentSeminarian()
    if (person) Object.assign(person, { firstName: input.firstName, lastName: input.lastName })
    writeAudit('Edit', 'My Profile', 'Own contact details changed.')
    return ok(null, 'Saved Successfully.')
  },
  changePassword: (currentPassword: string) => (currentPassword.trim() === '' ? refuse(400, 'The Current Password Is Incorrect.') : ok(null, 'Password Changed Successfully.')),
}
