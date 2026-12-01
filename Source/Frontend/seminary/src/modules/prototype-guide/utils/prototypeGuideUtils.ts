import type { GuideScenario, GuideStep } from '../types/PrototypeGuide.types'

const REYES = { accountKey: 'staff-1', person: 'Fr. Michael Reyes (Admin)' }
const SHAW = { accountKey: 'staff-2', person: 'Mrs. Linda Shaw (Admin, Administration only)' }
const GRANT = { accountKey: 'staff-3', person: 'Fr. Thomas Grant (Formator)' }
const KELLER = { accountKey: 'staff-4', person: 'Dr. Anne Keller (Faculty)' }
const BRENNAN = { accountKey: 'staff-5', person: 'Fr. Paul Brennan (Formator And Faculty)' }
const MILLER = { accountKey: 'seminarian-1', person: 'John Miller (Seminarian)' }

const step = (key: string, who: { accountKey: string; person: string }, page: string, path: string, action: string): GuideStep => ({ key, ...who, page, path, action })

/** The demo scenarios of the Prototype Guide, step by step with the role switches. The data resets on reload, so a scenario is walked in one visit. */
export const GUIDE_SCENARIOS: readonly GuideScenario[] = [
  {
    key: 'admit', title: '1. Admit A Seminarian, Then Assign A Formator', phases: 'Admissions (Phase 3), Formation (Phase 5)',
    steps: [
      step('admit1', SHAW, 'Admissions', '/admissions', 'Open Luke Brennan (Ready): the checklist can be updated, but Accept and Return are hidden (no Formation Decisions).'),
      step('admit2', REYES, 'Admissions', '/admissions', 'Open Luke Brennan and click Accept: start date, Propaedeutic, Propaedeutic Year. The sponsor is notified.'),
      step('admit3', REYES, 'Formation', '/formation', 'Find Luke Brennan in the grid and pick Fr. Thomas Grant in his Formator dropdown.'),
    ],
  },
  {
    key: 'evaluation', title: "2. John Miller's Annual Evaluation, From Open Cycle To Released", phases: 'Evaluations (Phase 6), My Evaluations (Phase 10)',
    steps: [
      step('eval1', MILLER, 'My Evaluations', '/my-evaluations', 'Fill in the self-evaluation (four dimensions) and Submit.'),
      step('eval2', GRANT, 'Evaluations', '/evaluations', "Open John Miller's draft, complete the four dimensions, Save Draft, then Submit For Review."),
      step('eval3', BRENNAN, 'Evaluations', '/evaluations', "John Miller's row shows a lock: as his spiritual director he cannot comment or vote (the attempt is logged)."),
      step('eval4', KELLER, 'Evaluations', '/evaluations', 'Comment and vote in the faculty review.'),
      step('eval5', REYES, 'Evaluations', '/evaluations', 'Close Review, choose the Recommendation and Sign.'),
      step('eval6', MILLER, 'My Evaluations', '/my-evaluations', 'Read the report and Sign As Read (or Refuse To Sign with a response).'),
      step('eval7', REYES, 'Evaluations', '/evaluations', 'Release: the checklist shows the signatures and the consent form; the report goes to the Bishop of Cleveland.'),
    ],
  },
  {
    key: 'advance', title: '3. Daniel Ortiz From Propaedeutic To Discipleship', phases: 'Formation (Phase 5)',
    steps: [
      step('advance1', GRANT, 'Formation', '/formation', 'Daniel Ortiz has a released "Advance": Propose Next Stage (Discipleship, College I).'),
      step('advance2', REYES, 'Formation', '/formation', 'Approve the proposal in the pending proposals; his stage history and the profile follow.'),
    ],
  },
  {
    key: 'internship', title: '4. An Internship From Proposed To Reviewed', phases: 'Internships (Phase 8)',
    steps: [
      step('intern1', REYES, 'Internships', '/internships', 'New Placement for a seminarian (Proposed), then Simulate: Sponsor Approved Site and Start Placement.'),
      step('intern2', MILLER, 'My Formation', '/my-formation', 'Add a weekly log to his running placement (pending the supervisor).'),
      step('intern3', REYES, 'Internships', '/internships', 'Simulate: Supervisor Confirmed and Simulate: Supervisor Submitted Final, then Mark Reviewed with "Attach to annual evaluation".'),
    ],
  },
  {
    key: 'lector', title: '5. A Lector Petition To The Ceremony', phases: 'Milestones (Phase 9), My Formation (Phase 10)',
    steps: [
      step('lector1', MILLER, 'My Formation', '/my-formation', 'His Lector petition is in Voting (the next eligible milestone is offered for a new petition).'),
      step('lector2', GRANT, 'Milestones', '/milestones', "Open John Miller's Lector petition and vote."),
      step('lector3', REYES, 'Milestones', '/milestones', 'Close Voting, write the recommendation, Send To Sponsor, Record Decision (Called), then Record Ceremony (Received).'),
    ],
  },
  {
    key: 'leave', title: '6. A Leave Of Absence And The Return', phases: 'Seminarians (Phase 4)',
    steps: [
      step('leave1', REYES, 'Seminarians', '/seminarians', 'Open a seminarian, Change Status: Leave Of Absence (reason, summary, expected return); the status shows "Leave - Awaiting Sponsor".'),
      step('leave2', REYES, 'Seminarians', '/seminarians', 'Change Status: Return From Leave; the days of leave pause his time in stage on the Formation tab.'),
    ],
  },
]

/** The final QA checklist of Phase 11. */
export const QA_ITEMS: readonly string[] = [
  'The role-versus-menu matrix of Phase 0 is enforced in the menus and by the address bar (Access Denied).',
  'An Admin with only Administration never sees a formation-decision button; an Admin with only Formation Decisions never sees Staff And Rights or Settings.',
  "A spiritual director is excluded from his directee's evaluations and milestone votes, and the refused attempts are written to the Audit Log.",
  'Psychological reports are locked without the Confidential Documents right; every view is written to the Audit Log.',
  'A seminarian sees only himself and never votes, comments or faculty notes.',
  'The owner fields of the seminary are never editable (only Acutis changes them).',
  'Nothing in the Diocese, Congregation, Acutis or Parish portal folders, routes, styles or shared components was changed.',
]
