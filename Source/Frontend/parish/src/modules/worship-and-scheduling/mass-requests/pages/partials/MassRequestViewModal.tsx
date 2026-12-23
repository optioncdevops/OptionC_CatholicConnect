import { X } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Row } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import type { MassRequestRow } from '../../types/MassRequest.types'
import { massRequestStatusText, requesterKindText } from '../../utils/massRequestUtils'

export interface MassRequestViewModalProps {
  request: MassRequestRow
  /** A parishioner's own view: no requester or contact facts. */
  isMemberView: boolean
  onClose: () => void
}

/** Every fact of one mass request, read only. */
export function MassRequestViewModal({ request, isMemberView, onClose }: MassRequestViewModalProps) {
  //#region Render
  const lines = [
    { id: 'txtMassViewIntention', label: 'Intention', value: request.intention },
    { id: 'txtMassViewDedicatedTo', label: 'Dedicated To', value: request.dedicatedTo ?? '' },
    { id: 'txtMassViewStatus', label: 'Status', value: massRequestStatusText(request.status) },
    { id: 'txtMassViewFirstDate', label: 'First Choice Date', value: formatDate(request.firstChoiceDate) },
    { id: 'txtMassViewSecondDate', label: 'Second Choice Date', value: request.secondChoiceDate ? formatDate(request.secondChoiceDate) : '' },
    ...(isMemberView
      ? []
      : [
        { id: 'txtMassViewRequester', label: `Requested By (${requesterKindText(request.requesterKind)})`, value: request.requesterName },
        { id: 'txtMassViewEmail', label: 'Email', value: request.email ?? '' },
        { id: 'txtMassViewMobile', label: 'Mobile', value: request.mobile ?? '' },
        { id: 'txtMassViewFamily', label: 'Family', value: request.familyName ?? '' },
        { id: 'txtMassViewParish', label: 'Parish', value: request.churchName },
      ]),
    { id: 'txtMassViewAmount', label: 'Amount', value: request.paymentAmount === null || request.paymentAmount === undefined ? '' : formatAmount(request.paymentAmount) },
    { id: 'txtMassViewRequestedAt', label: 'Requested On', value: formatDate(request.requestedAt) },
    { id: 'txtMassViewDecidedAt', label: 'Responded On', value: request.decidedAt ? formatDate(request.decidedAt) : '' },
    { id: 'txtMassViewReason', label: 'Response', value: request.decisionReason ?? '' },
  ].filter((line) => line.value.trim() !== '')

  return (
    <Modal
      id="dlgViewMassRequest"
      open
      onClose={onClose}
      title="Mass Request"
      size="lg"
      footer={(
        <Row gap={2} justify="center">
          <Button id="btnCloseMassRequest" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
        </Row>
      )}
    >
      <Grid cols={2}>
        {lines.map((line) => <Fact key={line.id} id={line.id} label={line.label} value={line.value} />)}
      </Grid>
    </Modal>
  )
  //#endregion
}
