import { useMemo } from 'react'
import { CircleCheck, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { DetailList, Heading, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useFormSubmission, useReviewFormSubmission } from '../../hooks/useDocumentLibrary'
import { answerText, isNewSubmission, submissionFamilyText, submissionStatusName } from '../../utils/documentLibraryUtils'

export interface FormSubmissionModalProps {
  /** The submission to show. */
  submissionId: number
  canWrite: boolean
  pageTitle: string
  onClose: () => void
}

/**
 * One submission of an online form: who sent it, from which family, when, its status (with who reviewed it and when), then every answer under its field label.
 * Mark As Reviewed (a New submission) reports the API's message and the dialog and the list read again.
 */
export function FormSubmissionModal({ submissionId, canWrite, pageTitle, onClose }: FormSubmissionModalProps) {
  //#region Hooks
  const submission = useFormSubmission(submissionId)
  const review = useReviewFormSubmission()
  //#endregion

  //#region Handlers
  const markReviewed = () => {
    review.mutate({ id: submissionId }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  const data = submission.data
  const details = useMemo(() => (data
    ? [
        { id: 'txtSubmissionUser', label: 'Submitted By', value: data.userName },
        { id: 'txtSubmissionFamily', label: 'Family', value: submissionFamilyText(data.familyName, data.familyCode) },
        { id: 'txtSubmissionDate', label: 'Submitted At', value: formatUtcDateTime(data.submittedAt) },
        { id: 'txtSubmissionStatus', label: 'Status', value: <Badge tone={isNewSubmission(data.status) ? 'warning' : 'success'}>{submissionStatusName(data.status)}</Badge> },
        ...(data.reviewedByName ? [{ id: 'txtSubmissionReviewedBy', label: 'Reviewed By', value: `${data.reviewedByName}, ${formatUtcDateTime(data.reviewedAt)}` }] : []),
      ]
    : []), [data])
  const answers = useMemo(() => (data ? data.answers.map((answer) => ({ id: `txtAnswer${idToText(answer.fieldId)}`, label: answer.label, value: answerText(answer) })) : []), [data])
  return (
    <Modal
      id="dlgFormSubmission"
      open
      onClose={onClose}
      title="Form Submission"
      description={data?.documentTitle}
      size="lg"
      footer={
        <>
          <Show when={canWrite && data && isNewSubmission(data.status)}>
            <Button id="btnMarkReviewed" variant="primary" startIcon={<Icon as={CircleCheck} />} loading={review.isPending} onClick={markReviewed}>Mark As Reviewed</Button>
          </Show>
          <Button id="btnCloseFormSubmission" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
        </>
      }
    >
      <Show when={submission.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={submission.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(submission.error)}</Alert>
      </Show>
      <Show when={data}>
        <Stack gap={4}>
          <DetailList id="listSubmissionDetails" items={details} />
          <Heading level={3}>Answers</Heading>
          <DetailList id="listSubmissionAnswers" items={answers} />
        </Stack>
      </Show>
    </Modal>
  )
  //#endregion
}
