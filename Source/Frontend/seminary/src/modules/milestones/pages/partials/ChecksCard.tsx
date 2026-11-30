import { CheckCircle2, CircleDashed, XCircle } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { CommonCheckbox } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Icon, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useSetDocument } from '../../hooks/useMilestones'
import type { MilestoneCheck, PetitionDetail } from '../../types/Milestones.types'

const TITLE = 'Petition Details'

const STATE_LOOK = {
  pass: { tone: 'success', icon: CheckCircle2, text: 'Passed' },
  fail: { tone: 'danger', icon: XCircle, text: 'Missing' },
  na: { tone: 'neutral', icon: CircleDashed, text: 'Not Applicable' },
} as const

/**
 * The canonical checks of the petition (a green tick passed, a red cross missing, grey not applicable), each with its canon, and the documents the Admin
 * marks as received while the petition is open.
 */
export function ChecksCard({ petition }: { petition: PetitionDetail }) {
  //#region Hooks
  const { mutate: setDocument, isPending } = useSetDocument()
  //#endregion

  //#region Functions
  const counted = petition.checks.filter((item) => item.state !== 'na')
  const passed = counted.filter((item) => item.state === 'pass').length
  const editable = petition.canDecide && ['Petitioned', 'Voting', 'Sent To Sponsor'].includes(petition.status)
  const renderCheck = (item: MilestoneCheck) => {
    const look = STATE_LOOK[item.state]
    return (
      <Row key={item.key} justify="between" align="start" gap={3}>
        <Row gap={2} align="start">
          <Badge tone={look.tone}><Icon as={look.icon} size="xs" /> {look.text}</Badge>
          <Stack gap={0}>
            <Text weight="semibold">{item.label}</Text>
            <Text size="xs" tone="muted">{item.detail}</Text>
          </Stack>
        </Row>
        <Show when={item.canon}><Badge>{item.canon}</Badge></Show>
      </Row>
    )
  }
  //#endregion

  //#region Handlers
  const handleDocument = (key: string, received: boolean) => {
    setDocument({ id: petition.id, key, received }, {
      onSuccess: (result) => { notify.result(TITLE, result) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      id="cardCanonicalChecks"
      title="Canonical Checks"
      description={`Measured on the planned date of the ${petition.milestone.toLowerCase()}.`}
      actions={<Badge tone={counted.some((item) => item.state === 'fail') ? 'danger' : 'success'} dot>{intToText(passed)}/{intToText(counted.length)} Passed</Badge>}
    >
      <Stack gap={4}>
        <Stack gap={3}>{petition.checks.map(renderCheck)}</Stack>
        <SecondaryCard id="cardPetitionDocuments" title="Documents" description={editable ? 'Mark each document when it is received.' : undefined}>
          <Stack gap={2}>
            {petition.documents.map((item) => (
              <Row key={item.key} justify="between" gap={3}>
                <Text>{item.label}</Text>
                <Show when={editable} fallback={<Badge tone={item.received ? 'success' : 'warning'} dot>{item.received ? 'Received' : 'Not Received'}</Badge>}>
                  <CommonCheckbox name={`chkDocument${item.key}`} label="Mark Received" checked={item.received} disabled={isPending} hideErrorMessage onCheckedChange={(checked) => { handleDocument(item.key, checked) }} />
                </Show>
              </Row>
            ))}
          </Stack>
        </SecondaryCard>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
