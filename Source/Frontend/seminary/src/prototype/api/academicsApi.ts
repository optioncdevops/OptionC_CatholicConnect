import { currentSeminary, currentSeminaryId, currentStaff, currentUserName, hasGroup, isAdmin, writeAudit } from '../access'
import { TODAY } from '../clock'
import { db, nextId } from '../db'
import { completedCourses, creditsOf, prerequisitesOf, pushNotification, seminarianById, seminarianNameOf, sponsorOf, staffNameOf, type CompletedCourse, type PrerequisiteStatus } from '../derive'
import type { CourseOffering, Semester, SemesterStatus, Term } from '../model'
import { ok, refuse } from '../respond'

//#region Contract
export interface AcademicsOption {
  value: string
  label: string
}

export interface AcademicsLookups {
  areas: AcademicsOption[]
  faculty: AcademicsOption[]
  yearLevels: AcademicsOption[]
  grades: AcademicsOption[]
  seminarians: (AcademicsOption & { yearLevel: string })[]
  /** The signed-in person may set up semesters, courses and enrollments and lock a semester (Admin with the Administration group). */
  canAdminister: boolean
  /** The signed-in person may release a transcript (Admin). */
  canRelease: boolean
}

export interface CourseRow {
  id: number
  semesterId: number
  code: string
  title: string
  area: string
  credits: number
  facultyId: number
  faculty: string
  yearLevels: string[]
  enrolled: number
  gradesEntered: number
  submitted: boolean
  semesterStatus: SemesterStatus
}

export interface GradeRow {
  seminarianId: number
  name: string
  yearLevel: string
  grade: string | null
  comment: string
  savedOn: string | null
}

export interface CourseDetail {
  course: CourseRow
  semester: Semester
  rows: GradeRow[]
  grades: AcademicsOption[]
  /** Grades can be changed: the semester is not locked and the person teaches the course (or is an Admin). */
  canEdit: boolean
  canAdminister: boolean
}

export interface SemesterInput {
  year: string
  term: Term
  start: string
  end: string
}

export interface CourseInput {
  semesterId: number
  code: string
  title: string
  area: string
  credits: number
  facultyId: number
  yearLevels: string[]
}

export interface GradeInput {
  seminarianId: number
  grade: string | null
  comment: string
}

export interface LockPreview {
  missing: { code: string; title: string; missing: number }[]
}

export interface TranscriptRow {
  seminarianId: number
  name: string
  stage: string
  yearLevel: string
  status: string
  credits: number
  prerequisites: PrerequisiteStatus
  lastRelease: string | null
}

export interface TranscriptGroup {
  year: string
  term: string
  credits: number
  courses: CompletedCourse[]
}

export interface Transcript {
  seminarianId: number
  name: string
  seminary: string
  sponsor: string
  stage: string
  yearLevel: string
  dateOfBirth: string
  groups: TranscriptGroup[]
  credits: { philosophy: number; theology: number; total: number }
  prerequisites: PrerequisiteStatus
  releases: { releasedOn: string; releasedTo: string; by: string }[]
}
//#endregion

//#region Rules
const ofSeminary = <T extends { seminaryId: number }>(rows: T[]) => rows.filter((row) => row.seminaryId === currentSeminaryId())
const canAdminister = () => hasGroup(currentStaff(), 'Administration')
const semesterOf = (id: number) => ofSeminary(db.semesters).find((semester) => semester.id === id)

const toRow = (offering: CourseOffering): CourseRow => ({
  id: offering.id, semesterId: offering.semesterId, code: offering.code, title: offering.title, area: offering.area, credits: offering.credits, facultyId: offering.facultyId,
  faculty: staffNameOf(offering.facultyId), yearLevels: offering.yearLevels, enrolled: offering.enrollments.length,
  gradesEntered: offering.enrollments.filter((item) => item.grade !== null).length, submitted: offering.submitted, semesterStatus: semesterOf(offering.semesterId)?.status ?? 'Open',
})

/** The courses the signed-in person sees: an Admin every course, a Faculty member his own. */
const visible = (offering: CourseOffering) => {
  const staff = currentStaff()
  return isAdmin(staff) || offering.facultyId === staff?.id
}

