import { History, MessageSquarePlus, ThumbsUp, UserCheck } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, PrimaryCard } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import type { EvaluationDetail } from '../../types/Evaluations.types'
import { SELF_TONE } from '../../utils/evaluationsUtils'

export interface ReviewPanelProps {
  detail: EvaluationDetail
  onComment: () => void
  onVote: () => void
}

/** The right side of an evaluation: the seminarian's self-evaluation (read only), the faculty comments and votes, and the activity. */
export function ReviewPanel({ detail, onComment, onVote }: ReviewPanelProps) {
  //#region Render
  const self = detail.selfEvaluation
  return (
    <Stack gap={4}>
      <PrimaryCard id="cardSelfEvaluation" title="Self-Evaluation" actions={<Badge tone={SELF_TONE[self.status] ?? 'neutral'} dot>{self.status}</Badge>}>
        <Stack gap={2}>
          <Show when={self.status === 'Waived'}>
            <Text size="sm" tone="muted">Self-evaluation waived by Admin: {self.waiveReason}</Text>
          </Show>
          <Show when={self.status === 'Pending'}>
            <Text size="sm" tone="muted">Due {formatDate(detail.cycle.selfDue)}. The Formator's Submit For Review opens when it is submitted or waived.</Text>
          </Show>
          <Show when={self.status === 'Submitted'}>
            <Text size="xs" tone="muted">Submitted {formatDate(self.submittedOn)}</Text>
            {Object.entries(self.dimensions).map(([name, entry]) => (
              <Stack key={name} gap={0}>
                <Text weight="semibold">{name} · {intToText(entry.rating)}/5</Text>
                <Text size="sm">{entry.narrative}</Text>
              </Stack>
            ))}
            <Show when={self.goalsReview}>
              <Text size="sm"><Text as="strong" weight="semibold">Goals Review: </Text>{self.goalsReview}</Text>
            </Show>
          </Show>
        </Stack>
      </PrimaryCard>
      <PrimaryCard
        id="cardFacultyReview"
        title="Faculty Review"
        description={`Votes ${intToText(detail.votes.length)} of ${intToText(detail.votersTotal)}${detail.reviewClosed ? ' · Review closed' : ''}`}
        actions={detail.permissions.canCommentVote ? (
          <Row gap={2}>
            <Button id="btnComment" size="xs" variant="outline" startIcon={<Icon as={MessageSquarePlus} />} onClick={onComment}>Comment</Button>
            <Button id="btnVote" size="xs" startIcon={<Icon as={ThumbsUp} />} onClick={onVote}>{detail.myVote ? 'Change Vote' : 'Vote'}</Button>
          </Row>
        ) : undefined}
      >
        <Stack gap={3}>
          {detail.votes.map((vote) => (
            <Stack key={vote.staffId} gap={0}>
              <Row gap={2}><Icon as={UserCheck} /><Text weight="semibold">{vote.name}</Text><Badge tone="info">{vote.vote}</Badge></Row>
              <Show when={vote.comment}><Text size="sm">{vote.comment}</Text></Show>
              <Text size="xs" tone="muted">{formatDateTimeMedium(vote.at)}</Text>
            </Stack>
          ))}
          {detail.comments.map((comment) => (
            <Stack key={`${intToText(comment.staffId)}${comment.at}`} gap={0}>
              <Text size="sm"><Text as="strong" weight="semibold">{comment.name}: </Text>{comment.text}</Text>
              <Text size="xs" tone="muted">{formatDateTimeMedium(comment.at)}</Text>
            </Stack>
          ))}
          <Show when={detail.votes.length === 0 && detail.comments.length === 0}>
            <Text size="sm" tone="muted">No vote or comment yet.</Text>
          </Show>
        </Stack>
      </PrimaryCard>
      <PrimaryCard id="cardEvaluationActivity" title="Activity" actions={<Icon as={History} />}>
        <Stack gap={3}>
          {[...detail.activity].reverse().map((entry) => (
            <Stack key={`${entry.at}${entry.text}`} gap={0}>
              <Text size="sm">{entry.text}</Text>
              <Text size="xs" tone="muted">{entry.by} · {formatDateTimeMedium(entry.at)}</Text>
            </Stack>
          ))}
        </Stack>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
