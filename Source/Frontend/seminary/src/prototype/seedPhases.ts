import type {
  CourseOffering, DimensionEntry, EvaluationCycle, EvaluationRecord, EvaluationStatus, FormationStage, MilestoneName, Petition, PetitionDocument, Placement, Semester, Seminarian,
  SeminarianRecord, StageProposal, SupervisorEvaluation, TranscriptRelease, WeeklyLog,
} from './model'
import { buildChecklist } from './seedChecklist'

/**
 * Seed data of Phases 4 to 11: the seminarian records, stage proposals, evaluations, academics, internships and milestone petitions. The mock scenarios of
 * the prototype prompts are here: Daniel Ortiz released "Advance", Peter Novak 27 philosophy credits, James O'Connor deacon since June 2026, a pending
 * proposal from Fr. Thomas Grant, an evaluation in every status, John Miller's Lector petition in voting, Br. Luke's diaconate blocked by perpetual vows.
 */

//#region Seminarian Records
const PPF: FormationStage[] = ['Propaedeutic', 'Discipleship', 'Configuration', 'Vocational Synthesis']
const EARLIER_LEVEL: Record<string, string> = { Propaedeutic: 'Propaedeutic Year', Discipleship: 'Pre-Theology II', Configuration: 'Theology III' }
const STAGE_YEARS: Record<string, number> = { Propaedeutic: 1, Discipleship: 2, Configuration: 3 }

/** The stage history of a seminarian: the earlier PPF stages (built back from the current one) and the current stage, open. */
function stageHistory(stage: FormationStage, yearLevel: string, start: string, end: string | null = null): SeminarianRecord['stageHistory'] {
  if (stage === 'Minor Seminary Pathway') return [{ stage, yearLevel, start, end, pausedDays: 0 }]
  const entries: SeminarianRecord['stageHistory'] = []
  let year = Number.parseInt(start.slice(0, 4), 10)
  for (let index = PPF.indexOf(stage) - 1; index >= 0; index--) {
    const earlier = PPF[index] ?? 'Propaedeutic'
    const from = year - (STAGE_YEARS[earlier] ?? 1)
    entries.unshift({ stage: earlier, yearLevel: EARLIER_LEVEL[earlier] ?? '', start: `${String(from)}-08-15`, end: `${String(year)}-05-20`, pausedDays: 0 })
    year = from
  }
  entries.push({ stage, yearLevel, start, end, pausedDays: 0 })
  return entries
}

const NO_MILESTONES: SeminarianRecord['milestones'] = { Candidacy: null, Lector: null, Acolyte: null, Diaconate: null, Priesthood: null }

/** The record of a seminarian with the defaults of a new admission; `overrides` sets what differs. Admissions (Accept) uses it for a new seminarian. */
export function recordFor(person: Seminarian, stageStart: string, overrides: Partial<SeminarianRecord> = {}): SeminarianRecord {
  return {
    seminarianId: person.id, phone: `(440) 555-${String(1200 + person.id)}`, address: `${String(100 + person.id * 7)} Main Street`, city: 'Cleveland', state: 'Ohio', parish: 'St. John Cathedral, Cleveland',
    baptismDate: `${person.dateOfBirth.slice(0, 4)}-${person.dateOfBirth.slice(5, 7)}-28`, confirmationDate: `${String(Number.parseInt(person.dateOfBirth.slice(0, 4), 10) + 15)}-05-10`,
    guardian: null, consent: 'Signed', consentDate: '2026-08-20', stageHistory: stageHistory(person.stage, person.yearLevel, stageStart),
    spiritualDirectorStart: person.spiritualDirector ? '2025-09-01' : null, spiritualDirectorEnd: null, documents: buildChecklist([]),
    history: [{ at: `${stageStart}T09:00:00`, by: 'Fr. Michael Reyes', text: `In ${person.stage} (${person.yearLevel}).` }],
    leave: null, priorCredits: { philosophy: 0, theology: 0 }, religiousPath: null, milestones: { ...NO_MILESTONES }, perpetualVows: null, celibacyPromise: false, transition: null,
    ...overrides,
  }
}

