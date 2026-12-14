import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useMyFormSubmissions } from '../../hooks/useDocumentCenter'
import type { MyFormSubmissionRow } from '../../types/DocumentCenter.types'
import { isReviewedSubmission, submissionStatusName, toMyFormSubmissionQuery } from '../../utils/documentCenterUtils'

export interface MyFormSubmissionsTableProps {
  pageTitle: string
}

/**
 * My Forms of the Documents Center: the person's own form submissions (form title, when, status New or Reviewed), newest first, paged, sorted and searched (on
 * the title) on the server; an empty page shows the API's message. Read only.
 */
export function MyFormSubmissionsTable({ pageTitle }: MyFormSubmissionsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useMyFormSubmissions(toMyFormSubmissionQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyFormSubmissionRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'newest', header: 'Submitted At', accessorFn: (row) => formatUtcDateTime(row.submittedAt) },
    {
      id: 'status',
      header: 'Status',
      enableSorting: false,
      accessorFn: (row) => submissionStatusName(row.status),
      cell: ({ row }) => <Badge tone={isReviewedSubmission(row.original.status) ? 'success' : 'warning'}>{submissionStatusName(row.original.status)}</Badge>,
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMyFormSubmissions"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        columnMenu={false}
        hidePrint
        emptyTitle="No Forms Yet"
        emptyDescription={data?.statusMessage}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
