import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Show } from '@app/components/layout'
import { Alert, Modal, Skeleton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useSubscriptionHistory } from '../../hooks/useSubscriptions'
import type { SubscriptionTarget } from '../../types/Subscription.types'

interface SubscriptionHistoryModalProps {
  /** The organisation or group whose history is shown; `null` closes the dialog. */
  target: SubscriptionTarget | null
  pageTitle: string
  onClose: () => void
}

/** View History of a card (legacy history eye): who referred or invited the donor, when, and when he joined. */
export function SubscriptionHistoryModal({ target, pageTitle, onClose }: SubscriptionHistoryModalProps) {
  //#region Hooks
  const history = useSubscriptionHistory(target)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgSubscriptionHistory" open={target !== null} onClose={onClose} title={target?.name ?? 'History'} description="History" size="md">
      <Show when={history.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(history.error)}</Alert>
      </Show>
      <Show when={!history.isLoading} fallback={<Skeleton />}>
        <Grid cols={1}>
          <Fact id="txtHistoryReferredBy" label="Referred By" value={history.data?.referredBy} />
          <Fact id="txtHistoryReferredOn" label="Referred On" value={formatDate(history.data?.referredOn)} />
          <Fact id="txtHistoryJoinedOn" label="Joined On" value={formatDate(history.data?.joinedOn)} />
        </Grid>
      </Show>
    </Modal>
  )
  //#endregion
}
