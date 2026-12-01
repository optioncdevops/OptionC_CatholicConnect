import type { FacultyVote } from '@prototype'
import { evaluationsApi, type DraftInput, type OpenCycleInput } from '@prototype/api/evaluationsApi'

/** Evaluations: cycles, drafts, faculty review, signatures and release. Answers from the prototype layer until the Seminary API exists. */
export const evaluationsService = {
  list: () => evaluationsApi.list(),
  get: (id: number) => evaluationsApi.get(id),
  attemptLocked: (id: number) => evaluationsApi.attemptLocked(id),
  openCycleLookups: () => evaluationsApi.openCycleLookups(),
  openCycle: (input: OpenCycleInput) => evaluationsApi.openCycle(input),
  saveDraft: (id: number, input: DraftInput) => evaluationsApi.saveDraft(id, input),
  submit: (id: number, input: DraftInput) => evaluationsApi.submit(id, input),
  waiveSelf: (id: number, reason: string) => evaluationsApi.waiveSelf(id, reason),
  comment: (id: number, text: string) => evaluationsApi.comment(id, text),
  vote: (id: number, vote: FacultyVote, comment: string) => evaluationsApi.vote(id, vote, comment),
  closeReview: (id: number) => evaluationsApi.closeReview(id),
  sendBack: (id: number, comments: string) => evaluationsApi.sendBack(id, comments),
  sign: (id: number, recommendation: string) => evaluationsApi.sign(id, recommendation),
  simulateRead: (id: number, refused: boolean, response: string) => evaluationsApi.simulateRead(id, refused, response),
  release: (id: number) => evaluationsApi.release(id),
  createCorrection: (id: number) => evaluationsApi.createCorrection(id),
}