/** Where each seminarian's current stage started, and what differs from the defaults. */
const RECORD_SEED: Record<number, { start: string; overrides?: Partial<SeminarianRecord> }> = {
  1: { start: '2026-08-17', overrides: { parish: 'St. Ann, Cleveland Heights', priorCredits: { philosophy: 30, theology: 9 }, milestones: { ...NO_MILESTONES, Candidacy: '2026-03-19' }, spiritualDirectorStart: '2024-09-01' } },
  2: { start: '2025-08-18', overrides: { city: 'Toledo', parish: 'Rosary Cathedral, Toledo', priorCredits: { philosophy: 21, theology: 9 } } },
  3: {
    start: '2025-08-18',
    overrides: {
      city: 'Notre Dame', state: 'Indiana', parish: 'Holy Cross Novitiate', priorCredits: { philosophy: 30, theology: 15 }, religiousPath: ['Postulancy', 'Novitiate', 'Temporary Vows', 'Perpetual Vows'],
      milestones: { ...NO_MILESTONES, Lector: '2025-09-14', Acolyte: '2026-02-14' },
    },
  },
  4: { start: '2026-08-17', overrides: { parish: 'St. Clare, Lyndhurst' } },
  5: {
    start: '2026-06-06',
    overrides: {
      city: 'Youngstown', parish: 'St. Columba Cathedral, Youngstown', consent: 'Not Signed', consentDate: null, priorCredits: { philosophy: 30, theology: 12 }, celibacyPromise: true,
      milestones: { Candidacy: '2024-03-17', Lector: '2024-09-15', Acolyte: '2025-02-16', Diaconate: '2026-06-06', Priesthood: null },
    },
  },
  6: { start: '2026-08-17' },
  7: { start: '2025-08-18', overrides: { city: 'Columbus', parish: 'St. Joseph Cathedral, Columbus' } },
  8: { start: '2024-08-19', overrides: { city: 'Toledo' } },
  9: { start: '2023-08-21' },
  10: { start: '2024-08-19', overrides: { city: 'Youngstown', priorCredits: { philosophy: 30, theology: 12 }, milestones: { ...NO_MILESTONES, Candidacy: '2025-03-16', Lector: '2025-09-14' } } },
  11: { start: '2023-08-21', overrides: { priorCredits: { philosophy: 30, theology: 12 }, milestones: { ...NO_MILESTONES, Candidacy: '2024-03-17', Lector: '2025-02-16' } } },
  12: {
    start: '2025-08-18',
    overrides: {
      city: 'Columbus', leave: { start: '2026-11-02', expectedReturn: '2027-01-11', awaitingSponsor: false },
      history: [{ at: '2025-08-18T09:00:00', by: 'Fr. Michael Reyes', text: 'In Discipleship (Pre-Theology I).' }, { at: '2026-11-02T14:00:00', by: 'Fr. Michael Reyes', text: 'Leave Of Absence from 02 Nov 2026 (Health); expected return 11 Jan 2027; sponsor approved.' }],
    },
  },
  13: {
    start: '2025-08-18',
    overrides: {
      city: 'Toledo', history: [{ at: '2025-08-18T09:00:00', by: 'Fr. Michael Reyes', text: 'In Configuration (Theology I).' }, { at: '2026-09-30T10:00:00', by: 'Fr. Michael Reyes', text: 'Withdrawal effective 30 Sep 2026 (Further Discernment); sponsor notified.' }],
    },
  },
  14: { start: '2026-08-17', overrides: { city: 'Euclid', parish: 'St. Robert, Euclid' } },
  15: { start: '2024-08-19', overrides: { guardian: { name: 'Karen Webb', email: 'kwebb@example.org', phone: '(216) 555-0181' } } },
  16: { start: '2025-08-18', overrides: { guardian: { name: 'Thomas Morris', email: 'tmorris@example.org', phone: '(216) 555-0182' } } },
}

export function createRecords(seminarians: Seminarian[]): Record<number, SeminarianRecord> {
  const records = Object.fromEntries(seminarians.map((person) => [person.id, recordFor(person, RECORD_SEED[person.id]?.start ?? '2026-08-17', RECORD_SEED[person.id]?.overrides)]))
  // Ryan Foster withdrew: his stage closed on 30 Sep 2026.
  const ryan = records[13]?.stageHistory.at(-1)
  if (ryan) ryan.end = '2026-09-30'
  return records
}
//#endregion

//#region Formation
export function createProposals(): StageProposal[] {
  return [
    {
      id: 1, seminaryId: 1, seminarianId: 14, fromStage: 'Propaedeutic', toStage: 'Discipleship', yearLevel: 'College I', effectiveDate: '2027-01-11', note: 'Released evaluation recommends Advance; ready for College I in January.',
      proposedBy: 'Fr. Thomas Grant', proposedById: 3, proposedOn: '2026-11-13', status: 'Pending', decidedBy: null, decidedOn: null, reason: null, skip: false, sponsorApproval: false,
    },
    {
      id: 2, seminaryId: 1, seminarianId: 6, fromStage: 'Propaedeutic', toStage: 'Discipleship', yearLevel: 'College I', effectiveDate: '2026-08-17', note: 'Completed the propaedeutic year.',
      proposedBy: 'Fr. David Kowalski', proposedById: 6, proposedOn: '2026-05-04', status: 'Approved', decidedBy: 'Fr. Michael Reyes', decidedOn: '2026-05-12', reason: null, skip: false, sponsorApproval: false,
    },
  ]
}
//#endregion

