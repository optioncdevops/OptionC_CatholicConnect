import { useMemo, useState } from 'react'
import { CheckCheck } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { useMarkNotificationRead, useNotificationList } from '../hooks/useNotifications'
import type { ParticipantNotification } from '../types/Notification.types'
import { notificationDateText, toNotificationQuery } from '../utils/notificationUtils'

const PAGE_TITLE = 'Notifications'

/** The notifications of the signed-in participant, newest first, paged on the server. A notification is marked read by its row action. */
export default function NotificationListPage() {
  //#region Hooks
  const markRead = useMarkNotificationRead()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useNotificationList(toNotificationQuery(state))
  //#endregion

  //#region Columns
  const { mutate: markAsRead } = markRead
  const columns = useMemo<ColumnDef<ParticipantNotification>[]>(() => {
    const read = (row: ParticipantNotification) => {
      markAsRead(row.id, {
        onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
        onError: (e) => { notify.failure(PAGE_TITLE, e) },
      })
    }
    return [
    { id: 'title', header: 'Title', accessorKey: 'title', enableSorting: false },
    { id: 'message', header: 'Message', accessorKey: 'message', enableSorting: false },
    { id: 'event', header: 'Event', accessorFn: (row) => row.eventName ?? '', enableSorting: false },
    { id: 'createdAt', header: 'Date', accessorFn: (row) => notificationDateText(row), enableSorting: false },
    { id: 'status', header: 'Status', enableSorting: false, cell: ({ row }) => <Badge tone={row.original.isRead ? 'neutral' : 'primary'}>{row.original.isRead ? 'Read' : 'Unread'}</Badge> },
    actionsColumn<ParticipantNotification>((row) => (row.isRead
      ? []
      : [{ key: 'read', id: 'menuItemMarkNotificationRead', label: 'Mark As Read', icon: <Icon as={CheckCheck} />, onSelect: () => { read(row) } }])),
    ]
  }, [markAsRead])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblNotifications"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Notifications Found"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
