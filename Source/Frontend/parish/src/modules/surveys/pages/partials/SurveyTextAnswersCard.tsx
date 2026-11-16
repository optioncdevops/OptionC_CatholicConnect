import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, PrimaryCard } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useSurveyTextAnswers } from '../../hooks/useSurveys'
import type { SurveyTextAnswer } from '../../types/Survey.types'
import { toTextAnswerQuery } from '../../utils/surveyUtils'

export interface SurveyTextAnswersCardProps {
  questionId: number
  /** The card title: the number and the text of the question. */
  title: string
  description: string
  pageTitle: string
}

/** The text answers of one question on the results page, paged on the server, the latest first; no name of a person. */
export function SurveyTextAnswersCard({ questionId, title, description, pageTitle }: SurveyTextAnswersCardProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useSurveyTextAnswers(toTextAnswerQuery(questionId, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SurveyTextAnswer>[]>(() => [
    { id: 'answer', header: 'Answer', accessorKey: 'answerText', enableSorting: false },
    { id: 'submittedAt', header: 'Answered On', accessorFn: (row) => formatDateTime(row.submittedAt), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <PrimaryCard title={title} description={description}>
      <Stack gap={4}>
        <Show when={error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable level="secondary"
          id={`tblTextAnswers${questionId}`}
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Answers Yet"
          emptyDescription="Nobody has answered this question."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