//#region Evaluations
const CRITERIA: Record<string, string[]> = {
  Human: ['Maturity And Self-Knowledge', 'Relationships And Community Life', 'Affective Maturity And Chastity', 'Responsibility And Work'],
  Spiritual: ['Faithful Prayer And Liturgy', 'Openness To Spiritual Direction (Attendance Only)', 'Simplicity Of Life'],
  Intellectual: ['Academic Diligence', 'Integration Of Study With Ministry', 'Theological Understanding'],
  Pastoral: ['Pastoral Charity', 'Preaching And Teaching', 'Collaboration With Others'],
}

const dimension = (name: string, rating: number, filled = true): DimensionEntry => ({
  ratings: filled ? Object.fromEntries((CRITERIA[name] ?? []).map((criterion, index) => [criterion, Math.max(1, Math.min(5, rating - (index % 2)))])) : {},
  strengths: filled ? `Steady growth in the ${name.toLowerCase()} dimension; reliable and well liked by the community.` : '',
  growth: filled ? `Keep working on consistency in the ${name.toLowerCase()} dimension.` : '',
})

const dimensions = (rating: number, filledNames: string[] = Object.keys(CRITERIA)) =>
  Object.fromEntries(Object.keys(CRITERIA).map((name) => [name, dimension(name, rating, filledNames.includes(name))]))

const selfDone = (on: string) => ({
  status: 'Submitted' as const, waiveReason: null, submittedOn: on, goalsReview: 'I kept my goals of daily holy hour and a reading plan; I need to plan my time better.',
  dimensions: Object.fromEntries(Object.keys(CRITERIA).map((name) => [name, { rating: 4, narrative: `My own reading of the ${name.toLowerCase()} dimension this year.` }])),
})
const selfPending = { status: 'Pending' as const, waiveReason: null, submittedOn: null, goalsReview: '', dimensions: {} }

interface EvaluationSeed {
  id: number
  cycleId: number
  seminaryId?: number
  seminarianId: number
  status: EvaluationStatus
  author: number | null
  version?: number
  correctionOf?: number | null
  rating?: number
  filled?: string[]
  self?: EvaluationRecord['selfEvaluation']
  extra?: Partial<EvaluationRecord>
}

const sig = (name: string, on: string) => ({ name, on })

function evaluation(seed: EvaluationSeed): EvaluationRecord {
  const afterReview = ['Admin Signed', 'Seminarian Read', 'Released', 'Acknowledged'].includes(seed.status)
  const released = ['Released', 'Acknowledged'].includes(seed.status)
  return {
    id: seed.id, seminaryId: seed.seminaryId ?? 1, cycleId: seed.cycleId, seminarianId: seed.seminarianId, version: seed.version ?? 1, correctionOf: seed.correctionOf ?? null, status: seed.status,
    dueDate: seed.cycleId === 1 ? '2025-11-30' : '2026-11-30', draftAuthorId: seed.author, dimensions: dimensions(seed.rating ?? 4, seed.filled), goals: seed.status === 'Draft' ? '' : 'Daily holy hour; a weekly study plan; one new pastoral skill.',
    lastYearGoals: 'Daily holy hour; read the Catechism in a year; improve public speaking.', selfEvaluation: seed.self ?? selfDone('2026-11-18'),
    votes: [], comments: [], reviewClosed: afterReview, sentBackComments: null, recommendation: afterReview ? 'Advance' : null,
    signatures: { formator: seed.status === 'Draft' ? null : sig('Formator', '2026-11-19'), admin: afterReview ? sig('Fr. Michael Reyes', '2026-11-21') : null, seminarian: ['Seminarian Read', 'Released', 'Acknowledged'].includes(seed.status) ? sig('Seminarian', '2026-11-23') : null },
    seminarianResponse: null, refusedToSign: false, releasedOn: released ? '2026-11-24' : null, releasedTo: null, acknowledgedBy: null, acknowledgedOn: null, sponsorReply: null,
    activity: [{ at: '2026-11-05T08:30:00', by: 'Fr. Michael Reyes', text: 'Cycle opened.' }],
    ...seed.extra,
  }
}

export function createCycles(): EvaluationCycle[] {
  return [
    { id: 1, seminaryId: 1, type: 'Annual', year: '2025-2026', templateVersion: 1, selfDue: '2025-11-20', draftDue: '2025-11-30', reviewClose: '2025-12-10', openedOn: '2025-11-05', openedBy: 'Fr. Michael Reyes' },
    { id: 2, seminaryId: 1, type: 'Annual', year: '2026-2027', templateVersion: 1, selfDue: '2026-11-20', draftDue: '2026-11-30', reviewClose: '2026-12-10', openedOn: '2026-11-05', openedBy: 'Fr. Michael Reyes' },
    { id: 3, seminaryId: 2, type: 'Annual', year: '2026-2027', templateVersion: 1, selfDue: '2026-11-25', draftDue: '2026-12-05', reviewClose: '2026-12-12', openedOn: '2026-11-06', openedBy: 'Fr. Robert Lindgren' },
  ]
}

