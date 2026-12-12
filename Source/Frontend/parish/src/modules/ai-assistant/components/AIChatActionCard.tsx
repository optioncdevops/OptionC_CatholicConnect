import { Check, X } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, TertiaryCard } from '@app/components/ui'
import type { AIActionCard, AIActionDecision } from '../types/AIAssistant.types'
import { AI_ACTION_STATUS_BADGES, aiActionResultTone, isActionPending } from '../utils/aiAssistantUtils'

export interface AIChatActionCardProps {
  card: AIActionCard
  /** The decision that is being sent for this card (its button shows the loader); nothing when none is. */
  deciding?: AIActionDecision
  /** Another card of the screen is being decided: the buttons are off, but this card shows no loader. */
  disabled: boolean
  onDecide: (card: AIActionCard, decision: AIActionDecision) => void
}

/**
 * The approval card of a change the assistant PREPARED: its title, the label and final value of every field (exactly what the portal will receive) and, while it waits, the Approve and Reject buttons. Nothing is saved
 * until Approve is pressed. A decided card has no buttons and shows its outcome: the portal API's own message unchanged (rule F-11), or the standard text of a rejected or expired card. Plain text only.
 */
export function AIChatActionCard({ card, deciding, disabled, onDecide }: AIChatActionCardProps) {
  //#region Render
  const badge = AI_ACTION_STATUS_BADGES[card.status]
  const pending = isActionPending(card)
  const busy = deciding !== undefined || disabled
  const buttons = (
    <Row gap={2} justify="end">
      <Button id={`btnRejectAIAction${String(card.id)}`} variant="outline" startIcon={<Icon as={X} />} disabled={busy} loading={deciding === 'reject'} onClick={() => { onDecide(card, 'reject') }}>Reject</Button>
      <Button id={`btnApproveAIAction${String(card.id)}`} variant="primary" startIcon={<Icon as={Check} />} disabled={busy} loading={deciding === 'approve'} onClick={() => { onDecide(card, 'approve') }}>Approve</Button>
    </Row>
  )
  return (
    <TertiaryCard id={`cardAIAction${String(card.id)}`} title={card.title} actions={<Badge tone={badge.tone} dot>{badge.label}</Badge>} footer={pending ? buttons : undefined}>
      <Stack gap={3}>
        <Grid cols={1} gap={3}>
          {card.rows.map((row) => <Fact key={row.label} label={row.label} value={row.value} multiline />)}
        </Grid>
        <Show when={!pending && card.resultMessage}>
          <Alert tone={aiActionResultTone(card.status)} title={badge.label}>{card.resultMessage}</Alert>
        </Show>
      </Stack>
    </TertiaryCard>
  )
  //#endregion
}
