import type {
  Application, AuditEntry, CourseOffering, EvaluationCycle, EvaluationRecord, MenuKey, NotificationEntry, NotificationPreferences, Petition, Placement, Semester, Seminarian, SeminarianRecord,
  Seminary, SeminarySettings, Sponsor, StaffMember, StageProposal, TaskEntry, TranscriptRelease,
} from './model'
import { buildChecklist } from './seedChecklist'
import {
  createCycles, createEvaluations, createOfferings, createPetitions, createPlacements, createProposals, createRecords, createSemesters, createTranscriptReleases,
} from './seedPhases'

export { buildChecklist }

/** The prototype's database: one fresh copy per page load, so every change resets on reload. */
export interface PrototypeDb {
  seminaries: Seminary[]
  sponsors: Sponsor[]
  staff: StaffMember[]
  seminarians: Seminarian[]
  applications: Application[]
  settings: Record<number, SeminarySettings>
  audit: AuditEntry[]
  notifications: NotificationEntry[]
  tasks: TaskEntry[]
  /** People already in Catholic Connect who can be added as staff (Add Staff search). */
  directory: { id: number; title: string; firstName: string; lastName: string; email: string; phone: string }[]
  /** Phase 4: personal details, stage history, documents, consent and milestones of each seminarian (by seminarian id). */
  records: Record<number, SeminarianRecord>
  /** Phase 5: stage proposals (pending, approved, rejected). */
  proposals: StageProposal[]
  /** Phase 6: evaluation cycles and evaluations (a correction is a new record with `version` 2). */
  cycles: EvaluationCycle[]
  evaluations: EvaluationRecord[]
  /** Phase 7: semesters, course offerings with enrollments and grades, transcript releases. */
  semesters: Semester[]
  offerings: CourseOffering[]
  transcriptReleases: TranscriptRelease[]
  /** Phase 8: internship placements with logs and supervisor evaluations. */
  placements: Placement[]
  /** Phase 9: milestone petitions. */
  petitions: Petition[]
  /** Phase 11: notification preferences by account key (created on first read). */
  preferences: Record<string, NotificationPreferences>
}

//#region Rights
const FORMATOR_MENUS: MenuKey[] = ['dashboard', 'seminarians', 'formation', 'evaluations', 'internships', 'milestones', 'reports']
const FACULTY_MENUS: MenuKey[] = ['dashboard', 'seminarians', 'evaluations', 'academics', 'milestones']
const ALL_MENUS: MenuKey[] = ['dashboard', 'admissions', 'seminarians', 'formation', 'evaluations', 'academics', 'internships', 'milestones', 'reports', 'administration']
const union = (...lists: MenuKey[][]) => ALL_MENUS.filter((key) => lists.some((list) => list.includes(key)))
//#endregion