export function createEvaluations(): EvaluationRecord[] {
  const bishopCleveland = 'Most Rev. Daniel Hart, Bishop Of Cleveland'
  return [
    // Cycle 2026-2027 (St. Mary Seminary): one evaluation in every status.
    evaluation({ id: 1, cycleId: 2, seminarianId: 1, status: 'Draft', author: 3, filled: ['Human', 'Spiritual'], self: selfPending, extra: { activity: [{ at: '2026-11-05T08:30:00', by: 'Fr. Michael Reyes', text: 'Cycle opened.' }, { at: '2026-11-23T10:30:00', by: 'Fr. Thomas Grant', text: 'Draft saved (Human, Spiritual).' }] } }),
    evaluation({
      id: 2, cycleId: 2, seminarianId: 2, status: 'Admin Signed', author: 3, rating: 3,
      extra: {
        recommendation: 'Advance With Conditions', signatures: { formator: sig('Fr. Thomas Grant', '2026-11-16'), admin: sig('Fr. Michael Reyes', '2026-11-22'), seminarian: null },
        votes: [{ staffId: 4, name: 'Dr. Anne Keller', vote: 'Advance With Conditions', comment: 'Needs the remaining philosophy credits first.', at: '2026-11-18T11:00:00' }, { staffId: 6, name: 'Fr. David Kowalski', vote: 'Advance', comment: '', at: '2026-11-18T15:20:00' }],
      },
    }),
    evaluation({
      id: 3, cycleId: 2, seminarianId: 3, status: 'Faculty Review', author: 6,
      extra: {
        reviewClosed: false, recommendation: null, signatures: { formator: sig('Fr. David Kowalski', '2026-11-20'), admin: null, seminarian: null },
        votes: [{ staffId: 4, name: 'Dr. Anne Keller', vote: 'Advance', comment: 'Excellent in Christology.', at: '2026-11-21T09:40:00' }, { staffId: 3, name: 'Fr. Thomas Grant', vote: 'Advance With Conditions', comment: 'Perpetual vows first.', at: '2026-11-22T13:10:00' }],
        comments: [{ staffId: 4, name: 'Dr. Anne Keller', text: 'His CPE evaluation is very strong.', at: '2026-11-21T09:41:00' }],
      },
    }),
    evaluation({ id: 4, cycleId: 2, seminarianId: 4, status: 'Released', author: 3, rating: 5, extra: { signatures: { formator: sig('Fr. Thomas Grant', '2026-11-12'), admin: sig('Fr. Michael Reyes', '2026-11-16'), seminarian: sig('Daniel Ortiz', '2026-11-18') }, releasedOn: '2026-11-20', releasedTo: bishopCleveland } }),
    evaluation({ id: 5, cycleId: 2, seminarianId: 5, status: 'Seminarian Read', author: 6, extra: { signatures: { formator: sig('Fr. David Kowalski', '2026-11-14'), admin: sig('Fr. Michael Reyes', '2026-11-19'), seminarian: sig("Rev. Mr. James O'Connor", '2026-11-24') }, recommendation: 'Recommend For A Milestone' } }),
    evaluation({
      id: 6, cycleId: 2, seminarianId: 6, status: 'Faculty Review', author: 6,
      extra: { reviewClosed: false, recommendation: null, signatures: { formator: sig('Fr. David Kowalski', '2026-11-17'), admin: null, seminarian: null }, votes: [{ staffId: 5, name: 'Fr. Paul Brennan', vote: 'Advance', comment: '', at: '2026-11-19T10:00:00' }] },
    }),
    evaluation({
      id: 7, cycleId: 2, seminarianId: 7, status: 'Draft', author: 5, filled: ['Human'],
      self: { status: 'Waived', waiveReason: 'In hospital during the self-evaluation window.', submittedOn: null, goalsReview: '', dimensions: {} },
    }),
    evaluation({
      id: 8, cycleId: 2, seminarianId: 9, status: 'Sent Back', author: 5,
      extra: { reviewClosed: true, recommendation: null, sentBackComments: 'Please add concrete examples in the Pastoral dimension and set measurable goals.', signatures: { formator: sig('Fr. Paul Brennan', '2026-11-15'), admin: null, seminarian: null } },
    }),
    evaluation({
      id: 9, cycleId: 2, seminarianId: 11, status: 'Acknowledged', author: 6,
      extra: {
        signatures: { formator: sig('Fr. David Kowalski', '2026-11-09'), admin: sig('Fr. Michael Reyes', '2026-11-12'), seminarian: sig('Joseph Turner', '2026-11-13') }, releasedOn: '2026-11-15', releasedTo: bishopCleveland,
        acknowledgedBy: bishopCleveland, acknowledgedOn: '2026-11-20', sponsorReply: 'Thank you. We support the recommendation and look forward to his pastoral year report.',
      },
    }),
    evaluation({ id: 10, cycleId: 2, seminarianId: 14, status: 'Released', author: 3, rating: 5, extra: { signatures: { formator: sig('Fr. Thomas Grant', '2026-11-04'), admin: sig('Fr. Michael Reyes', '2026-11-07'), seminarian: sig('Gabriel Duarte', '2026-11-08') }, releasedOn: '2026-11-10', releasedTo: bishopCleveland } }),
    evaluation({
      id: 11, cycleId: 2, seminarianId: 14, status: 'Released', author: 3, rating: 5, version: 2, correctionOf: 10,
      extra: { signatures: { formator: sig('Fr. Thomas Grant', '2026-11-16'), admin: sig('Fr. Michael Reyes', '2026-11-17'), seminarian: sig('Gabriel Duarte', '2026-11-17') }, releasedOn: '2026-11-18', releasedTo: bishopCleveland, activity: [{ at: '2026-11-16T09:00:00', by: 'Fr. Michael Reyes', text: 'Correction of version 1: the Human narrative was corrected. The sponsor sees both versions.' }] },
    }),
    evaluation({ id: 12, cycleId: 3, seminaryId: 2, seminarianId: 15, status: 'Draft', author: 5, filled: [], self: selfPending }),
    // Cycle 2025-2026: released and acknowledged (last year's goals, the profile's Evaluations tab).
    evaluation({ id: 20, cycleId: 1, seminarianId: 1, status: 'Acknowledged', author: 3, extra: { releasedOn: '2025-12-15', releasedTo: bishopCleveland, acknowledgedBy: bishopCleveland, acknowledgedOn: '2025-12-20' } }),
    evaluation({ id: 21, cycleId: 1, seminarianId: 2, status: 'Acknowledged', author: 3, extra: { releasedOn: '2025-12-15', releasedTo: 'Most Rev. Martin Gray, Bishop Of Toledo', acknowledgedBy: 'Most Rev. Martin Gray, Bishop Of Toledo', acknowledgedOn: '2025-12-22' } }),
    evaluation({ id: 22, cycleId: 1, seminarianId: 13, status: 'Released', author: 6, extra: { releasedOn: '2025-12-15', releasedTo: 'Most Rev. Martin Gray, Bishop Of Toledo' } }),
    evaluation({ id: 23, cycleId: 1, seminarianId: 11, status: 'Acknowledged', author: 3, extra: { releasedOn: '2025-12-15', releasedTo: bishopCleveland, acknowledgedBy: bishopCleveland, acknowledgedOn: '2025-12-19' } }),
  ]
}
//#endregion

