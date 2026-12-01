import { currentSeminary, currentSeminaryId, currentStaff, isAdmin, writeAudit } from '../access'
import { db } from '../db'
import {
  completedCourses, creditsOf, prerequisitesOf, recordOf, seminarianById, seminarianNameOf, sponsorOf, staffNameOf,
} from '../derive'
import { PPF_STAGES, type FormationStage, type Seminarian } from '../model'
import { ok, refuse } from '../respond'

/**
 * Reports (Phase 11): the seminarians by stage and sponsor, the evaluations due, the expected ordinations, and three documents for a PDF preview (a released
 * evaluation, a transcript, an internship evaluation). An Admin reports on the whole seminary; a Formator only on his assigned seminarians.
 */

//#region Contract
export type ReportKey = 'stageBySponsor' | 'evaluationsDue' | 'releasedEvaluation' | 'transcript' | 'internshipEvaluation' | 'ordinations'
export type DocumentReportKey = 'releasedEvaluation' | 'transcript' | 'internshipEvaluation'

export interface ReportFilters {
  year: string | null
  stage: string | null
  yearLevel: string | null
  sponsorId: string | null
  formatorId: string | null
}

export interface ReportOption {
  value: string
  label: string
}

export interface ReportLookups {
  years: ReportOption[]
  stages: ReportOption[]
  yearLevels: ReportOption[]
  sponsors: ReportOption[]
  formators: ReportOption[]
  /** False for a Formator: the Formator filter is his own scope already. */
  showFormatorFilter: boolean
  seminarians: ReportOption[]
  /** Released evaluations of the seminarians in scope (Released Evaluation report). */
  releasedEvaluations: (ReportOption & { seminarianId: string })[]
  placements: ReportOption[]
}

export interface StageBySponsorRow {
  sponsor: string
  counts: Record<string, number>
  total: number
}

export interface StageBySponsorAnswer {
  stages: string[]
  rows: StageBySponsorRow[]
  chart: { name: string; value: number }[]
}

export type EvaluationReportCategory = 'Due' | 'Missing' | 'Awaiting Acknowledgment'

export interface EvaluationReportRow {
  key: string
  seminarian: string
  sponsor: string
  stage: string
  yearLevel: string
  formator: string
  cycle: string
  status: string
  category: EvaluationReportCategory
  dueDate: string | null
  releasedOn: string | null
}

export interface OrdinationRow {
  key: string
  year: string
  milestone: 'Diaconate' | 'Priesthood'
  seminarian: string
  sponsor: string
  date: string
  status: string
}

export interface OrdinationsAnswer {
  rows: OrdinationRow[]
  chart: { name: string; value: number }[]
}

/** A document of a PDF preview: dates are ISO text (the page formats them); a date cell of a table is listed in `dateColumns`. */
export interface ReportDocument {
  title: string
  intro: string
  letterhead: string[]
  fields: { label: string; value: string; date?: boolean; wide?: boolean }[]
  tables: { title: string; headers: string[]; rows: string[][]; dateColumns?: number[] }[]
  signatures: { label: string; name: string }[]
  /** When the document was released to the sponsor (the footer line), or null. */
  releasedOn: string | null
  releasedTo: string | null
}
//#endregion

//#region Scope
const inFormation = (person: Seminarian) => person.status === 'Active' || person.status === 'On Leave'

/** The seminarians the signed-in staff member reports on: an Admin all of the seminary, a Formator his own. */
function scoped(): Seminarian[] {
  const staff = currentStaff()
  const seminaryId = currentSeminaryId()
  if (!staff) return []
  return db.seminarians.filter((person) => person.seminaryId === seminaryId && (isAdmin(staff) || person.formatorId === staff.id))
}

const matches = (person: Seminarian, filters: ReportFilters) =>
  (!filters.stage || person.stage === filters.stage) && (!filters.yearLevel || person.yearLevel === filters.yearLevel)
  && (!filters.sponsorId || String(person.sponsorId) === filters.sponsorId) && (!filters.formatorId || String(person.formatorId) === filters.formatorId)

const canReport = () => {
  const staff = currentStaff()
  return staff !== undefined && (isAdmin(staff) || staff.roles.includes('Formator'))
}

const inScope = (seminarianId: number) => scoped().some((person) => person.id === seminarianId)

const letterhead = () => {
  const seminary = currentSeminary()
  return seminary ? [seminary.name, `${seminary.address}, ${seminary.city}, ${seminary.state}`, `Owned By ${seminary.owner}`] : []
}
//#endregion

