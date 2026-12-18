import { useMemo, useState } from 'react'
import { CheckCheck, ExternalLink, MailCheck, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useDeleteNotification, useMarkAllNotificationsRead, useMarkNotificationRead, useNotificationList, useNotificationSummary } from '../hooks/useNotifications'
import type { NotificationRow } from '../types/Notification.types'
import { notificationTarget, toNotificationQuery } from '../utils/notificationUtils'

const PAGE_TITLE = 'Notifications'

/**
 * Notifications (legacy header list and its "view all" page): the signed-in user's own notifications, newest first, paged on the server, with the
 * Unread Only switch, Mark All As Read and, per row, Open (marks it read and goes to its page), Mark As Read and Delete. Every signed-in user has it.
 */
export default function NotificationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const markRead = useMarkNotificationRead()
  const markAll = useMarkAllNotificationsRead()
  const remove = useDeleteNotification()
  const summary = useNotificationSummary()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [unreadOnly, setUnreadOnly] = useState(false)
  const [toDelete, setToDelete] = useState<NotificationRow | null>(null)
  const { data, isLoading, isFetching, error } = useNotificationList(toNotificationQuery(state, unreadOnly))
  //#endregion

  //#region Handlers
  const firstPage = () => { setState((current) => ({ ...current, pageIndex: 0 })) }

  const changeUnreadOnly = (checked: boolean) => {
    setUnreadOnly(checked)
    firstPage()
  }

  const readAll = () => {
    markAll.mutate(undefined, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); if (unreadOnly) firstPage() },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const markReadNow = markRead.mutate
  const columns = useMemo<ColumnDef<NotificationRow>[]>(() => {
    const read = (row: NotificationRow) => {
      markReadNow(row.id, { onSuccess: (result) => { notify.result(PAGE_TITLE, result) }, onError: (e) => { notify.failure(PAGE_TITLE, e) } })
    }
    const open = (row: NotificationRow) => {
      if (row.readAt === null) markReadNow(row.id, { onError: (e) => { notify.failure(PAGE_TITLE, e) } })
      void navigate(notificationTarget(row))
    }
    return [
      { id: 'title', header: 'Title', accessorKey: 'title', enableSorting: false },
      { id: 'content', header: 'Message', accessorFn: (row) => row.content ?? '', enableSorting: false },
      { id: 'fromName', header: 'From', accessorFn: (row) => row.fromName ?? '', enableSorting: false },
      { id: 'createdAt', header: 'Received At', accessorFn: (row) => formatDateTime(row.createdAt), enableSorting: false },
      {
        id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => (row.readAt === null ? 'Unread' : 'Read'),
        cell: ({ row }) => (row.original.readAt === null ? <Badge tone="primary">Unread</Badge> : <Badge>Read</Badge>),
      },
      actionsColumn<NotificationRow>((row) => [
        { key: 'open', id: 'menuItemOpenNotification', label: 'Open', icon: <Icon as={ExternalLink} />, onSelect: () => { open(row) } },
        ...(row.readAt === null ? [{ key: 'read', id: 'menuItemMarkNotificationRead', label: 'Mark As Read', icon: <Icon as={MailCheck} />, onSelect: () => { read(row) } }] : []),
        { key: 'delete', id: 'menuItemDeleteNotification', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
      ]),
    ]
  }, [markReadNow, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <CommonSwitch name="chkUnreadOnly" label="Unread Only" checked={unreadOnly} onCheckedChange={changeUnreadOnly} />
      </FilterBar>
      <DataTable
        id="tblNotifications"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="notifications"
        emptyTitle="No Notifications Found"
        emptyDescription={unreadOnly ? 'Every notification has been read.' : 'Nothing has been sent to you yet.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        toolbarActions={<Button id="btnMarkAllNotificationsRead" variant="outline" startIcon={<Icon as={CheckCheck} />} loading={markAll.isPending} disabled={summary.data?.unreadCount === 0} onClick={readAll}>Mark All As Read</Button>}
      />
      <ConfirmDialog
        id="dlgDeleteNotification"
        open={toDelete !== null}
        title="Delete Notification"
        message="Are you sure to delete this Notification?"
        recordName={toDelete?.title}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
