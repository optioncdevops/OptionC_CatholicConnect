import type { TransferRow } from '../types/ClergyAssignment.types'

/*
 * PROTOTYPE DATA (fictional). Clergy Assignments And Records has no API yet: `clergyAssignmentService` answers from these rows so the screen can be
 * reviewed. When the Diocese API has the endpoints, the service calls `httpClient` and this file is deleted; the page, hooks and types stay as they are.
 */

const PARISH_ROLE = { priest: 'Parish Priest', assistant: 'Assistant Pastor', associate: 'Associate Pastor', pastor: 'Pastor' } as const

const parish = (id: number, firstName: string, lastName: string, parishName: string | null, roleName: string, yearsInPost: string): TransferRow => ({
  id, firstName, lastName, parishName, clusterName: null, roleName, yearsInPost,
})

const MAPLE_VALLEY_BRENDAN = 'St. Brendan Catholic Church, Maple Valley'
const EASTON_SHEPHERD = 'Good Shepherd Catholic Church, Easton'
const LINDEN_ASCENSION = 'Ascension Catholic Church, Linden'
const MILLBROOK_LUCY = 'St. Lucy Catholic Church, Millbrook'
const BROOKHAVEN_HEART = 'Sacred Heart Catholic Church, Brookhaven'
const FAIRMONT_CLARE = 'St. Clare Catholic Church, Fairmont'
const RIVERTON_TRINITY = 'Holy Trinity Catholic Church, Riverton'
const CEDAR_MARTIN = 'St. Martin de Porres Catholic Church, Cedar Falls'
const STONEBRIDGE_PEACE = 'Queen of Peace Catholic Church, Stonebridge'
const ASHFORD_ISIDORE = 'St. Isidore Catholic Church, Ashford'
const MAPLE_VALLEY_CECILIA = 'St. Cecilia Catholic Church, Maple Valley'
const HARLOW_RAPHAEL = 'St. Raphael Catholic Church, Harlow'
const LINDEN_CONCEPTION = 'Immaculate Conception Catholic Church, Linden'

