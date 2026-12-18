import { useMemo, useState } from 'react'
import { Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { formatCurrency } from '@app/utilities/format'
import { ActivityStatusBadges } from '@modules/ministries/activities/pages/partials/ActivityStatusBadges'
import { activityRowStatusText } from '@modules/ministries/activities/utils/activityUtils'
import { useMyMinistryActivities, useMyMinistryMeetings } from '../../hooks/useMyMinistries'
import type { MyMinistryActivity, MyMinistryMeetingRow, MyMinistryMember } from '../../types/MyMinistry.types'
import { memberStatusText, toMyMinistryQuery } from '../../utils/myMinistryUtils'

/** The member rows of the ministry (legacy "Group Members"; a ministry has a few dozen, so the grid is client-side). */
export function MyMinistryMembersTable({ members }: { members: MyMinistryMember[] }) {
  //#region Columns
  const columns = useMemo<ColumnDef<MyMinistryMember>[]>(() => [
    { id: 'name', header: 'Member', accessorFn: (row) => row.name ?? '-' },
    { id: 'roleName', header: 'Role', accessorKey: 'roleName' },
    { id: 'dateFrom', header: 'Date Of Joining', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'dateTo', header: 'Date Of Exit', accessorFn: (row) => formatDate(row.dateTo) },
    { id: 'status', header: 'Status', accessorFn: (row) => memberStatusText(row.status) },
  ], [])
  //#endregion

  //#region Render
  return <DataTable id="tblGroupMembers" columns={columns} data={members} getRowId={(row) => String(row.id)} exportFileName="group-members" emptyTitle="No Members" />
  //#endregion
}

/** The activities of the ministry (legacy "Group Activities"): paged, searched (prefix of the title) and sorted on the server, read only. */
export function MyMinistryActivitiesTable({ ministryId, pageTitle }: { ministryId: number; pageTitle: string }) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useMyMinistryActivities(toMyMinistryQuery(ministryId, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyMinistryActivity>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startsAt', header: 'Date And Start Time', accessorFn: (row) => formatDateTime(row.startsAt) },
    { id: 'headedBy', header: 'Headed By', accessorFn: (row) => row.headedBy ?? '-', enableSorting: false },
    { id: 'sponsoredBy', header: 'Sponsored By', accessorFn: (row) => row.sponsoredBy ?? '-', enableSorting: false },
    { id: 'expenses', header: 'Expenses', accessorFn: (row) => (row.expenses === null ? '-' : formatCurrency(row.expenses)), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: activityRowStatusText, cell: ({ row }) => <ActivityStatusBadges activity={row.original} />, enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblGroupActivities"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="group-activities"
        emptyTitle="No Activities Found"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

/** The meetings of the ministry (legacy "Minutes Of Meeting" of the detail): paged on the server, with View opening the read-only meeting page. */
export function MyMinistryMeetingsTable({ ministryId, pageTitle }: { ministryId: number; pageTitle: string }) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useMyMinistryMeetings(toMyMinistryQuery(ministryId, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyMinistryMeetingRow>[]>(() => [
    { id: 'name', header: 'Meeting Name', accessorKey: 'name' },
    { id: 'startsAt', header: 'Start Date And Time', accessorFn: (row) => formatDateTime(row.startsAt) },
    { id: 'endsAt', header: 'End Date And Time', accessorFn: (row) => formatDateTime(row.endsAt), enableSorting: false },
    { id: 'venue', header: 'Venue', accessorFn: (row) => row.venue ?? '-', enableSorting: false },
    { id: 'attendees', header: 'Attendees', accessorKey: 'attendees', enableSorting: false },
    actionsColumn<MyMinistryMeetingRow>((row) => [
      { key: 'view', id: 'menuItemViewGroupMeeting', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/ministry-group-meeting', { state: { ministryId, meetingId: row.id } }) } },
    ]),
  ], [navigate, ministryId])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblGroupMeetings"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="group-meetings"
        emptyTitle="No Meetings Found"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
