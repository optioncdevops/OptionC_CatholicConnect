/** The prototype's fixed calendar: every page sees the same "today", so due dates, statuses and ages stay the same on every machine. */
export const TODAY = '2026-11-27'

/** The academic year and semester the mock data is in. */
export const ACADEMIC_YEAR = '2026-2027'
export const CURRENT_SEMESTER = 'Fall 2026'

const pad = (value: number) => String(value).padStart(2, '0')

/** A time stamp on the prototype's today, with the real time of day (an activity entry or an audit row written now). */
export const nowStamp = (): string => {
  const clock = new Date()
  return `${TODAY}T${pad(clock.getHours())}:${pad(clock.getMinutes())}:${pad(clock.getSeconds())}`
}

/** The age in whole years on the prototype's today of a person born on `dateOfBirth` (`yyyy-MM-dd`). */
export const ageOn = (dateOfBirth: string, today: string = TODAY): number => {
  const [birthYear = 0, birthMonth = 0, birthDay = 0] = dateOfBirth.split('-').map((part) => Number.parseInt(part, 10))
  const [year = 0, month = 0, day = 0] = today.split('-').map((part) => Number.parseInt(part, 10))
  const hadBirthday = month > birthMonth || (month === birthMonth && day >= birthDay)
  return year - birthYear - (hadBirthday ? 0 : 1)
}
