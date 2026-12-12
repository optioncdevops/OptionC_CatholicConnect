import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One novena (`NovenaResult`): the dates, the prayer, the status (1 Upcoming, 2 In progress, 3 Completed), today's day number when in progress and the member's own join, reminder and checked days. */
export interface Novena {
  id: number
  title: string
  startDate: string
  endDate: string
  totalDays: number
  prayer: string
  note: string
  feastNote: string
  isParishNovena: boolean
  status: number
  dayNumber: number | null
  isJoined: boolean
  reminderTime: string | null
  intention: string
  checkedDays: number[]
}

/** The query of the novena list. */
export type NovenaQuery = PageQuery

/** The values of the Join Novena and Edit dialog (the reminder is `HH:mm`, empty for none). */
export interface NovenaJoinFormValues {
  reminderTime: string
  intention: string
}

/** The JSON body of `JoinNovena` and `UpdateNovenaJoin` (`NovenaJoinDTO`). */
export interface NovenaJoinInput {
  id: number
  reminderTime: string | null
  intention: string
}

/** The JSON body of `CheckNovenaDay` (`NovenaDayDTO`). */
export interface NovenaDayInput {
  id: number
  dayNo: number
}
