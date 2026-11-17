import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useSurveyRespondents } from '../../hooks/useSurveys'
import type { SurveyRespondent } from '../../types/Survey.types'
import { submittedText, toScopeQuery } from '../../utils/surveyUtils'

export interface RespondentsTableProps {
  /** The title of the page: the title of the error alert (rule F-11). */
  pageTitle: string
  surveyId: number
  /** The event filter of a default survey: the id as text, or `null` for every event. */
  eventFilter: string | null
}

/** The respondents of a survey, paged and sorted on the server (the column ids `name` and `submitted` are the sort keys the API whitelists). */
export function RespondentsTable({ pageTitle, surveyId, eventFilter }: RespondentsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useSurveyRespondents(toScopeQuery(surveyId, eventFilter, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SurveyRespondent>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-', enableSorting: false },
    { id: 'eventName', header: 'Event', accessorKey: 'eventName', enableSorting: false },
    { id: 'submitted', header: 'Submitted', accessorFn: (row) => submittedText(row.submittedAt) },
  ], [])
  //#endregion

  //#region Render
  return (
    <>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSurveyRespondents"
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.responseId)}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="survey-respondents"
        emptyTitle="No Respondents Yet"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </>
  )
  //#endregion
}
