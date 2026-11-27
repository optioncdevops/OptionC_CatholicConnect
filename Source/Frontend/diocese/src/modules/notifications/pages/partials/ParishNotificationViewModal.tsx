import { X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useParishNotification } from '../../hooks/useNotifications'
import { NOTIFICATION_TITLE, parishAudienceText, parishNamesText, parishScopeText } from '../../utils/notificationUtils'

interface ParishNotificationViewModalProps {
  /** The parish notification to show, or `null` while the dialog is closed. */
  id: number | null
  onClose: () => void
}

/** A read-only view of one parish notification: its start and end dates, who it went to, when and by whom, its status, its text (plain text, line breaks kept) and the names of its parishes. */
export function ParishNotificationViewModal({ id, onClose }: ParishNotificationViewModalProps) {
  //#region Hooks
  const notification = useParishNotification(id ?? undefined)
  //#endregion

  //#region Render
  const data = notification.data
  return (
    <Modal
      id="dlgViewParishNotification"
      open={id !== null}
      onClose={onClose}
      title="Notification Details"
      size="lg"
      footer={<Button id="btnCloseParishNotification" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}
    >
      <Show when={notification.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={notification.error}>
        <Alert tone="danger" title={NOTIFICATION_TITLE}>{errorMessage(notification.error)}</Alert>
      </Show>
      <Show when={data}>
        <Stack gap={4}>
          <Fact id="txtViewParishNotificationTitle" label="Title" value={data?.title} />
          <Grid cols={2}>
            <Fact id="txtViewParishNotificationStartDate" label="Start Date" value={formatDate(data?.startDate)} />
            <Fact id="txtViewParishNotificationEndDate" label="End Date" value={formatDate(data?.endDate)} />
            <Fact id="txtViewParishNotificationSentTo" label="Sent To" value={data ? parishScopeText(data) : undefined} />
            <Fact id="txtViewParishNotificationParishUsers" label="Parish Users" value={data ? parishAudienceText(data) : undefined} />
            <Fact id="txtViewParishNotificationRecipients" label="Recipients" value={data?.recipientCount} />
            <Fact
              id="txtViewParishNotificationStatus"
              label="Status"
              value={data?.cancelledAt ? <Badge tone="danger">Cancelled</Badge> : <Badge tone="success">Active</Badge>}
            />
            <Fact id="txtViewParishNotificationSentOn" label="Sent On" value={formatDate(data?.createdAt)} />
            <Fact id="txtViewParishNotificationSentBy" label="Sent By" value={data?.createdByName} />
            <Show when={data?.cancelledAt}>
              <Fact id="txtViewParishNotificationCancelledOn" label="Cancelled On" value={formatDate(data?.cancelledAt)} />
            </Show>
          </Grid>
          <Fact id="txtViewParishNotificationContent" label="Content" value={data?.content} multiline />
          <Fact id="txtViewParishNotificationParishes" label="Parishes" value={parishNamesText(data?.parishes)} />
        </Stack>
      </Show>
    </Modal>
  )
  //#endregion
}
