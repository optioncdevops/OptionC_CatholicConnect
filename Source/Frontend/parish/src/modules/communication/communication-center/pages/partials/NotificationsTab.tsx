import { useState } from 'react'
import { useNavigate } from 'react-router'
import { Bell, CheckCheck, ExternalLink, MailCheck } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Row, Stack } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { SegmentedControl } from '@app/components/portal'
import { RowList } from '@app/components/workspace'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useCenterNotifications, useCommunicationAction, useNotificationSummary } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import { COMMUNICATION_PAGE_SIZE, NOTIFICATION_FILTERS } from '../../utils/communicationCenterUtils'

/** The notifications of the signed-in user, newest first, all or unread only, with Mark As Read per row, Open for a linked one, and Mark All Read. */
export default function NotificationsTab({ pageTitle }: { pageTitle: string }) {
  //#region States
  const [filter, setFilter] = useState<'all' | 'unread'>('all')
  //#endregion

  //#region Hooks
  const navigate = useNavigate()
  const notifications = useCenterNotifications({ pageNumber: 1, pageSize: COMMUNICATION_PAGE_SIZE, unreadOnly: filter === 'unread' })
  const summary = useNotificationSummary()
  const markRead = useCommunicationAction(communicationCenterService.markNotificationRead)
  const markAll = useCommunicationAction(communicationCenterService.markAllNotificationsRead)
  //#endregion

  //#region Handlers
  const report = { onSuccess: (result: Parameters<typeof notify.result>[1]) => { notify.result(pageTitle, result) }, onError: (e: unknown) => { notify.failure(pageTitle, e) } }
  const rows = notifications.data?.items ?? []
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id="cardParishNotifications"
      title="Notifications"
      actions={<Button id="btnMarkAllRead" size="sm" variant="outline" startIcon={<Icon as={CheckCheck} />} loading={markAll.isPending} disabled={summary.data?.unreadCount === 0} onClick={() => { markAll.mutate(undefined, report) }}>Mark All Read</Button>}
    >
      <Stack gap={4}>
        <SegmentedControl id="navNotificationFilter" label="Show" value={filter} onChange={setFilter} items={NOTIFICATION_FILTERS.map((item) => ({ key: item.key, id: `filter${item.label}`, label: item.label }))} />
        {notifications.isLoading && <Skeleton height="lg" />}
        {notifications.error && <Alert tone="danger" title={pageTitle}>{errorMessage(notifications.error)}</Alert>}
        {notifications.data && rows.length === 0 && <EmptyState compact title="No Notifications Found" description="Nothing here yet." icon={<Icon as={Bell} />} />}
        {rows.length > 0 && (
          <RowList
            id="rowNotification"
            items={rows.map((n) => ({
              id: String(n.id),
              primary: n.title,
              secondary: `${n.content ?? ''} ${formatDateTime(n.createdAt)}${n.fromName ? `, from ${n.fromName}` : ''}.`,
              badge: n.readAt ? undefined : <Badge tone="primary" dot>Unread</Badge>,
              action: (
                <Row gap={2}>
                  {n.linkPath && <Button id={`btnOpenNotification${String(n.id)}`} size="sm" variant="outline" startIcon={<Icon as={ExternalLink} />} onClick={() => { void navigate(n.linkPath ?? '/') }}>Open</Button>}
                  {!n.readAt && <Button id={`btnMarkRead${String(n.id)}`} size="sm" variant="ghost" startIcon={<Icon as={MailCheck} />} onClick={() => { markRead.mutate(n.id, report) }}>Mark As Read</Button>}
                </Row>
              ),
            }))}
          />
        )}
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
