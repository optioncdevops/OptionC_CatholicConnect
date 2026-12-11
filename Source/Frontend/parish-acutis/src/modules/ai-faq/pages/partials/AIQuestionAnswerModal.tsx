import { X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useAIQuestion } from '../../hooks/useAIFaq'
import { aiFaqLanguageLabel, aiFaqPageLabel, aiFaqPortalLabel } from '../../utils/aiFaqUtils'

export interface AIQuestionAnswerModalProps {
  /** The asked question to show. */
  id: number
  pageTitle: string
  onClose: () => void
}

/** "Sample Answer": a question people ask with the answer the model gave the last time it was recorded, read-only, so a person can judge it before making a FAQ entry from it. */
export function AIQuestionAnswerModal({ id, pageTitle, onClose }: AIQuestionAnswerModalProps) {
  //#region Hooks
  const { data: question, isLoading, error } = useAIQuestion(id)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgAIQuestionAnswer"
      open
      onClose={onClose}
      title="Sample Answer"
      size="lg"
      footer={<Button startIcon={<Icon as={X} />} id="btnCloseAIQuestionAnswer" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={question}>
        <Stack gap={4}>
          <Alert tone="warning" title="Unverified Answer">This is an answer the model gave to a user and nobody has checked it. Review it carefully before you use it in a FAQ entry.</Alert>
          <Grid cols={2}>
            <Fact id="txtQuestionPortal" label="Portal" value={question ? aiFaqPortalLabel(question.portalCode) : undefined} />
            <Fact id="txtQuestionPage" label="Page" value={question ? aiFaqPageLabel(question.routePath) : undefined} />
            <Fact id="txtQuestionLanguage" label="Language" value={question ? aiFaqLanguageLabel(question.language) : undefined} />
            <Fact id="txtQuestionLastAsked" label="Last Asked" value={formatUtcDateTime(question?.lastAskedAt)} />
          </Grid>
          <Fact id="txtQuestionSample" label="Sample Question" value={question?.sampleQuestion} multiline />
          <Fact id="txtQuestionSampleAnswer" label="Sample Answer" value={question?.sampleAnswer} multiline />
        </Stack>
      </Show>
    </Modal>
  )
  //#endregion
}
