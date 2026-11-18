import type { ColumnDef } from '@tanstack/react-table'

/** A registration question of an event as the attendee lists need it: the id and the text that becomes the column header. */
export interface AnswerQuestion {
  id: number
  label: string
}

/** One answer of one attendee to one question (an unanswered question has none). */
export interface AnswerValue {
  attendeeId: number
  questionId: number
  answer: string
}

/** The key of one answer in the maps the answer columns read: the attendee and the question. */
export const answerKey = (attendeeId: number, questionId: number): string => `${String(attendeeId)}:${String(questionId)}`

/**
 * One column per registration question, filled with the answer of each attendee (the legacy Manage Attendees and Attendees List grids showed the questions as columns); `-` where
 * the attendee did not answer. The answers are the ones of the page being shown: the API sends them with the page. `extra` is a map that the CSV export of the whole list fills with the
 * answers of the other pages before the file is written; it is read when a cell is read, so the export sees every row's answers.
 */
export const answerColumns = <TRow extends { id: number }>(questions: readonly AnswerQuestion[], answers: readonly AnswerValue[], extra?: ReadonlyMap<string, string>): ColumnDef<TRow>[] => {
  const byKey = new Map<string, string>(answers.map((item) => [answerKey(item.attendeeId, item.questionId), item.answer]))
  return questions.map((question) => ({
    id: `question${String(question.id)}`,
    header: question.label,
    accessorFn: (row: TRow) => byKey.get(answerKey(row.id, question.id)) ?? extra?.get(answerKey(row.id, question.id)) ?? '-',
    enableSorting: false,
  }))
}