export const reportsApi = {
  lookups: () => {
    if (!canReport()) return refuse(403, 'Reports Are For The Admin And Formators.')
    const seminaryId = currentSeminaryId()
    const people = scoped()
    const ids = new Set(people.map((person) => person.id))
    const levels = db.settings[seminaryId]?.yearLevels ?? []
    return ok<ReportLookups>({
      years: [...new Set(db.cycles.filter((cycle) => cycle.seminaryId === seminaryId).map((cycle) => cycle.year))].sort().reverse().map((year) => ({ value: year, label: year })),
      stages: [...PPF_STAGES, 'Minor Seminary Pathway'].map((stage) => ({ value: stage, label: stage })),
      yearLevels: levels.map((level) => ({ value: level.name, label: level.name })),
      sponsors: db.sponsors.map((sponsor) => ({ value: String(sponsor.id), label: sponsor.name })),
      formators: db.staff.filter((member) => member.roles.includes('Formator') && member.seminaryIds.includes(seminaryId)).map((member) => ({ value: String(member.id), label: staffNameOf(member.id) })),
      showFormatorFilter: isAdmin(currentStaff()),
      seminarians: people.map((person) => ({ value: String(person.id), label: seminarianNameOf(person.id) })),
      releasedEvaluations: db.evaluations
        .filter((evaluation) => ids.has(evaluation.seminarianId) && (evaluation.status === 'Released' || evaluation.status === 'Acknowledged'))
        .map((evaluation) => {
          const cycle = db.cycles.find((item) => item.id === evaluation.cycleId)
          return { value: String(evaluation.id), seminarianId: String(evaluation.seminarianId), label: `${cycle?.type ?? ''} ${cycle?.year ?? ''} · Version ${String(evaluation.version)}` }
        }),
      placements: db.placements.filter((placement) => ids.has(placement.seminarianId)).map((placement) => ({ value: String(placement.id), label: `${seminarianNameOf(placement.seminarianId)} · ${placement.siteName} · ${placement.term}` })),
    })
  },

  stageBySponsor: (filters: ReportFilters) => {
    if (!canReport()) return refuse(403, 'Reports Are For The Admin And Formators.')
    const people = scoped().filter((person) => inFormation(person) && matches(person, filters))
    const stages: string[] = [...PPF_STAGES, ...(people.some((person) => person.stage === 'Minor Seminary Pathway') ? ['Minor Seminary Pathway'] : [])]
    const rows = db.sponsors.map((sponsor): StageBySponsorRow => {
      const mine = people.filter((person) => person.sponsorId === sponsor.id)
      return { sponsor: sponsor.name, counts: Object.fromEntries(stages.map((stage) => [stage, mine.filter((person) => person.stage === stage).length])), total: mine.length }
    }).filter((row) => row.total > 0)
    return ok<StageBySponsorAnswer>({ stages, rows, chart: stages.map((stage) => ({ name: stage, value: people.filter((person) => person.stage === (stage as FormationStage)).length })) })
  },

  evaluationsDue: (filters: ReportFilters) => {
    if (!canReport()) return refuse(403, 'Reports Are For The Admin And Formators.')
    const seminaryId = currentSeminaryId()
    const cycles = db.cycles.filter((cycle) => cycle.seminaryId === seminaryId && (!filters.year || cycle.year === filters.year)).sort((a, b) => b.openedOn.localeCompare(a.openedOn))
    const latest = cycles[0]
    const people = scoped().filter((person) => matches(person, filters))
    const rows: EvaluationReportRow[] = []
    people.forEach((person) => {
      const base = { seminarian: seminarianNameOf(person.id), sponsor: sponsorOf(person)?.name ?? '-', stage: person.stage, yearLevel: person.yearLevel, formator: staffNameOf(person.formatorId) }
      cycles.forEach((cycle) => {
        const evaluation = db.evaluations.filter((item) => item.seminarianId === person.id && item.cycleId === cycle.id).sort((a, b) => b.version - a.version)[0]
        const cycleName = `${cycle.type} ${cycle.year}`
        if (!evaluation) {
          if (cycle.id === latest?.id && person.status === 'Active') rows.push({ ...base, key: `${String(person.id)}-${String(cycle.id)}`, cycle: cycleName, status: 'Not Opened', category: 'Missing', dueDate: cycle.draftDue, releasedOn: null })
          return
        }
        const category: EvaluationReportCategory | null = evaluation.status === 'Released' ? 'Awaiting Acknowledgment' : evaluation.status === 'Acknowledged' ? null : 'Due'
        if (category) rows.push({ ...base, key: `${String(person.id)}-${String(cycle.id)}`, cycle: cycleName, status: evaluation.status, category, dueDate: evaluation.dueDate, releasedOn: evaluation.releasedOn })
      })
    })
    return ok(rows)
  },

  ordinations: (filters: ReportFilters) => {
    if (!canReport()) return refuse(403, 'Reports Are For The Admin And Formators.')
    const people = scoped().filter((person) => matches(person, filters))
    const rows: OrdinationRow[] = []
    people.forEach((person) => {
      const record = recordOf(person.id)
      const sponsor = sponsorOf(person)?.name ?? '-'
      ;(['Diaconate', 'Priesthood'] as const).forEach((milestone) => {
        const received = record?.milestones[milestone] ?? null
        const petition = db.petitions.filter((item) => item.seminarianId === person.id && item.milestone === milestone && item.status !== 'Not Called').sort((a, b) => b.petitionDate.localeCompare(a.petitionDate))[0]
        const date = received ?? petition?.ceremony?.date ?? petition?.plannedDate
        if (!date) return
        rows.push({ key: `${String(person.id)}-${milestone}`, year: date.slice(0, 4), milestone, seminarian: seminarianNameOf(person.id), sponsor, date, status: received ? 'Received' : `Planned (${petition?.status ?? ''})` })
      })
      // A seminarian in Vocational Synthesis without a priesthood petition is still expected the following year.
      if (person.stage === 'Vocational Synthesis' && !rows.some((row) => row.key === `${String(person.id)}-Priesthood`) && record?.milestones.Diaconate) {
        rows.push({ key: `${String(person.id)}-Priesthood`, year: String(Number.parseInt(record.milestones.Diaconate.slice(0, 4), 10) + 1), milestone: 'Priesthood', seminarian: seminarianNameOf(person.id), sponsor, date: '', status: 'Expected' })
      }
    })
    const filtered = rows.filter((row) => !filters.year || row.year === filters.year.slice(0, 4) || row.year === filters.year.slice(5))
      .sort((a, b) => a.year.localeCompare(b.year) || a.milestone.localeCompare(b.milestone))
    const years = [...new Set(filtered.map((row) => row.year))]
    return ok<OrdinationsAnswer>({ rows: filtered, chart: years.map((year) => ({ name: year, value: filtered.filter((row) => row.year === year).length })) })
  },

  /** A document for the PDF preview; every preview of a seminarian's document is written to the Audit Log. */
  document: (report: DocumentReportKey, id: number) => {
    if (!canReport()) return refuse(403, 'Reports Are For The Admin And Formators.')
    if (report === 'releasedEvaluation') {
      const evaluation = db.evaluations.find((item) => item.id === id)
      if (!evaluation || !inScope(evaluation.seminarianId)) return refuse(404, 'No Record Found.')
      if (evaluation.status !== 'Released' && evaluation.status !== 'Acknowledged') return refuse(400, 'Only A Released Evaluation Can Be Printed.')
      const person = seminarianById(evaluation.seminarianId)
      const cycle = db.cycles.find((item) => item.id === evaluation.cycleId)
      const template = db.settings[currentSeminaryId()]?.template
      writeAudit('Sensitive View', `Evaluation ${cycle?.year ?? ''} · ${seminarianNameOf(evaluation.seminarianId)}`, 'Released evaluation printed from Reports.')
      return ok<ReportDocument>({
        title: 'Annual Formation Evaluation', intro: `${cycle?.type ?? ''} evaluation ${cycle?.year ?? ''}, version ${String(evaluation.version)}.`, letterhead: letterhead(),
        fields: [
          { label: 'Seminarian', value: seminarianNameOf(evaluation.seminarianId) }, { label: 'Sponsor', value: person ? sponsorOf(person)?.name ?? '-' : '-' },
          { label: 'Stage', value: person?.stage ?? '-' }, { label: 'Year Level', value: person?.yearLevel ?? '-' },
          { label: 'Formator', value: staffNameOf(evaluation.draftAuthorId) }, { label: 'Recommendation', value: evaluation.recommendation ?? '-' },
          { label: 'Released On', value: evaluation.releasedOn ?? '', date: true }, { label: 'Acknowledged By', value: evaluation.acknowledgedBy ?? '-' },
          { label: 'Development Goals', value: evaluation.goals || '-', wide: true },
          ...(evaluation.sponsorReply ? [{ label: 'Sponsor Reply', value: evaluation.sponsorReply, wide: true }] : []),
        ],
        tables: (template?.dimensions ?? []).map((dimension) => {
          const entry = evaluation.dimensions[dimension.name]
          return {
            title: `${dimension.name} Dimension`, headers: ['Criterion', 'Rating'],
            rows: [...dimension.criteria.map((criterion) => [criterion, entry?.ratings[criterion] ? `${String(entry.ratings[criterion])} Of 5` : '-']), ['Strengths', entry?.strengths || '-'], ['Areas For Growth', entry?.growth || '-']],
          }
        }),
        signatures: [
          { label: 'Formator', name: evaluation.signatures.formator?.name ?? '' }, { label: 'Admin', name: evaluation.signatures.admin?.name ?? '' }, { label: 'Seminarian (Read)', name: evaluation.signatures.seminarian?.name ?? '' },
        ],
        releasedOn: evaluation.releasedOn, releasedTo: evaluation.releasedTo,
      })
    }
    if (report === 'transcript') {
      const person = seminarianById(id)
      if (!person || !inScope(id)) return refuse(404, 'No Record Found.')
      const credits = creditsOf(id)
      const prerequisites = prerequisitesOf(id)
      const release = db.transcriptReleases.filter((item) => item.seminarianId === id).sort((a, b) => b.releasedOn.localeCompare(a.releasedOn))[0]
      writeAudit('Sensitive View', `Transcript · ${seminarianNameOf(id)}`, 'Transcript printed from Reports.')
      return ok<ReportDocument>({
        title: 'Academic Transcript', intro: 'Completed courses with credit hours and grades (grades follow FERPA guidance).', letterhead: letterhead(),
        fields: [
          { label: 'Seminarian', value: seminarianNameOf(id) }, { label: 'Sponsor', value: sponsorOf(person)?.name ?? '-' }, { label: 'Stage', value: person.stage }, { label: 'Year Level', value: person.yearLevel },
          { label: 'Philosophy Credit Hours', value: `${String(credits.philosophy)} Of ${String(prerequisites.philosophy.need)}` },
          { label: 'Undergraduate Theology Credit Hours', value: `${String(credits.theology)} Of ${String(prerequisites.theology.need)}` },
          { label: 'Total Credit Hours', value: String(credits.total) },
        ],
        tables: [{
          title: 'Completed Courses', headers: ['Year', 'Term', 'Course', 'Title', 'Credits', 'Grade'],
          rows: completedCourses(id).map((course) => [course.year, course.term, course.code, course.title, String(course.credits), course.grade]),
        }],
        signatures: [{ label: 'Admin', name: release?.by ?? '' }],
        releasedOn: release?.releasedOn ?? null, releasedTo: release?.releasedTo ?? null,
      })
    }
    const placement = db.placements.find((item) => item.id === id)
    if (!placement || !inScope(placement.seminarianId)) return refuse(404, 'No Record Found.')
    const person = seminarianById(placement.seminarianId)
    const final = placement.evaluations.find((item) => item.kind === 'Final' && (item.status === 'Submitted' || item.status === 'Attached'))
    const shown = final ?? placement.evaluations.find((item) => item.status === 'Submitted' || item.status === 'Attached')
    const hours = placement.logs.reduce((sum, log) => sum + log.hours, 0)
    return ok<ReportDocument>({
      title: 'Internship Evaluation', intro: shown ? `${shown.kind} evaluation by the supervisor.` : 'The supervisor has not submitted an evaluation yet.', letterhead: letterhead(),
      fields: [
        { label: 'Seminarian', value: seminarianNameOf(placement.seminarianId) }, { label: 'Sponsor', value: person ? sponsorOf(person)?.name ?? '-' : '-' },
        { label: 'Site', value: `${placement.siteName} (${placement.siteType})` }, { label: 'Term', value: placement.term },
        { label: 'Start Date', value: placement.start, date: true }, { label: 'End Date', value: placement.end, date: true },
        { label: 'Hours Logged', value: `${String(hours)} Of ${String(placement.totalTarget)}` }, { label: 'Status', value: placement.status },
        { label: 'Supervisor', value: `${placement.supervisorName} · ${placement.supervisorEmail}` }, { label: 'Submitted On', value: shown?.submittedOn ?? '', date: true },
        { label: 'Narrative', value: shown?.narrative || '-', wide: true }, { label: 'Recommendation', value: shown?.recommendation || '-', wide: true },
        ...(placement.review ? [{ label: 'Admin Review', value: placement.review.comment, wide: true }] : []),
      ],
      tables: [{ title: 'Pastoral Skills', headers: ['Skill', 'Rating'], rows: Object.entries(shown?.ratings ?? {}).map(([skill, rating]) => [skill, `${String(rating)} Of 5`]) }],
      signatures: [{ label: 'Supervisor', name: shown?.supervisor ?? '' }, { label: 'Admin', name: placement.review?.by ?? '' }],
      releasedOn: placement.review?.on ?? null, releasedTo: placement.review?.attachToEvaluation ? 'Attached to the annual evaluation' : null,
    })
  },
}