//#region Academics
export function createSemesters(): Semester[] {
  return [
    { id: 1, seminaryId: 1, year: '2025-2026', term: 'Fall', start: '2025-08-18', end: '2025-12-19', status: 'Locked' },
    { id: 2, seminaryId: 1, year: '2025-2026', term: 'Spring', start: '2026-01-12', end: '2026-05-15', status: 'Locked' },
    { id: 3, seminaryId: 1, year: '2026-2027', term: 'Fall', start: '2026-08-17', end: '2026-12-18', status: 'Grading' },
    { id: 4, seminaryId: 1, year: '2026-2027', term: 'Spring', start: '2027-01-11', end: '2027-05-14', status: 'Open' },
  ]
}

const enrolled = (grades: Record<number, string | null>) =>
  Object.entries(grades).map(([id, grade]) => ({ seminarianId: Number.parseInt(id, 10), grade, comment: '', savedOn: grade ? '2026-11-11' : null }))

export function createOfferings(): CourseOffering[] {
  const course = (id: number, semesterId: number, code: string, title: string, area: string, credits: number, facultyId: number, yearLevels: string[], grades: Record<number, string | null>, submitted: boolean): CourseOffering =>
    ({ id, seminaryId: 1, semesterId, code, title, area, credits, facultyId, yearLevels, enrollments: enrolled(grades), submitted })
  return [
    // Fall 2025 (locked)
    course(1, 1, 'PHIL 201', 'Logic', 'Philosophy', 3, 4, ['Pre-Theology I', 'College II', 'College III'], { 2: 'A-', 7: 'B+', 8: 'B', 9: 'A', 12: 'B' }, true),
    course(2, 1, 'THEO 101', 'Introduction To Theology', 'Theology', 3, 5, ['Pre-Theology I', 'College II', 'College III'], { 2: 'B+', 7: 'A-', 8: 'B+', 9: 'A-' }, true),
    course(3, 1, 'THEO 501', 'Fundamental Theology', 'Theology', 3, 4, ['Theology I'], { 1: 'A', 3: 'A-', 10: 'B+', 13: 'B' }, true),
    // Spring 2026 (locked)
    course(4, 2, 'PHIL 210', 'Philosophy Of Nature', 'Philosophy', 3, 4, ['Pre-Theology I', 'College II', 'College III'], { 2: 'B', 7: 'B+', 8: 'A-', 9: 'B+' }, true),
    course(5, 2, 'SCRP 501', 'Pentateuch', 'Scripture', 3, 5, ['Theology I'], { 1: 'A-', 3: 'B+', 10: 'A', 13: 'C' }, true),
    course(6, 2, 'PAST 310', 'Pastoral Care Of The Sick', 'Pastoral', 2, 5, ['Theology II', 'Theology III'], { 3: 'A', 10: 'A-', 5: 'A' }, true),
    // Fall 2026 (grading)
    course(7, 3, 'PHIL 301', 'Metaphysics', 'Philosophy', 3, 4, ['Pre-Theology II', 'College I', 'College II', 'College III', 'College IV'], { 2: null, 6: null, 7: null, 8: null, 9: null }, false),
    course(8, 3, 'THEO 510', 'Christology', 'Theology', 3, 4, ['Theology I', 'Theology II', 'Theology III'], { 1: 'A-', 3: 'B+', 10: null }, false),
    course(9, 3, 'THEO 420', 'Fundamental Moral Theology', 'Theology', 3, 5, ['Theology I', 'Theology II', 'Theology III'], { 1: null, 3: null, 10: null }, false),
    course(10, 3, 'PAST 410', 'Homiletics', 'Pastoral', 2, 5, ['Theology IV (Deacon Year)', 'Pastoral Year'], { 5: 'A', 11: 'P' }, true),
  ]
}

