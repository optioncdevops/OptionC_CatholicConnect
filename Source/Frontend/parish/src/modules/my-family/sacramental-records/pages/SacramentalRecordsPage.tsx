import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Clock, Cross, Droplet, FileText, Flame, HeartPulse, History, Ring, Wheat, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DetailList, Grid, MilestoneTimeline, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, Button, ButtonNavbar, Icon, PageSpinner, PrimaryCard, Skeleton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useSacramentStatus, useSacramentalRecordMembers, useSacramentalRecords } from '../hooks/useSacramentalRecords'
import type { SacramentalRecord, SacramentalRecordKind } from '../types/SacramentalRecord.types'
import {
  defaultMemberId, isSacramentReceived, memberKey, recordHistory, recordsOfKind, registerReference, sacramentCardId, sacramentDateLabel, sacramentEmptyText,
  sacramentHasCertificate, sacramentMinisterLabel, sacramentName, sacramentStatusLabel, sacramentStatusTone, sacramentalRecordRowId, shownSacramentKinds,
} from '../utils/sacramentalRecordUtils'

const PAGE_TITLE = 'Sacramental Records'

/** The icon of each register. */
const KIND_ICONS: Readonly<Record<SacramentalRecordKind, AppIconComponent>> = Object.freeze({
  1: Droplet,
  2: Wheat,
  3: Flame,
  4: Ring,
  5: Cross,
  6: HeartPulse,
})

/**
 * Sacramental Records (`/sacramental-records`, menu "My Family", feature 302, phase 16 step B), laid out after the prototype `demo.optionc.com/parish/sacramental.html`
 * (2026-12-14): a read-only note, a strip of the family members the signed-in member may see (only the member, or the whole family for its head, owner
 * decision F4; shown when there are two or more), the Sacrament History timeline of the chosen member (filled when received, from a register entry in any
 * parish or the member's sacrament summary; a node scrolls to its card), one card per sacrament with its register entries, and the Record History, newest
 * first. A certificate is asked for on Certificate Requests (decision F9); the cards link there.
 */
