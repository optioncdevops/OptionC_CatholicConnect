import { myApi, type MyPetitionInput, type MySelfEvaluationInput, type MySignInput, type MyWeeklyLogInput } from '@prototype/api/myApi'

/** The seminarian's own pages. Answers from the prototype layer until the Seminary API exists. */
export const myPortalService = {
  home: () => myApi.home(),
  formation: () => myApi.formation(),
  addWeeklyLog: (input: MyWeeklyLogInput) => myApi.addWeeklyLog(input),
  submitPetition: (input: MyPetitionInput) => myApi.submitPetition(input),
  signConsent: (typedName: string) => myApi.signConsent(typedName),
  revokeConsent: () => myApi.revokeConsent(),
  evaluations: () => myApi.evaluations(),
  selfEvaluation: (id: number) => myApi.selfEvaluation(id),
  saveSelfEvaluation: (id: number, input: MySelfEvaluationInput, submit: boolean) => myApi.saveSelfEvaluation(id, input, submit),
  report: (id: number) => myApi.report(id),
  signReport: (id: number, input: MySignInput) => myApi.signReport(id, input),
  academics: () => myApi.academics(),
}
