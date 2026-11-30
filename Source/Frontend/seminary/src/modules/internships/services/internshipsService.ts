import { internshipsApi } from '@prototype/api/internshipsApi'
import type { NewSiteInput, PlacementInput, SupervisorEvaluation } from '../types/Internships.types'

/** Internships: placements, weekly logs and supervisor evaluations. Answers from the prototype layer until the Seminary API exists. */
export const internshipsService = {
  list: () => internshipsApi.list(),
  get: (id: number) => internshipsApi.get(id),
  lookups: () => internshipsApi.lookups(),
  addSite: (input: NewSiteInput) => internshipsApi.addSite(input),
  save: (id: number | null, input: PlacementInput) => internshipsApi.save(id, input),
  simulateSponsorApproved: (id: number) => internshipsApi.simulateSponsorApproved(id),
  start: (id: number) => internshipsApi.start(id),
  simulateLogConfirmed: (id: number, logId: number) => internshipsApi.simulateLogConfirmed(id, logId),
  resendLink: (id: number, kind: SupervisorEvaluation['kind']) => internshipsApi.resendLink(id, kind),
  attachExternal: (id: number, kind: SupervisorEvaluation['kind'], attachment: string) => internshipsApi.attachExternal(id, kind, attachment),
  simulateSupervisorSubmitted: (id: number, kind: SupervisorEvaluation['kind']) => internshipsApi.simulateSupervisorSubmitted(id, kind),
  markReviewed: (id: number, comment: string, attachToEvaluation: boolean) => internshipsApi.markReviewed(id, comment, attachToEvaluation),
}