export function createTranscriptReleases(): TranscriptRelease[] {
  return [{ seminarianId: 11, releasedOn: '2026-10-28', releasedTo: 'Diocese Of Cleveland', by: 'Fr. Michael Reyes' }]
}
//#endregion

//#region Internships
/** The pastoral skills a supervisor rates. */
export const PASTORAL_SKILLS = ['Pastoral Presence', 'Listening And Care', 'Preaching And Teaching', 'Collaboration', 'Reliability'] as const

const logs = (count: number, hours: number, confirmedUpTo: number, firstMonday: string): WeeklyLog[] =>
  Array.from({ length: count }, (_, index) => ({
    id: index + 1, week: index + 1, dates: `Week of ${firstMonday.slice(5)} + ${String(index * 7)} days`, hours, activities: index % 2 === 0 ? 'Visited the homebound; helped at Sunday Masses.' : 'Taught a confirmation class; parish council meeting.',
    reflection: 'I am learning to listen before I speak.', confirmed: index < confirmedUpTo, enteredOn: firstMonday,
  }))

const supervisorEvaluation = (kind: SupervisorEvaluation['kind'], status: SupervisorEvaluation['status'], supervisor: string, on: string | null, attachment: string | null = null): SupervisorEvaluation => ({
  kind, status, sentOn: status === 'Not Sent' ? null : on, submittedOn: status === 'Submitted' || status === 'Attached' ? on : null,
  ratings: status === 'Submitted' || status === 'Attached' ? Object.fromEntries(PASTORAL_SKILLS.map((skill, index) => [skill, 5 - (index % 2)])) : {},
  narrative: status === 'Submitted' || status === 'Attached' ? 'Warm presence with the sick and the elderly; prepares well; should delegate more.' : '',
  recommendation: status === 'Submitted' || status === 'Attached' ? 'Ready for more responsibility.' : '', supervisor, attachment,
})

