import type { CensusFigures, CensusOption, CensusScope, CensusTrendPoint } from '../types/CensusFigure.types'

/*
 * PROTOTYPE DATA (fictional). Parish Census Figures has no API yet: `censusFigureService` builds every report from these totals so the screen can be reviewed.
 * When the Parish API has the endpoint, the service calls `httpClient` and this file is deleted; the page, hook and types stay as they are.
 */

/** The parishioners and households of each census year of the main parish. */
export const SAMPLE_YEAR_TOTALS: Readonly<Record<number, { parishioners: number; households: number }>> = {
  2022: { parishioners: 2380, households: 710 },
  2023: { parishioners: 2490, households: 745 },
  2024: { parishioners: 2610, households: 785 },
  2025: { parishioners: 2720, households: 820 },
  2026: { parishioners: 2840, households: 850 },
}

export const SAMPLE_FIRST_YEAR = 2022
export const SAMPLE_YEARS = [2026, 2025, 2024, 2023]

/** The value of the signed-in user's own parish and of the whole cluster in the Parish filter. */
export const OWN_PARISH = 'mary'
export const ALL_PARISHES = 'all'

/** The sample parish of the signed-in user: the size of the other parishes of the cluster is a share of it. `all` is every parish of the cluster together. */
const OWN_PARISH_LABEL = "St. Mary's Catholic Church"
const NEIGHBOURS: CensusOption[] = [
  { value: 'holy', label: 'Holy Family Catholic Church' },
  { value: 'trinity', label: 'Holy Trinity Catholic Church' },
]
const ALL_PARISHES_LABEL = 'All Parishes (Cluster)'

/**
 * The parishes the signed-in user may read: the own parish (named as the session says); and, only when that parish is in a cluster, the other parishes of the cluster
 * and `all`, the cluster together. The API decides this from the token; the prototype takes the scope from the page.
 */
export const sampleParishes = (scope: CensusScope): CensusOption[] => [
  { value: OWN_PARISH, label: scope.parishName === '' ? OWN_PARISH_LABEL : scope.parishName },
  ...(scope.inCluster ? [...NEIGHBOURS, { value: ALL_PARISHES, label: ALL_PARISHES_LABEL }] : []),
]

const PARISH_SHARE: Readonly<Record<string, number>> = { [OWN_PARISH]: 1, holy: 0.58, trinity: 0.42 }

/** The make-up of the main parish in 2026, used to give every other year and parish a believable shape. */
const AGE_WEIGHTS = [420, 280, 720, 940, 480]
const MALE_SHARE = [205 / 420, 135 / 280, 350 / 720, 450 / 940, 220 / 480]
const REFERENCE_PARISHIONERS = 2840
const REFERENCE_OPENING_2022 = 2270
const SACRAMENTS_BY_YEAR: Readonly<Record<number, readonly number[]>> = {
  2026: [64, 8, 56, 45, 23, 5, 8, 40, 18],
  2025: [58, 7, 48, 38, 18, 4, 5, 32, 20],
}
const SACRAMENTS_OTHER_YEARS = [52, 6, 45, 35, 17, 3, 4, 30, 17]
const SACRAMENT_BASE_PARISHIONERS = 2610
const PARTICIPATION_2026 = [1850, 320, 18, 15, 240, 3, 12, 185]

const sum = (values: readonly number[]): number => values.reduce((total, value) => total + value, 0)
const at = (values: readonly number[], index: number): number => values[index] ?? 0

/** Splits `total` over the weights, whole numbers that add up to the total. */
const split = (total: number, weights: readonly number[]): number[] => {
  const weightSum = sum(weights)
  const parts = weights.map((weight) => Math.floor((total * weight) / weightSum))
  for (let index = 0; sum(parts) < total; index += 1) parts[index % parts.length] = at(parts, index % parts.length) + 1
  return parts
}

