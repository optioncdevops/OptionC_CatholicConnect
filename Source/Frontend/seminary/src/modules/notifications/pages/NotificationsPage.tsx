import { useCallback, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { CheckCheck, ExternalLink, SlidersHorizontal } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { formatDateTimeMedium } from '@app/utilities/dateFormat'
import { useMarkRead, useNotificationList } from '../hooks/useNotifications'
import type { NotificationEntry, NotificationFilters } from '../types/Notifications.types'
import { EMPTY_NOTIFICATION_FILTERS, NOTIFICATION_PATHS, READ_OPTIONS, TYPE_OPTIONS, TYPE_TONE, filterNotifications } from '../utils/notificationsUtils'

const PAGE_TITLE = 'Notifications'

/**
 * Every notification of the signed-in person (staff: the seminary's; a seminarian: his own), newest first, with the type, message, date and read state.
 * Opening one marks it read and goes to its record; Mark All As Read clears the bell. Preferences sets in-app and e-mail per type.
 */
export default function NotificationsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error, refetch } = useNotificationList()
  const { mutate: markRead, isPending: marking } = useMarkRead()
  //#endregion

  //#region States
  const [filters, setFilters] = useState<NotificationFilters>(EMPTY_NOTIFICATION_FILTERS)
  //#endregion

  //#region Functions
  const rows = useMemo(() => filterNotifications(data?.items ?? [], filters), [data, filters])
  //#endregion

  //#region Handlers
  const handleOpen = useCallback((item: NotificationEntry) => {
    markRead(item.id)
    void navigate(item.to)
  }, [markRead, navigate])

  const handleMarkAll = () => {
    markRead(null, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<NotificationEntry>[]>(() => [
    { id: 'type', header: 'Type', accessorKey: 'type', cell: ({ row }) => <Badge tone={TYPE_TONE[row.original.type]}>{row.original.type}</Badge> },
    { id: 'text', header: 'Message', accessorKey: 'text', cell: ({ row }) => <Text weight={row.original.read ? 'normal' : 'semibold'}>{row.original.text}</Text> },
    { id: 'at', header: 'Date', accessorKey: 'at', cell: ({ row }) => formatDateTimeMedium(row.original.at) },
    { id: 'read', header: 'Status', accessorFn: (item) => (item.read ? 'Read' : 'Unread'), cell: ({ row }) => <Badge tone={row.original.read ? 'neutral' : 'info'} dot>{row.original.read ? 'Read' : 'Unread'}</Badge> },
    actionsColumn<NotificationEntry>((item) => [
      { key: 'open', id: 'menuItemOpenNotification', label: 'Open', icon: <Icon as={ExternalLink} />, onSelect: () => { handleOpen(item) } },
    ], (item) => item.type),
  ], [handleOpen])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={(
          <Row gap={2}>
            <Button id="btnNotificationPreferences" variant="outline" startIcon={<Icon as={SlidersHorizontal} />} onClick={() => { void navigate(NOTIFICATION_PATHS.preferences) }}>Preferences</Button>
            <Button id="btnMarkAllRead" startIcon={<Icon as={CheckCheck} />} disabled={(data?.unread ?? 0) === 0} loading={marking} onClick={handleMarkAll}>Mark All As Read</Button>
          </Row>
        )}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblNotifications"
        columns={columns}
        data={rows}
        getRowId={(item) => String(item.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        onRowClick={handleOpen}
        exportFileName="notifications"
        filters={(
          <Row gap={3} wrap align="end">
            <Select id="filterNotificationType" label="Type" placeholder="All types" options={TYPE_OPTIONS} value={filters.type} onChange={(type) => { setFilters((current) => ({ ...current, type })) }} searchable={false} />
            <Select id="filterNotificationStatus" label="Status" placeholder="Read and unread" options={READ_OPTIONS} value={filters.status} onChange={(status) => { setFilters((current) => ({ ...current, status })) }} searchable={false} />
          </Row>
        )}
        emptyTitle="No Notifications"
        emptyDescription="Nothing matches these filters."
      />
    </Stack>
  )
  //#endregion
}
