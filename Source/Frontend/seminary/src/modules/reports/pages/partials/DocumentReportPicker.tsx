import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { FileText } from '@app/components/icons/fontAwesome'
import { Select } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, PrimaryCard } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import type { DocumentPick, DocumentReportKey, ReportLookups, ReportPreviewState } from '../../types/Reports.types'
import { EMPTY_DOCUMENT_PICK, REPORT_PATHS } from '../../utils/reportsUtils'

export interface DocumentReportPickerProps {
  report: DocumentReportKey
  title: string
  description: string
  lookups: ReportLookups | undefined
}

/** c) d) e) The document reports: pick the seminarian (and the cycle) or the placement, then open the PDF preview. */
export function DocumentReportPicker({ report, title, description, lookups }: DocumentReportPickerProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [pick, setPick] = useState<DocumentPick>(EMPTY_DOCUMENT_PICK)
  //#endregion

  //#region Functions
  const evaluations = useMemo(() => (lookups?.releasedEvaluations ?? []).filter((item) => item.seminarianId === pick.seminarianId).map(({ value, label }) => ({ value, label })), [lookups, pick.seminarianId])
  const chosen = report === 'releasedEvaluation' ? pick.evaluationId : report === 'transcript' ? pick.seminarianId : pick.placementId
  //#endregion

  //#region Handlers
  const handleOpen = () => {
    const id = toPositiveInt(chosen)
    if (id === undefined) return
    const state: ReportPreviewState = { report, id }
    void navigate(REPORT_PATHS.preview, { state })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id={`card${report}`} title={title} description={description}>
      <Stack gap={4}>
        <Row gap={3} wrap align="end">
          <Show when={report !== 'internshipEvaluation'}>
            <Select id="ddlReportSeminarian" label="Seminarian" placeholder="Select seminarian" options={lookups?.seminarians ?? []} value={pick.seminarianId} onChange={(seminarianId) => { setPick({ ...pick, seminarianId, evaluationId: null }) }} />
          </Show>
          <Show when={report === 'releasedEvaluation'}>
            <Select id="ddlReportCycle" label="Cycle" placeholder={pick.seminarianId ? 'Select cycle' : 'Select seminarian first'} options={evaluations} value={pick.evaluationId} onChange={(evaluationId) => { setPick({ ...pick, evaluationId }) }} disabled={!pick.seminarianId} searchable={false} />
          </Show>
          <Show when={report === 'internshipEvaluation'}>
            <Select id="ddlReportPlacement" label="Placement" placeholder="Select placement" options={lookups?.placements ?? []} value={pick.placementId} onChange={(placementId) => { setPick({ ...pick, placementId }) }} />
          </Show>
        </Row>
        <Show when={report === 'releasedEvaluation' && pick.seminarianId && evaluations.length === 0}>
          <Text tone="muted">He has no released evaluation yet.</Text>
        </Show>
        <Row>
          <Button id="btnOpenPdfPreview" startIcon={<Icon as={FileText} />} disabled={!chosen} onClick={handleOpen}>Open PDF Preview</Button>
        </Row>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