/** The figures of one parish in one year; `share` is the size of the parish against the main parish. */
const figuresOf = (year: number, share: number): CensusFigures => {
  const totals = SAMPLE_YEAR_TOTALS[year] ?? SAMPLE_YEAR_TOTALS[2026] ?? { parishioners: REFERENCE_PARISHIONERS, households: 850 }
  const parishioners = Math.round(totals.parishioners * share)
  const households = Math.round(totals.households * share)
  const scale = (value: number): number => Math.round(value * share * (totals.parishioners / REFERENCE_PARISHIONERS))
  const ageGroups = split(parishioners, AGE_WEIGHTS)
  const maleByAge = ageGroups.map((count, index) => Math.round(count * (MALE_SHARE[index] ?? 0.5)))
  const previousTotals = SAMPLE_YEAR_TOTALS[year - 1]
  const openingPopulation = previousTotals ? Math.round(previousTotals.parishioners * share) : Math.round(REFERENCE_OPENING_2022 * share)
  const births = scale(55)
  const transfersIn = scale(40)
  const transfersOut = scale(52)
  const deaths = scale(18)
  const sacraments = (SACRAMENTS_BY_YEAR[year] ?? SACRAMENTS_OTHER_YEARS.map((value) => Math.round((value * totals.parishioners) / SACRAMENT_BASE_PARISHIONERS))).map((value) => Math.round(value * share))
  return {
    households,
    activeHouseholds: households - scale(55),
    catholicHouseholds: households - scale(70),
    newHouseholds: scale(42),
    householdsIn: scale(18),
    householdsOut: scale(30),
    parishioners,
    activeParishioners: parishioners - scale(190),
    catholicParishioners: parishioners - scale(130),
    ageGroups,
    maleByAge,
    openingPopulation,
    newRegistrations: parishioners - openingPopulation - births - transfersIn + transfersOut + deaths,
    births,
    transfersIn,
    transfersOut,
    deaths,
    sacraments,
    participation: PARTICIPATION_2026.map(scale),
  }
}

const addLists = (first: readonly number[], second: readonly number[]): number[] => first.map((value, index) => value + at(second, index))

/** Two parishes as one: every count is added. */
const combine = (first: CensusFigures, second: CensusFigures): CensusFigures => ({
  households: first.households + second.households,
  activeHouseholds: first.activeHouseholds + second.activeHouseholds,
  catholicHouseholds: first.catholicHouseholds + second.catholicHouseholds,
  newHouseholds: first.newHouseholds + second.newHouseholds,
  householdsIn: first.householdsIn + second.householdsIn,
  householdsOut: first.householdsOut + second.householdsOut,
  parishioners: first.parishioners + second.parishioners,
  activeParishioners: first.activeParishioners + second.activeParishioners,
  catholicParishioners: first.catholicParishioners + second.catholicParishioners,
  ageGroups: addLists(first.ageGroups, second.ageGroups),
  maleByAge: addLists(first.maleByAge, second.maleByAge),
  openingPopulation: first.openingPopulation + second.openingPopulation,
  newRegistrations: first.newRegistrations + second.newRegistrations,
  births: first.births + second.births,
  transfersIn: first.transfersIn + second.transfersIn,
  transfersOut: first.transfersOut + second.transfersOut,
  deaths: first.deaths + second.deaths,
  sacraments: addLists(first.sacraments, second.sacraments),
  participation: addLists(first.participation, second.participation),
})

/** The figures of a parish (`mary`, `holy`, `trinity`) or of the cluster (`all`) in a year. */
export const sampleFigures = (year: number, parish: string): CensusFigures => {
  const share = PARISH_SHARE[parish]
  if (share !== undefined) return figuresOf(year, share)
  return Object.values(PARISH_SHARE).map((value) => figuresOf(year, value)).reduce((total, next) => combine(total, next))
}

/** The parishioners and households of a parish in each year from the first year to `year`. */
export const sampleTrend = (year: number, parish: string): CensusTrendPoint[] =>
  Object.keys(SAMPLE_YEAR_TOTALS)
    .map(Number)
    .filter((value) => value <= year)
    .map((value) => {
      const figures = sampleFigures(value, parish)
      return { year: value, parishioners: figures.parishioners, households: figures.households }
    })
