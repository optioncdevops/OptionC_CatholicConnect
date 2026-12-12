import type { RosaryData, RosaryMystery, RosaryPrayer, RosaryStep } from '../types/Rosary.types'

/** The set numbers of the API (`RosarySet`). */
export const ROSARY_SET = Object.freeze({ joyful: 1, sorrowful: 2, glorious: 3, luminous: 4 } as const)

/** The prayer codes of the API. */
export const ROSARY_PRAYER = Object.freeze({
  signOfTheCross: 'SignOfTheCross',
  apostlesCreed: 'ApostlesCreed',
  ourFather: 'OurFather',
  hailMary: 'HailMary',
  gloryBe: 'GloryBe',
  fatimaPrayer: 'FatimaPrayer',
  hailHolyQueen: 'HailHolyQueen',
  closingPrayer: 'ClosingPrayer',
} as const)

/** The set chips above the guide, in the order of the demo page. */
export const ROSARY_SET_CHIPS: readonly { id: string; label: string; setNo: number }[] = Object.freeze([
  { id: 'btnRosarySetJoyful', label: 'Joyful', setNo: ROSARY_SET.joyful },
  { id: 'btnRosarySetSorrowful', label: 'Sorrowful', setNo: ROSARY_SET.sorrowful },
  { id: 'btnRosarySetGlorious', label: 'Glorious', setNo: ROSARY_SET.glorious },
  { id: 'btnRosarySetLuminous', label: 'Luminous', setNo: ROSARY_SET.luminous },
])

/** The weekday rule as the demo writes it. */
export const ROSARY_WEEKDAY_NOTE = 'Weekday mysteries: Monday and Saturday Joyful, Tuesday and Friday Sorrowful, Wednesday and Sunday Glorious, Thursday Luminous.'

/** The set of a weekday (`Date.getDay()`: 0 Sunday to 6 Saturday). */
const SET_BY_WEEKDAY: readonly number[] = Object.freeze([
  ROSARY_SET.glorious, ROSARY_SET.joyful, ROSARY_SET.sorrowful, ROSARY_SET.glorious, ROSARY_SET.luminous, ROSARY_SET.sorrowful, ROSARY_SET.joyful,
])

/** The set prayed today by the weekday rule, from the browser date (`now` is for tests). */
export const todayRosarySet = (now: Date = new Date()): number => SET_BY_WEEKDAY[now.getDay()] ?? ROSARY_SET.joyful

/** The Hail Marys of a decade and of the opening. */
const DECADE_HAIL_MARYS = 10
const OPENING_HAIL_MARYS = 3
const DECADES = 5
const ORDINALS: readonly string[] = ['1st', '2nd', '3rd', '4th', '5th']

/** The mysteries of one set, in order. */
export const mysteriesOfSet = (data: RosaryData | undefined, setNo: number): RosaryMystery[] =>
  (data?.mysteries ?? []).filter((m) => m.setNo === setNo).sort((a, b) => a.position - b.position)

/**
 * The bead-by-bead guide of one set, one page per bead as in the parish prototype: the crucifix (Sign of the Cross with the Apostles' Creed), the opening (Our Father, three Hail Marys, Glory Be),
 * five decades (the mystery announced with the Our Father, ten Hail Marys, the Glory Be with the Fatima Prayer), then Hail Holy Queen with the Closing Prayer.
 */
export const buildRosarySteps = (data: RosaryData | undefined, setNo: number): RosaryStep[] => {
  if (!data) return []
  const prayer = (code: string): RosaryPrayer => data.prayers.find((p) => p.code === code) ?? { code, title: code, body: '' }
  const steps: RosaryStep[] = []
  const seen = new Set<string>()
  const add = (key: string, codes: readonly string[], caption: string, repeats: boolean, head?: { title: string; text: string }) => {
    const parts = codes.map((code) => {
      const p = prayer(code)
      const repeated = seen.has(code)
      seen.add(code)
      return { title: p.title, text: p.body, repeated }
    })
    const first = head ?? { title: parts[0]?.title ?? '', text: parts[0]?.text ?? '' }
    const rest = head ? parts : parts.slice(1)
    steps.push({ key, title: first.title, caption, text: first.text, repeatCode: repeats && !head ? (codes[0] ?? '') : '', more: rest })
  }

  add('cross', [ROSARY_PRAYER.signOfTheCross, ROSARY_PRAYER.apostlesCreed], 'On the crucifix', false)
  add('openingOurFather', [ROSARY_PRAYER.ourFather], 'First bead', true)
  for (let i = 1; i <= OPENING_HAIL_MARYS; i += 1) add(`openingHailMary${String(i)}`, [ROSARY_PRAYER.hailMary], `Hail Mary ${String(i)} of ${String(OPENING_HAIL_MARYS)}`, true)
  add('openingGloryBe', [ROSARY_PRAYER.gloryBe], 'Opening', true)

  const mysteries = mysteriesOfSet(data, setNo)
  for (let d = 0; d < DECADES; d += 1) {
    const mystery = mysteries[d]
    const decade = `Decade ${String(d + 1)}`
    const prefix = `decade${String(d + 1)}`
    add(`${prefix}OurFather`, [ROSARY_PRAYER.ourFather], `${decade} · announce the mystery`, false, {
      title: `${ORDINALS[d] ?? ''} ${mystery?.setName ?? ''} Mystery: ${mystery?.title ?? ''}`.trim(),
      text: mystery ? `Fruit of the mystery: ${mystery.fruit}` : '',
    })
    for (let i = 1; i <= DECADE_HAIL_MARYS; i += 1) add(`${prefix}HailMary${String(i)}`, [ROSARY_PRAYER.hailMary], `${decade} · Hail Mary ${String(i)} of ${String(DECADE_HAIL_MARYS)}`, true)
    add(`${prefix}GloryBe`, [ROSARY_PRAYER.gloryBe, ROSARY_PRAYER.fatimaPrayer], `${decade} · closing`, true)
  }

  add('hailHolyQueen', [ROSARY_PRAYER.hailHolyQueen, ROSARY_PRAYER.closingPrayer], 'Closing prayers', false)
  return steps
}

/** True when the step repeats a prayer that already appeared earlier in the guide (the first appearance is always shown in full). */
export const isRepeatedStep = (steps: readonly RosaryStep[], index: number): boolean => {
  const step = steps[index]
  return !!step && step.repeatCode !== '' && steps.findIndex((s) => s.repeatCode === step.repeatCode) < index
}
