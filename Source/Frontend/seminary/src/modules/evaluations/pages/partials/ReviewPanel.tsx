import { History, ThumbsUp, UserCheck } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import type { EvaluationDetail } from '../../types/Evaluations.types'
import { DIMENSIONS, SELF_LABEL, SELF_TONE, SEMINARIAN_KIND, VOTE_LABEL, answerOf, criteriaOf, narrativeOf } from '../../utils/evaluationsUtils'

export interface ReviewPanelProps {
  detail: EvaluationDetail
  onVote: () => void
}

/** The right side of an evaluation: the seminarian's self-evaluation (read only), the faculty votes, and the activity. */
export function ReviewPanel({ detail, onVote }: ReviewPanelProps) {
  //#region Render
  const { evaluation } = detail
  const self = evaluation.selfEvaluationStatus
  return (
    <Stack gap={4}>
      <SecondaryCard id="cardSelfEvaluation" title="Self-Evaluation" actions={<Badge tone={SELF_TONE[self] ?? 'neutral'} dot>{SELF_LABEL[self]}</Badge>}>
        <Stack gap={2}>
          <Show when={self === 3}>
            <Text size="sm" tone="muted">Self-evaluation waived by Admin: {evaluation.selfWaiveReason}</Text>
          </Show>
          <Show when={self === 1}>
            <Text size="sm" tone="muted">Due {formatDate(evaluation.selfEvaluationDue)}. The Formator's Submit For Review opens when it is submitted or waived.</Text>
          </Show>
          <Show when={self === 2}>
            <Text size="xs" tone="muted">Submitted {formatDate(evaluation.selfSubmittedAt)}</Text>
            {DIMENSIONS.map((dimension) => {
              const narrative = narrativeOf(detail, dimension.id, SEMINARIAN_KIND)
              const answers = criteriaOf(detail, dimension.id, true).flatMap((criterion) => {
                const answer = answerOf(detail, criterion.id, SEMINARIAN_KIND)
                return answer ? [{ criterion, answer }] : []
              })
              if (!narrative && answers.length === 0) return null
              return (
                <Stack key={dimension.id} gap={0}>
                  <Text weight="semibold">{dimension.name}</Text>
                  {answers.map(({ criterion, answer }) => (
                    <Text key={criterion.id} size="sm">{joinFilled([criterion.prompt, answer.ratingName, answer.answerText], ' · ')}</Text>
                  ))}
                  <Show when={narrative?.strengths}><Text size="sm">{narrative?.strengths}</Text></Show>
                  <Show when={narrative?.growthAreas}><Text size="sm">{narrative?.growthAreas}</Text></Show>
                </Stack>
              )
            })}
          </Show>
        </Stack>
      </SecondaryCard>
      <SecondaryCard
        id="cardFacultyReview"
        title="Faculty Review"
        description={`Votes ${intToText(detail.votes.length)} of ${intToText(evaluation.votersTotal)}${evaluation.reviewClosedAt ? ' · Review closed' : ''}`}
        actions={evaluation.canVote ? (
          <Button id="btnVote" size="xs" startIcon={<Icon as={ThumbsUp} />} onClick={onVote}>{evaluation.myVote ? 'Change Vote' : 'Vote'}</Button>
        ) : undefined}
      >
        <Stack gap={3}>
          {detail.votes.map((vote) => (
            <Stack key={`${vote.staffName}${vote.votedAt}`} gap={0}>
              <Row gap={2}><Icon as={UserCheck} /><Text weight="semibold">{vote.staffName}</Text><Badge tone="info">{VOTE_LABEL[vote.vote]}</Badge></Row>
              <Show when={vote.comment}><Text size="sm">{vote.comment}</Text></Show>
              <Text size="xs" tone="muted">{formatDateTimeMedium(vote.votedAt)}</Text>
            </Stack>
          ))}
          <Show when={detail.votes.length === 0}>
            <Text size="sm" tone="muted">No vote yet.</Text>
          </Show>
        </Stack>
      </SecondaryCard>
      <SecondaryCard id="cardEvaluationActivity" title="Activity" actions={<Icon as={History} />}>
        <Stack gap={3}>
          {detail.history.map((entry) => (
            <Stack key={`${entry.at}${entry.text ?? ''}`} gap={0}>
              <Text size="sm">{entry.text}</Text>
              <Text size="xs" tone="muted">{joinFilled([entry.by, formatDateTimeMedium(entry.at)], ' · ')}</Text>
            </Stack>
          ))}
          <Show when={detail.history.length === 0}>
            <Text size="sm" tone="muted">No activity yet.</Text>
          </Show>
        </Stack>
      </SecondaryCard>
    </Stack>
  )
  //#endregion
}
