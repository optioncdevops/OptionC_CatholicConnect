import { formationApi } from '@prototype/api/formationApi'
import type { FormationStage, ProposeInput, SkipInput, SpiritualDirectorInput, YearLevelChange } from '../types/Formation.types'

/** Formation: the grid, stage proposals and approvals, Formators, spiritual directors and year levels. Answers from the prototype layer until the Seminary API exists. */
export const formationService = {
  get: () => formationApi.get(),
  checks: (seminarianId: number, toStage: FormationStage) => formationApi.checks(seminarianId, toStage),
  propose: (input: ProposeInput) => formationApi.propose(input),
  approve: (id: number) => formationApi.approve(id),
  reject: (id: number, reason: string) => formationApi.reject(id, reason),
  assignFormator: (seminarianIds: number[], formatorId: number) => formationApi.assignFormator(seminarianIds, formatorId),
  recordSpiritualDirector: (seminarianId: number, input: SpiritualDirectorInput) => formationApi.recordSpiritualDirector(seminarianId, input),
  setYearLevels: (changes: YearLevelChange[]) => formationApi.setYearLevels(changes),
  skipStage: (input: SkipInput) => formationApi.skipStage(input),
}
