import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useSurveyTextAnswers } from '../../hooks/useSurveys'
import type { SurveyTextAnswer } from '../../types/Survey.types'
import { submittedText, toTextAnswerQuery } from '../../utils/surveyUtils'

export interface TextAnswersTableProps {
  /** The title of the page: the title of the error alert (rule F-11). */
  pageTitle: string
  surveyId: number
  questionId: number
  /** The event filter of a default survey: the id as text, or `null` for every event. */
  eventFilter: string | null
}

/** The text answers of one question of a survey, newest first, paged on the server (the API offers no other sort and no search). */
export function TextAnswersTable({ pageTitle, surveyId, questionId, eventFilter }: TextAnswersTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useSurveyTextAnswers(toTextAnswerQuery(surveyId, questionId, eventFilter, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SurveyTextAnswer>[]>(() => [
    { id: 'answerText', header: 'Answer', accessorKey: 'answerText', enableSorting: false },
    { id: 'submittedAt', header: 'Submitted', accessorFn: (row) => submittedText(row.submittedAt), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tblSurveyTextAnswers${String(questionId)}`}
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => `${row.submittedAt}-${row.answerText}`}
        loading={isLoading || isFetching}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Answers Yet"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </>
  )
  //#endregion
}