export const SAMPLE_TRANSFER_ROWS: TransferRow[] = [
  parish(501, 'Adrian', 'Abernathy', MAPLE_VALLEY_BRENDAN, PARISH_ROLE.priest, '1 Year 10 Months'),
  parish(525, 'Anselm', 'Santangelo', 'St. Thomas More Catholic Church, Maple Valley', PARISH_ROLE.priest, '8 Years 11 Months'),
  parish(526, 'Bruno', 'Okafor', 'St. Agnes Catholic Church, Harlow', PARISH_ROLE.priest, '5 Years 1 Month'),
  parish(527, 'Cormac', 'Carrow', 'Epiphany Catholic Church, Easton', PARISH_ROLE.priest, '1 Year 4 Months'),
  parish(528, 'Dominic', 'Jessup', 'St. Kateri Catholic Church, Millbrook', PARISH_ROLE.priest, '6 Years 10 Months'),
  parish(529, 'Edmund', 'Quill', MAPLE_VALLEY_BRENDAN, PARISH_ROLE.assistant, '3 Years 1 Month'),
  parish(506, 'Felix', 'Fenwick', BROOKHAVEN_HEART, PARISH_ROLE.priest, '1 Year 6 Months'),
  parish(531, 'Gabriel', 'Abernathy', EASTON_SHEPHERD, PARISH_ROLE.assistant, '3 Years 9 Months'),
  parish(507, 'Gerard', 'Merriweather', FAIRMONT_CLARE, PARISH_ROLE.priest, '3 Years 7 Months'),
  parish(532, 'Harold', 'Hollis', LINDEN_ASCENSION, PARISH_ROLE.associate, '7 Years 7 Months'),
  parish(508, 'Hugh', 'Thornbury', RIVERTON_TRINITY, PARISH_ROLE.priest, '9 Years 1 Month'),
  parish(509, 'Ignatius', 'Nguyenly', CEDAR_MARTIN, PARISH_ROLE.priest, '8 Years 10 Months'),
  parish(533, 'Isaac', 'Oakes', MAPLE_VALLEY_BRENDAN, PARISH_ROLE.assistant, '2 Years'),
  parish(510, 'Jerome', 'Dunmore', LINDEN_CONCEPTION, PARISH_ROLE.priest, '5 Years'),
  parish(535, 'Kenneth', 'Marchetti', EASTON_SHEPHERD, PARISH_ROLE.assistant, '7 Years 3 Months'),
  parish(511, 'Kieran', 'Kilbride', ASHFORD_ISIDORE, PARISH_ROLE.priest, '3 Years 8 Months'),
  parish(536, 'Lawrence', 'Fenwick', LINDEN_ASCENSION, PARISH_ROLE.associate, '1 Year 9 Months'),
  parish(512, 'Lucian', 'Rosario', STONEBRIDGE_PEACE, PARISH_ROLE.priest, '7 Years 5 Months'),
  parish(513, 'Malachi', 'Zielinski', MAPLE_VALLEY_CECILIA, PARISH_ROLE.priest, '5 Years 5 Months'),
  parish(537, 'Marcus', 'Merriweather', MAPLE_VALLEY_BRENDAN, PARISH_ROLE.assistant, '5 Years 6 Months'),
  parish(514, 'Nolan', 'Bellweather', HARLOW_RAPHAEL, PARISH_ROLE.priest, '9 Years 2 Months'),
  parish(539, 'Oscar', 'Nguyenly', EASTON_SHEPHERD, PARISH_ROLE.assistant, '1 Year 5 Months'),
  parish(515, 'Owen', 'Ives', EASTON_SHEPHERD, PARISH_ROLE.priest, '7 Years 2 Months'),
  parish(516, 'Patrick', 'Pemberton', MILLBROOK_LUCY, PARISH_ROLE.priest, '1 Year 7 Months'),
  parish(540, 'Philip', 'Dunmore', null, PARISH_ROLE.pastor, ''),
  parish(541, 'Quentin', 'Aldridge', MILLBROOK_LUCY, PARISH_ROLE.assistant, '4 Years 2 Months'),
  parish(517, 'Rafael', 'Montoya', BROOKHAVEN_HEART, PARISH_ROLE.priest, '2 Years 3 Months'),
  parish(542, 'Silas', 'Whitcombe', FAIRMONT_CLARE, PARISH_ROLE.assistant, '1 Year 1 Month'),
  parish(543, 'Thaddeus', 'Grimaldi', RIVERTON_TRINITY, PARISH_ROLE.associate, '6 Years'),
  parish(544, 'Ulrich', 'Haverford', CEDAR_MARTIN, PARISH_ROLE.assistant, '2 Years 8 Months'),
  parish(545, 'Vincent', 'Castellano', STONEBRIDGE_PEACE, PARISH_ROLE.assistant, '3 Years'),
  parish(546, 'Walter', 'Penhallow', ASHFORD_ISIDORE, PARISH_ROLE.associate, '4 Years 4 Months'),
  parish(547, 'Xavier', 'Delacroix', MAPLE_VALLEY_CECILIA, PARISH_ROLE.assistant, '10 Months'),
  parish(548, 'Yves', 'Montrose', LINDEN_CONCEPTION, PARISH_ROLE.associate, '5 Years 9 Months'),
  parish(549, 'Zachary', 'Holloway', HARLOW_RAPHAEL, PARISH_ROLE.assistant, '1 Year 2 Months'),
]

/** Priests who are away studying: they are not posted, so they are in none of the transfer lists. */
export const SAMPLE_STUDY_PEOPLE: TransferRow[] = [
  parish(550, 'Ambrose', 'Whitlock', null, PARISH_ROLE.associate, ''),
  parish(551, 'Basil', 'Ferrante', null, PARISH_ROLE.assistant, ''),
  parish(552, 'Cyril', 'Lombardi', null, PARISH_ROLE.associate, ''),
  parish(553, 'Dunstan', 'Reyes', null, PARISH_ROLE.assistant, ''),
]

/** The clusters: the priest who leads each one serves its main parish and sits on the Cluster tab. */
export const SAMPLE_CLUSTERS: { name: string; priestId: number }[] = [
  { name: 'North Lakes Cluster', priestId: 506 },
  { name: 'River Bend Cluster', priestId: 507 },
  { name: 'Hillside Cluster', priestId: 508 },
  { name: 'Harbor Cluster', priestId: 509 },
]

/** A starting assignment; the days are counted from today so the statuses (Ending Soon, Overdue) are always shown. */
export interface SeedAssignment {
  type: 'institution' | 'study' | 'outside' | 'office'
  userId: number | null
  person?: string
  home?: string
  place: string
  role: string
  city?: string
  country?: string
  startAgoDays: number
  /** Days from today to the expected end (negative: already past); null when open ended. */
  expectedEndInDays: number | null
  /** Days ago the assignment ended; omitted while it is open. */
  endedAgoDays?: number
  /** Days ago the letter of good standing is dated (outside clergy). */
  standingAgoDays?: number
  keepsPost?: boolean
}

