import { BellOff, BellRing, HandCoins, History } from '@app/components/icons/fontAwesome'
import { Row, Stack, Text } from '@app/components/layout'
import { Avatar, Badge, Button, Icon, PrimaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatMoney } from '@app/utilities/money'
import { idToText } from '@app/utilities/valueConvert'
import { useSubscriptionLogo } from '../../hooks/useSubscriptions'
import type { SubscriptionTarget } from '../../types/Subscription.types'

interface SubscriptionCardProps {
  target: SubscriptionTarget
  /** The purpose of a group, shown under its name. */
  description?: string
  /** True when the organisation has a logo (organisation cards only). */
  hasLogo?: boolean
  /** "Paid" of an organisation card (its counted organisation donations); omitted on a group card. */
  paidAmount?: number
  canWrite: boolean
  onToggle: (target: SubscriptionTarget) => void
  onHistory: (target: SubscriptionTarget) => void
  /** Opens Make Donation for the organisation; given only when the organisation can take online donations (legacy Donate link). */
  onDonate?: (target: SubscriptionTarget) => void
}

/**
 * One card of the Subscribe page (legacy card): the name, the logo of an organisation, the subscription state, an organisation's "Paid" amount,
 * View History, Subscribe / Unsubscribe and, for an organisation that can take online donations, Donate.
 */
export function SubscriptionCard({ target, description, hasLogo = false, paidAmount, canWrite, onToggle, onHistory, onDonate }: SubscriptionCardProps) {
  //#region Hooks
  const logo = useSubscriptionLogo(target.id, target.kind === 'organization' && hasLogo)
  const logoUrl = useObjectUrl(logo.data)
  //#endregion

  //#region Functions
  const key = `${target.kind === 'organization' ? 'Organization' : 'Group'}${idToText(target.id)}`
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      title={target.name}
      description={description}
      actions={<Badge tone={target.isSubscribed ? 'success' : 'neutral'}>{target.isSubscribed ? 'Subscribed' : 'Unsubscribed'}</Badge>}
    >
      <Stack gap={4}>
        {target.kind === 'organization' && <Avatar name={target.name} src={logoUrl} size="lg" />}
        <Text tone="muted">{target.kind === 'organization' ? 'Organization' : 'Group'}</Text>
        {paidAmount !== undefined && (
          <Row gap={2}>
            <Text weight="semibold">Paid:</Text>
            <Text id={`txtPaid${key}`} weight="semibold">{formatMoney(paidAmount)}</Text>
          </Row>
        )}
        <Row gap={2} wrap>
          <Button id={`btnHistory${key}`} variant="outline" startIcon={<Icon as={History} />} onClick={() => { onHistory(target) }}>View History</Button>
          {canWrite && (
            <Button id={`btnSubscribe${key}`} variant={target.isSubscribed ? 'outline' : 'primary'} startIcon={<Icon as={target.isSubscribed ? BellOff : BellRing} />} onClick={() => { onToggle(target) }}>
              {target.isSubscribed ? 'Unsubscribe' : 'Subscribe'}
            </Button>
          )}
          {onDonate && (
            <Button id={`btnDonate${key}`} variant="success" startIcon={<Icon as={HandCoins} />} onClick={() => { onDonate(target) }}>Donate</Button>
          )}
        </Row>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
