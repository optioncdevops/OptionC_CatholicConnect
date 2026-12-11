import type { ColumnDef } from '@tanstack/react-table'
import { Eye, Lock } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { intToText } from '@app/utilities/valueConvert'
import { useSeminarianDocument } from '../../hooks/useSeminarians'
import type { SeminarianDetail, SeminarianDocument } from '../../types/Seminarians.types'
import { consentLabel, consentTone, verificationLabel, verificationTone } from '../../utils/seminariansUtils'

const TITLE = 'Seminarian Profile'

/** The reason a restricted document cannot be opened. */
const RESTRICTED = 'Requires The Confidential Documents Right.'

/** Documents: the papers of his file (latest version of each) and the consent form. A confidential paper is locked without the Confidential Documents right; every view is logged. */
export function DocumentsTab({ detail: { profile, documents } }: { detail: SeminarianDetail }) {
  //#region Hooks
  const { mutate: download } = useSeminarianDocument()
  //#endregion

  //#region Columns
  // Built on every render: Open reads this render's profile.
  const locked = (item: SeminarianDocument) => item.isConfidential && !profile.canSeeRestricted
  const columns: ColumnDef<SeminarianDocument>[] = [
    {
      id: 'documentName',
      header: 'Document',
      accessorKey: 'documentName',
      cell: ({ row: { original: item } }) => (
        <Stack gap={0}>
          <Row gap={2}>
            <Text weight="semibold">{item.documentName}</Text>
            <Show when={item.isConfidential}><Badge tone="gold"><Icon as={Lock} size="xs" /> Restricted</Badge></Show>
          </Row>
          <Show when={locked(item)}><Text size="xs" tone="muted">Requires the Confidential Documents right.</Text></Show>
        </Stack>
      ),
    },
    { id: 'status', header: 'Status', accessorFn: (item) => verificationLabel(item.verificationStatus), cell: ({ row }) => <Badge tone={verificationTone(row.original.verificationStatus)} dot>{verificationLabel(row.original.verificationStatus)}</Badge> },
    { id: 'version', header: 'Version', accessorKey: 'versionNumber', meta: { align: 'right' }, cell: ({ row }) => `V${intToText(row.original.versionNumber)}` },
    { id: 'uploadedAt', header: 'Uploaded On', accessorKey: 'uploadedAt', cell: ({ row }) => formatDate(row.original.uploadedAt) },
    { id: 'file', header: 'File', accessorFn: (item) => item.fileName ?? '-', cell: ({ row: { original: item } }) => (locked(item) && item.fileName ? <Text tone="muted">Locked</Text> : <Text mono size="xs">{item.fileName ?? '-'}</Text>) },
    actionsColumn<SeminarianDocument>((item) => [
      {
        key: 'open', id: 'menuItemOpenSeminarianDocument', label: 'Open', icon: <Icon as={Eye} />, disabled: !item.fileName || locked(item), disabledReason: locked(item) ? RESTRICTED : 'No File.',
        onSelect: () => { download({ id: profile.id, documentId: item.id }, { onSuccess: (file) => { downloadBlob(file, item.fileName ?? item.documentName) }, onError: (e) => { notify.failure(TITLE, e) } }) },
      },
    ], (item) => item.documentName),
  ]
  //#endregion

  //#region Render
  const consentDate = profile.consentStatus === 2 ? profile.consentRevokedOn : profile.consentSignedOn
  return (
    <Stack gap={4}>
      <SecondaryCard id="cardConsent" title="Consent Form" description="Evaluations and transcripts are released to the sponsor only while the consent is signed.">
        <Grid cols={3}>
          <Fact id="txtConsentStatus" label="Status" value={<Badge tone={consentTone(profile.consentStatus)} dot>{consentLabel(profile.consentStatus)}</Badge>} />
          <Fact id="txtConsentDate" label="Date" value={formatDate(consentDate)} />
        </Grid>
      </SecondaryCard>
      <SecondaryCard id="cardDocuments" title="Documents" description="From his admission file." flush>
        <DataTable id="tblSeminarianDocuments" columns={columns} data={documents} getRowId={(item) => String(item.id)} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Documents" />
      </SecondaryCard>
    </Stack>
  )
  //#endregion
}
