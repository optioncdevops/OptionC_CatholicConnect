import { Link2Off, UserCheck, UserPlus } from '@app/components/icons/fontAwesome'
import { Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, TertiaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { DuplicateMatch } from '../../types/Admissions.types'

export interface DuplicateModalProps {
  matches: DuplicateMatch[]
  saving: boolean
  /** Link the new application to this existing record, or `null` to create a new person. */
  onChoose: (match: DuplicateMatch | null) => void
  onCancel: () => void
}

/** "Possible Existing Record": a person with the same name and date of birth, or the same e-mail, is already known. Link To Existing or Create New. */
export function DuplicateModal({ matches, saving, onChoose, onCancel }: DuplicateModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgPossibleDuplicate"
      open={matches.length > 0}
      onClose={onCancel}
      title="Possible Existing Record"
      description="This person may already be in Catholic Connect. Link the application to the existing record, or create a new one."
      size="lg"
      footer={(
        <>
          <Button id="btnCreateNewRecord" variant="secondary" startIcon={<Icon as={UserPlus} />} loading={saving} onClick={() => { onChoose(null) }}>Create New</Button>
          <Button id="btnCancelDuplicate" variant="outline" startIcon={<Icon as={Link2Off} />} disabled={saving} onClick={onCancel}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Alert tone="warning" title="Same Name And Date Of Birth, Or Same Email" />
        {matches.map((match) => (
          <TertiaryCard key={match.key} id={`cardMatch${match.key.replace('-', '')}`}>
            <Row justify="between" gap={3}>
              <Stack gap={0}>
                <Row gap={2}><Text weight="semibold">{match.name}</Text><Badge tone="info">{match.kind}</Badge></Row>
                <Text size="xs" tone="muted">Born {formatDate(match.dateOfBirth)} · {match.email} · {match.detail}</Text>
              </Stack>
              <Button id={`btnLinkExisting${match.key.replace('-', '')}`} size="sm" startIcon={<Icon as={UserCheck} />} disabled={saving} onClick={() => { onChoose(match) }}>Link To Existing</Button>
            </Row>
          </TertiaryCard>
        ))}
      </Stack>
    </Modal>
  )
  //#endregion
}
