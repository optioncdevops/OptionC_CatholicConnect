import type { ColumnDef } from '@tanstack/react-table'
import { Eye, Lock } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Icon, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useOpenSeminarianDocument } from '../../hooks/useSeminarians'
import type { ChecklistItem, SeminarianProfile } from '../../types/Seminarians.types'
import { toneOfStatus } from '../../utils/seminariansUtils'

const TITLE = 'Seminarian Profile'

/** The reason a restricted document cannot be opened. */
const RESTRICTED = 'Requires The Confidential Documents Right.'

/** Documents: the papers of his admission file and the consent form. The psychological report is locked without the Confidential Documents right; every view is logged. */
export function DocumentsTab({ profile }: { profile: SeminarianProfile }) {
  //#region Hooks
  const { mutate: open } = useOpenSeminarianDocument()
  //#endregion

  //#region Columns
  // Built on every render: Open reads this render's profile.
  const locked = (item: ChecklistItem) => item.restricted && !profile.canSeeRestricted
  const columns: ColumnDef<ChecklistItem>[] = [
    {
      id: 'label',
      header: 'Document',
      accessorKey: 'label',
      cell: ({ row: { original: item } }) => (
        <Stack gap={0}>
          <Row gap={2}>
            <Text weight="semibold">{item.label}</Text>
            <Show when={item.restricted}><Badge tone="gold"><Icon as={Lock} size="xs" /> Restricted</Badge></Show>
          </Row>
          <Show when={locked(item)}><Text size="xs" tone="muted">Requires the Confidential Documents right.</Text></Show>
        </Stack>
      ),
    },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={row.original.status === 'Received' ? 'success' : row.original.status === 'Missing' ? 'warning' : 'neutral'} dot>{row.original.status}</Badge> },
    { id: 'file', header: 'File', accessorFn: (item) => item.fileName ?? '-', cell: ({ row: { original: item } }) => (locked(item) && item.fileName ? <Text tone="muted">Locked</Text> : <Text mono size="xs">{item.fileName ?? '-'}</Text>) },
    actionsColumn<ChecklistItem>((item) => [
      {
        key: 'open', id: 'menuItemOpenSeminarianDocument', label: 'Open', icon: <Icon as={Eye} />, disabled: !item.fileName || locked(item), disabledReason: locked(item) ? RESTRICTED : 'No File.',
        onSelect: () => { open({ id: profile.id, key: item.key }, { onSuccess: (result) => { notify.result(TITLE, result) }, onError: (e) => { notify.failure(TITLE, e) } }) },
      },
    ], (item) => item.label),
  ]
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PrimaryCard id="cardConsent" title="Consent Form" description="Evaluations and transcripts are released to the sponsor only while the consent is signed.">
        <Grid cols={3}>
          <Fact id="txtConsentStatus" label="Status" value={<Badge tone={toneOfStatus(profile.consent)} dot>{profile.consent}</Badge>} />
          <Fact id="txtConsentDate" label="Date" value={formatDate(profile.consentDate)} />
        </Grid>
      </PrimaryCard>
      <PrimaryCard id="cardDocuments" title="Documents" description="From his admission file." flush>
        <DataTable id="tblSeminarianDocuments" columns={columns} data={profile.documents} getRowId={(item) => item.key} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Documents" />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