/** A fresh copy of the mock data (St. Mary Seminary, Cleveland, academic year 2026-2027, Fall 2026). */
export function createSeed(): PrototypeDb {
  const seed: Omit<PrototypeDb, 'records'> = {
    seminaries: [
      {
        id: 1, name: 'St. Mary Seminary', abbreviation: 'SMS', type: 'Major Seminary', ownerType: 'Diocese', owner: 'Diocese Of Cleveland', province: null, locatedIn: 'Diocese Of Cleveland',
        stagesOffered: ['Propaedeutic', 'Discipleship', 'Configuration', 'Vocational Synthesis'], address: '28700 Euclid Avenue', city: 'Wickliffe', state: 'Ohio', country: 'United States',
        phone: '(440) 555-0140', email: 'office@stmary.example.org', website: 'https://stmary.example.org', academicYear: '2026-2027', currentSemester: 'Fall 2026', status: 'Active',
      },
      {
        id: 2, name: 'Borromeo College Seminary', abbreviation: 'BCS', type: 'Minor Seminary', ownerType: 'Diocese', owner: 'Diocese Of Cleveland', province: null, locatedIn: 'Diocese Of Cleveland',
        stagesOffered: ['Minor Seminary Pathway'], address: '28700 Euclid Avenue', city: 'Wickliffe', state: 'Ohio', country: 'United States',
        phone: '(440) 555-0175', email: 'office@borromeo.example.org', website: 'https://borromeo.example.org', academicYear: '2026-2027', currentSemester: 'Fall 2026', status: 'Active',
      },
    ],
    sponsors: [
      { id: 1, name: 'Diocese Of Cleveland', type: 'Diocesan', approvalAuthority: 'Most Rev. Daniel Hart, Bishop Of Cleveland', vocationDirector: 'Fr. Kevin Doyle', contactEmail: 'vocations@cleveland.example.org' },
      { id: 2, name: 'Diocese Of Toledo', type: 'Diocesan', approvalAuthority: 'Most Rev. Martin Gray, Bishop Of Toledo', vocationDirector: 'Fr. Adam Price', contactEmail: 'vocations@toledo.example.org' },
      { id: 3, name: 'Diocese Of Youngstown', type: 'Diocesan', approvalAuthority: 'Most Rev. Thomas Ward, Bishop Of Youngstown', vocationDirector: 'Fr. Luke Sharp', contactEmail: 'vocations@youngstown.example.org' },
      { id: 4, name: 'Congregation Of Holy Cross', type: 'Religious', approvalAuthority: 'Very Rev. Mark Ellis, CSC, Provincial', vocationDirector: 'Br. Simon Hale, CSC', contactEmail: 'vocations@holycross.example.org' },
      { id: 5, name: 'Diocese Of Columbus', type: 'Diocesan', approvalAuthority: 'Most Rev. John Avery, Bishop Of Columbus', vocationDirector: 'Fr. Neil Brandt', contactEmail: 'vocations@columbus.example.org' },
    ],
    staff: [
      { id: 1, title: 'Fr.', firstName: 'Michael', lastName: 'Reyes', email: 'mreyes@example.org', phone: '(440) 555-0101', roles: ['Admin'], groups: ['Administration', 'Formation Decisions'], confidential: true, startDate: '2019-08-01', endDate: null, source: 'Added Here', seminaryIds: [1], menuRights: ALL_MENUS, courses: [] },
      { id: 2, title: 'Mrs.', firstName: 'Linda', lastName: 'Shaw', email: 'lshaw@example.org', phone: '(440) 555-0102', roles: ['Admin'], groups: ['Administration'], confidential: false, startDate: '2021-01-11', endDate: null, source: 'Added Here', seminaryIds: [1], menuRights: ALL_MENUS, courses: [] },
      { id: 3, title: 'Fr.', firstName: 'Thomas', lastName: 'Grant', email: 'tgrant@example.org', phone: '(440) 555-0103', roles: ['Formator'], groups: [], confidential: false, startDate: '2022-08-15', endDate: null, source: 'Added Here', seminaryIds: [1], menuRights: FORMATOR_MENUS, courses: [] },
      { id: 4, title: 'Dr.', firstName: 'Anne', lastName: 'Keller', email: 'akeller@example.org', phone: '(440) 555-0104', roles: ['Faculty'], groups: [], confidential: false, startDate: '2020-08-17', endDate: null, source: 'Added Here', seminaryIds: [1], menuRights: FACULTY_MENUS, courses: ['PHIL 301', 'THEO 510'] },
      { id: 5, title: 'Fr.', firstName: 'Paul', lastName: 'Brennan', email: 'pbrennan@example.org', phone: '(440) 555-0105', roles: ['Formator', 'Faculty'], groups: [], confidential: false, startDate: '2018-08-20', endDate: null, source: 'Added Here', seminaryIds: [1, 2], menuRights: union(FORMATOR_MENUS, FACULTY_MENUS), courses: ['THEO 420'] },
      { id: 6, title: 'Fr.', firstName: 'David', lastName: 'Kowalski', email: 'dkowalski@example.org', phone: '(440) 555-0106', roles: ['Formator'], groups: [], confidential: false, startDate: '2023-08-14', endDate: null, source: 'Added Here', seminaryIds: [1], menuRights: FORMATOR_MENUS, courses: [] },
      { id: 7, title: 'Dr.', firstName: 'Maria', lastName: 'Santos', email: 'msantos@example.org', phone: '(440) 555-0107', roles: ['Faculty'], groups: [], confidential: false, startDate: '2019-08-19', endDate: '2026-06-30', source: 'Added Here', seminaryIds: [1], menuRights: FACULTY_MENUS, courses: [] },
      { id: 8, title: 'Br.', firstName: 'Kevin', lastName: 'Walsh, CSC', email: 'kwalsh@example.org', phone: '(574) 555-0108', roles: [], groups: [], confidential: false, startDate: '2026-11-02', endDate: null, source: 'Assigned By Congregation Of Holy Cross', seminaryIds: [1], menuRights: [], courses: [] },
      { id: 9, title: 'Fr.', firstName: 'James', lastName: 'Whitfield', email: 'jwhitfield@example.org', phone: '(440) 555-0109', roles: ['Faculty'], groups: [], confidential: false, startDate: '2027-01-11', endDate: null, source: 'Added Here', seminaryIds: [1], menuRights: FACULTY_MENUS, courses: [] },
      { id: 10, title: 'Fr.', firstName: 'Robert', lastName: 'Lindgren', email: 'rlindgren@example.org', phone: '(440) 555-0110', roles: ['Admin'], groups: ['Administration', 'Formation Decisions'], confidential: true, startDate: '2020-07-01', endDate: null, source: 'Added Here', seminaryIds: [2], menuRights: ALL_MENUS, courses: [] },
    ],
    seminarians: [
      { id: 1, seminaryId: 1, title: '', firstName: 'John', lastName: 'Miller', email: 'jmiller@example.org', dateOfBirth: '1999-04-12', sponsorId: 1, path: 'Theology', stage: 'Configuration', yearLevel: 'Theology I', formatorId: 3, spiritualDirector: 'Fr. Paul Brennan', spiritualDirectorStaffId: 5, status: 'Active', religiousStage: null, hasAccount: true },
      { id: 2, seminaryId: 1, title: '', firstName: 'Peter', lastName: 'Novak', email: 'pnovak@example.org', dateOfBirth: '2001-09-03', sponsorId: 2, path: 'Pre-Theology', stage: 'Discipleship', yearLevel: 'Pre-Theology II', formatorId: 3, spiritualDirector: 'Fr. Henry Cole', spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 3, seminaryId: 1, title: 'Br.', firstName: 'Luke', lastName: 'Martin, CSC', email: 'lmartin@example.org', dateOfBirth: '1997-02-21', sponsorId: 4, path: 'Theology', stage: 'Configuration', yearLevel: 'Theology II', formatorId: 6, spiritualDirector: 'Fr. Owen Pratt, CSC', spiritualDirectorStaffId: null, status: 'Active', religiousStage: 'Temporary Vows (Since Aug 2025)', hasAccount: false },
      { id: 4, seminaryId: 1, title: '', firstName: 'Daniel', lastName: 'Ortiz', email: 'dortiz@example.org', dateOfBirth: '2004-06-30', sponsorId: 1, path: 'College', stage: 'Propaedeutic', yearLevel: 'Propaedeutic Year', formatorId: 3, spiritualDirector: 'Fr. Henry Cole', spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 5, seminaryId: 1, title: 'Rev. Mr.', firstName: 'James', lastName: "O'Connor", email: 'joconnor@example.org', dateOfBirth: '1995-11-08', sponsorId: 3, path: 'Theology', stage: 'Vocational Synthesis', yearLevel: 'Theology IV (Deacon Year)', formatorId: 6, spiritualDirector: 'Fr. Henry Cole', spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 6, seminaryId: 1, title: '', firstName: 'Matthew', lastName: 'Clarke', email: 'mclarke@example.org', dateOfBirth: '2006-01-17', sponsorId: 1, path: 'College', stage: 'Discipleship', yearLevel: 'College I', formatorId: 6, spiritualDirector: null, spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 7, seminaryId: 1, title: '', firstName: 'Andrew', lastName: 'Kim', email: 'akim@example.org', dateOfBirth: '2005-03-09', sponsorId: 5, path: 'College', stage: 'Discipleship', yearLevel: 'College II', formatorId: 5, spiritualDirector: 'Fr. Henry Cole', spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 8, seminaryId: 1, title: '', firstName: 'Samuel', lastName: 'Reed', email: 'sreed@example.org', dateOfBirth: '2004-12-01', sponsorId: 2, path: 'College', stage: 'Discipleship', yearLevel: 'College III', formatorId: 6, spiritualDirector: 'Fr. Henry Cole', spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 9, seminaryId: 1, title: '', firstName: 'Benjamin', lastName: 'Hayes', email: 'bhayes@example.org', dateOfBirth: '2003-07-25', sponsorId: 1, path: 'College', stage: 'Discipleship', yearLevel: 'College IV', formatorId: 5, spiritualDirector: 'Fr. Owen Pratt, CSC', spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 10, seminaryId: 1, title: '', firstName: 'Christopher', lastName: 'Lane', email: 'clane@example.org', dateOfBirth: '1998-05-14', sponsorId: 3, path: 'Theology', stage: 'Configuration', yearLevel: 'Theology III', formatorId: 6, spiritualDirector: 'Fr. Henry Cole', spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 11, seminaryId: 1, title: '', firstName: 'Joseph', lastName: 'Turner', email: 'jturner@example.org', dateOfBirth: '1997-10-02', sponsorId: 1, path: 'Theology', stage: 'Configuration', yearLevel: 'Pastoral Year', formatorId: 6, spiritualDirector: 'Fr. Henry Cole', spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 12, seminaryId: 1, title: '', firstName: 'Nathan', lastName: 'Brooks', email: 'nbrooks@example.org', dateOfBirth: '2002-08-19', sponsorId: 5, path: 'Pre-Theology', stage: 'Discipleship', yearLevel: 'Pre-Theology I', formatorId: 6, spiritualDirector: null, spiritualDirectorStaffId: null, status: 'On Leave', religiousStage: null, hasAccount: false },
      { id: 13, seminaryId: 1, title: '', firstName: 'Ryan', lastName: 'Foster', email: 'rfoster@example.org', dateOfBirth: '2000-02-11', sponsorId: 2, path: 'Theology', stage: 'Configuration', yearLevel: 'Theology I', formatorId: null, spiritualDirector: null, spiritualDirectorStaffId: null, status: 'Withdrawn', religiousStage: null, hasAccount: false },
      { id: 14, seminaryId: 1, title: '', firstName: 'Gabriel', lastName: 'Duarte', email: 'gduarte@example.org', dateOfBirth: '2005-10-27', sponsorId: 1, path: 'College', stage: 'Propaedeutic', yearLevel: 'Propaedeutic Year', formatorId: 3, spiritualDirector: 'Fr. Henry Cole', spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 15, seminaryId: 2, title: '', firstName: 'Aaron', lastName: 'Webb', email: 'awebb@example.org', dateOfBirth: '2010-04-02', sponsorId: 1, path: 'Minor Seminary', stage: 'Minor Seminary Pathway', yearLevel: 'Grade 11', formatorId: 5, spiritualDirector: null, spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
      { id: 16, seminaryId: 2, title: '', firstName: 'Kevin', lastName: 'Morris', email: 'kmorris@example.org', dateOfBirth: '2011-01-15', sponsorId: 1, path: 'Minor Seminary', stage: 'Minor Seminary Pathway', yearLevel: 'Grade 10', formatorId: 5, spiritualDirector: null, spiritualDirectorStaffId: null, status: 'Active', religiousStage: null, hasAccount: false },
    ],
    applications: [
      {
        id: 1, seminaryId: 1, code: 'APP-2027-0001', firstName: 'Luke', lastName: 'Brennan', dateOfBirth: '2002-03-18', email: 'lbrennan@example.org', phone: '(440) 555-0188', address: '412 Mayfield Road', city: 'Lyndhurst', state: 'Ohio', parish: 'St. Clare, Lyndhurst',
        sponsorId: 1, sponsorContact: 'Fr. Kevin Doyle', path: 'Pre-Theology', startYear: '2027-2028', source: 'Sent From Sponsor', receivedOn: '2026-11-20', status: 'Ready', checklist: buildChecklist([]),
        activity: [{ at: '2026-11-20T09:12:00', by: 'Diocese Of Cleveland', text: 'Arrived through Send To Seminary with all papers.' }, { at: '2026-11-21T14:30:00', by: 'Mrs. Linda Shaw', text: 'Checklist reviewed: all items received.' }],
        education: [{ school: 'Case Western Reserve University', program: 'BS Engineering', years: '2020-2024' }], priorFormation: '', startingStageOther: false, startingStageReason: '', guardian: null, returnReason: null, seminarianId: null,
      },
      {
        id: 2, seminaryId: 1, code: 'APP-2027-0002', firstName: 'Marcus', lastName: 'Webb', dateOfBirth: '2003-06-07', email: 'mwebb@example.org', phone: '(419) 555-0122', address: '18 Oak Street', city: 'Toledo', state: 'Ohio', parish: 'Rosary Cathedral, Toledo',
        sponsorId: 2, sponsorContact: 'Fr. Adam Price', path: 'Pre-Theology', startYear: '2027-2028', source: 'Sent From Sponsor', receivedOn: '2026-11-18', status: 'Missing Items', checklist: buildChecklist(['medical', 'psychological']),
        activity: [{ at: '2026-11-18T11:05:00', by: 'Diocese Of Toledo', text: 'Arrived through Send To Seminary.' }, { at: '2026-11-19T10:00:00', by: 'Mrs. Linda Shaw', text: 'Medical and psychological reports are still missing.' }],
        education: [{ school: 'University Of Toledo', program: 'BA History', years: '2021-2025' }], priorFormation: '', startingStageOther: false, startingStageReason: '', guardian: null, returnReason: null, seminarianId: null,
      },
      {
        id: 3, seminaryId: 1, code: 'APP-2027-0003', firstName: 'Ethan', lastName: 'Cole', dateOfBirth: '2009-02-14', email: 'ecole@example.org', phone: '(216) 555-0145', address: '77 Lake Avenue', city: 'Cleveland', state: 'Ohio', parish: 'St. Ann, Cleveland Heights',
        sponsorId: 1, sponsorContact: 'Fr. Kevin Doyle', path: 'Minor Seminary', startYear: '2027-2028', source: 'Paper Application', receivedOn: '2026-11-25', status: 'New', checklist: buildChecklist([], true),
        activity: [{ at: '2026-11-25T15:40:00', by: 'Mrs. Linda Shaw', text: 'Paper application added.' }],
        education: [{ school: 'St. Ignatius High School', program: 'Grade 11', years: '2023-2026' }], priorFormation: '', startingStageOther: false, startingStageReason: '',
        guardian: { name: 'Laura Cole', email: 'lcole@example.org', phone: '(216) 555-0146' }, returnReason: null, seminarianId: null,
      },
      {
        id: 4, seminaryId: 1, code: 'APP-2027-0004', firstName: 'Noah', lastName: 'Fischer', dateOfBirth: '2001-12-03', email: 'nfischer@example.org', phone: '(330) 555-0167', address: '9 Market Street', city: 'Youngstown', state: 'Ohio', parish: 'St. Columba Cathedral, Youngstown',
        sponsorId: 3, sponsorContact: 'Fr. Luke Sharp', path: 'Pre-Theology', startYear: '2027-2028', source: 'Sent From Sponsor', receivedOn: '2026-11-24', status: 'New', checklist: buildChecklist(['references']),
        activity: [{ at: '2026-11-24T08:50:00', by: 'Diocese Of Youngstown', text: 'Arrived through Send To Seminary with papers.' }],
        education: [{ school: 'Youngstown State University', program: 'BA Philosophy', years: '2020-2024' }], priorFormation: '', startingStageOther: false, startingStageReason: '', guardian: null, returnReason: null, seminarianId: null,
      },
      {
        id: 5, seminaryId: 1, code: 'APP-2027-0005', firstName: 'Isaac', lastName: 'Moreno', dateOfBirth: '2004-05-22', email: 'imoreno@example.org', phone: '(614) 555-0133', address: '220 High Street', city: 'Columbus', state: 'Ohio', parish: 'St. Joseph Cathedral, Columbus',
        sponsorId: 5, sponsorContact: 'Fr. Neil Brandt', path: 'College', startYear: '2027-2028', source: 'Sent From Sponsor', receivedOn: '2026-11-10', status: 'Missing Items', checklist: buildChecklist(['transcripts']),
        activity: [{ at: '2026-11-10T13:15:00', by: 'Diocese Of Columbus', text: 'Arrived through Send To Seminary.' }, { at: '2026-11-12T09:30:00', by: 'Fr. Michael Reyes', text: 'Final high school transcript requested.' }],
        education: [{ school: 'Bishop Watterson High School', program: 'High School Diploma', years: '2018-2022' }], priorFormation: '', startingStageOther: false, startingStageReason: '', guardian: null, returnReason: null, seminarianId: null,
      },
      {
        id: 6, seminaryId: 1, code: 'APP-2027-0006', firstName: 'Simon', lastName: 'Hale', dateOfBirth: '1999-09-09', email: 'shale@example.org', phone: '(574) 555-0119', address: '1 Holy Cross Drive', city: 'Notre Dame', state: 'Indiana', parish: 'Holy Cross Novitiate',
        sponsorId: 4, sponsorContact: 'Br. Simon Hale, CSC', path: 'Theology', startYear: '2027-2028', source: 'Sent From Sponsor', receivedOn: '2026-11-15', status: 'Ready', checklist: buildChecklist([]),
        activity: [{ at: '2026-11-15T10:20:00', by: 'Congregation Of Holy Cross', text: 'Arrived through Send To Seminary with all papers.' }],
        education: [{ school: 'University Of Portland', program: 'BA Theology', years: '2017-2021' }], priorFormation: 'Novitiate completed with the Congregation of Holy Cross (2024-2025).', startingStageOther: true,
        startingStageReason: 'Philosophy and novitiate completed; the congregation asks for entry into Configuration.', guardian: null, returnReason: null, seminarianId: null,
      },
      {
        id: 7, seminaryId: 1, code: 'APP-2026-0019', firstName: 'Owen', lastName: 'Price', dateOfBirth: '2003-01-30', email: 'oprice@example.org', phone: '(440) 555-0191', address: '5 Center Street', city: 'Mentor', state: 'Ohio', parish: 'St. Mary, Mentor',
        sponsorId: 1, sponsorContact: 'Fr. Kevin Doyle', path: 'College', startYear: '2026-2027', source: 'Sent From Sponsor', receivedOn: '2026-05-02', status: 'Accepted', checklist: buildChecklist([]),
        activity: [{ at: '2026-05-02T09:00:00', by: 'Diocese Of Cleveland', text: 'Arrived through Send To Seminary.' }, { at: '2026-06-10T16:00:00', by: 'Fr. Michael Reyes', text: 'Accepted; starts in Propaedeutic on 17 Aug 2026.' }],
        education: [{ school: 'Lakeland Community College', program: 'Associate Of Arts', years: '2021-2023' }], priorFormation: '', startingStageOther: false, startingStageReason: '', guardian: null, returnReason: null, seminarianId: null,
      },
      {
        id: 8, seminaryId: 1, code: 'APP-2026-0021', firstName: 'Caleb', lastName: 'Young', dateOfBirth: '2002-07-12', email: 'cyoung@example.org', phone: '(419) 555-0150', address: '41 River Road', city: 'Findlay', state: 'Ohio', parish: 'St. Michael, Findlay',
        sponsorId: 2, sponsorContact: 'Fr. Adam Price', path: 'Pre-Theology', startYear: '2026-2027', source: 'Sent From Sponsor', receivedOn: '2026-05-20', status: 'Returned', checklist: buildChecklist(['psychological', 'background']),
        activity: [{ at: '2026-05-20T10:00:00', by: 'Diocese Of Toledo', text: 'Arrived through Send To Seminary.' }, { at: '2026-07-01T11:30:00', by: 'Fr. Michael Reyes', text: 'Returned: the sponsor asked to defer entry by one year.' }],
        education: [{ school: 'Bowling Green State University', program: 'BS Biology', years: '2020-2024' }], priorFormation: '', startingStageOther: false, startingStageReason: '', guardian: null,
        returnReason: 'The sponsor asked to defer entry by one year.', seminarianId: null,
      },
      {
        id: 9, seminaryId: 1, code: 'APP-2027-0007', firstName: 'Adrian', lastName: 'Lopez', dateOfBirth: '2005-08-16', email: 'alopez@example.org', phone: '(216) 555-0171', address: '300 Euclid Avenue', city: 'Cleveland', state: 'Ohio', parish: 'St. John Cathedral, Cleveland',
        sponsorId: 1, sponsorContact: 'Fr. Kevin Doyle', path: 'College', startYear: '2027-2028', source: 'Paper Application', receivedOn: '2026-11-26', status: 'New', checklist: buildChecklist([], true),
        activity: [{ at: '2026-11-26T12:10:00', by: 'Mrs. Linda Shaw', text: 'Paper application added.' }],
        education: [{ school: 'Cuyahoga Community College', program: 'General Studies', years: '2023-2025' }], priorFormation: '', startingStageOther: false, startingStageReason: '', guardian: null, returnReason: null, seminarianId: null,
      },
      {
        id: 10, seminaryId: 1, code: 'APP-2026-0016', firstName: 'Gabriel', lastName: 'Duarte', dateOfBirth: '2005-10-27', email: 'gduarte@example.org', phone: '(440) 555-0177', address: '88 Chardon Road', city: 'Euclid', state: 'Ohio', parish: 'St. Robert, Euclid',
        sponsorId: 1, sponsorContact: 'Fr. Kevin Doyle', path: 'College', startYear: '2026-2027', source: 'Sent From Sponsor', receivedOn: '2026-04-11', status: 'Accepted', checklist: buildChecklist([]),
        activity: [{ at: '2026-04-11T09:00:00', by: 'Diocese Of Cleveland', text: 'Arrived through Send To Seminary.' }, { at: '2026-05-28T15:00:00', by: 'Fr. Michael Reyes', text: 'Accepted; starts in Propaedeutic on 17 Aug 2026.' }],
        education: [{ school: 'Euclid High School', program: 'High School Diploma', years: '2020-2024' }], priorFormation: '', startingStageOther: false, startingStageReason: '', guardian: null, returnReason: null, seminarianId: 14,
      },
    ],
    settings: { 1: createSettings(), 2: createSettings() },
    audit: createAudit(),
    notifications: [
      { id: 1, seminaryId: 1, type: 'Application', text: 'New application from Diocese Of Youngstown: Noah Fischer.', at: '2026-11-24T08:51:00', read: false, to: '/admissions', accountKey: null },
      { id: 2, seminaryId: 1, type: 'Due Date', text: "Evaluation draft for John Miller is due on 30 Nov 2026.", at: '2026-11-23T07:00:00', read: false, to: '/evaluations', accountKey: null },
      { id: 3, seminaryId: 1, type: 'Task', text: 'Peter Novak\'s evaluation is signed and waits for his reading.', at: '2026-11-22T16:20:00', read: false, to: '/evaluations', accountKey: null },
      { id: 4, seminaryId: 1, type: 'Acknowledged', text: 'Bishop Of Cleveland acknowledged Joseph Turner\'s evaluation.', at: '2026-11-20T10:05:00', read: true, to: '/evaluations', accountKey: null },
      { id: 5, seminaryId: 1, type: 'Milestone', text: 'Lector petition of John Miller is open for votes.', at: '2026-11-18T09:30:00', read: true, to: '/milestones', accountKey: null },
      { id: 6, seminaryId: 1, type: 'Status', text: 'Nathan Brooks: leave of absence recorded.', at: '2026-11-02T14:00:00', read: true, to: '/seminarians', accountKey: null },
      { id: 7, seminaryId: 2, type: 'Due Date', text: 'Aaron Webb: evaluation draft is due on 05 Dec 2026.', at: '2026-11-21T08:00:00', read: false, to: '/evaluations', accountKey: null },
      { id: 8, seminaryId: 1, type: 'Due Date', text: 'Your self-evaluation for 2026-2027 was due on 20 Nov 2026.', at: '2026-11-21T07:00:00', read: false, to: '/my-evaluations', accountKey: 'seminarian-1' },
      { id: 9, seminaryId: 1, type: 'Milestone', text: 'Your Lector petition is open for the formation team votes.', at: '2026-11-18T09:31:00', read: true, to: '/my-formation', accountKey: 'seminarian-1' },
    ],
    tasks: [
      { id: 1, seminaryId: 1, task: 'Accept Or Return The Application Of Luke Brennan', seminarianId: null, type: 'Review', dueDate: '2026-11-30', status: 'Open', to: '/admissions', staffIds: [1, 10], formationDecision: true },
      { id: 2, seminaryId: 1, task: 'Approve The Proposal To Move Gabriel Duarte To Discipleship', seminarianId: 14, type: 'Approval', dueDate: '2026-11-25', status: 'Open', to: '/formation', staffIds: [1], formationDecision: true },
      { id: 3, seminaryId: 1, task: 'Sign The Annual Evaluation', seminarianId: 2, type: 'Signature', dueDate: '2026-12-05', status: 'Open', to: '/evaluations', staffIds: [1], formationDecision: true },
      { id: 4, seminaryId: 1, task: 'Release The Annual Evaluation', seminarianId: 5, type: 'Approval', dueDate: '2026-12-01', status: 'In Progress', to: '/evaluations', staffIds: [1], formationDecision: true },
      { id: 5, seminaryId: 1, task: 'Send The Priesthood Petition To The Sponsor', seminarianId: 5, type: 'Approval', dueDate: '2026-11-20', status: 'Open', to: '/milestones', staffIds: [1], formationDecision: true },
      { id: 6, seminaryId: 1, task: 'Chase The Missing Medical And Psychological Reports', seminarianId: null, type: 'Review', dueDate: '2026-11-26', status: 'In Progress', to: '/admissions', staffIds: [1, 2], formationDecision: false },
      { id: 7, seminaryId: 1, task: 'Set Up The Spring 2027 Semester', seminarianId: null, type: 'Review', dueDate: '2026-12-15', status: 'Open', to: '/academics', staffIds: [1, 2], formationDecision: false },
      { id: 8, seminaryId: 1, task: 'Renew The Agreement With Cleveland Clinic CPE', seminarianId: null, type: 'Review', dueDate: '2026-12-10', status: 'Open', to: '/internships', staffIds: [2], formationDecision: false },
      { id: 9, seminaryId: 1, task: 'Write The Annual Evaluation Draft', seminarianId: 1, type: 'Draft To Write', dueDate: '2026-11-24', status: 'In Progress', to: '/evaluations', staffIds: [3], formationDecision: false },
      { id: 10, seminaryId: 1, task: 'Revise The Sent-Back Evaluation Draft', seminarianId: 9, type: 'Draft To Write', dueDate: '2026-12-04', status: 'Open', to: '/evaluations', staffIds: [5], formationDecision: false },
      { id: 11, seminaryId: 1, task: 'Vote In The Faculty Review', seminarianId: 6, type: 'Vote', dueDate: '2026-12-02', status: 'Open', to: '/evaluations', staffIds: [3, 4, 5, 6], formationDecision: false },
      { id: 12, seminaryId: 1, task: 'Propose The Next Stage', seminarianId: 4, type: 'Approval', dueDate: '2026-12-08', status: 'Open', to: '/formation', staffIds: [3], formationDecision: false },
      { id: 13, seminaryId: 1, task: 'Enter The Grades Of PHIL 301', seminarianId: null, type: 'Grade Entry', dueDate: '2026-12-18', status: 'Open', to: '/academics', staffIds: [4], formationDecision: false },
      { id: 14, seminaryId: 1, task: 'Vote In The Faculty Review', seminarianId: 3, type: 'Vote', dueDate: '2026-11-22', status: 'Open', to: '/evaluations', staffIds: [4, 5, 6], formationDecision: false },
      { id: 15, seminaryId: 1, task: 'Enter The Grades Of THEO 420', seminarianId: null, type: 'Grade Entry', dueDate: '2026-12-18', status: 'Open', to: '/academics', staffIds: [5], formationDecision: false },
      { id: 16, seminaryId: 1, task: 'Write The Annual Evaluation Draft', seminarianId: 7, type: 'Draft To Write', dueDate: '2026-12-04', status: 'Open', to: '/evaluations', staffIds: [5], formationDecision: false },
      { id: 17, seminaryId: 2, task: 'Write The Annual Evaluation Draft', seminarianId: 15, type: 'Draft To Write', dueDate: '2026-12-05', status: 'Open', to: '/evaluations', staffIds: [5, 10], formationDecision: false },
    ],
    directory: [
      { id: 101, title: 'Fr.', firstName: 'Henry', lastName: 'Cole', email: 'hcole@example.org', phone: '(440) 555-0121' },
      { id: 102, title: 'Sr.', firstName: 'Margaret', lastName: 'Doyle, OSU', email: 'mdoyle@example.org', phone: '(216) 555-0122' },
      { id: 103, title: 'Dr.', firstName: 'Paul', lastName: 'Whitman', email: 'pwhitman@example.org', phone: '(330) 555-0123' },
      { id: 104, title: 'Mr.', firstName: 'Steven', lastName: 'Park', email: 'spark@example.org', phone: '(440) 555-0124' },
    ],
    proposals: createProposals(),
    cycles: createCycles(),
    evaluations: createEvaluations(),
    semesters: createSemesters(),
    offerings: createOfferings(),
    transcriptReleases: createTranscriptReleases(),
    placements: createPlacements(),
    petitions: createPetitions(),
    preferences: {},
  }
  return { ...seed, records: createRecords(seed.seminarians) }
}

//#region Settings Seed
function createSettings(): SeminarySettings {
  return {
    yearLevels: [
      { id: 1, order: 1, name: 'Minor Seminary Grades 9-12', stage: 'Minor Seminary Pathway' },
      { id: 2, order: 2, name: 'Propaedeutic Year', stage: 'Propaedeutic' },
      { id: 3, order: 3, name: 'College I', stage: 'Discipleship' },
      { id: 4, order: 4, name: 'College II', stage: 'Discipleship' },
      { id: 5, order: 5, name: 'College III', stage: 'Discipleship' },
      { id: 6, order: 6, name: 'College IV', stage: 'Discipleship' },
      { id: 7, order: 7, name: 'Pre-Theology I', stage: 'Discipleship' },
      { id: 8, order: 8, name: 'Pre-Theology II', stage: 'Discipleship' },
      { id: 9, order: 9, name: 'Theology I', stage: 'Configuration' },
      { id: 10, order: 10, name: 'Theology II', stage: 'Configuration' },
      { id: 11, order: 11, name: 'Theology III', stage: 'Configuration' },
      { id: 12, order: 12, name: 'Pastoral Year', stage: 'Configuration' },
      { id: 13, order: 13, name: 'Theology IV (Deacon Year)', stage: 'Vocational Synthesis' },
    ],
    gradeScale: [
      { id: 1, order: 1, grade: 'A', description: 'Excellent', passing: true },
      { id: 2, order: 2, grade: 'A-', description: 'Excellent', passing: true },
      { id: 3, order: 3, grade: 'B+', description: 'Very Good', passing: true },
      { id: 4, order: 4, grade: 'B', description: 'Good', passing: true },
      { id: 5, order: 5, grade: 'B-', description: 'Good', passing: true },
      { id: 6, order: 6, grade: 'C+', description: 'Satisfactory', passing: true },
      { id: 7, order: 7, grade: 'C', description: 'Satisfactory', passing: true },
      { id: 8, order: 8, grade: 'D', description: 'Poor', passing: false },
      { id: 9, order: 9, grade: 'F', description: 'Failing', passing: false },
      { id: 10, order: 10, grade: 'P', description: 'Pass (Pass/Fail Course)', passing: true },
    ],
    courseAreas: [
      { id: 1, name: 'Philosophy' }, { id: 2, name: 'Theology' }, { id: 3, name: 'Scripture' }, { id: 4, name: 'Pastoral' }, { id: 5, name: 'Languages' }, { id: 6, name: 'Liturgy And Music' },
    ],
    prerequisites: { philosophyCredits: 30, theologyCredits: 12 },
    template: {
      version: 1,
      savedOn: '2026-08-01',
      ratingScale: ['1 Not Yet Evident', '2 Beginning', '3 Developing', '4 Consistent', '5 Exemplary'],
      dimensions: [
        { name: 'Human', criteria: ['Maturity And Self-Knowledge', 'Relationships And Community Life', 'Affective Maturity And Chastity', 'Responsibility And Work'] },
        { name: 'Spiritual', criteria: ['Faithful Prayer And Liturgy', 'Openness To Spiritual Direction (Attendance Only)', 'Simplicity Of Life'] },
        { name: 'Intellectual', criteria: ['Academic Diligence', 'Integration Of Study With Ministry', 'Theological Understanding'] },
        { name: 'Pastoral', criteria: ['Pastoral Charity', 'Preaching And Teaching', 'Collaboration With Others'] },
      ],
      narrativeFields: ['Strengths', 'Areas For Growth'],
      recommendations: ['Advance', 'Advance With Conditions', 'Repeat Or Extend', 'Recommend For A Milestone', 'Leave Of Absence', 'Withdrawal'],
    },
    sites: [
      { id: 1, name: 'St. Clare Parish, Lyndhurst', type: 'Parish', address: '5655 Mayfield Road, Lyndhurst, Ohio', supervisorName: 'Fr. Joseph Hartman', supervisorEmail: 'jhartman@example.org', supervisorPhone: '(440) 555-0131', usesParishPortal: true, approvedForSponsorIds: [1, 3, 5] },
      { id: 2, name: 'Cleveland Clinic CPE', type: 'Hospital', address: '9500 Euclid Avenue, Cleveland, Ohio', supervisorName: 'Rev. Anna Lindqvist', supervisorEmail: 'alindqvist@example.org', supervisorPhone: '(216) 555-0132', usesParishPortal: false, approvedForSponsorIds: [1, 2, 3, 4, 5] },
      { id: 3, name: 'St. Ignatius High School', type: 'School', address: '1911 West 30th Street, Cleveland, Ohio', supervisorName: 'Mr. David Ross', supervisorEmail: 'dross@example.org', supervisorPhone: '(216) 555-0133', usesParishPortal: false, approvedForSponsorIds: [1] },
      { id: 4, name: 'Grafton Correctional Institution', type: 'Prison', address: '2500 South Avon Belden Road, Grafton, Ohio', supervisorName: 'Deacon Frank Ruiz', supervisorEmail: 'fruiz@example.org', supervisorPhone: '(440) 555-0134', usesParishPortal: false, approvedForSponsorIds: [1, 2] },
    ],
    reasons: [
      { id: 1, name: 'Health', appliesTo: ['Leave Of Absence'] },
      { id: 2, name: 'Family Need', appliesTo: ['Leave Of Absence', 'Withdrawal'] },
      { id: 3, name: 'Further Discernment', appliesTo: ['Leave Of Absence', 'Withdrawal'] },
      { id: 4, name: 'Academic', appliesTo: ['Withdrawal', 'Dismissal'] },
      { id: 5, name: 'Formation Concerns', appliesTo: ['Dismissal'] },
    ],
    retentionYears: 2,
  }
}
//#endregion

//#region Audit Seed
function createAudit(): AuditEntry[] {
  const rows: Omit<AuditEntry, 'id' | 'seminaryId'>[] = [
    { at: '2026-11-26T12:10:00', user: 'Mrs. Linda Shaw', role: 'Admin', group: 'Administration', action: 'Create', record: 'Application APP-2027-0007', details: 'Paper application of Adrian Lopez added.' },
    { at: '2026-11-25T15:40:00', user: 'Mrs. Linda Shaw', role: 'Admin', group: 'Administration', action: 'Create', record: 'Application APP-2027-0003', details: 'Paper application of Ethan Cole added (under 18; parent informed).' },
    { at: '2026-11-25T09:02:00', user: 'Fr. Paul Brennan', role: 'Formator', group: '-', action: 'Refused Request', record: 'Evaluation 2026-2027 · John Miller', details: 'Refused: spiritual director attempted to vote.' },
    { at: '2026-11-24T16:45:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Formation Decisions', action: 'Sensitive View', record: 'Application APP-2027-0001', details: 'Confidential document viewed: Psychological Report.' },
    { at: '2026-11-24T08:51:00', user: 'System', role: '-', group: '-', action: 'Create', record: 'Application APP-2027-0004', details: 'Arrived from Diocese Of Youngstown through Send To Seminary.' },
    { at: '2026-11-23T10:30:00', user: 'Fr. Thomas Grant', role: 'Formator', group: '-', action: 'Edit', record: 'Evaluation 2026-2027 · John Miller', details: 'Draft saved (Human, Spiritual).' },
    { at: '2026-11-22T16:20:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Formation Decisions', action: 'Edit', record: 'Evaluation 2026-2027 · Peter Novak', details: 'Signed as Admin.' },
    { at: '2026-11-21T14:30:00', user: 'Mrs. Linda Shaw', role: 'Admin', group: 'Administration', action: 'Edit', record: 'Application APP-2027-0001', details: 'Checklist updated: all items received.' },
    { at: '2026-11-20T10:05:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Formation Decisions', action: 'Release', record: 'Evaluation 2025-2026 · Joseph Turner', details: 'Released to the Bishop Of Cleveland.' },
    { at: '2026-11-20T09:12:00', user: 'System', role: '-', group: '-', action: 'Create', record: 'Application APP-2027-0001', details: 'Arrived from Diocese Of Cleveland through Send To Seminary.' },
    { at: '2026-11-19T11:00:00', user: 'Mrs. Linda Shaw', role: 'Admin', group: 'Administration', action: 'Edit', record: 'Settings · Internship Sites', details: 'Supervisor of St. Clare Parish changed.' },
    { at: '2026-11-18T09:30:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Formation Decisions', action: 'Edit', record: 'Milestone · John Miller · Lector', details: 'Voting opened.' },
    { at: '2026-11-18T08:15:00', user: 'Dr. Anne Keller', role: 'Faculty', group: '-', action: 'Sign In', record: 'Account', details: 'Signed in.' },
    { at: '2026-11-17T13:40:00', user: 'Fr. David Kowalski', role: 'Formator', group: '-', action: 'Edit', record: 'Evaluation 2026-2027 · Matthew Clarke', details: 'Submitted for faculty review.' },
    { at: '2026-11-16T10:00:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Formation Decisions', action: 'Sensitive View', record: 'Seminarian · Br. Luke Martin, CSC', details: 'Confidential document viewed: Psychological Report.' },
    { at: '2026-11-14T15:25:00', user: 'Mrs. Linda Shaw', role: 'Admin', group: 'Administration', action: 'Create', record: 'Staff · Br. Kevin Walsh, CSC', details: 'Assigned by Congregation Of Holy Cross; no role yet.' },
    { at: '2026-11-13T09:45:00', user: 'Fr. Thomas Grant', role: 'Formator', group: '-', action: 'Create', record: 'Formation · Daniel Ortiz', details: 'Proposed next stage: Discipleship.' },
    { at: '2026-11-12T09:30:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Administration', action: 'Edit', record: 'Application APP-2027-0005', details: 'Transcript requested from the sponsor.' },
    { at: '2026-11-11T14:10:00', user: 'Dr. Anne Keller', role: 'Faculty', group: '-', action: 'Edit', record: 'Course THEO 510', details: '2 grades entered.' },
    { at: '2026-11-10T13:15:00', user: 'System', role: '-', group: '-', action: 'Create', record: 'Application APP-2027-0005', details: 'Arrived from Diocese Of Columbus through Send To Seminary.' },
    { at: '2026-11-07T10:20:00', user: 'Mrs. Linda Shaw', role: 'Admin', group: 'Administration', action: 'Edit', record: 'Seminary Profile', details: 'Website changed.' },
    { at: '2026-11-05T08:30:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Formation Decisions', action: 'Create', record: 'Evaluation Cycle · Annual 2026-2027', details: 'Cycle opened for 13 seminarians.' },
    { at: '2026-11-03T16:00:00', user: 'Fr. Paul Brennan', role: 'Faculty', group: '-', action: 'Refused Request', record: 'Seminarian · John Miller · Documents', details: 'Refused: no Confidential Documents right.' },
    { at: '2026-11-02T14:00:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Formation Decisions', action: 'Edit', record: 'Seminarian · Nathan Brooks', details: 'Leave of absence recorded; sponsor notified.' },
    { at: '2026-10-30T11:00:00', user: 'Mrs. Linda Shaw', role: 'Admin', group: 'Administration', action: 'Edit', record: 'Staff And Rights · User Rights', details: 'Reports ticked for Fr. David Kowalski.' },
    { at: '2026-10-28T09:10:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Formation Decisions', action: 'Release', record: 'Transcript · Joseph Turner', details: 'Transcript released to the Diocese Of Cleveland.' },
    { at: '2026-10-21T10:40:00', user: 'Mrs. Linda Shaw', role: 'Admin', group: 'Administration', action: 'Edit', record: 'Settings · Grade Scale', details: 'Grade P added for Pass/Fail courses.' },
    { at: '2026-10-15T08:55:00', user: 'Fr. Thomas Grant', role: 'Formator', group: '-', action: 'Sign In', record: 'Account', details: 'Signed in.' },
    { at: '2026-10-09T13:30:00', user: 'Fr. Michael Reyes', role: 'Admin', group: 'Formation Decisions', action: 'Edit', record: 'Formation · Joseph Turner', details: 'Formator changed to Fr. Thomas Grant.' },
    { at: '2026-10-01T09:00:00', user: 'Mrs. Linda Shaw', role: 'Admin', group: 'Administration', action: 'Edit', record: 'Settings · Data Retention', details: 'Closed records kept for 2 years.' },
  ]
  return rows.map((row, index) => ({ ...row, id: index + 1, seminaryId: 1 }))
}
//#endregion