export function createPlacements(): Placement[] {
  const base = { seminaryId: 1, activity: [] as Placement['activity'] }
  return [
    {
      ...base, id: 1, seminarianId: 1, siteId: 1, siteName: 'St. Clare Parish, Lyndhurst', siteType: 'Parish', supervisorName: 'Fr. Joseph Hartman', supervisorEmail: 'jhartman@example.org', supervisorPhone: '(440) 555-0131',
      channel: 'Parish Portal', term: 'Fall 2026', start: '2026-09-01', end: '2026-12-15', weeklyTarget: 6, totalTarget: 90, goals: 'Ministry to the homebound; one homily outline a month.', status: 'Running',
      sponsorApproval: { by: 'Fr. Kevin Doyle for the Diocese Of Cleveland', on: '2026-08-20' }, logs: logs(10, 6, 8, '2026-09-07'),
      evaluations: [supervisorEvaluation('Mid-Point', 'Submitted', 'Fr. Joseph Hartman', '2026-10-20'), supervisorEvaluation('Final', 'Not Sent', 'Fr. Joseph Hartman', null)], review: null,
    },
    {
      ...base, id: 2, seminarianId: 3, siteId: 2, siteName: 'Cleveland Clinic CPE', siteType: 'Hospital', supervisorName: 'Rev. Anna Lindqvist', supervisorEmail: 'alindqvist@example.org', supervisorPhone: '(216) 555-0132',
      channel: 'External Upload', term: 'Summer CPE 2026', start: '2026-06-01', end: '2026-08-07', weeklyTarget: 40, totalTarget: 400, goals: 'One unit of Clinical Pastoral Education.', status: 'Final Submitted',
      sponsorApproval: { by: 'Br. Simon Hale, CSC for the Congregation Of Holy Cross', on: '2026-04-15' }, logs: logs(10, 40, 10, '2026-06-01'),
      evaluations: [supervisorEvaluation('Mid-Point', 'Attached', 'Rev. Anna Lindqvist', '2026-07-03', 'cpe-midpoint-luke-martin.pdf'), supervisorEvaluation('Final', 'Attached', 'Rev. Anna Lindqvist', '2026-08-10', 'cpe-final-luke-martin.pdf')], review: null,
    },
    {
      ...base, id: 3, seminarianId: 5, siteId: 4, siteName: 'Grafton Correctional Institution', siteType: 'Prison', supervisorName: 'Deacon Frank Ruiz', supervisorEmail: 'fruiz@example.org', supervisorPhone: '(440) 555-0134',
      channel: 'Emailed Link', term: 'Fall 2026', start: '2026-09-01', end: '2026-12-15', weeklyTarget: 4, totalTarget: 60, goals: 'Prison ministry; Liturgy of the Word on Sundays.', status: 'Running',
      sponsorApproval: { by: 'Fr. Luke Sharp for the Diocese Of Youngstown', on: '2026-08-18' }, logs: logs(6, 4, 5, '2026-09-07'),
      evaluations: [supervisorEvaluation('Mid-Point', 'Sent', 'Deacon Frank Ruiz', '2026-10-15'), supervisorEvaluation('Final', 'Not Sent', 'Deacon Frank Ruiz', null)], review: null,
    },
    {
      ...base, id: 4, seminarianId: 10, siteId: 2, siteName: 'Cleveland Clinic CPE', siteType: 'Hospital', supervisorName: 'Rev. Anna Lindqvist', supervisorEmail: 'alindqvist@example.org', supervisorPhone: '(216) 555-0132',
      channel: 'Emailed Link', term: 'Fall 2026', start: '2026-09-01', end: '2026-12-15', weeklyTarget: 8, totalTarget: 120, goals: 'Hospital visits on the oncology floor.', status: 'Running',
      sponsorApproval: { by: 'Fr. Luke Sharp for the Diocese Of Youngstown', on: '2026-08-18' }, logs: logs(8, 8, 8, '2026-09-07'),
      evaluations: [supervisorEvaluation('Mid-Point', 'Submitted', 'Rev. Anna Lindqvist', '2026-10-22'), supervisorEvaluation('Final', 'Not Sent', 'Rev. Anna Lindqvist', null)], review: null,
    },
    {
      ...base, id: 5, seminarianId: 11, siteId: 1, siteName: 'St. Clare Parish, Lyndhurst', siteType: 'Parish', supervisorName: 'Fr. Joseph Hartman', supervisorEmail: 'jhartman@example.org', supervisorPhone: '(440) 555-0131',
      channel: 'Parish Portal', term: 'Summer 2026', start: '2026-06-08', end: '2026-08-07', weeklyTarget: 20, totalTarget: 160, goals: 'Summer parish assignment.', status: 'Reviewed',
      sponsorApproval: { by: 'Fr. Kevin Doyle for the Diocese Of Cleveland', on: '2026-05-01' }, logs: logs(8, 20, 8, '2026-06-08'),
      evaluations: [supervisorEvaluation('Mid-Point', 'Submitted', 'Fr. Joseph Hartman', '2026-07-06'), supervisorEvaluation('Final', 'Submitted', 'Fr. Joseph Hartman', '2026-08-10')],
      review: { comment: 'Strong summer; attached to the annual evaluation.', by: 'Fr. Michael Reyes', on: '2026-08-20', attachToEvaluation: true },
    },
    {
      ...base, id: 6, seminarianId: 6, siteId: 3, siteName: 'St. Ignatius High School', siteType: 'School', supervisorName: 'Mr. David Ross', supervisorEmail: 'dross@example.org', supervisorPhone: '(216) 555-0133',
      channel: 'Emailed Link', term: 'Spring 2027', start: '2027-01-18', end: '2027-05-07', weeklyTarget: 3, totalTarget: 45, goals: 'Campus ministry and retreats.', status: 'Proposed',
      sponsorApproval: null, logs: [], evaluations: [supervisorEvaluation('Mid-Point', 'Not Sent', 'Mr. David Ross', null), supervisorEvaluation('Final', 'Not Sent', 'Mr. David Ross', null)], review: null,
    },
    {
      ...base, id: 7, seminarianId: 9, siteId: 4, siteName: 'Grafton Correctional Institution', siteType: 'Prison', supervisorName: 'Deacon Frank Ruiz', supervisorEmail: 'fruiz@example.org', supervisorPhone: '(440) 555-0134',
      channel: 'Emailed Link', term: 'Spring 2027', start: '2027-01-18', end: '2027-05-07', weeklyTarget: 4, totalTarget: 60, goals: 'Prison ministry.', status: 'Sponsor Approved',
      sponsorApproval: { by: 'Fr. Kevin Doyle for the Diocese Of Cleveland', on: '2026-11-20' }, logs: [], evaluations: [supervisorEvaluation('Mid-Point', 'Not Sent', 'Deacon Frank Ruiz', null), supervisorEvaluation('Final', 'Not Sent', 'Deacon Frank Ruiz', null)], review: null,
    },
  ]
}
//#endregion

