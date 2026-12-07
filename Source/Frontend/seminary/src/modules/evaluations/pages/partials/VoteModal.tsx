import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { ThumbsUp, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSelect, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import type { VoteValues } from '../../types/Evaluations.types'
import { VOTE_OPTIONS } from '../../utils/evaluationsUtils'
import { EVALUATION_FIELD_LIMITS, voteSchema } from '../../validators/Evaluations.validator'

export interface VoteModalProps {
  open: boolean
  /** The caller's present vote (1 to 4) and comment, when he has voted. */
  myVote: number | null
  myComment: string | null
  saving: boolean
  onConfirm: (values: VoteValues) => void
  onClose: () => void
}

/** Vote in the faculty review: one vote per person (Advance, Advance With Conditions, Do Not Advance, Abstain) with a comment; it can change until the review closes. */
export function VoteModal({ open, myVote, myComment, saving, onConfirm, onClose }: VoteModalProps) {
  //#region Form
  const { control, handleSubmit, reset } = useForm<VoteValues>({ resolver: zodResolver(voteSchema), mode: 'onBlur', defaultValues: { vote: '', comment: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset({ vote: idToText(myVote), comment: myComment ?? '' }) }, [open, myVote, myComment, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => { onConfirm(values) }, (errors) => { notify.error('Vote', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgVote"
      open={open}
      onClose={onClose}
      title={myVote ? 'Change Vote' : 'Vote'}
      description="One vote per person; it can change until the Admin closes the review."
      footer={(
        <>
          <Button id="btnSaveVote" type="submit" form="formVote" startIcon={<Icon as={ThumbsUp} />} loading={saving}>Save</Button>
          <Button id="btnCancelVote" variant="outline" startIcon={<Icon as={X} />} disabled={saving} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formVote" onSubmit={(e) => { void submit(e) }}>
        <FormRequiredNote placement="inline" />
        <FormGrid cols={1}>
          <FormSelect control={control} id="ddlVote" name="vote" label="Vote" placeholder="Select vote" options={VOTE_OPTIONS} searchable={false} required />
          <FormTextarea control={control} id="txtaVoteComment" name="comment" label="Comment" placeholder="Enter comment" rows={3} maxLength={EVALUATION_FIELD_LIMITS.comment} />
        </FormGrid>
      </Form>
    </Modal>
  )
  //#endregion
}
