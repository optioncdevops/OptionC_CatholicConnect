import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useParticipantList } from '../../hooks/useParticipants'
import type { ParticipantAccount } from '../../types/Participant.types'
import { toParticipantQuery } from '../../utils/participantUtils'

export interface ParticipantsTableProps {
  /** The title of the page: the title of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The Participants list: the participant accounts that booked an event of the organization, paged, searched (name, email, phone, created date, number of events, Yes or No)
 * and sorted on the server. It has no row actions: the list is read only.
 */
export function ParticipantsTable({ pageTitle }: ParticipantsTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useParticipantList(toParticipantQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ParticipantAccount>[]>(() => [
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorKey: 'lastName' },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'phone', header: 'Phone', accessorKey: 'phone' },
    {
      id: 'isEmailVerified',
      header: 'Email Verified',
      accessorFn: (row) => (row.isEmailVerified ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.isEmailVerified ? <Badge tone="success" dot>Yes</Badge> : <Badge tone="neutral" dot>No</Badge>),
    },
    {
      id: 'isActive',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.isActive ? <Badge tone="success" dot>Yes</Badge> : <Badge tone="neutral" dot>No</Badge>),
    },
    { id: 'eventCount', header: 'Events Booked', accessorKey: 'eventCount' },
    { id: 'createdDate', header: 'Created', accessorFn: (row) => formatDate(row.createdDate) },
  ], [])
  //#endregion

  //#region Render
  return (
    <>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblParticipants"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.participantId)}
        loading={isLoading || isFetching}
        exportFileName="participants"
        emptyTitle="No Participants Found"
        emptyDescription="Participants appear here after they book one of your events."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </>
  )
  //#endregion
}
