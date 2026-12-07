/** A row of `Staff/GetUserRights` (`UserRightResult`): the feature ids are comma separated. */
export interface UserRightResultRow {
  staffId: number
  name: string
  isAdmin: boolean
  isFormator: boolean
  isFaculty: boolean
  isAdministrator: boolean
  hasConfidentialDocuments: boolean
  featureIds: string
  readOnlyFeatureIds: string
}

/** A line of the User Rights matrix as the page edits it. */
export interface UserRightRow {
  staffId: number
  name: string
  roleLabel: string
  /** The Administrator's line is shown with every right and never sent. */
  administrator: boolean
  featureIds: number[]
  readOnlyFeatureIds: number[]
  confidential: boolean
}

/** A line of `Staff/SaveUserRights` (`UserRightRowDTO`). */
export interface UserRightInput {
  staffId: number
  featureIds: number[]
  readOnlyFeatureIds: number[]
  confidential: boolean
}