//#region Milestones
/** The documents a petition for `milestone` needs (a religious gives perpetual vows instead of the promise of celibacy, which is a check on his record). */
export function petitionDocuments(milestone: MilestoneName, religious: boolean, received = false): PetitionDocument[] {
  const doc = (key: string, label: string) => ({ key, label, received })
  if (milestone === 'Candidacy') return [doc('letter', 'Signed Petition Letter'), doc('sacraments', 'Baptism And Confirmation Certificates')]
  if (milestone === 'Lector' || milestone === 'Acolyte') return [doc('letter', 'Signed Petition Letter')]
  const common = [doc('freedom', 'Declaration Of Freedom'), doc('sacraments', 'Baptism And Confirmation Certificates'), doc('scrutiny', 'Scrutiny Completed'), doc('retreat', 'Retreat Completed')]
  if (milestone === 'Diaconate') return religious ? common : [...common, doc('celibacy', 'Promise Of Celibacy')]
  return [...common, doc('diaconate', 'Diaconate Ordination Certificate')]
}

export function createPetitions(): Petition[] {
  const base = { seminaryId: 1, activity: [] as Petition['activity'], recommendation: null, sentOn: null, decision: null, ceremony: null, votes: [] as Petition['votes'], votingOpen: false }
  const letter = (name: string, milestone: string) => `I, ${name}, freely ask to be admitted to ${milestone}. I have prayed about this step with my spiritual director and I ask the formation team for its recommendation.`
  return [
    {
      ...base, id: 1, seminarianId: 1, milestone: 'Lector', petitionDate: '2026-11-10', plannedDate: '2027-01-17', letter: letter('John Miller', 'the ministry of Lector'), status: 'Voting', votingOpen: true,
      documents: petitionDocuments('Lector', false, true),
      votes: [{ staffId: 4, name: 'Dr. Anne Keller', vote: 'Recommend', comment: 'Reads well and prepares carefully.', at: '2026-11-19T10:00:00' }, { staffId: 6, name: 'Fr. David Kowalski', vote: 'Recommend', comment: '', at: '2026-11-20T09:15:00' }],
    },
    {
      ...base, id: 2, seminarianId: 3, milestone: 'Diaconate', petitionDate: '2026-11-03', plannedDate: '2027-04-10', letter: letter('Br. Luke Martin, CSC', 'the Order of Deacon'), status: 'Petitioned',
      documents: petitionDocuments('Diaconate', true).map((item) => ({ ...item, received: ['freedom', 'sacraments'].includes(item.key) })),
    },
    {
      ...base, id: 3, seminarianId: 5, milestone: 'Priesthood', petitionDate: '2026-10-20', plannedDate: '2027-05-22', letter: letter("Rev. Mr. James O'Connor", 'the Order of Presbyter'), status: 'Sent To Sponsor',
      documents: petitionDocuments('Priesthood', false, true), recommendation: 'The formation team unanimously recommends him for priestly ordination.', sentOn: '2026-11-21',
      votes: [{ staffId: 3, name: 'Fr. Thomas Grant', vote: 'Recommend', comment: '', at: '2026-11-12T10:00:00' }, { staffId: 4, name: 'Dr. Anne Keller', vote: 'Recommend', comment: '', at: '2026-11-12T11:00:00' }, { staffId: 6, name: 'Fr. David Kowalski', vote: 'Recommend', comment: 'Ready.', at: '2026-11-13T09:00:00' }],
    },
    {
      ...base, id: 4, seminarianId: 9, milestone: 'Candidacy', petitionDate: '2026-09-15', plannedDate: '2026-12-08', letter: letter('Benjamin Hayes', 'candidacy for Holy Orders'), status: 'Called',
      documents: petitionDocuments('Candidacy', false, true), recommendation: 'Recommended for candidacy.', sentOn: '2026-10-30', decision: { result: 'Called', by: 'Most Rev. Daniel Hart, Bishop Of Cleveland', on: '2026-11-19', note: 'Admission to candidacy on 08 Dec 2026.' },
    },
    {
      ...base, id: 5, seminarianId: 10, milestone: 'Acolyte', petitionDate: '2026-09-01', plannedDate: '2026-11-15', letter: letter('Christopher Lane', 'the ministry of Acolyte'), status: 'Deferred',
      documents: petitionDocuments('Acolyte', false, true), recommendation: 'Recommended with reservations.', sentOn: '2026-10-10', decision: { result: 'Deferred', by: 'Most Rev. Thomas Ward, Bishop Of Youngstown', on: '2026-10-30', note: 'Defer to the spring, after the pastoral evaluation.' },
    },
  ]
}
//#endregion

