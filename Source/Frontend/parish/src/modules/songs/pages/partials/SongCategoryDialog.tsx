import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateSongCategory } from '../../hooks/useSongs'
import type { SongCategoryFormValues } from '../../types/Song.types'
import { SONG_FIELD_LIMITS, songCategorySchema } from '../../validators/Song.validator'

export interface SongCategoryDialogProps {
  open: boolean
  pageTitle: string
  /** Called with the new category id after the API saved it. */
  onSaved: (id: number) => void
  onClose: () => void
}

/** "Add Category" (legacy inline dialog of the song form): the category is saved at once, so the form can choose it. */
export function SongCategoryDialog({ open, pageTitle, onSaved, onClose }: SongCategoryDialogProps) {
  //#region Hooks
  const create = useCreateSongCategory()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SongCategoryFormValues>({ resolver: zodResolver(songCategorySchema), defaultValues: { name: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: SongCategoryFormValues) => {
    try {
      const result = await create.mutateAsync(values.name.trim())
      notify.result(pageTitle, result)
      onSaved(result.data)
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<SongCategoryFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgSongCategory" open={open} onClose={onClose} title="Add Category">
      <Form id="formSongCategory" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField control={control} id="txtCategoryName" name="name" label="Category Name" required autoFocus placeholder="Enter category name" maxLength={SONG_FIELD_LIMITS.categoryName} />
        <FormRequiredNote id="txtCategoryRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveCategory" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelCategory" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
