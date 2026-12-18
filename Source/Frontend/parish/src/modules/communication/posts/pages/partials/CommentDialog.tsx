import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveComment } from '../../hooks/usePosts'
import type { PostComment, PostCommentFormValues, PostKind } from '../../types/Post.types'
import { POST_FIELD_LIMITS, postCommentSchema } from '../../validators/Post.validator'

export interface CommentDialogProps {
  kind: PostKind
  postId: number
  /** The comment to edit; undefined for a new one. */
  comment?: PostComment
  pageTitle: string
  onClose: () => void
}

/** "Add Comment" / "Edit Comment" (legacy `ManageCommentDialog`): the comment, at most 500 characters, published at once (P59). */
export function CommentDialog({ kind, postId, comment, pageTitle, onClose }: CommentDialogProps) {
  //#region Hooks
  const save = useSaveComment(kind)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<PostCommentFormValues>({ resolver: zodResolver(postCommentSchema), defaultValues: { comment: comment?.comment ?? '' } })
  //#endregion

  //#region Handlers
  const onValid = async (v: PostCommentFormValues) => {
    try {
      notify.result(pageTitle, await save.mutateAsync({ postId, id: comment?.id, comment: v.comment.trim() }))
      onClose()
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<PostCommentFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgComment" open onClose={onClose} title={comment ? 'Edit Comment' : 'Add Comment'}>
      <Form id="formComment" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextarea control={control} id="txtaComment" name="comment" label="Comment" required placeholder="Enter comment" rows={5} maxLength={POST_FIELD_LIMITS.comment} showCount />
        <FormRequiredNote id="txtCommentRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveComment" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelComment" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}