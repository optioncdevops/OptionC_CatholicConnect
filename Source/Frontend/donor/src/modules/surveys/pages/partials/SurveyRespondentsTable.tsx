import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import { useSurveyRespondents } from '../../hooks/useSurveys'
import type { ReportQuestion, SurveyReportFilter, SurveyRespondent } from '../../types/Survey.types'
import { answerTextOf, toRespondentQuery } from '../../utils/surveyUtils'

interface SurveyRespondentsTableProps {
  /** Id of the table (`tblRespondentsQuestion12`). */
  id: string
  pageTitle: string
  /** The survey and the event (none: every event in scope); the question is `question`. */
  filter: SurveyReportFilter
  question: ReportQuestion
  /** The option chosen in the Options filter (none: every respondent of the question). The caller remounts the table when it changes. */
  optionId?: number
  /** Shows the Event column (Survey Answered Details). */
  showEvent: boolean
}

/**
 * The respondents of one question (legacy Name / Answer table): paged, sorted (`name`, `event`) and searched (a name prefix) on the server; the
 * answer is the text, or the chosen option texts joined by ", ".
 */
export function SurveyRespondentsTable({ id, pageTitle, filter, question, optionId, showEvent }: SurveyRespondentsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const query = toRespondentQuery(state, { ...filter, questionId: question.questionId }, optionId)
  const { data, isLoading, isFetching, error } = useSurveyRespondents(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SurveyRespondent>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'donorName' },
    ...(showEvent ? [{ id: 'event', header: 'Event', accessorKey: 'eventName' } satisfies ColumnDef<SurveyRespondent>] : []),
    { id: 'answer', header: 'Answer', enableSorting: false, accessorFn: (row) => answerTextOf(row, question) },
  ], [showEvent, question])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level="tertiary"
        id={id}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => `${idToText(row.donorId)}Event${idToText(row.eventId)}`}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name..."
        columnMenu={false}
        emptyTitle="No Answers Found"
        emptyDescription="No donor answered this question yet."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