export const SAMPLE_ASSIGNMENTS: SeedAssignment[] = [
  { type: 'institution', userId: 528, place: 'St. Clare Hospital', role: 'Chaplain', startAgoDays: 410, expectedEndInDays: 320 },
  { type: 'institution', userId: 531, place: 'Maple Valley Catholic High School', role: 'Religion Teacher', startAgoDays: 190, expectedEndInDays: 35 },
  { type: 'institution', userId: 510, place: 'Good Shepherd Retreat Center', role: 'Spiritual Director', startAgoDays: 820, expectedEndInDays: null },
  { type: 'institution', userId: 532, place: 'Holy Family Nursing Home', role: 'Chaplain', startAgoDays: 900, expectedEndInDays: -170, endedAgoDays: 172 },
  { type: 'study', userId: 550, place: 'Pontifical University, Rome', role: 'Licentiate in Canon Law', city: 'Rome', country: 'Italy', startAgoDays: 480, expectedEndInDays: 250, keepsPost: false },
  { type: 'study', userId: 551, place: 'Theological Faculty, Chicago', role: 'Doctorate in Sacred Scripture', city: 'Chicago', country: 'United States', startAgoDays: 300, expectedEndInDays: 48, keepsPost: false },
  { type: 'study', userId: 552, place: 'Liturgical Institute, Rome', role: 'Licentiate in Liturgy', city: 'Rome', country: 'Italy', startAgoDays: 760, expectedEndInDays: -12, keepsPost: false },
  { type: 'study', userId: 553, place: 'Theological Faculty, Chicago', role: 'Master of Divinity', city: 'Chicago', country: 'United States', startAgoDays: 4200, expectedEndInDays: -3500, endedAgoDays: 3490, keepsPost: false },
  { type: 'outside', userId: null, person: 'Rev. Emeka Obiora', home: 'Diocese of Pine Ridge', place: STONEBRIDGE_PEACE, role: 'Parochial Vicar', startAgoDays: 260, expectedEndInDays: 470, standingAgoDays: 275 },
  { type: 'outside', userId: null, person: 'Rev. Tomasz Wilk, OFM', home: 'Order of Friars Minor', place: HARLOW_RAPHAEL, role: 'Weekend Assistant', startAgoDays: 340, expectedEndInDays: 24, standingAgoDays: 350 },
  { type: 'outside', userId: null, person: 'Rev. Joseph Tran', home: 'Diocese of Clearwater Bay', place: MILLBROOK_LUCY, role: 'Hospital Chaplain', startAgoDays: 120, expectedEndInDays: 245, standingAgoDays: 130 },
  { type: 'office', userId: 513, place: 'Office of the Bishop', role: 'Vicar General', startAgoDays: 1100, expectedEndInDays: 730 },
  { type: 'office', userId: 514, place: 'Tribunal', role: 'Judicial Vicar', startAgoDays: 640, expectedEndInDays: 1180 },
  { type: 'office', userId: 511, place: 'Vocations Office', role: 'Director of Vocations', startAgoDays: 530, expectedEndInDays: 52 },
  { type: 'office', userId: 515, place: 'Chancery', role: 'Chancellor', startAgoDays: 220, expectedEndInDays: 1240, keepsPost: false },
]

export const SAMPLE_PARISH_OPTIONS: string[] = [
  LINDEN_ASCENSION,
  'Blessed Sacrament Catholic Church, Stonebridge',
  'Corpus Christi Catholic Church, Brookhaven',
  EASTON_SHEPHERD,
  'Epiphany Catholic Church, Easton',
  'St. Agnes Catholic Church, Harlow',
  MAPLE_VALLEY_BRENDAN,
  MAPLE_VALLEY_CECILIA,
  FAIRMONT_CLARE,
  'St. Kateri Catholic Church, Millbrook',
  MILLBROOK_LUCY,
  ASHFORD_ISIDORE,
  CEDAR_MARTIN,
  HARLOW_RAPHAEL,
  'St. Thomas More Catholic Church, Maple Valley',
  BROOKHAVEN_HEART,
  RIVERTON_TRINITY,
  LINDEN_CONCEPTION,
  STONEBRIDGE_PEACE,
]

export const SAMPLE_ROLE_OPTIONS: string[] = [PARISH_ROLE.priest, PARISH_ROLE.pastor, PARISH_ROLE.associate, PARISH_ROLE.assistant]
