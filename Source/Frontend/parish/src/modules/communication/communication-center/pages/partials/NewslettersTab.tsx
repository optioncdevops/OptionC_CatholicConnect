import { useState } from 'react'
import { BookOpenText, Ban } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { CommonSwitch } from '@app/components/formControls'
import { Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { useCommunicationAction, useNewsletterSubscriptions } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'

/** What the confirmation is asked for: one publication switched on or off, or every subscription turned off. */
type PendingChange = { kind: 'one'; publicationId: number; name: string; isSubscribed: boolean } | { kind: 'all' }

/** Newsletter subscriptions: a switch per publication (asked to confirm), and Unsubscribe From All (asked to confirm). */
export default function NewslettersTab({ pageTitle }: { pageTitle: string }) {
  //#region Hooks
  const newsletters = useNewsletterSubscriptions()
  const save = useCommunicationAction(communicationCenterService.saveNewsletter)
  const unsubscribeAll = useCommunicationAction(communicationCenterService.unsubscribeAll)
  //#endregion

  //#region States
  const [pending, setPending] = useState<PendingChange | null>(null)
  const rows = newsletters.data ?? []
  //#endregion

  //#region Handlers
  const close = () => { setPending(null) }
  const report = {
    onSuccess: (result: Parameters<typeof notify.result>[1]) => { notify.result(pageTitle, result); close() },
    onError: (e: unknown) => { notify.failure(pageTitle, e); close() },
  }

  const confirm = () => {
    if (pending === null) return
    if (pending.kind === 'all') unsubscribeAll.mutate(undefined, report)
    else save.mutate({ publicationId: pending.publicationId, isSubscribed: pending.isSubscribed }, report)
  }

  const subscribing = pending?.kind === 'one' && pending.isSubscribed
  const dialogTitle = pending?.kind === 'all' ? 'Unsubscribe From All Newsletters' : subscribing ? 'Subscribe To Newsletter' : 'Unsubscribe From Newsletter'
  const dialogMessage = pending?.kind === 'all'
    ? 'Do you want to stop receiving every newsletter?'
    : pending?.kind === 'one'
      ? `Do you want to ${pending.isSubscribed ? 'subscribe to' : 'unsubscribe from'} ${pending.name}?`
      : ''
  //#endregion

  //#region Render
  return (
    <SecondaryCard id="cardNewsletters" title="Newsletter Subscription" description="Sent to your email address on file.">
      <Stack gap={4}>
        {newsletters.isLoading && <Skeleton height="lg" />}
        {newsletters.error && <Alert tone="danger" title={pageTitle}>{errorMessage(newsletters.error)}</Alert>}
        {newsletters.data && rows.length === 0 && <EmptyState compact title="No Newsletters" description="Your diocese has no newsletters yet." icon={<Icon as={BookOpenText} />} />}
        {rows.length > 0 && (
          <RowList
            id="rowNewsletter"
            items={rows.map((n) => ({
              id: String(n.publicationId),
              primary: n.name,
              leading: <Icon as={BookOpenText} />,
              badge: (
                <Row gap={3}>
                  <Badge tone={n.isSubscribed ? 'primary' : 'neutral'}>{n.isSubscribed ? 'Subscribed' : 'Not Subscribed'}</Badge>
                  <CommonSwitch name={`chkSubscribe${String(n.publicationId)}`} label="Subscribed" hideLabel checked={n.isSubscribed} onCheckedChange={(value) => { setPending({ kind: 'one', publicationId: n.publicationId, name: n.name, isSubscribed: value }) }} />
                </Row>
              ),
            }))}
          />
        )}
        <Row gap={3} wrap>
          <Button id="btnUnsubscribeAll" size="sm" variant="outline" startIcon={<Icon as={Ban} />} disabled={!rows.some((n) => n.isSubscribed)} onClick={() => { setPending({ kind: 'all' }) }}>Unsubscribe From All Newsletters</Button>
          <Text size="sm" tone="muted">News alerts are not newsletters and are managed under SMS, Email And Notifications.</Text>
        </Row>
      </Stack>
      <ConfirmDialog
        id="dlgNewsletterSubscription"
        open={pending !== null}
        title={dialogTitle}
        message={dialogMessage}
        confirmLabel={subscribing ? 'Subscribe' : 'Unsubscribe'}
        tone={subscribing ? 'primary' : 'warning'}
        loading={save.isPending || unsubscribeAll.isPending}
        onConfirm={confirm}
        onCancel={close}
      />
    </SecondaryCard>
  )
  //#endregion
}
