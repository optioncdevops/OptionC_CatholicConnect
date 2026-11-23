import { useMemo } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveNewsletter } from '../../hooks/useNewsletters'
import type { Newsletter, NewsletterFormValues } from '../../types/Newsletter.types'
import { toNewsletterFormValues, toNewsletterInput } from '../../utils/newsletterUtils'
import { NEWSLETTER_FIELD_LIMITS, NEWSLETTER_FILE_LIMITS, newsletterSchema } from '../../validators/Newsletter.validator'

export interface NewsletterDialogProps {
  /** The newsletter to edit; undefined for an add. */
  row?: Newsletter
  pageTitle: string
  onClose: () => void
}

/** "Add Newsletter" / "Edit Newsletter" (legacy `AddNewsLetter`): the name, Date From, Date To and the file (required for a new newsletter; an edit may replace it). */
export function NewsletterDialog({ row, pageTitle, onClose }: NewsletterDialogProps) {
  //#region Hooks
  const save = useSaveNewsletter()
  //#endregion

  //#region Form
  const schema = useMemo(() => newsletterSchema(row === undefined), [row])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<NewsletterFormValues>({ resolver: zodResolver(schema), defaultValues: toNewsletterFormValues(row) })
  //#endregion

  //#region Handlers
  const onValid = async (v: NewsletterFormValues) => {
    try {
      notify.result(pageTitle, await save.mutateAsync(toNewsletterInput(row?.id, v)))
      onClose()
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<NewsletterFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgNewsletter" open onClose={onClose} title={row ? 'Edit Newsletter' : 'Add Newsletter'}>
      <Form id="formNewsletter" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField control={control} id="txtNewsletterName" name="name" label="Newsletter Name" required autoFocus placeholder="Enter newsletter name" maxLength={NEWSLETTER_FIELD_LIMITS.name} />
        <FormTextField control={control} id="dtpNewsletterDateFrom" name="dateFrom" label="Date From" type="date" required placeholder="Select date from" />
        <FormTextField control={control} id="dtpNewsletterDateTo" name="dateTo" label="Date To" type="date" placeholder="Select date to" />
        <FormFileDropzone
          control={control}
          id="fileNewsletter"
          name="file"
          label="Upload File"
          required={row === undefined}
          hint={row ? `Current file: ${row.originalFileName}. Choose a file only to replace it.` : 'A PDF, JPEG or PNG file.'}
          extensions={NEWSLETTER_FILE_LIMITS.extensions}
          maxSizeMb={NEWSLETTER_FILE_LIMITS.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
        />
        <FormRequiredNote id="txtNewsletterRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveNewsletter" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelNewsletter" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}