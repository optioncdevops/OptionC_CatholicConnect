import { currentSeminary, currentStaff, hasGroup, writeAudit } from '../access'
import type { FormationStage, Seminary, SeminaryType } from '../model'
import { ok, refuse } from '../respond'

/** What the Admin may change on Seminary Profile; the owner, province, "located in" and status are set by the owner (only Acutis changes them). */
export interface SeminaryProfileInput {
  name: string
  abbreviation: string
  type: SeminaryType
  stagesOffered: FormationStage[]
  address: string
  city: string
  state: string
  country: string
  phone: string
  email: string
  website: string
  academicYear: string
}

export const seminaryApi = {
  current: () => {
    const seminary = currentSeminary()
    return seminary ? ok<Seminary>(seminary) : refuse(404, 'No Record Found.')
  },
  save: (input: SeminaryProfileInput) => {
    const seminary = currentSeminary()
    if (!seminary) return refuse(404, 'No Record Found.')
    if (!hasGroup(currentStaff(), 'Administration')) return refuse(403, 'You Need The Administration Group To Change The Seminary Profile.')
    const stagesOffered: FormationStage[] = input.type === 'Minor Seminary' ? ['Minor Seminary Pathway'] : input.stagesOffered
    Object.assign(seminary, input, { stagesOffered })
    writeAudit('Edit', 'Seminary Profile', 'Seminary details changed.', 'Administration')
    return ok(null, 'Saved Successfully.')
  },
}
