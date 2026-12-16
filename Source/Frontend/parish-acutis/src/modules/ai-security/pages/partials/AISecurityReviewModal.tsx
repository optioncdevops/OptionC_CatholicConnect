import { useState } from 'react'
import { Check, Undo2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Badge, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useReviewAISecurityEvent } from '../../hooks/useAISecurity'
import type { AISecurityReviewFormValues, AISecurityRow } from '../../types/AISecurity.types'
import { AI_SECURITY_SEVERITY_TONES, aiSecurityLocation, aiSecurityOrganization, aiSecurityTenantLabel, aiSecurityUser, toReviewFormValues, toReviewInput } from '../../utils/aiSecurityUtils'
import { AI_SECURITY_FIELD_LIMITS, aiSecurityReviewSchema } from '../../validators/AISecurity.validator'

interface EventDetailsProps {
  row: AISecurityRow
}

/** The read-only facts of a blocked request: when, where, who, what kind, how severe, the full request text and the review so far. */
function EventDetails({ row }: EventDetailsProps) {
  //#region Render
  return (
    <Stack gap={4}>
      <Grid cols={2}>
        <Fact id="txtSecurityWhen" label="When" value={formatUtcDateTime(row.occurredAt)} />
        <Fact id="txtSecurityOrganization" label="Organization" value={`${aiSecurityOrganization(row)} (${aiSecurityTenantLabel(row.tenantType)})`} />
        <Fact id="txtSecurityLocation" label="Diocese And Parish" value={aiSecurityLocation(row)} />
        <Fact id="txtSecurityUser" label="User" value={aiSecurityUser(row)} />
        <Fact id="txtSecurityRole" label="Role" value={row.roleName} />
        <Fact id="txtSecurityCategory" label="Category" value={row.categoryName} />
        <Fact id="txtSecuritySeverity" label="Severity" value={<Badge tone={AI_SECURITY_SEVERITY_TONES[row.severity] ?? 'neutral'} dot>{row.severityName}</Badge>} />
        <Fact id="txtSecurityStatus" label="Status" value={row.isReviewed ? 'Reviewed' : 'New'} />
        <Fact id="txtSecurityReviewedBy" label="Reviewed By" value={row.reviewedByName} />
        <Fact id="txtSecurityReviewedAt" label="Reviewed At" value={row.isReviewed ? formatUtcDateTime(row.reviewedAt) : undefined} />
      </Grid>
      <Fact id="txtSecurityRequest" label="Request" value={row.messageExcerpt} multiline />
      <Fact id="txtSecurityReviewNote" label="Review Note" value={row.reviewNote} multiline />
    </Stack>
  )
  //#endregion
}

interface ReviewFormProps {
  row: AISecurityRow
  pageTitle: string
  onClose: () => void
}

/** The note and the Mark Reviewed or Reopen button of one request. A refused save stays in the form with the API's message. */
function ReviewForm({ row, pageTitle, onClose }: ReviewFormProps) {
  //#region Hooks
  const review = useReviewAISecurityEvent()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AISecurityReviewFormValues>({ resolver: zodResolver(aiSecurityReviewSchema), defaultValues: toReviewFormValues(row) })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AISecurityReviewFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await review.mutateAsync(toReviewInput(row, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AISecurityReviewFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAISecurityReview" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextarea id="txtaSecurityNote" control={control} name="note" label="Note" placeholder="Enter note" maxLength={AI_SECURITY_FIELD_LIMITS.note} showCount rows={3} />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={row.isReviewed ? Undo2 : Check} />} id="btnSaveAISecurityReview" type="submit" variant="primary" loading={isSubmitting}>{row.isReviewed ? 'Reopen' : 'Mark Reviewed'}</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAISecurityReview" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AISecurityReviewModalProps {
  /** The blocked request to show, or null while the dialog is closed. */
  row: AISecurityRow | null
  /** True when the role may change data (Read/Write): the dialog then holds the note and the Mark Reviewed or Reopen button; otherwise it only shows the request. */
  canWrite: boolean
  pageTitle: string
  onClose: () => void
}

/**
 * "Blocked Request": the full details of one blocked request and, for a Read/Write role, the optional note and the button that marks it reviewed (or reopens a reviewed one). The form is built only
 * while the dialog is open, so it always starts from the current row.
 */
export function AISecurityReviewModal({ row, canWrite, pageTitle, onClose }: AISecurityReviewModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgAISecurityReview"
      open={row !== null}
      onClose={onClose}
      title={canWrite ? (row?.isReviewed ? 'Reopen Blocked Request' : 'Review Blocked Request') : 'Blocked Request'}
      size="lg"
      footer={canWrite ? undefined : <Button startIcon={<Icon as={X} />} id="btnCloseAISecurityReview" variant="outline" onClick={onClose}>Close</Button>}
    >
      {row ? (
        <Stack gap={4}>
          <EventDetails row={row} />
          {canWrite ? <ReviewForm row={row} pageTitle={pageTitle} onClose={onClose} /> : null}
        </Stack>
      ) : null}
    </Modal>
  )
  //#endregion
}
