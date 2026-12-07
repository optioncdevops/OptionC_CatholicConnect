import { CheckCircle2, Send, X, XCircle } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import type { EvaluationDetail } from '../../types/Evaluations.types'
import { releaseChecklist } from '../../utils/evaluationsUtils'

export interface ReleaseModalProps {
  open: boolean
  detail: EvaluationDetail
  saving: boolean
  onConfirm: () => void
  onClose: () => void
}

/** Release: the checklist before the report goes to the sponsor (Admin signature, the seminarian's reading or refusal, the consent form); the API decides. */
export function ReleaseModal({ open, detail, saving, onConfirm, onClose }: ReleaseModalProps) {
  //#region Render
  const checklist = releaseChecklist(detail)
  const blocked = checklist.some((item) => !item.ok)
  return (
    <Modal
      id="dlgRelease"
      open={open}
      onClose={onClose}
      title="Release Evaluation"
      description={`The report is sent to ${detail.evaluation.sponsorName ?? 'the sponsor'} and locked.`}
      footer={(
        <>
          <Button id="btnConfirmRelease" variant="success" startIcon={<Icon as={Send} />} disabled={blocked} loading={saving} onClick={onConfirm}>Release</Button>
          <Button id="btnCancelRelease" variant="outline" startIcon={<Icon as={X} />} disabled={saving} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        {checklist.map((item) => (
          <Row key={item.label} gap={2}>
            <Icon as={item.ok ? CheckCircle2 : XCircle} size="md" label={item.ok ? 'Done' : 'Missing'} />
            <Text tone={item.ok ? 'success' : 'danger'} weight="medium">{item.label}</Text>
          </Row>
        ))}
        <Show when={blocked}>
          <Alert tone="danger" title="Release Is Blocked">The release opens when every item above is done. A revoked or missing consent form keeps the report inside the seminary.</Alert>
        </Show>
      </Stack>
    </Modal>
  )
  //#endregion
}