export default function SacramentalRecordsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const certificateAccess = useFeatureAccess('/certificate-requests')
  const members = useSacramentalRecordMembers()
  const status = useSacramentStatus()
  //#endregion

  //#region States
  const [chosen, setChosen] = useState('')
  const memberList = members.data ?? []
  const member = memberList.find((item) => memberKey(item.id) === chosen) ?? memberList.find((item) => item.id === defaultMemberId(memberList))
  const records = useSacramentalRecords({ memberId: member?.id }, member !== undefined)
  const memberRecords = useMemo(() => records.data ?? [], [records.data])
  const memberStatus = status.data?.find((row) => row.id === member?.id)
  const kinds = useMemo(() => shownSacramentKinds(memberRecords), [memberRecords])
  const receivedCount = kinds.filter((kind) => isSacramentReceived(memberRecords, memberStatus, kind)).length
  //#endregion

  //#region Functions
  const recordItems = (record: SacramentalRecord) => [
    { id: `txtSacramentDate${sacramentalRecordRowId(record)}`, label: sacramentDateLabel(record.kind), value: formatDate(record.sacramentDate) },
    { label: 'Church Or Place', value: record.place },
    { label: sacramentMinisterLabel(record.kind), value: record.ministerName },
    ...(record.kind === 4 ? [{ label: 'Spouse', value: record.spouseName }] : []),
    { label: 'Registered Parish', value: record.parishName },
    { label: 'Record Id', value: record.code },
    { label: 'Register', value: registerReference(record) },
  ]
  //#endregion

  //#region Render
  if (members.isLoading) return <PageSpinner />
  if (members.error || !members.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(members.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={certificateAccess.canRead}>
            <Button id="btnGoToCertificateRequests" variant="outline" startIcon={<Icon as={FileText} />} onClick={() => { void navigate('/certificate-requests') }}>Certificate Requests</Button>
          </Show>
        }
      />
      <Alert tone="info" title="Read Only">Records come from the parish sacramental registers. To correct an entry, contact the parish office; corrections are made only from the original register.</Alert>
      <Show when={memberList.length > 1}>
        <ButtonNavbar<string>
          id="navSacramentalRecordMembers"
          ariaLabel="Choose Family Member"
          size="lg"
          items={memberList.map((item) => ({
            key: memberKey(item.id),
            id: `btnSacramentalMember${String(item.id)}`,
            label: `${item.fullName} (${item.isSelf ? 'You' : item.relationshipName})`,
            icon: <Avatar name={item.fullName} size="sm" />,
          }))}
          value={memberKey(member?.id)}
          onChange={setChosen}
        />
      </Show>
      <Show when={records.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(records.error)}</Alert>
      </Show>
      <PrimaryCard
        id="sectionSacramentHistory"
        title={<Row gap={2}><Icon as={History} />Sacrament History</Row>}
        actions={<Text tone="muted" size="sm">{`${member?.fullName ?? ''} · ${String(receivedCount)} Of ${String(kinds.length)} Recorded`}</Text>}
      >
        {records.isLoading ? <Skeleton /> : (
          <MilestoneTimeline
            id="tlSacraments"
            ariaLabel="Sacrament History"
            items={kinds.map((kind) => {
              const first = recordsOfKind(memberRecords, kind)[0]
              const received = isSacramentReceived(memberRecords, memberStatus, kind)
              const KindIcon = KIND_ICONS[kind]
              return {
                key: String(kind),
                id: `btnTimelineSacrament${String(kind)}`,
                label: sacramentName(kind),
                caption: first ? formatDate(first.sacramentDate) : received ? 'Received' : '',
                state: received ? 'done' : 'none',
                icon: <KindIcon />,
                targetId: sacramentCardId(kind),
              }
            })}
            legend={{ done: 'Received', none: 'Not Recorded' }}
            hint="Select a sacrament to jump to its record."
          />
        )}
      </PrimaryCard>
      <Grid cols="pair-lg" gap={6}>
        {kinds.map((kind) => {
          const entries = recordsOfKind(memberRecords, kind)
          const received = isSacramentReceived(memberRecords, memberStatus, kind)
          return (
            <PrimaryCard
              key={kind}
              id={sacramentCardId(kind)}
              title={<Row gap={2}><Icon as={KIND_ICONS[kind]} />{sacramentName(kind)}</Row>}
              actions={<Badge tone={sacramentStatusTone(received)} dot>{sacramentStatusLabel(received)}</Badge>}
              footer={entries.length > 0 && sacramentHasCertificate(kind) && certificateAccess.canRead ? (
                <Row gap={3} justify="between" wrap>
                  <Text tone="muted" size="sm">{`Recorded by ${entries[0]?.parishName ?? "the parish"}. Certificates are issued through Certificate Requests.`}</Text>
                  <Button id={`btnRequestCertificate${String(kind)}`} variant="outline" size="sm" startIcon={<Icon as={FileText} />} onClick={() => { void navigate('/certificate-requests') }}>Request Certificate</Button>
                </Row>
              ) : undefined}
            >
              {records.isLoading ? <Skeleton /> : entries.length > 0 ? (
                <Stack gap={4}>
                  {entries.map((record) => <DetailList key={sacramentalRecordRowId(record)} items={recordItems(record)} />)}
                </Stack>
              ) : (
                <Stack gap={1}>
                  <Text weight="semibold">{received ? `${sacramentName(kind)} Received` : `No ${sacramentName(kind)} Record`}</Text>
                  <Text tone="muted" size="sm">{received ? 'The parish has noted it in the member\'s sacrament summary; the register entry is held by another parish.' : sacramentEmptyText(kind)}</Text>
                </Stack>
              )}
            </PrimaryCard>
          )
        })}
      </Grid>
      <PrimaryCard id="sectionRecordHistory" title={<Row gap={2}><Icon as={Clock} />Record History</Row>}>
        {records.isLoading ? <Skeleton /> : memberRecords.length > 0 ? (
          <DetailList
            items={recordHistory(memberRecords).map((record) => ({
              id: `txtRecordHistory${sacramentalRecordRowId(record)}`,
              label: formatDate(record.sacramentDate),
              value: `${sacramentName(record.kind)} Recorded`,
              note: joinFilled([record.parishName, registerReference(record)], ' · '),
            }))}
          />
        ) : (
          <Text tone="muted" size="sm">No register entry is recorded for this member yet.</Text>
        )}
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