const gradeOptions = () => (db.settings[currentSeminaryId()]?.gradeScale ?? []).map((row) => ({ value: row.grade, label: `${row.grade} · ${row.description}` }))

const inFormation = (status: string) => status === 'Active' || status === 'On Leave'
//#endregion

export const academicsApi = {
  semesters: () => ok(ofSeminary(db.semesters).sort((a, b) => a.start.localeCompare(b.start))),

  lookups: () => {
    const settings = db.settings[currentSeminaryId()]
    return ok<AcademicsLookups>({
      areas: (settings?.courseAreas ?? []).map((area) => ({ value: area.name, label: area.name })),
      faculty: db.staff.filter((member) => member.roles.includes('Faculty') && member.seminaryIds.includes(currentSeminaryId()) && (member.endDate === null || member.endDate >= TODAY))
        .map((member) => ({ value: String(member.id), label: staffNameOf(member.id) })),
      yearLevels: (settings?.yearLevels ?? []).map((level) => ({ value: level.name, label: level.name })),
      grades: gradeOptions(),
      seminarians: ofSeminary(db.seminarians).filter((person) => inFormation(person.status)).map((person) => ({ value: String(person.id), label: seminarianNameOf(person.id), yearLevel: person.yearLevel })),
      canAdminister: canAdminister(),
      canRelease: isAdmin(currentStaff()),
    })
  },

  courses: (semesterId: number) => ok(ofSeminary(db.offerings).filter((offering) => offering.semesterId === semesterId && visible(offering)).map(toRow).sort((a, b) => a.code.localeCompare(b.code))),

  setUpSemester: (input: SemesterInput) => {
    if (!canAdminister()) return refuse(403, 'You Need The Administration Group To Set Up A Semester.')
    if (ofSeminary(db.semesters).some((semester) => semester.year === input.year && semester.term === input.term)) return refuse(409, 'This Semester Is Already Set Up.')
    const semester: Semester = { id: nextId(db.semesters), seminaryId: currentSeminaryId(), year: input.year, term: input.term, start: input.start, end: input.end, status: 'Open' }
    db.semesters.push(semester)
    writeAudit('Create', `Semester · ${input.term} ${input.year}`, 'Semester set up.', 'Administration')
    return ok(semester.id, 'Saved Successfully.')
  },

  saveCourse: (id: number | null, input: CourseInput) => {
    if (!canAdminister()) return refuse(403, 'You Need The Administration Group To Change Courses.')
    const semester = semesterOf(input.semesterId)
    if (!semester) return refuse(404, 'No Record Found.')
    if (semester.status === 'Locked') return refuse(400, 'This Semester Is Locked.')
    if (ofSeminary(db.offerings).some((offering) => offering.id !== id && offering.semesterId === input.semesterId && offering.code.toLowerCase() === input.code.trim().toLowerCase())) return refuse(409, 'This Course Code Is Already In The Semester.')
    if (id === null) {
      const offering: CourseOffering = { id: nextId(db.offerings), seminaryId: currentSeminaryId(), ...input, enrollments: [], submitted: false }
      db.offerings.push(offering)
      writeAudit('Create', `Course ${offering.code}`, `Added to ${semester.term} ${semester.year}.`, 'Administration')
      return ok(offering.id, 'Saved Successfully.')
    }
    const offering = ofSeminary(db.offerings).find((item) => item.id === id)
    if (!offering) return refuse(404, 'No Record Found.')
    Object.assign(offering, input)
    writeAudit('Edit', `Course ${offering.code}`, 'Course details changed.', 'Administration')
    return ok(offering.id, 'Updated Successfully.')
  },

  /** Enrolls everyone in formation of a year level, or the seminarians picked one by one (a man already enrolled is skipped). */
  enroll: (courseId: number, yearLevel: string | null, seminarianIds: number[]) => {
    if (!canAdminister()) return refuse(403, 'You Need The Administration Group To Enroll Seminarians.')
    const offering = ofSeminary(db.offerings).find((item) => item.id === courseId)
    if (!offering) return refuse(404, 'No Record Found.')
    if (semesterOf(offering.semesterId)?.status === 'Locked') return refuse(400, 'This Semester Is Locked.')
    const ids = yearLevel ? ofSeminary(db.seminarians).filter((person) => person.yearLevel === yearLevel && inFormation(person.status)).map((person) => person.id) : seminarianIds
    const added = ids.filter((id) => !offering.enrollments.some((item) => item.seminarianId === id))
    if (added.length === 0) return refuse(400, 'Everyone Chosen Is Already Enrolled.')
    added.forEach((seminarianId) => { offering.enrollments.push({ seminarianId, grade: null, comment: '', savedOn: null }) })
    offering.submitted = false
    writeAudit('Edit', `Course ${offering.code}`, `${String(added.length)} seminarian(s) enrolled.`, 'Administration')
    return ok(added.length, 'Enrolled Successfully.')
  },

  unenroll: (courseId: number, seminarianId: number) => {
    if (!canAdminister()) return refuse(403, 'You Need The Administration Group To Enroll Seminarians.')
    const offering = ofSeminary(db.offerings).find((item) => item.id === courseId)
    if (!offering) return refuse(404, 'No Record Found.')
    if (semesterOf(offering.semesterId)?.status === 'Locked') return refuse(400, 'This Semester Is Locked.')
    offering.enrollments = offering.enrollments.filter((item) => item.seminarianId !== seminarianId)
    writeAudit('Edit', `Course ${offering.code}`, `${seminarianNameOf(seminarianId)} removed.`, 'Administration')
    return ok(null, 'Removed Successfully.')
  },

  course: (id: number) => {
    const offering = ofSeminary(db.offerings).find((item) => item.id === id)
    const semester = offering ? semesterOf(offering.semesterId) : undefined
    if (!offering || !semester) return refuse(404, 'No Record Found.')
    if (!visible(offering)) return refuse(403, 'You Can Open Only Your Own Courses.')
    const rows: GradeRow[] = offering.enrollments.map((item) => ({
      seminarianId: item.seminarianId, name: seminarianNameOf(item.seminarianId), yearLevel: seminarianById(item.seminarianId)?.yearLevel ?? '-', grade: item.grade, comment: item.comment, savedOn: item.savedOn,
    })).sort((a, b) => a.name.localeCompare(b.name))
    return ok<CourseDetail>({ course: toRow(offering), semester, rows, grades: gradeOptions(), canEdit: semester.status !== 'Locked', canAdminister: canAdminister() })
  },

  /** Saves the grades of a course; `submit` hands them in (every enrolled man needs a grade). Faculty for their own courses, until the semester is locked. */
  saveGrades: (id: number, rows: GradeInput[], submit: boolean) => {
    const offering = ofSeminary(db.offerings).find((item) => item.id === id)
    const semester = offering ? semesterOf(offering.semesterId) : undefined
    if (!offering || !semester) return refuse(404, 'No Record Found.')
    if (!visible(offering)) return refuse(403, 'You Can Enter Grades Only For Your Own Courses.')
    if (semester.status === 'Locked') return refuse(400, 'This Semester Is Locked; Grades Can No Longer Change.')
    const scale = new Set(gradeOptions().map((option) => option.value))
    if (rows.some((row) => row.grade !== null && !scale.has(row.grade))) return refuse(400, 'A Grade Is Not On The Seminary Grade Scale.')
    if (submit && rows.some((row) => row.grade === null)) return refuse(400, 'Enter A Grade For Every Seminarian Before Submitting.')
    rows.forEach((row) => {
      const enrollment = offering.enrollments.find((item) => item.seminarianId === row.seminarianId)
      if (!enrollment) return
      if (enrollment.grade !== row.grade || enrollment.comment !== row.comment) enrollment.savedOn = TODAY
      enrollment.grade = row.grade
      enrollment.comment = row.comment
    })
    if (submit) offering.submitted = true
    if (semester.status === 'Open') semester.status = 'Grading'
    writeAudit('Edit', `Course ${offering.code}`, submit ? 'Grades submitted.' : `${String(rows.filter((row) => row.grade !== null).length)} grade(s) saved.`)
    return ok(null, submit ? 'Grades Submitted Successfully.' : 'Saved Successfully.')
  },

  lockPreview: (semesterId: number) => ok<LockPreview>({
    missing: ofSeminary(db.offerings).filter((offering) => offering.semesterId === semesterId)
      .map((offering) => ({ code: offering.code, title: offering.title, missing: offering.enrollments.filter((item) => item.grade === null).length }))
      .filter((row) => row.missing > 0),
  }),

  /** Locks a semester: grades can no longer change, the transcripts count it. Missing grades block the lock unless they are marked Incomplete (I). */
  lockSemester: (semesterId: number, markIncomplete: boolean) => {
    if (!canAdminister()) return refuse(403, 'You Need The Administration Group To Lock A Semester.')
    const semester = semesterOf(semesterId)
    if (!semester) return refuse(404, 'No Record Found.')
    if (semester.status === 'Locked') return refuse(400, 'This Semester Is Already Locked.')
    const offerings = ofSeminary(db.offerings).filter((offering) => offering.semesterId === semesterId)
    const missing = offerings.flatMap((offering) => offering.enrollments.filter((item) => item.grade === null))
    if (missing.length > 0 && !markIncomplete) return refuse(400, 'Some Grades Are Missing. Mark Them Incomplete To Lock Anyway.')
    missing.forEach((item) => { item.grade = 'I'; item.savedOn = TODAY })
    semester.status = 'Locked'
    writeAudit('Edit', `Semester · ${semester.term} ${semester.year}`, `Locked${missing.length > 0 ? ` with ${String(missing.length)} incomplete grade(s)` : ''}; credits totalled.`, 'Administration')
    return ok(null, 'Semester Locked. Credits Are Totalled.')
  },

  transcripts: () => {
    if (!isAdmin(currentStaff())) return refuse(403, 'Only An Admin Can Open The Transcripts.')
    return ok<TranscriptRow[]>(ofSeminary(db.seminarians).filter((person) => person.stage !== 'Minor Seminary Pathway').map((person) => ({
      seminarianId: person.id, name: seminarianNameOf(person.id), stage: person.stage, yearLevel: person.yearLevel, status: person.status, credits: creditsOf(person.id).total,
      prerequisites: prerequisitesOf(person.id), lastRelease: db.transcriptReleases.filter((release) => release.seminarianId === person.id).map((release) => release.releasedOn).sort().at(-1) ?? null,
    })).sort((a, b) => a.name.localeCompare(b.name)))
  },

  transcript: (seminarianId: number) => {
    const person = seminarianById(seminarianId)
    if (!person || person.seminaryId !== currentSeminaryId()) return refuse(404, 'No Record Found.')
    const courses = completedCourses(seminarianId)
    const groups: TranscriptGroup[] = []
    courses.forEach((course) => {
      let group = groups.find((item) => item.year === course.year && item.term === course.term)
      if (!group) {
        group = { year: course.year, term: course.term, credits: 0, courses: [] }
        groups.push(group)
      }
      group.courses.push(course)
      group.credits += course.credits
    })
    return ok<Transcript>({
      seminarianId, name: seminarianNameOf(seminarianId), seminary: currentSeminary()?.name ?? '-', sponsor: sponsorOf(person)?.name ?? '-', stage: person.stage, yearLevel: person.yearLevel,
      dateOfBirth: person.dateOfBirth, groups, credits: creditsOf(seminarianId), prerequisites: prerequisitesOf(seminarianId),
      releases: db.transcriptReleases.filter((release) => release.seminarianId === seminarianId).map(({ releasedOn, releasedTo, by }) => ({ releasedOn, releasedTo, by })),
    })
  },

  releaseTranscript: (seminarianId: number) => {
    if (!isAdmin(currentStaff())) return refuse(403, 'Only An Admin Can Release A Transcript.')
    const person = seminarianById(seminarianId)
    if (!person || person.seminaryId !== currentSeminaryId()) return refuse(404, 'No Record Found.')
    const sponsor = sponsorOf(person)?.name ?? 'Sponsor'
    db.transcriptReleases.push({ seminarianId, releasedOn: TODAY, releasedTo: sponsor, by: currentUserName() })
    writeAudit('Release', `Transcript · ${seminarianNameOf(seminarianId)}`, `Transcript released to ${sponsor}.`, 'Formation Decisions')
    pushNotification(person.seminaryId, 'Released', `Transcript of ${seminarianNameOf(seminarianId)} released to ${sponsor}.`, '/academics')
    return ok(null, `Transcript Released To ${sponsor}.`)
  },
}
