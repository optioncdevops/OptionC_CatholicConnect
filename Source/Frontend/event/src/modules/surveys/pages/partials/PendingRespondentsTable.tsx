import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useSurveyPending } from '../../hooks/useSurveys'
import type { SurveyPending } from '../../types/Survey.types'
import { submittedText, toScopeQuery } from '../../utils/surveyUtils'

export interface PendingRespondentsTableProps {
  /** The title of the page: the title of the error alert (rule F-11). */
  pageTitle: string
  surveyId: number
  /** The event filter of a default survey: the id as text, or `null` for every event. */
  eventFilter: string | null
}

/** The attendees who were sent the survey and have not answered it, paged and sorted on the server (the column ids `name`, `email` and `invited` are the sort keys; `invited` is the API's `invitedAt`). */
export function PendingRespondentsTable({ pageTitle, surveyId, eventFilter }: PendingRespondentsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const query = toScopeQuery(surveyId, eventFilter, state)
  const { data, isLoading, isFetching, error } = useSurveyPending({ ...query, sortBy: query.sortBy === 'invited' ? 'invitedAt' : query.sortBy })
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SurveyPending>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-' },
    { id: 'eventName', header: 'Event', accessorKey: 'eventName', enableSorting: false },
    { id: 'invited', header: 'Invited', accessorFn: (row) => submittedText(row.invitedAt) },
  ], [])
  //#endregion

  //#region Render
  return (
    <>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSurveyPending"
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.attendeeId)}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="survey-not-answered"
        emptyTitle="Everyone Has Answered"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </>
  )
  //#endregion
}
