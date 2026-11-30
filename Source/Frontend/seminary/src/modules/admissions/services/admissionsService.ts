import { admissionsApi, type AcceptInput, type ApplicationInput, type ChecklistChange, type DuplicateMatch } from '@prototype'

/** Admissions: applications sent by a sponsor (Send To Seminary) or added from paper. Answers from the prototype layer until the Seminary API exists. */
export const admissionsService = {
  list: () => admissionsApi.list(),
  get: (id: number) => admissionsApi.get(id),
  lookups: () => admissionsApi.lookups(),
  findDuplicates: (input: Pick<ApplicationInput, 'firstName' | 'lastName' | 'dateOfBirth' | 'email'>) => admissionsApi.findDuplicates(input),
  create: (input: ApplicationInput, linkedTo: DuplicateMatch | null) => admissionsApi.create(input, linkedTo),
  updateChecklist: (id: number, key: string, change: ChecklistChange) => admissionsApi.updateChecklist(id, key, change),
  openDocument: (id: number, key: string) => admissionsApi.openDocument(id, key),
  accept: (id: number, input: AcceptInput) => admissionsApi.accept(id, input),
  returnToSponsor: (id: number, reason: string) => admissionsApi.returnToSponsor(id, reason),
}
