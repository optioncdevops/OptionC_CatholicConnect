import { Link2Off, UserPlus } from '@app/components/icons/fontAwesome'
import { Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, TertiaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { DuplicateMatch } from '../../types/Admissions.types'
import { duplicateKindLabel } from '../../utils/admissionsUtils'

export interface DuplicateModalProps {
  matches: DuplicateMatch[]
  saving: boolean
  /** Save the application as a new record. */
  onCreate: () => void
  onCancel: () => void
}

/** "Possible Existing Record": a seminarian or application with the same name and date of birth, or the same e-mail, is already known. Create New or Cancel. */
export function DuplicateModal({ matches, saving, onCreate, onCancel }: DuplicateModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgPossibleDuplicate"
      open={matches.length > 0}
      onClose={onCancel}
      title="Possible Existing Record"
      description="This person may already be in Catholic Connect. Check the records below before you create a new one."
      size="lg"
      footer={(
        <>
          <Button id="btnCreateNewRecord" variant="secondary" startIcon={<Icon as={UserPlus} />} loading={saving} onClick={onCreate}>Create New</Button>
          <Button id="btnCancelDuplicate" variant="outline" startIcon={<Icon as={Link2Off} />} disabled={saving} onClick={onCancel}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Alert tone="warning" title="Same Name And Date Of Birth, Or Same Email" />
        {matches.map((match) => (
          <TertiaryCard key={`${String(match.kind)}-${String(match.id)}`} id={`cardMatch${String(match.kind)}${String(match.id)}`}>
            <Stack gap={0}>
              <Row gap={2}><Text weight="semibold">{match.name}</Text><Badge tone="info">{duplicateKindLabel(match.kind)}</Badge></Row>
              <Text size="xs" tone="muted">Born {formatDate(match.dateOfBirth)} · {match.email ?? '-'} · {match.detail ?? ''}</Text>
            </Stack>
          </TertiaryCard>
        ))}
      </Stack>
    </Modal>
  )
  //#endregion
}
