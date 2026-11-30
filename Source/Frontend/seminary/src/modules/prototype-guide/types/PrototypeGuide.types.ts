/** One step of a demo scenario: the person to view the portal as, the page to open and what to do there. */
export interface GuideStep {
  key: string
  /** The prototype account (`staff-1`, `seminarian-1`). */
  accountKey: string
  person: string
  page: string
  path: string
  action: string
}

/** A demo scenario of the Prototype Guide. */
export interface GuideScenario {
  key: string
  title: string
  phases: string
  steps: GuideStep[]
}
