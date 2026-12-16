import { BookMarked, X } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Badge, Button, Icon, Modal } from '@app/components/ui'
import { formatInteger } from '@app/utilities/numberFormat'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { AIFeedbackQuestionRow } from '../../types/AIFeedback.types'
import { AI_FEEDBACK_STATUS_TONES, aiFeedbackLanguageLabel, aiFeedbackPageLabel, aiFeedbackPortalLabel, aiFeedbackStatusLabel } from '../../utils/aiFeedbackUtils'

export interface AIFeedbackQuestionModalProps {
  /** The question to show, or null while the dialog is closed. */
  row: AIFeedbackQuestionRow | null
  /** True when the role may open the FAQ page: a learned question then offers the Open FAQ button. */
  canOpenFaq: boolean
  onOpenFaq: (faqId: number) => void
  onClose: () => void
}

/**
 * "Question": one screened sample question of the learning list with its sample answer, read-only. The texts are shown as plain text (never as HTML) and carry no customer or user. A question
 * that was learned as a FAQ answer offers a button that opens its FAQ entry.
 */
export function AIFeedbackQuestionModal({ row, canOpenFaq, onOpenFaq, onClose }: AIFeedbackQuestionModalProps) {
  //#region Render
  const faqId = row?.promotedFaqId ?? null
  return (
    <Modal
      id="dlgAIFeedbackQuestion"
      open={row !== null}
      onClose={onClose}
      title="Question"
      size="lg"
      footer={(
        <>
          {faqId !== null && canOpenFaq
            ? <Button startIcon={<Icon as={BookMarked} />} id="btnOpenAIFeedbackFaq" variant="primary" onClick={() => { onOpenFaq(faqId) }}>Open FAQ</Button>
            : null}
          <Button startIcon={<Icon as={X} />} id="btnCloseAIFeedbackQuestion" variant="outline" onClick={onClose}>Close</Button>
        </>
      )}
    >
      {row ? (
        <Stack gap={4}>
          <Grid cols={2}>
            <Fact id="txtFeedbackQuestionPortal" label="Portal" value={aiFeedbackPortalLabel(row.portal)} />
            <Fact id="txtFeedbackQuestionPage" label="Page" value={aiFeedbackPageLabel(row.routePath)} />
            <Fact id="txtFeedbackQuestionLanguage" label="Language" value={aiFeedbackLanguageLabel(row.language)} />
            <Fact id="txtFeedbackQuestionStatus" label="Status" value={<Badge tone={AI_FEEDBACK_STATUS_TONES[row.status] ?? 'neutral'} dot>{aiFeedbackStatusLabel(row.status)}</Badge>} />
            <Fact id="txtFeedbackQuestionAsked" label="Asked" value={formatInteger(row.askCount)} />
            <Fact id="txtFeedbackQuestionLastAsked" label="Last Asked" value={formatUtcDateTime(row.lastAskedAt)} />
            <Fact id="txtFeedbackQuestionUp" label="Thumbs Up" value={formatInteger(row.thumbsUpCount)} />
            <Fact id="txtFeedbackQuestionDown" label="Thumbs Down" value={formatInteger(row.thumbsDownCount)} />
          </Grid>
          <Fact id="txtFeedbackQuestionText" label="Question" value={row.sampleQuestion} multiline />
          <Fact id="txtFeedbackQuestionAnswer" label="Answer" value={row.sampleAnswer} multiline />
        </Stack>
      ) : null}
    </Modal>
  )
  //#endregion
}
