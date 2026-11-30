export type { FormationStage, Seminary, SeminaryProfileInput, SeminaryType } from '@prototype'

/** The form of Seminary Profile: the editable details, plus the owner's fields shown locked. */
export interface SeminaryProfileValues {
  name: string
  abbreviation: string
  type: string
  stagesOffered: string[]
  address: string
  city: string
  state: string
  country: string
  phone: string
  email: string
  website: string
  academicYear: string
  ownerType: string
  owner: string
  province: string
  locatedIn: string
  status: string
}
