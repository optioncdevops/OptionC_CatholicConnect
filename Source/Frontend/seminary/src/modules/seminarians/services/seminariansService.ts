import { seminariansApi, type ChangeStatusInput } from '@prototype/api/seminariansApi'

/** Seminarians: the list, the profile and Change Status. Answers from the prototype layer until the Seminary API exists. */
export const seminariansService = {
  list: () => seminariansApi.list(),
  get: (id: number) => seminariansApi.get(id),
  lookups: () => seminariansApi.lookups(),
  changeStatus: (id: number, input: ChangeStatusInput) => seminariansApi.changeStatus(id, input),
  simulateLeaveApproved: (id: number) => seminariansApi.simulateLeaveApproved(id),
  openDocument: (id: number, key: string) => seminariansApi.openDocument(id, key),
}
