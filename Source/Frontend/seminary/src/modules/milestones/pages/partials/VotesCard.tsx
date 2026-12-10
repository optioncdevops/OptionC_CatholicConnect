import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Lock, Save, ThumbsUp, X } from '@app/components/icons/fontAwesome'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSelect, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { formatDateTimeMedium } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useOpenVoting, useVote } from '../../hooks/useMilestones'
import type { Petition, PetitionVote, VoteValues } from '../../types/Milestones.types'
import { PETITION_STATUS, VOTE_OPTIONS, voteName, voteTone } from '../../utils/milestonesUtils'
import { MILESTONE_FIELD_LIMITS, voteSchema } from '../../validators/Milestones.validator'

const TITLE = 'Petition Details'

/** The vote a spiritual director's attempt sends (1 Recommend); the API refuses it and writes the refusal to the Audit Log. */
const ATTEMPT_VOTE = 1

/**
 * The votes of the Formators and Faculty (one per person, changed while voting is open). The Admin with Formation Decisions opens voting. The
 * seminarian's spiritual director cannot vote: the form is locked, and an attempt is refused and written to the Audit Log.
 */
export function VotesCard({ petition, votes }: { petition: Petition; votes: PetitionVote[] }) {
  //#region Hooks
  const vote = useVote()
  const openVoting = useOpenVoting()
  //#endregion

  //#region Form
  const mine = (): VoteValues => ({ vote: petition.myVote ? String(petition.myVote) : '', comment: petition.myVoteComment ?? '' })
  const { control, handleSubmit, reset } = useForm<VoteValues>({ resolver: zodResolver(voteSchema), mode: 'onBlur', defaultValues: mine() })
  //#endregion

  //#region Effects
  useEffect(() => { reset({ vote: petition.myVote ? String(petition.myVote) : '', comment: petition.myVoteComment ?? '' }) }, [petition.myVote, petition.myVoteComment, reset])
  //#endregion

  //#region Handlers
  const report = { onSuccess: (result: ApiResult<null>) => { notify.result(TITLE, result) }, onError: (e: unknown) => { notify.failure(TITLE, e) } }
  const submit = handleSubmit((values) => {
    const comment = values.comment.trim()
    vote.mutate({ id: petition.id, vote: toPositiveInt(values.vote) ?? 0, comment: comment === '' ? null : comment }, report)
  }, (errors) => { notify.error('Vote', collectFieldErrorMessages(errors)) })
  const handleRefusedAttempt = () => { vote.mutate({ id: petition.id, vote: ATTEMPT_VOTE, comment: null }, report) }
  const votingOpen = petition.status === PETITION_STATUS.voting
  const canOpen = petition.canDecide && petition.status === PETITION_STATUS.petitioned
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id="cardVotes"
      title="Votes"
      description={`${intToText(votes.length)} of ${intToText(petition.votersTotal)} Formators and Faculty have voted.`}
      actions={(
        <Row gap={2}>
          <Badge tone={votingOpen ? 'info' : 'neutral'} dot>{votingOpen ? 'Voting Open' : 'Voting Closed'}</Badge>
          <Show when={canOpen}>
            <Button id="btnOpenVoting" size="sm" variant="outline" startIcon={<Icon as={ThumbsUp} />} loading={openVoting.isPending} onClick={() => { openVoting.mutate(petition.id, report) }}>Open Voting</Button>
          </Show>
        </Row>
      )}
    >
      <Stack gap={4}>
        <Show when={votes.length === 0}>
          <Text tone="muted">No vote yet.</Text>
        </Show>
        {votes.map((item) => (
          <Row key={`${item.staffName}${item.votedAt}`} justify="between" align="start" gap={3}>
            <Stack gap={0}>
              <Text weight="semibold">{item.staffName}</Text>
              <Show when={item.comment}><Text size="sm" tone="muted">{item.comment}</Text></Show>
              <Text size="xs" tone="subtle">{formatDateTimeMedium(item.votedAt)}</Text>
            </Stack>
            <Badge tone={voteTone(item.vote)} dot>{voteName(item.vote)}</Badge>
          </Row>
        ))}
        <Show when={petition.excludedAsDirector}>
          <Alert tone="warning" title="Excluded: Recorded As His Spiritual Director">
            <Stack gap={2}>
              <Text>A spiritual director never votes on his directee. An attempt is refused and written to the Audit Log.</Text>
              <Row><Button id="btnTryVote" size="sm" variant="outline" startIcon={<Icon as={Lock} />} loading={vote.isPending} onClick={handleRefusedAttempt}>Vote</Button></Row>
            </Stack>
          </Alert>
        </Show>
        <Show when={petition.canVote}>
          <TertiaryCard id="cardMyVote" title={petition.myVote ? 'Change My Vote' : 'My Vote'}>
            <Form id="formVote" onSubmit={(e) => { void submit(e) }}>
              <FormGrid cols={2}>
                <FormSelect control={control} id="ddlVote" name="vote" label="Vote" placeholder="Select vote" options={VOTE_OPTIONS} searchable={false} required />
                <FormTextarea control={control} id="txtaVoteComment" name="comment" label="Comment" placeholder="Enter comment" rows={2} maxLength={MILESTONE_FIELD_LIMITS.comment} />
              </FormGrid>
              <FormActions variant="inline">
                <Button id="btnSaveVote" type="submit" startIcon={<Icon as={Save} />} loading={vote.isPending}>Save</Button>
                <Button id="btnCancelVote" variant="outline" startIcon={<Icon as={X} />} onClick={() => { reset(mine()) }}>Cancel</Button>
              </FormActions>
            </Form>
          </TertiaryCard>
        </Show>
        <Show when={!petition.canVote && !petition.excludedAsDirector && votingOpen}>
          <Row gap={2}><Icon as={ThumbsUp} /><Text size="sm" tone="muted">Formators and Faculty vote here.</Text></Row>
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
