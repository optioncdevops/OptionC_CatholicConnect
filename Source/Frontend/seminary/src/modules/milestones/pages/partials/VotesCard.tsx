import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Lock, Save, ThumbsUp, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSelect, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { formatDateTimeMedium } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useSetVoting, useVote } from '../../hooks/useMilestones'
import type { MilestoneVote, PetitionDetail, VoteValues } from '../../types/Milestones.types'
import { VOTE_OPTIONS, VOTE_TONE } from '../../utils/milestonesUtils'
import { MILESTONE_FIELD_LIMITS, voteSchema } from '../../validators/Milestones.validator'

const TITLE = 'Petition Details'

/**
 * The votes of the Formators and Faculty (one per person, changed while voting is open). The Admin with Formation Decisions opens and closes voting. The
 * seminarian's spiritual director cannot vote: the form is locked, and an attempt is refused and written to the Audit Log.
 */
export function VotesCard({ petition }: { petition: PetitionDetail }) {
  //#region Hooks
  const vote = useVote()
  const voting = useSetVoting()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<VoteValues>({ resolver: zodResolver(voteSchema), mode: 'onBlur', defaultValues: { vote: '', comment: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { reset({ vote: petition.myVote?.vote ?? '', comment: petition.myVote?.comment ?? '' }) }, [petition.myVote, reset])
  //#endregion

  //#region Handlers
  const report = { onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(TITLE, result) }, onError: (e: unknown) => { notify.failure(TITLE, e) } }
  const submit = handleSubmit((values) => {
    vote.mutate({ id: petition.id, vote: values.vote as MilestoneVote, comment: values.comment.trim() }, report)
  }, (errors) => { notify.error('Vote', collectFieldErrorMessages(errors)) })
  /** A spiritual director's attempt: the API refuses it and writes the refusal to the Audit Log. */
  const handleRefusedAttempt = () => { vote.mutate({ id: petition.id, vote: 'Recommend', comment: '' }, report) }
  const canToggle = petition.canDecide && ['Petitioned', 'Voting'].includes(petition.status)
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      id="cardVotes"
      title="Votes"
      description={`${intToText(petition.votes.length)} of ${intToText(petition.voters)} Formators and Faculty have voted.`}
      actions={(
        <Row gap={2}>
          <Badge tone={petition.votingOpen ? 'info' : 'neutral'} dot>{petition.votingOpen ? 'Voting Open' : 'Voting Closed'}</Badge>
          <Show when={canToggle}>
            <Button id={petition.votingOpen ? 'btnCloseVoting' : 'btnOpenVoting'} size="sm" variant="outline" startIcon={<Icon as={petition.votingOpen ? Lock : ThumbsUp} />} loading={voting.isPending} onClick={() => { voting.mutate({ id: petition.id, open: !petition.votingOpen }, report) }}>
              {petition.votingOpen ? 'Close Voting' : 'Open Voting'}
            </Button>
          </Show>
        </Row>
      )}
    >
      <Stack gap={4}>
        <Show when={petition.votes.length === 0}>
          <Text tone="muted">No vote yet.</Text>
        </Show>
        {petition.votes.map((item) => (
          <Row key={item.staffId} justify="between" align="start" gap={3}>
            <Stack gap={0}>
              <Text weight="semibold">{item.name}</Text>
              <Show when={item.comment}><Text size="sm" tone="muted">{item.comment}</Text></Show>
              <Text size="xs" tone="subtle">{formatDateTimeMedium(item.at)}</Text>
            </Stack>
            <Badge tone={VOTE_TONE[item.vote]} dot>{item.vote}</Badge>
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
        <Show when={!petition.excludedAsDirector && petition.voteBlockedReason}>
          <Alert tone="info" title="Voting">{petition.voteBlockedReason}</Alert>
        </Show>
        <Show when={petition.canVote}>
          <SecondaryCard id="cardMyVote" title={petition.myVote ? 'Change My Vote' : 'My Vote'}>
            <Form id="formVote" onSubmit={(e) => { void submit(e) }}>
              <FormGrid cols={2}>
                <FormSelect control={control} id="ddlVote" name="vote" label="Vote" placeholder="Select vote" options={VOTE_OPTIONS} searchable={false} required />
                <FormTextarea control={control} id="txtaVoteComment" name="comment" label="Comment" placeholder="Enter comment" rows={2} maxLength={MILESTONE_FIELD_LIMITS.comment} />
              </FormGrid>
              <FormActions variant="inline">
                <Button id="btnSaveVote" type="submit" startIcon={<Icon as={Save} />} loading={vote.isPending}>Save</Button>
                <Button id="btnCancelVote" variant="outline" startIcon={<Icon as={X} />} onClick={() => { reset({ vote: petition.myVote?.vote ?? '', comment: petition.myVote?.comment ?? '' }) }}>Cancel</Button>
              </FormActions>
            </Form>
          </SecondaryCard>
        </Show>
        <Show when={!petition.canVote && !petition.excludedAsDirector && !petition.voteBlockedReason && petition.votingOpen}>
          <Row gap={2}><Icon as={ThumbsUp} /><Text size="sm" tone="muted">Formators and Faculty vote here.</Text></Row>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
