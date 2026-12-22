import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { CircleCheck, Clock, Cross, Droplet, FileText, Flame, HeartPulse, History, Info, Ring, Wheat, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DetailList, MilestoneTimeline, PageHeader, Show, Stack, Text, MetricBar } from '@app/components/layout'
import { BentoCell, BentoGrid, DefinitionGrid, IdentityHero, MetricCard, PanelBody, PortalCard } from '@app/components/portal'
import { Alert, Avatar, Badge, Button, Tabs, Icon, PageSpinner, Skeleton } from '@app/components/ui'
import { SectionPanel } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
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
 * Sacramental Records (`/sacramental-records`, menu "My Family", feature 302, phase 16 step B), laid out like Family Profile (the portal cards, 2026-12-17):
 * a strip of the family members the signed-in member may see (only the member, or the whole family for its head, owner decision F4; shown when there are
 * two or more), then one panel: the chosen member's card (Read Only and progress chips) beside a Sacrament Progress card, the Sacrament History timeline
 * (filled when received, from a register entry in any parish or the member's sacrament summary; a node scrolls to its card), one card per sacrament with
 * its register entries, and the Record History, newest first. A certificate is asked for on Certificate Requests (decision F9); the cards link there.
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
  const notRecordedCount = kinds.length - receivedCount
  //#endregion

  //#region Functions
  const recordItems = (record: SacramentalRecord) => {
    const key = sacramentalRecordRowId(record)
    return [
      { id: `txtSacramentDate${key}`, label: sacramentDateLabel(record.kind), value: formatDate(record.sacramentDate) },
      { id: `txtSacramentPlace${key}`, label: 'Church Or Place', value: record.place },
      { id: `txtSacramentMinister${key}`, label: sacramentMinisterLabel(record.kind), value: record.ministerName },
      ...(record.kind === 4 ? [{ id: `txtSacramentSpouse${key}`, label: 'Spouse', value: record.spouseName }] : []),
      { id: `txtSacramentParish${key}`, label: 'Registered Parish', value: record.parishName },
      { id: `txtSacramentCode${key}`, label: 'Record Id', value: record.code },
      { id: `txtSacramentRegister${key}`, label: 'Register', value: registerReference(record) },
    ]
  }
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
      <Show when={memberList.length > 1}>
        <Tabs<string>
          id="navSacramentalRecordMembers"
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
      <SectionPanel>
        <PanelBody>
          <BentoGrid>
            <BentoCell span={7}>
              <IdentityHero
                id="sectionSacramentMember"
                name={member?.fullName ?? PAGE_TITLE}
                eyebrow="Sacramental Records"
                leading={<Avatar name={member?.fullName ?? PAGE_TITLE} size="lg" />}
                place="Records come from the parish registers. To correct an entry, contact the parish office."
                placeIcon={<Icon as={Info} size="sm" />}
              >
                <Badge tone="info">Read Only</Badge>
                <Badge tone="gold">{`${intToText(receivedCount)} Of ${intToText(kinds.length)} Recorded`}</Badge>
              </IdentityHero>
            </BentoCell>
            <BentoCell span={5}>
              <PortalCard id="cardSacramentProgress" title="Sacrament Progress" icon={<Icon as={History} size="md" />}>
                <MetricBar>
                  <MetricCard id="crdSacramentsReceived" label="Received" value={intToText(receivedCount)} zero={receivedCount === 0} icon={<Icon as={CircleCheck} size="md" />} />
                  <MetricCard id="crdSacramentsNotRecorded" label="Not Recorded" value={intToText(notRecordedCount)} zero={notRecordedCount === 0} icon={<Icon as={Clock} size="md" />} />
                </MetricBar>
              </PortalCard>
            </BentoCell>

            <BentoCell span={12}>
              <PortalCard id="sectionSacramentHistory" title="Sacrament History" icon={<Icon as={History} size="md" />}>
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
              </PortalCard>
            </BentoCell>

            {kinds.map((kind) => {
              const entries = recordsOfKind(memberRecords, kind)
              const received = isSacramentReceived(memberRecords, memberStatus, kind)
              return (
                <BentoCell key={kind} span={6} half fit>
                  <PortalCard id={sacramentCardId(kind)} title={sacramentName(kind)} icon={<Icon as={KIND_ICONS[kind]} size="md" />} actions={<Badge tone={sacramentStatusTone(received)} dot>{sacramentStatusLabel(received)}</Badge>}>
                    {records.isLoading ? <Skeleton /> : entries.length > 0 ? entries.map((record) => <DefinitionGrid key={sacramentalRecordRowId(record)} items={recordItems(record)} />) : (
                      <Stack gap={1}>
                        <Text weight="semibold">{received ? `${sacramentName(kind)} Received` : `No ${sacramentName(kind)} Record`}</Text>
                        <Text tone="muted" size="sm">{received ? 'The parish has noted it in the member\'s sacrament summary; the register entry is held by another parish.' : sacramentEmptyText(kind)}</Text>
                      </Stack>
                    )}
                    {entries.length > 0 && sacramentHasCertificate(kind) && certificateAccess.canRead ? (
                      <Stack gap={2}>
                        <Text tone="muted" size="sm">{`Recorded by ${entries[0]?.parishName ?? 'the parish'}.`}</Text>
                        <Button id={`btnRequestCertificate${String(kind)}`} variant="outline" size="sm" startIcon={<Icon as={FileText} />} onClick={() => { void navigate('/certificate-requests') }}>Request Certificate</Button>
                      </Stack>
                    ) : null}
                  </PortalCard>
                </BentoCell>
              )
            })}

            <BentoCell span={12}>
              <PortalCard id="sectionRecordHistory" title="Record History" icon={<Icon as={Clock} size="md" />}>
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
              </PortalCard>
            </BentoCell>
          </BentoGrid>
        </PanelBody>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
