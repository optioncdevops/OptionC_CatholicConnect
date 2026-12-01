import { staffApi, type StaffInput, type UserRightInput } from '@prototype'

/** Staff And Rights: the staff of the seminary and their user rights. Answers from the prototype layer until the Seminary API exists. */
export const staffRightsService = {
  list: () => staffApi.list(),
  directory: () => staffApi.directory(),
  save: (id: number | null, input: StaffInput) => staffApi.save(id, input),
  endAccess: (id: number) => staffApi.endAccess(id),
  resendInvitation: (id: number) => staffApi.resendInvitation(id),
  rights: () => staffApi.rights(),
  saveRights: (rows: UserRightInput[]) => staffApi.saveRights(rows),
}
