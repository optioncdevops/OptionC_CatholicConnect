import { milestonesApi, type CeremonyInput, type DecisionInput } from '@prototype/api/milestonesApi'
import type { MilestoneVote } from '@prototype'

/** Milestones: petitions, votes, Send To Sponsor, decisions and ceremonies. Answers from the prototype layer until the Seminary API exists. */
export const milestonesService = {
  list: () => milestonesApi.list(),
  get: (id: number) => milestonesApi.get(id),
  setDocument: (id: number, key: string, received: boolean) => milestonesApi.setDocument(id, key, received),
  setVoting: (id: number, open: boolean) => milestonesApi.setVoting(id, open),
  vote: (id: number, vote: MilestoneVote, comment: string) => milestonesApi.vote(id, vote, comment),
  sendToSponsor: (id: number, recommendation: string) => milestonesApi.sendToSponsor(id, recommendation),
  recordDecision: (id: number, input: DecisionInput) => milestonesApi.recordDecision(id, input),
  recordCeremony: (id: number, input: CeremonyInput) => milestonesApi.recordCeremony(id, input),
}
